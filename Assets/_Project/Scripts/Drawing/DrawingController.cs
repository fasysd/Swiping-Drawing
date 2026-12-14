using System;
using System.Collections.Generic;
using Swiping.Audio;
using Swiping.Core;
using Swiping.Player;
using Swiping.Skills;
using Swiping.WorldCurve;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Swiping.Drawing
{
    public class DrawingController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private PlayerInk _playerInk;
        [SerializeField] private DrawSkillExecutor _skillExecutor;
        [SerializeField] private Camera _gameplayCamera;
        [SerializeField] private ScreenInkTrailGraphic _screenInkTrail;
        [SerializeField] private PlayerStatusController _playerStatusController;

        [Header("Input")]
        [SerializeField] private InputActionReference _drawAction;
        [SerializeField] private InputActionReference _pointerPositionAction;

        [Header("Templates & Settings")]
        [SerializeField] private List<GestureTemplateSO> _gestureTemplates = new List<GestureTemplateSO>();
        [SerializeField] private float _minAnchorDistance = 0.25f;
        [SerializeField] private float _inkCostPerUnit = 6f;
        [SerializeField] [Range(0f, 1f)] private float _failedDrawInkRefundRatio = 0.5f;
        [SerializeField] private int _minAnchorCount = 6;
        [SerializeField] [Range(0.5f, 0.95f)] private float _minRecognitionScore = 0.75f;

        [Header("Drawing Audio")]
        [SerializeField] private AudioSource _drawLoopSource;
        [SerializeField] private AudioClip _drawPaintbrushLoopClip;
        [SerializeField] [Range(0f, 1f)] private float _drawLoopVolume = 0.55f;
        [SerializeField] private float _drawStrokeActiveHoldSeconds = 0.14f;
        [SerializeField] private float _drawFadeSpeed = 12f;

        private readonly List<Vector2> _screenAnchors = new List<Vector2>();
        private readonly List<Vector3> _worldAnchorsXZ = new List<Vector3>();
        private float _consumedInkThisStroke;
        private float _drawMotionHoldTimer;

        public bool IsDrawing { get; private set; }

        public event Action<string> OnDrawingFeedback;
        public event Action<bool> OnDrawingStateChanged;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_matchStateController == null || _playerInk == null || _skillExecutor == null || _gameplayCamera == null || _screenInkTrail == null || _playerStatusController == null || _drawLoopSource == null)
            {
                Debug.LogError($"[{nameof(DrawingController)}] Thiếu tham chiếu bắt buộc trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_drawAction == null || _drawAction.action == null || _pointerPositionAction == null || _pointerPositionAction.action == null)
            {
                Debug.LogError($"[{nameof(DrawingController)}] Thiếu Draw hoặc PointerPosition InputActionReference trên {gameObject.name}.", this);
                enabled = false;
                return;
            }

            // Bước 2: Khởi tạo nét vẽ trên màn hình trống và kênh âm thanh cọ vẽ lúc bắt đầu
            _screenInkTrail.Clear();
            IsDrawing = false;
            _drawLoopSource.loop = true;
            _drawLoopSource.clip = _drawPaintbrushLoopClip;
            _drawLoopSource.volume = 0f;
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký sự kiện bắt đầu/kết thúc vẽ, cạn mực và đổi trạng thái trận đấu
            _drawAction.action.started += HandleDrawStarted;
            _drawAction.action.canceled += HandleDrawCanceled;
            _drawAction.action.Enable();
            _pointerPositionAction.action.Enable();

            if (_playerInk != null)
            {
                _playerInk.OnInkDepleted += HandleInkDepleted;
            }

            if (_matchStateController != null)
            {
                _matchStateController.OnStateChanged += HandleMatchStateChanged;
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện và dọn trạng thái vẽ
            if (_drawAction != null && _drawAction.action != null)
            {
                _drawAction.action.started -= HandleDrawStarted;
                _drawAction.action.canceled -= HandleDrawCanceled;
            }

            if (_playerInk != null)
            {
                _playerInk.OnInkDepleted -= HandleInkDepleted;
            }

            if (_matchStateController != null)
            {
                _matchStateController.OnStateChanged -= HandleMatchStateChanged;
            }

            CancelDrawingWithoutCast();
        }

        private void Update()
        {
            // Bước 0: Cập nhật fade âm thanh cọ vẽ theo thời gian thực ngay cả khi đã ngừng vẽ hoặc đang TimeScale = 0
            UpdateDrawingLoopAudio(Time.unscaledDeltaTime);

            // Bước 1: Chỉ lấy mẫu điểm neo và tiêu hao mực khi đang Vẽ ở trạng thái Playing
            if (!IsDrawing)
            {
                return;
            }

            if (_matchStateController.CurrentState != MatchState.Playing)
            {
                CancelDrawingWithoutCast();
                return;
            }

            Vector2 screenPos = _pointerPositionAction.action.ReadValue<Vector2>();
            if (!XZPlanePointerUtility.TryGetWorldPointOnXZ(_gameplayCamera, screenPos, out Vector3 worldPointXZ))
            {
                return;
            }

            Vector3 lastWorld = _worldAnchorsXZ[_worldAnchorsXZ.Count - 1];
            float distance = Vector3.Distance(worldPointXZ, lastWorld);

            // Bước 2: Nếu vượt ngưỡng khoảng cách tối thiểu thì tiêu hao mực và thêm điểm neo mới
            if (distance >= _minAnchorDistance)
            {
                float inkCost = distance * _inkCostPerUnit;
                float inkBefore = _playerInk.CurrentInk;
                bool hasRemainingInk = _playerInk.TryConsumeInk(inkCost);
                _consumedInkThisStroke += Mathf.Max(0f, inkBefore - _playerInk.CurrentInk);

                _screenAnchors.Add(screenPos);
                _worldAnchorsXZ.Add(worldPointXZ);
                UpdateLineRenderer();
                NotifyDrawingStrokeMoved();

                // Nếu cạn mực và OnInkDepleted chưa kết thúc nét vẽ thì kết thúc ngay
                if (!hasRemainingInk && IsDrawing)
                {
                    FinishAndRecognize();
                }
            }
        }

        private void HandleDrawStarted(InputAction.CallbackContext context)
        {
            // Bước 1: Kiểm tra trạng thái Playing, không bị khống chế, không bấm lên UI và còn mực
            if (_matchStateController.CurrentState != MatchState.Playing || _playerStatusController.IsCrowdControlled)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            if (_playerInk.CurrentInk <= 0f)
            {
                OnDrawingFeedback?.Invoke("Hết mực!");
                return;
            }

            Vector2 screenPos = _pointerPositionAction.action.ReadValue<Vector2>();
            if (!XZPlanePointerUtility.TryGetWorldPointOnXZ(_gameplayCamera, screenPos, out Vector3 worldPointXZ))
            {
                return;
            }

            // Bước 2: Bắt đầu vẽ, tạm dừng hồi mực và tạm dừng thời gian trận đấu
            IsDrawing = true;
            _consumedInkThisStroke = 0f;
            _playerInk.SetRegenPaused(true);
            _matchStateController.SetDrawingPaused(true);
            OnDrawingStateChanged?.Invoke(true);

            _screenAnchors.Clear();
            _worldAnchorsXZ.Clear();
            _screenAnchors.Add(screenPos);
            _worldAnchorsXZ.Add(worldPointXZ);
            UpdateLineRenderer();
        }

        private void HandleDrawCanceled(InputAction.CallbackContext context)
        {
            // Bước 1: Kết thúc vẽ và phân tích hình khi người chơi thả chuột phải
            if (IsDrawing)
            {
                FinishAndRecognize();
            }
        }

        private void HandleInkDepleted()
        {
            // Bước 1: Tự động hoàn tất nét vẽ nếu bình mực chạm 0
            if (IsDrawing)
            {
                FinishAndRecognize();
            }
        }

        private void HandleMatchStateChanged(MatchState newState)
        {
            // Bước 1: Hủy nét vẽ tạm nếu trận đấu chuyển sang tạm dừng hoặc kết thúc
            if (newState != MatchState.Playing && IsDrawing)
            {
                CancelDrawingWithoutCast();
            }
        }

        private void FinishAndRecognize()
        {
            // Bước 1: Chặn gọi trùng lặp (ví dụ giữa OnInkDepleted và Update) trong cùng 1 nét vẽ
            if (!IsDrawing)
            {
                return;
            }

            // Bước 2: Kết thúc trạng thái vẽ, bật lại hồi mực, khôi phục thời gian trận đấu và xóa nét vẽ tạm
            IsDrawing = false;
            _drawMotionHoldTimer = 0f;
            _playerInk.SetRegenPaused(false);
            _matchStateController.SetDrawingPaused(false);
            _screenInkTrail.Clear();
            OnDrawingStateChanged?.Invoke(false);

            // Bước 3: Kiểm tra số điểm neo tối thiểu trước khi chạy thuật toán $1
            if (_screenAnchors.Count < _minAnchorCount)
            {
                _screenAnchors.Clear();
                _worldAnchorsXZ.Clear();
                RefundFailedStrokeInk();
                OnDrawingFeedback?.Invoke("Nét vẽ quá ngắn");
                return;
            }

            // Bước 4: Tính tâm và kích cỡ World Space trên mặt phẳng XZ rồi dọn bộ đệm điểm neo
            CalculateWorldBoundsXZ(_worldAnchorsXZ, out Vector3 centerXZ, out float drawnWorldSize);
            List<Vector2> candidatePoints = new List<Vector2>(_screenAnchors);
            _screenAnchors.Clear();
            _worldAnchorsXZ.Clear();

            // Bước 5: Nhận diện bằng thuật toán $1 và chuyển ứng viên sang DrawSkillExecutor (tối đa 1 kỹ năng)
            List<GestureMatchResult> matches = DollarOneRecognizer.Recognize(candidatePoints, _gestureTemplates, _minRecognitionScore);
            if (matches.Count == 0)
            {
                RefundFailedStrokeInk();
                OnDrawingFeedback?.Invoke("Không nhận diện được hình vẽ (<75%)");
                return;
            }

            if (_skillExecutor.TryCastFromCandidates(matches, centerXZ, drawnWorldSize, out string castInfo))
            {
                _consumedInkThisStroke = 0f;
                OnDrawingFeedback?.Invoke(castInfo);
            }
            else
            {
                RefundFailedStrokeInk();
                OnDrawingFeedback?.Invoke($"Nhận diện {matches[0].Template.TemplateName} ({matches[0].Score * 100f:F0}%) nhưng chưa mở khóa hoặc đang hồi chiêu");
            }
        }

        private void RefundFailedStrokeInk()
        {
            // Bước 1: Hoàn lại 50% (theo cấu hình) lượng mực đã tiêu thụ khi tổng kết hình không có kỹ năng phù hợp
            float refundAmount = _consumedInkThisStroke * _failedDrawInkRefundRatio;
            _consumedInkThisStroke = 0f;

            if (refundAmount > 0f && _playerInk != null)
            {
                _playerInk.RestoreInk(refundAmount);
            }
        }

        private void CancelDrawingWithoutCast()
        {
            // Bước 1: Hủy trạng thái vẽ hiện tại, khôi phục hồi mực và thời gian trận đấu
            bool wasDrawing = IsDrawing;
            IsDrawing = false;
            _drawMotionHoldTimer = 0f;
            _consumedInkThisStroke = 0f;

            if (_playerInk != null)
            {
                _playerInk.SetRegenPaused(false);
            }

            if (_matchStateController != null)
            {
                _matchStateController.SetDrawingPaused(false);
            }

            if (_screenInkTrail != null)
            {
                _screenInkTrail.Clear();
            }

            _screenAnchors.Clear();
            _worldAnchorsXZ.Clear();

            if (wasDrawing)
            {
                OnDrawingStateChanged?.Invoke(false);
            }
        }

        private void NotifyDrawingStrokeMoved()
        {
            // Bước 1: Gia hạn thời gian phát tiếng cọ vẽ khi con trỏ tạo điểm neo mới
            _drawMotionHoldTimer = _drawStrokeActiveHoldSeconds;
            if (_drawLoopSource != null && _drawLoopSource.clip != null && !_drawLoopSource.isPlaying)
            {
                _drawLoopSource.Play();
            }
        }

        private void UpdateDrawingLoopAudio(float dt)
        {
            // Bước 1: Fade âm lượng tiếng cọ vẽ mượt mà dựa theo Time.unscaledDeltaTime
            if (_drawLoopSource == null)
            {
                return;
            }

            if (_drawMotionHoldTimer > 0f)
            {
                _drawMotionHoldTimer = Mathf.Max(0f, _drawMotionHoldTimer - dt);
            }

            float globalSfxScale = GameAudioManager.Instance != null ? GameAudioManager.Instance.SfxVolumeMultiplier : 1f;
            float targetVol = (IsDrawing && _drawMotionHoldTimer > 0f)
                ? (_drawLoopVolume * globalSfxScale)
                : 0f;

            _drawLoopSource.volume = Mathf.MoveTowards(_drawLoopSource.volume, targetVol, _drawFadeSpeed * dt);
            if (_drawLoopSource.volume <= 0.001f && _drawLoopSource.isPlaying && targetVol <= 0f)
            {
                _drawLoopSource.Pause();
            }
        }

        private void UpdateLineRenderer()
        {
            // Bước 1: Đồng bộ toàn bộ điểm neo tọa độ màn hình lên ScreenInkTrailGraphic
            _screenInkTrail.SetScreenPoints(_screenAnchors);
        }

        private static void CalculateWorldBoundsXZ(IReadOnlyList<Vector3> worldPoints, out Vector3 centerXZ, out float worldSize)
        {
            // Bước 1: Tìm khung bao nhỏ nhất trên mặt phẳng XZ
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minZ = float.MaxValue;
            float maxZ = float.MinValue;

            for (int i = 0; i < worldPoints.Count; i++)
            {
                Vector3 p = worldPoints[i];
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.z < minZ) minZ = p.z;
                if (p.z > maxZ) maxZ = p.z;
            }

            // Bước 2: Tâm hình vẽ là tâm khung bao, kích cỡ là cạnh lớn hơn của khung bao XZ
            centerXZ = new Vector3((minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f);
            worldSize = Mathf.Max(maxX - minX, maxZ - minZ);
        }
    }
}

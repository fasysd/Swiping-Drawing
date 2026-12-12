using UnityEngine;

namespace Swiping.Enemies.Bosses
{
    public class DragonBlueBodyRig : MonoBehaviour
    {
        [Header("Rig References")]
        [SerializeField] private Transform _headTransform;
        [SerializeField] private Transform _leftWingPivot;
        [SerializeField] private Transform _rightWingPivot;
        [SerializeField] private Transform[] _bodySegments;

        [Header("Spine Follow Settings")]
        [SerializeField] private float _segmentSpacing = 0.72f;
        [SerializeField] private float _followSmoothSpeed = 20f;
        [SerializeField] private float _hoverAmplitude = 0.08f;
        [SerializeField] private float _hoverFrequency = 4.5f;

        [Header("Wing Flap Settings")]
        [SerializeField] private float _wingFlapSpeed = 9f;
        [SerializeField] private float _dashFlapSpeedMultiplier = 1.8f;
        [SerializeField] private float _wingFlapAngleZ = 32f;
        [SerializeField] private float _wingFlapAngleY = 18f;

        private Vector3[] _segmentWorldPositions;
        private Vector3 _headingXZ = Vector3.back;
        private float _flapPhase;
        private bool _isDashing;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ các tham chiếu khớp đầu, cánh và các đốt thân rồng
            if (_headTransform == null || _leftWingPivot == null || _rightWingPivot == null
                || _bodySegments == null || _bodySegments.Length == 0)
            {
                Debug.LogError($"[{nameof(DragonBlueBodyRig)}] Thiếu tham chiếu Head/Wing/BodySegments trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            for (int i = 0; i < _bodySegments.Length; i++)
            {
                if (_bodySegments[i] == null)
                {
                    Debug.LogError($"[{nameof(DragonBlueBodyRig)}] BodySegments[{i}] đang trống trên {gameObject.name}.", this);
                    enabled = false;
                    return;
                }
            }

            _segmentWorldPositions = new Vector3[_bodySegments.Length];
        }

        private void OnEnable()
        {
            // Bước 1: Xếp sẵn các đốt thân nối đuôi thẳng hàng phía sau đầu khi Boss xuất hiện
            ResetChainPositions();
        }

        public void SetMotionState(Vector3 headingXZ, bool isDashing)
        {
            // Bước 1: Nhận hướng di chuyển và trạng thái lao từ DragonBlueBossCombat để đồng bộ nhịp đập cánh
            if (headingXZ.sqrMagnitude > 0.001f)
            {
                _headingXZ = new Vector3(headingXZ.x, 0f, headingXZ.z).normalized;
            }

            _isDashing = isDashing;
        }

        public void ResetChainPositions()
        {
            if (_headTransform == null || _bodySegments == null || _segmentWorldPositions == null)
            {
                return;
            }

            Vector3 backDir = -_headingXZ;
            if (backDir.sqrMagnitude < 0.001f)
            {
                backDir = Vector3.forward;
            }

            Vector3 headPos = _headTransform.position;
            for (int i = 0; i < _bodySegments.Length; i++)
            {
                Vector3 pos = headPos + backDir * (_segmentSpacing * (i + 1));
                _segmentWorldPositions[i] = pos;
                _bodySegments[i].position = pos;
            }
        }

        private void LateUpdate()
        {
            // Bước 1: Dừng cập nhật nếu thời gian đang đóng băng (Pause / chọn Buff)
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            // Bước 2: Cập nhật hoạt ảnh đập cánh 3D liên tục cho 2 cánh
            UpdateWingFlapping(dt);

            // Bước 3: Cập nhật chuỗi đốt thân và đuôi bám mượt theo vị trí của đầu
            UpdateBodyChain(dt);
        }

        private void UpdateWingFlapping(float dt)
        {
            float speed = _isDashing ? _wingFlapSpeed * _dashFlapSpeedMultiplier : _wingFlapSpeed;
            _flapPhase += dt * speed;

            float wave = Mathf.Sin(_flapPhase);
            float angleZ = wave * _wingFlapAngleZ;
            float angleY = wave * _wingFlapAngleY;

            // Cánh phải xoay thuận, cánh trái xoay đối xứng qua trục vai
            _rightWingPivot.localRotation = Quaternion.Euler(0f, -angleY, angleZ);
            _leftWingPivot.localRotation = Quaternion.Euler(0f, angleY, -angleZ);
        }

        private void UpdateBodyChain(float dt)
        {
            Vector3 headPos = _headTransform.position;
            float spacing = Mathf.Max(0.1f, _segmentSpacing);
            float lerpFactor = 1f - Mathf.Exp(-_followSmoothSpeed * dt);

            for (int i = 0; i < _bodySegments.Length; i++)
            {
                Vector3 leaderPos = i == 0 ? headPos : _segmentWorldPositions[i - 1];
                Vector3 currentPos = _segmentWorldPositions[i];

                // Giữ ràng buộc khoảng cách trên mặt phẳng XZ giữa 2 đốt liền kề
                Vector3 deltaXZ = new Vector3(currentPos.x - leaderPos.x, 0f, currentPos.z - leaderPos.z);
                if (deltaXZ.sqrMagnitude < 0.0001f)
                {
                    deltaXZ = -_headingXZ;
                }

                Vector3 desiredPos = new Vector3(
                    leaderPos.x + deltaXZ.normalized.x * spacing,
                    headPos.y,
                    leaderPos.z + deltaXZ.normalized.z * spacing);

                Vector3 smoothedPos = Vector3.Lerp(currentPos, desiredPos, lerpFactor);

                // Chuẩn hóa lại khoảng cách cứng sau khi nội suy để các đốt không bị giãn khi lao tốc độ cao
                Vector3 finalDeltaXZ = new Vector3(smoothedPos.x - leaderPos.x, 0f, smoothedPos.z - leaderPos.z);
                if (finalDeltaXZ.sqrMagnitude > 0.0001f)
                {
                    smoothedPos.x = leaderPos.x + finalDeltaXZ.normalized.x * spacing;
                    smoothedPos.z = leaderPos.z + finalDeltaXZ.normalized.z * spacing;
                }

                float hoverOffset = Mathf.Sin(_flapPhase * (_hoverFrequency / Mathf.Max(1f, _wingFlapSpeed)) - i * 0.7f) * _hoverAmplitude;
                smoothedPos.y = headPos.y + hoverOffset;

                _segmentWorldPositions[i] = smoothedPos;
                _bodySegments[i].position = smoothedPos;

                // Xoay nhẹ chóp đuôi (đốt cuối cùng) hướng ra sau theo hướng nối từ đốt kế trước
                if (i == _bodySegments.Length - 1 && finalDeltaXZ.sqrMagnitude > 0.0001f)
                {
                    float tailAngle = Mathf.Atan2(finalDeltaXZ.x, -finalDeltaXZ.z) * Mathf.Rad2Deg;
                    _bodySegments[i].rotation = Quaternion.Euler(0f, 0f, tailAngle);
                }
            }
        }
    }
}

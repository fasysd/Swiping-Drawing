using UnityEngine;

namespace Swiping.Core
{
    /// <summary>
    /// Chế độ cập nhật độ dịch chuyển (Offset) của Texture để tạo hiệu ứng Parallax.
    /// </summary>
    public enum ParallaxUpdateMode
    {
        ByTarget = 0,
        ByTime = 1,
        Both = 2
    }

    /// <summary>
    /// Component điều khiển Offset của Texture thông qua MaterialPropertyBlock
    /// theo Target, theo thời gian, hoặc kết hợp cả hai dọc theo một vector hướng xác định.
    /// </summary>
    public class TextureParallaxOffset : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Renderer _targetRenderer;
        [SerializeField] private Transform _target;

        [Header("Mode & Direction")]
        [SerializeField] private ParallaxUpdateMode _updateMode = ParallaxUpdateMode.Both;

        [Tooltip("Vector hướng dịch chuyển của Texture trên hệ tọa độ UV (sẽ được chuẩn hóa khi chạy).")]
        [SerializeField] private Vector2 _direction = Vector2.right;

        [Header("Target Parallax Settings")]
        [Tooltip("Hệ số quy đổi quãng đường di chuyển của Target sang UV Offset.")]
        [SerializeField] private float _targetParallaxFactor = 0.02f;

        [Tooltip("Trọng số các trục thế giới (X, Y, Z) của Target ảnh hưởng lên Parallax. Mặc định chỉ lấy trục X (1, 0, 0).")]
        [SerializeField] private Vector3 _targetAxisWeights = new Vector3(1f, 0f, 0f);

        [Header("Time Parallax Settings")]
        [Tooltip("Tốc độ tự trôi của Texture theo thời gian (đơn vị UV/giây).")]
        [SerializeField] private float _timeScrollSpeed = 0.02f;

        [Header("Shader Property")]
        [Tooltip("Tên thuộc tính Tiling/Offset trong Shader. URP Lit/Unlit dùng '_BaseMap_ST', Sprite/Built-in dùng '_MainTex_ST'.")]
        [SerializeField] private string _textureStPropertyName = "_BaseMap_ST";

        private MaterialPropertyBlock _propertyBlock;
        private int _stPropertyId;
        private Vector2 _initialTiling;
        private Vector2 _initialOffset;
        private Vector3 _initialTargetPosition;
        private Vector2 _accumulatedTimeOffset;
        private Vector2 _normalizedDirection;

        private void Awake()
        {
            // Bước 1: Kiểm tra tham chiếu Renderer bắt buộc từ Inspector
            if (_targetRenderer == null)
            {
                Debug.LogError($"[{nameof(TextureParallaxOffset)}] Thiếu tham chiếu Target Renderer trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_targetRenderer.sharedMaterial == null)
            {
                Debug.LogError($"[{nameof(TextureParallaxOffset)}] Target Renderer trên {gameObject.name} chưa được gán Material.", this);
                enabled = false;
                return;
            }

            // Bước 2: Kiểm tra tham chiếu Target nếu chế độ có sử dụng Target
            bool usesTarget = _updateMode == ParallaxUpdateMode.ByTarget || _updateMode == ParallaxUpdateMode.Both;
            if (usesTarget && _target == null)
            {
                Debug.LogError($"[{nameof(TextureParallaxOffset)}] Chế độ {_updateMode} yêu cầu gán Target trên {gameObject.name}. Hãy gán Transform (Camera hoặc Player) trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 3: Kiểm tra tên thuộc tính _ST có tồn tại trên Material hay không
            if (string.IsNullOrWhiteSpace(_textureStPropertyName))
            {
                Debug.LogError($"[{nameof(TextureParallaxOffset)}] Texture ST Property Name không được để trống trên {gameObject.name}.", this);
                enabled = false;
                return;
            }

            _stPropertyId = Shader.PropertyToID(_textureStPropertyName);
            if (!_targetRenderer.sharedMaterial.HasProperty(_stPropertyId))
            {
                Debug.LogError($"[{nameof(TextureParallaxOffset)}] Material '{_targetRenderer.sharedMaterial.name}' không có thuộc tính '{_textureStPropertyName}'. Với URP Unlit/Lit hãy dùng '_BaseMap_ST', với Sprite/Built-in hãy dùng '_MainTex_ST'.", this);
                enabled = false;
                return;
            }

            // Bước 4: Chuẩn hóa vector hướng và kiểm tra hướng hợp lệ
            if (_direction.sqrMagnitude <= Mathf.Epsilon)
            {
                Debug.LogWarning($"[{nameof(TextureParallaxOffset)}] Direction trên {gameObject.name} đang bằng (0, 0), Texture sẽ không dịch chuyển.", this);
                _normalizedDirection = Vector2.zero;
            }
            else
            {
                _normalizedDirection = _direction.normalized;
            }

            // Bước 5: Lưu lại Tiling/Offset ban đầu của Material và vị trí gốc của Target
            Vector4 initialSt = _targetRenderer.sharedMaterial.GetVector(_stPropertyId);
            _initialTiling = new Vector2(initialSt.x, initialSt.y);
            _initialOffset = new Vector2(initialSt.z, initialSt.w);

            if (_target != null)
            {
                _initialTargetPosition = _target.position;
            }

            _propertyBlock = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            // Bước 1: Tính phần Offset đóng góp từ Target (nếu bật ByTarget hoặc Both)
            Vector2 targetOffset = Vector2.zero;
            if (_updateMode == ParallaxUpdateMode.ByTarget || _updateMode == ParallaxUpdateMode.Both)
            {
                Vector3 deltaPos = _target.position - _initialTargetPosition;
                float driveDistance = Vector3.Dot(deltaPos, _targetAxisWeights);
                targetOffset = _normalizedDirection * (driveDistance * _targetParallaxFactor);
            }

            // Bước 2: Cộng dồn phần Offset trôi theo thời gian (nếu bật ByTime hoặc Both)
            if (_updateMode == ParallaxUpdateMode.ByTime || _updateMode == ParallaxUpdateMode.Both)
            {
                _accumulatedTimeOffset += _normalizedDirection * (_timeScrollSpeed * Time.deltaTime);
                _accumulatedTimeOffset.x = Mathf.Repeat(_accumulatedTimeOffset.x, 1f);
                _accumulatedTimeOffset.y = Mathf.Repeat(_accumulatedTimeOffset.y, 1f);
            }

            // Bước 3: Tổng hợp Offset và giữ giá trị trong [0, 1) để tránh sai số dấu phẩy động khi chạy lâu
            Vector2 finalOffset = _initialOffset + targetOffset + _accumulatedTimeOffset;
            finalOffset.x = Mathf.Repeat(finalOffset.x, 1f);
            finalOffset.y = Mathf.Repeat(finalOffset.y, 1f);

            // Bước 4: Đẩy Tiling + Offset mới vào MaterialPropertyBlock (không tạo bản sao Material)
            _targetRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetVector(_stPropertyId, new Vector4(_initialTiling.x, _initialTiling.y, finalOffset.x, finalOffset.y));
            _targetRenderer.SetPropertyBlock(_propertyBlock);
        }
    }
}

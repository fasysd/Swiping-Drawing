using UnityEngine;
using UnityEngine.Tilemaps;

namespace SwipeBound.Tiles
{
    /// <summary>
    /// Lưu cấu hình để nướng (bake) các ô Tile trên mặt phẳng XZ thành các BoxCollider 3D gộp nhóm.
    /// Sử dụng kèm với Tilemap3DColliderBakerEditor trong Inspector để tạo/xóa collider khi thiết kế map.
    /// </summary>
    public class Tilemap3DColliderBaker : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [SerializeField] private Tilemap _sourceTilemap;
        [SerializeField] private Transform _colliderContainer;

        [Header("Cấu hình BoxCollider 3D (Trục Y)")]
        [SerializeField] private float _colliderHeight = 2f;
        [SerializeField] private float _colliderCenterY = 1f;
        [SerializeField] private bool _isTrigger;

        [Header("Layer cho Collider")]
        [SerializeField] private int _colliderLayer = 10; // Mặc định: Obstacle (Layer 10)

        public Tilemap SourceTilemap => _sourceTilemap;
        public Transform ColliderContainer => _colliderContainer;
        public float ColliderHeight => _colliderHeight;
        public float ColliderCenterY => _colliderCenterY;
        public bool IsTrigger => _isTrigger;
        public int ColliderLayer => _colliderLayer;

        private void Awake()
        {
            // Bước 1: Kiểm tra tham chiếu bắt buộc từ Inspector
            if (_sourceTilemap == null)
            {
                Debug.LogError($"[{nameof(Tilemap3DColliderBaker)}] Thiếu tham chiếu Source Tilemap trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_colliderContainer == null)
            {
                Debug.LogError($"[{nameof(Tilemap3DColliderBaker)}] Thiếu tham chiếu Collider Container trên {gameObject.name}. Hãy tạo một GameObject con và gán vào Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Cảnh báo nếu chiều cao collider không hợp lệ
            if (_colliderHeight <= 0f)
            {
                Debug.LogWarning($"[{nameof(Tilemap3DColliderBaker)}] Collider Height trên {gameObject.name} nên lớn hơn 0 để chặn va chạm 3D hiệu quả.", this);
            }
        }
    }
}

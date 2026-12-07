using UnityEngine;

namespace Swiping.Core
{
    public static class XZPlanePointerUtility
    {
        // Mặt phẳng nằm ngang XZ tại độ cao y = 0
        private static readonly Plane GroundPlane = new Plane(Vector3.up, Vector3.zero);

        public static bool TryGetWorldPointOnXZ(Camera targetCamera, Vector2 screenPosition, out Vector3 worldPointXZ)
        {
            // Bước 1: Kiểm tra camera hợp lệ trước khi tạo tia chiếu
            if (targetCamera == null)
            {
                worldPointXZ = Vector3.zero;
                return false;
            }

            // Bước 2: Tạo tia từ màn hình và tìm giao điểm với mặt phẳng XZ (y = 0)
            Ray ray = targetCamera.ScreenPointToRay(screenPosition);
            if (GroundPlane.Raycast(ray, out float enterDistance))
            {
                worldPointXZ = ray.GetPoint(enterDistance);
                worldPointXZ.y = 0f;
                return true;
            }

            worldPointXZ = Vector3.zero;
            return false;
        }
    }
}

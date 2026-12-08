using UnityEngine;

namespace Swiping.Core
{
    public static class XZPlanePointerUtility
    {
        // Mặt phẳng nằm ngang XZ tại độ cao y = 0
        private static readonly Plane GroundPlane = new Plane(Vector3.up, Vector3.zero);

        public static bool TryGetWorldPointOnXZ(Camera targetCamera, Vector2 screenPosition, out Vector3 worldPointXZ)
        {
            // Bước 1: Chiếu con trỏ chuột xuống mặt phẳng XZ chuẩn tại y = 0
            return TryGetWorldPointOnXZ(targetCamera, screenPosition, 0f, out worldPointXZ);
        }

        public static bool TryGetWorldPointOnXZ(Camera targetCamera, Vector2 screenPosition, float heightY, out Vector3 worldPointXZ)
        {
            // Bước 1: Kiểm tra camera hợp lệ trước khi tạo tia chiếu
            if (targetCamera == null)
            {
                worldPointXZ = Vector3.zero;
                return false;
            }

            // Bước 2: Tạo tia từ màn hình và tìm giao điểm với mặt phẳng ngang XZ tại độ cao heightY
            Plane targetPlane = heightY == 0f ? GroundPlane : new Plane(Vector3.up, new Vector3(0f, heightY, 0f));
            Ray ray = targetCamera.ScreenPointToRay(screenPosition);
            if (targetPlane.Raycast(ray, out float enterDistance))
            {
                worldPointXZ = ray.GetPoint(enterDistance);
                worldPointXZ.y = heightY;
                return true;
            }

            worldPointXZ = Vector3.zero;
            return false;
        }
    }
}

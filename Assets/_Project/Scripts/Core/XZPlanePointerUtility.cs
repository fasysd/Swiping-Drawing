using Swiping.WorldCurve;
using UnityEngine;

namespace Swiping.Core
{
    public static class XZPlanePointerUtility
    {
        public static bool TryGetWorldPointOnXZ(Camera targetCamera, Vector2 screenPosition, out Vector3 worldPointXZ)
        {
            // Bước 1: Gọi overload mặc định tại độ cao mặt đất chuẩn y = 0
            return TryGetWorldPointOnXZ(targetCamera, screenPosition, 0f, out worldPointXZ);
        }

        public static bool TryGetWorldPointOnXZ(Camera targetCamera, Vector2 screenPosition, float planeHeightY, out Vector3 worldPointXZ)
        {
            // Bước 1: Kiểm tra Camera hợp lệ trước khi tạo tia chiếu từ tọa độ màn hình
            if (targetCamera == null)
            {
                worldPointXZ = Vector3.zero;
                return false;
            }

            Ray ray = targetCamera.ScreenPointToRay(screenPosition);

            // Bước 2: Ủy quyền giải giao điểm tia–mặt cong (hỗ trợ cả tắt cong, cong 1 trục, cong 2 trục và mọi góc xoay Camera)
            return WorldCurveMath.TryRaycastSurface(ray, WorldCurveController.CurrentState, planeHeightY, out worldPointXZ);
        }
    }
}

using UnityEngine;

namespace Swiping.Core
{
    public static class XZPlanePointerUtility
    {
        public static bool TryGetWorldPointOnXZ(Camera targetCamera, Vector2 screenPosition, out Vector3 worldPointXZ)
        {
            // Bước 1: Gọi overload mặc định tại mặt phẳng chuẩn y = 0
            return TryGetWorldPointOnXZ(targetCamera, screenPosition, 0f, out worldPointXZ);
        }

        public static bool TryGetWorldPointOnXZ(Camera targetCamera, Vector2 screenPosition, float planeHeightY, out Vector3 worldPointXZ)
        {
            // Bước 1: Kiểm tra camera hợp lệ trước khi tạo tia chiếu
            if (targetCamera == null)
            {
                worldPointXZ = Vector3.zero;
                return false;
            }

            Ray ray = targetCamera.ScreenPointToRay(screenPosition);

            // Bước 2: Nếu đang bật hiệu ứng cong hình trụ, giải phương trình giao điểm Tia - Hình trụ tại độ cao planeHeightY
            if (WorldCurveController.IsActiveCurve && WorldCurveController.ActiveRadius > 0.01f)
            {
                return TryIntersectCurvedCylinder(
                    ray,
                    WorldCurveController.ActiveOriginZ,
                    WorldCurveController.ActiveRadius,
                    planeHeightY,
                    out worldPointXZ);
            }

            // Bước 3: Fallback về giao điểm mặt phẳng phẳng XZ tại độ cao planeHeightY khi không uốn cong
            Plane plane = new Plane(Vector3.up, new Vector3(0f, planeHeightY, 0f));
            if (plane.Raycast(ray, out float enterDistance))
            {
                worldPointXZ = ray.GetPoint(enterDistance);
                worldPointXZ.y = planeHeightY;
                return true;
            }

            worldPointXZ = Vector3.zero;
            return false;
        }

        public static bool TryIntersectCurvedCylinder(Ray ray, float originZ, float baseRadius, float planeHeightY, out Vector3 worldPointXZ)
        {
            // Phương trình hình trụ có trục song song X, tâm (y = -baseRadius, z = originZ), bán kính hiệu dụng tại độ cao y = baseRadius + planeHeightY:
            // (oy + t*dy + baseRadius)^2 + (oz + t*dz - originZ)^2 = (baseRadius + planeHeightY)^2
            float effectiveRadius = Mathf.Max(0.01f, baseRadius + planeHeightY);
            Vector3 o = ray.origin;
            Vector3 d = ray.direction;

            float uy = o.y + baseRadius;
            float uz = o.z - originZ;

            float a = d.y * d.y + d.z * d.z;
            if (a < 1e-6f)
            {
                worldPointXZ = Vector3.zero;
                return false;
            }

            float b = 2f * (uy * d.y + uz * d.z);
            float c = uy * uy + uz * uz - effectiveRadius * effectiveRadius;
            float discriminant = b * b - 4f * a * c;

            // Bước 1: Nếu Delta < 0 nghĩa là tia chuột trỏ lên vùng bầu trời (không chạm mặt đất cong)
            if (discriminant < 0f)
            {
                worldPointXZ = Vector3.zero;
                return false;
            }

            float sqrtDisc = Mathf.Sqrt(discriminant);
            float inv2A = 0.5f / a;
            float t1 = (-b - sqrtDisc) * inv2A;
            float t2 = (-b + sqrtDisc) * inv2A;

            // Bước 2: Chọn nghiệm dương gần camera nhất
            float hitT = t1 > 0f ? t1 : t2;
            if (hitT <= 0f)
            {
                worldPointXZ = Vector3.zero;
                return false;
            }

            Vector3 hitCurved = o + d * hitT;
            float cosPart = hitCurved.y + baseRadius;

            // Bước 3: Chỉ nhận mặt trên của hình trụ (|theta| <= 90 độ), loại bỏ mặt khuất sau chân trời
            if (cosPart < 0f)
            {
                worldPointXZ = Vector3.zero;
                return false;
            }

            // Bước 4: Quy đổi ngược từ góc theta trên hình trụ về tọa độ phẳng World Space XZ tại độ cao planeHeightY
            float theta = Mathf.Atan2(hitCurved.z - originZ, cosPart);
            float flatZ = originZ + baseRadius * theta;
            worldPointXZ = new Vector3(hitCurved.x, planeHeightY, flatZ);
            return true;
        }
    }
}

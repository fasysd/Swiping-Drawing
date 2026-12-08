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

            // Bước 2: Nếu đang bật hiệu ứng cong 1 phía, kiểm tra vùng phẳng (z <= originZ) rồi tới vùng cong (z > originZ)
            if (WorldCurveController.IsActiveCurve && WorldCurveController.ActiveRadius > 0.01f)
            {
                return TryIntersectOneSidedCurvedSurface(
                    ray,
                    WorldCurveController.ActiveOriginZ,
                    WorldCurveController.ActiveRadius,
                    planeHeightY,
                    out worldPointXZ);
            }

            // Bước 3: Fallback về giao điểm mặt phẳng phẳng XZ tại độ cao planeHeightY khi tắt hiệu ứng cong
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

        public static bool TryIntersectOneSidedCurvedSurface(Ray ray, float originZ, float baseRadius, float planeHeightY, out Vector3 worldPointXZ)
        {
            // Bước 1: Kiểm tra giao điểm với nửa mặt phẳng phía gần Camera (z <= originZ)
            Plane flatPlane = new Plane(Vector3.up, new Vector3(0f, planeHeightY, 0f));
            if (flatPlane.Raycast(ray, out float flatT))
            {
                Vector3 flatHit = ray.GetPoint(flatT);
                if (flatHit.z <= originZ)
                {
                    flatHit.y = planeHeightY;
                    worldPointXZ = flatHit;
                    return true;
                }
            }

            // Bước 2: Giải giao điểm với nửa mặt trụ phía trước (z >= originZ, y + baseRadius >= 0)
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

            // Delta < 0 nghĩa là tia chuột trỏ lên bầu trời phía trên đường chân trời cong
            if (discriminant < 0f)
            {
                worldPointXZ = Vector3.zero;
                return false;
            }

            float sqrtDisc = Mathf.Sqrt(discriminant);
            float inv2A = 0.5f / a;
            float t1 = (-b - sqrtDisc) * inv2A;
            float t2 = (-b + sqrtDisc) * inv2A;

            // Chọn nghiệm dương gần nhất thuộc nửa mặt trụ trên phía trước (z >= originZ && cosPart >= 0)
            if (TryEvaluateFrontCylinderHit(o, d, t1, originZ, baseRadius, planeHeightY, out worldPointXZ))
            {
                return true;
            }

            if (TryEvaluateFrontCylinderHit(o, d, t2, originZ, baseRadius, planeHeightY, out worldPointXZ))
            {
                return true;
            }

            worldPointXZ = Vector3.zero;
            return false;
        }

        private static bool TryEvaluateFrontCylinderHit(
            Vector3 rayOrigin,
            Vector3 rayDir,
            float t,
            float originZ,
            float baseRadius,
            float planeHeightY,
            out Vector3 worldPointXZ)
        {
            if (t <= 0f)
            {
                worldPointXZ = Vector3.zero;
                return false;
            }

            Vector3 hitCurved = rayOrigin + rayDir * t;
            float cosPart = hitCurved.y + baseRadius;
            if (cosPart < 0f || hitCurved.z < originZ)
            {
                worldPointXZ = Vector3.zero;
                return false;
            }

            float theta = Mathf.Atan2(hitCurved.z - originZ, cosPart);
            float flatZ = originZ + baseRadius * theta;
            worldPointXZ = new Vector3(hitCurved.x, planeHeightY, flatZ);
            return true;
        }
    }
}

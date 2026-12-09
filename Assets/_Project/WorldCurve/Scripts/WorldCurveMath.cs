using UnityEngine;

namespace Swiping.WorldCurve
{
    public readonly struct WorldCurveState
    {
        public readonly bool IsEnabled;
        public readonly Vector2 OriginXZ;
        public readonly Vector2 ForwardXZ;
        public readonly Vector2 RightXZ;
        public readonly WorldCurveAxisSettings ForwardAxis;
        public readonly WorldCurveAxisSettings LateralAxis;

        public bool HasAnyActiveAxis => IsEnabled && (ForwardAxis.IsActive || LateralAxis.IsActive);

        public WorldCurveState(
            bool isEnabled,
            Vector2 originXZ,
            Vector2 forwardXZ,
            WorldCurveAxisSettings forwardAxis,
            WorldCurveAxisSettings lateralAxis)
        {
            IsEnabled = isEnabled;
            OriginXZ = originXZ;
            ForwardXZ = forwardXZ.sqrMagnitude > 1e-6f ? forwardXZ.normalized : Vector2.up;
            RightXZ = new Vector2(ForwardXZ.y, -ForwardXZ.x);
            ForwardAxis = forwardAxis;
            LateralAxis = lateralAxis;
        }

        public static WorldCurveState Disabled => new WorldCurveState(
            false,
            Vector2.zero,
            Vector2.up,
            WorldCurveAxisSettings.CreateDisabled(),
            WorldCurveAxisSettings.CreateDisabled());
    }

    public static class WorldCurveMath
    {
        private const int DualAxisRayMarchSteps = 96;
        private const int DualAxisBisectionIterations = 24;
        private const float DualAxisRoundTripTolerance = 0.08f;

        public static void ComputeCameraHorizontalBasis(Transform cameraTransform, out Vector2 forwardXZ, out Vector2 rightXZ)
        {
            // Bước 1: Chiếu vector Forward của Camera xuống mặt phẳng XZ
            if (cameraTransform != null)
            {
                Vector3 fwd = cameraTransform.forward;
                Vector2 flatFwd = new Vector2(fwd.x, fwd.z);
                if (flatFwd.sqrMagnitude > 1e-4f)
                {
                    forwardXZ = flatFwd.normalized;
                    rightXZ = new Vector2(forwardXZ.y, -forwardXZ.x);
                    return;
                }

                // Bước 2: Nếu Camera nhìn thẳng từ trên xuống, fallback sang vector Up chiếu lên XZ
                Vector3 up = cameraTransform.up;
                Vector2 flatUp = new Vector2(up.x, up.z);
                if (flatUp.sqrMagnitude > 1e-4f)
                {
                    forwardXZ = flatUp.normalized;
                    rightXZ = new Vector2(forwardXZ.y, -forwardXZ.x);
                    return;
                }
            }

            // Bước 3: Fallback mặc định về hướng +Z và +X
            forwardXZ = Vector2.up;
            rightXZ = Vector2.right;
        }

        public static Vector3 ApplyCurve(Vector3 positionWS, in WorldCurveState state)
        {
            // Bước 1: Gọi overload đầy đủ khi không cần góc uốn đầu ra
            return ApplyCurve(positionWS, in state, out _, out _);
        }

        public static Vector3 ApplyCurve(
            Vector3 positionWS,
            in WorldCurveState state,
            out float forwardAngleRad,
            out float lateralAngleRad)
        {
            forwardAngleRad = 0f;
            lateralAngleRad = 0f;

            // Bước 1: Nếu hiệu ứng đang tắt thì giữ nguyên tọa độ thế giới phẳng
            if (!state.HasAnyActiveAxis)
            {
                return positionWS;
            }

            // Bước 2: Chuyển tọa độ XZ về hệ trục cục bộ (u = tiến/lùi, v = trái/phải) quanh OriginXZ
            Vector2 deltaXZ = new Vector2(positionWS.x - state.OriginXZ.x, positionWS.z - state.OriginXZ.y);
            float u = Vector2.Dot(deltaXZ, state.ForwardXZ);
            float v = Vector2.Dot(deltaXZ, state.RightXZ);

            // Bước 3: Uốn cong theo trục tiến/lùi (cuộn quanh trục ngang màn hình)
            EvaluateAxisBend(u, positionWS.y, state.ForwardAxis, out float u1, out float y1, out forwardAngleRad);

            // Bước 4: Uốn cong tiếp theo trục trái/phải (cuộn quanh trục dọc màn hình)
            EvaluateAxisBend(v, y1, state.LateralAxis, out float v2, out float y2, out lateralAngleRad);

            // Bước 5: Chuyển ngược từ tọa độ cục bộ (u1, v2) về World Space
            Vector2 curvedXZ = state.OriginXZ + state.ForwardXZ * u1 + state.RightXZ * v2;
            return new Vector3(curvedXZ.x, y2, curvedXZ.y);
        }

        public static Vector3 RotateNormal(
            Vector3 normalWS,
            in WorldCurveState state,
            float forwardAngleRad,
            float lateralAngleRad)
        {
            // Bước 1: Giữ nguyên pháp tuyến khi hiệu ứng tắt
            if (!state.HasAnyActiveAxis)
            {
                return normalWS;
            }

            // Bước 2: Chiếu pháp tuyến lên cặp trục ForwardXZ / RightXZ
            Vector2 normalXZ = new Vector2(normalWS.x, normalWS.z);
            float nu = Vector2.Dot(normalXZ, state.ForwardXZ);
            float nv = Vector2.Dot(normalXZ, state.RightXZ);
            float ny = normalWS.y;

            // Bước 3: Xoay pháp tuyến theo góc cong trục trước/sau
            if (Mathf.Abs(forwardAngleRad) > 1e-5f)
            {
                float sf = Mathf.Sin(forwardAngleRad);
                float cf = Mathf.Cos(forwardAngleRad);
                float nu1 = nu * cf + ny * sf;
                float ny1 = ny * cf - nu * sf;
                nu = nu1;
                ny = ny1;
            }

            // Bước 4: Xoay tiếp pháp tuyến theo góc cong trục trái/phải
            if (Mathf.Abs(lateralAngleRad) > 1e-5f)
            {
                float sl = Mathf.Sin(lateralAngleRad);
                float cl = Mathf.Cos(lateralAngleRad);
                float nv2 = nv * cl + ny * sl;
                float ny2 = ny * cl - nv * sl;
                nv = nv2;
                ny = ny2;
            }

            // Bước 5: Trả về vector pháp tuyến đã chuẩn hóa trong World Space
            Vector2 rotatedXZ = state.ForwardXZ * nu + state.RightXZ * nv;
            return new Vector3(rotatedXZ.x, ny, rotatedXZ.y).normalized;
        }

        public static bool TryRaycastSurface(
            Ray ray,
            in WorldCurveState state,
            float planeHeightY,
            out Vector3 worldPointXZ)
        {
            // Bước 1: Nếu không có trục cong nào hoạt động, giải giao điểm mặt phẳng phẳng chuẩn
            if (!state.HasAnyActiveAxis)
            {
                Plane flatPlane = new Plane(Vector3.up, new Vector3(0f, planeHeightY, 0f));
                if (flatPlane.Raycast(ray, out float enterDistance))
                {
                    worldPointXZ = ray.GetPoint(enterDistance);
                    worldPointXZ.y = planeHeightY;
                    return true;
                }

                worldPointXZ = Vector3.zero;
                return false;
            }

            // Bước 2: Chuyển tia chiếu sang hệ tọa độ cục bộ (u, y, v) của đường cong Camera
            Vector2 deltaOrigin = new Vector2(ray.origin.x - state.OriginXZ.x, ray.origin.z - state.OriginXZ.y);
            float ou = Vector2.Dot(deltaOrigin, state.ForwardXZ);
            float ov = Vector2.Dot(deltaOrigin, state.RightXZ);
            float oy = ray.origin.y;

            Vector2 dirXZ = new Vector2(ray.direction.x, ray.direction.z);
            float du = Vector2.Dot(dirXZ, state.ForwardXZ);
            float dv = Vector2.Dot(dirXZ, state.RightXZ);
            float dy = ray.direction.y;

            bool forwardActive = state.ForwardAxis.IsActive;
            bool lateralActive = state.LateralAxis.IsActive;

            bool hitFound;
            float hitU = 0f;
            float hitV = 0f;

            // Bước 3: Chọn bộ giải chính xác (nghiệm đóng 1 trục hoặc dò-chia đôi 2 trục)
            if (forwardActive && !lateralActive)
            {
                hitFound = TryIntersectSingleAxisSurface(ou, oy, ov, du, dy, dv, state.ForwardAxis, planeHeightY, out hitU, out hitV);
            }
            else if (!forwardActive && lateralActive)
            {
                hitFound = TryIntersectSingleAxisSurface(ov, oy, ou, dv, dy, du, state.LateralAxis, planeHeightY, out hitV, out hitU);
            }
            else
            {
                hitFound = TryIntersectDualAxisSurface(ray, ou, oy, ov, du, dy, dv, in state, planeHeightY, out hitU, out hitV);
            }

            if (!hitFound)
            {
                worldPointXZ = Vector3.zero;
                return false;
            }

            // Bước 4: Đưa tọa độ giao điểm phẳng (u, v) trở lại World Space XZ ở độ cao planeHeightY
            Vector2 worldXZ = state.OriginXZ + state.ForwardXZ * hitU + state.RightXZ * hitV;
            worldPointXZ = new Vector3(worldXZ.x, planeHeightY, worldXZ.y);
            return true;
        }

        private static void EvaluateAxisBend(
            float coord,
            float height,
            in WorldCurveAxisSettings axis,
            out float outCoord,
            out float outHeight,
            out float angleRad)
        {
            float shifted = coord - axis.StartOffset;
            if (!IsCoordInCurvedRegion(shifted, axis))
            {
                outCoord = coord;
                outHeight = height;
                angleRad = 0f;
                return;
            }

            float baseRadius = Mathf.Max(0.01f, axis.Radius);
            float maxAngle = axis.MaxAngleRadians;
            angleRad = Mathf.Clamp(shifted / baseRadius, -maxAngle, maxAngle);

            float effectiveRadius = Mathf.Max(0.01f, baseRadius + height);
            float sinA = Mathf.Sin(angleRad);
            float cosA = Mathf.Cos(angleRad);

            outCoord = axis.StartOffset + effectiveRadius * sinA;
            outHeight = effectiveRadius * cosA - baseRadius;
        }

        private static bool IsCoordInCurvedRegion(float shiftedCoord, in WorldCurveAxisSettings axis)
        {
            switch (axis.Mode)
            {
                case WorldCurveAxisMode.Symmetric:
                    return true;
                case WorldCurveAxisMode.PositiveOnly:
                    return shiftedCoord > 0f;
                case WorldCurveAxisMode.NegativeOnly:
                    return shiftedCoord < 0f;
                default:
                    return false;
            }
        }

        private static bool IsAngleValidForMode(float theta, in WorldCurveAxisSettings axis)
        {
            const float epsilon = 1e-4f;
            float maxAngle = axis.MaxAngleRadians + epsilon;

            switch (axis.Mode)
            {
                case WorldCurveAxisMode.Symmetric:
                    return Mathf.Abs(theta) <= maxAngle;
                case WorldCurveAxisMode.PositiveOnly:
                    return theta >= -epsilon && theta <= maxAngle;
                case WorldCurveAxisMode.NegativeOnly:
                    return theta <= epsilon && theta >= -maxAngle;
                default:
                    return false;
            }
        }

        private static bool TryIntersectSingleAxisSurface(
            float oAxis,
            float oY,
            float oPerp,
            float dAxis,
            float dY,
            float dPerp,
            in WorldCurveAxisSettings axis,
            float planeHeightY,
            out float hitFlatAxis,
            out float hitFlatPerp)
        {
            float bestT = float.PositiveInfinity;
            hitFlatAxis = 0f;
            hitFlatPerp = 0f;

            // Bước 1: Kiểm tra giao điểm với nửa mặt phẳng (nếu dùng chế độ cong 1 phía)
            if ((axis.Mode == WorldCurveAxisMode.PositiveOnly || axis.Mode == WorldCurveAxisMode.NegativeOnly) &&
                Mathf.Abs(dY) > 1e-6f)
            {
                float tFlat = (planeHeightY - oY) / dY;
                if (tFlat > 0f)
                {
                    float flatCoord = oAxis + dAxis * tFlat;
                    bool onFlatSide =
                        (axis.Mode == WorldCurveAxisMode.PositiveOnly && flatCoord <= axis.StartOffset) ||
                        (axis.Mode == WorldCurveAxisMode.NegativeOnly && flatCoord >= axis.StartOffset);

                    if (onFlatSide && tFlat < bestT)
                    {
                        bestT = tFlat;
                        hitFlatAxis = flatCoord;
                        hitFlatPerp = oPerp + dPerp * tFlat;
                    }
                }
            }

            // Bước 2: Giải phương trình bậc hai giao điểm giữa tia chiếu và mặt trụ uốn cong
            float baseRadius = Mathf.Max(0.01f, axis.Radius);
            float effectiveRadius = Mathf.Max(0.01f, baseRadius + planeHeightY);
            float uAxis = oAxis - axis.StartOffset;
            float uY = oY + baseRadius;

            float a = dAxis * dAxis + dY * dY;
            if (a >= 1e-6f)
            {
                float b = 2f * (uAxis * dAxis + uY * dY);
                float c = uAxis * uAxis + uY * uY - effectiveRadius * effectiveRadius;
                float discriminant = b * b - 4f * a * c;

                if (discriminant >= 0f)
                {
                    float sqrtDisc = Mathf.Sqrt(discriminant);
                    float inv2A = 0.5f / a;

                    float[] roots = { (-b - sqrtDisc) * inv2A, (-b + sqrtDisc) * inv2A };
                    for (int i = 0; i < roots.Length; i++)
                    {
                        float t = roots[i];
                        if (t <= 0f || t >= bestT)
                        {
                            continue;
                        }

                        float hitAxis = oAxis + dAxis * t;
                        float hitY = oY + dY * t;
                        float cosPart = hitY + baseRadius;
                        if (cosPart < 0f)
                        {
                            continue;
                        }

                        float theta = Mathf.Atan2(hitAxis - axis.StartOffset, cosPart);
                        if (!IsAngleValidForMode(theta, axis))
                        {
                            continue;
                        }

                        bestT = t;
                        hitFlatAxis = axis.StartOffset + baseRadius * theta;
                        hitFlatPerp = oPerp + dPerp * t;
                    }
                }
            }

            return !float.IsPositiveInfinity(bestT);
        }

        private static bool TryIntersectDualAxisSurface(
            Ray ray,
            float ou,
            float oy,
            float ov,
            float du,
            float dy,
            float dv,
            in WorldCurveState state,
            float planeHeightY,
            out float hitU,
            out float hitV)
        {
            hitU = 0f;
            hitV = 0f;

            // Bước 1: Xác định tầm dò tối đa đủ bao phủ toàn bộ vùng mặt vòm trước khi cắt chân trời
            float maxSearchDist =
                2.5f * (Mathf.Max(5f, state.ForwardAxis.Radius) + Mathf.Max(5f, state.LateralAxis.Radius)) +
                Mathf.Abs(oy) * 4f +
                80f;

            bool hasPrevValid = false;
            float prevT = 0f;
            float prevDist = 0f;

            // Bước 2: Dò dọc tia với phân bố bước dày hơn ở gần Camera để tìm đoạn đổi dấu (trên mặt đất -> dưới mặt đất)
            for (int i = 0; i <= DualAxisRayMarchSteps; i++)
            {
                float progress = (float)i / DualAxisRayMarchSteps;
                float currT = maxSearchDist * progress * progress;

                float pu = ou + du * currT;
                float py = oy + dy * currT;
                float pv = ov + dv * currT;

                bool currValid = TryEvaluateDualAxisHeightDelta(
                    pu,
                    py,
                    pv,
                    in state,
                    planeHeightY,
                    out float candU,
                    out float candV,
                    out float currDist);

                if (currValid)
                {
                    if (currDist <= 0f && hasPrevValid && prevDist > 0f)
                    {
                        // Bước 3: Dùng phương pháp chia đôi trên đoạn [prevT, currT] để đạt độ chính xác dưới milimét
                        float lo = prevT;
                        float hi = currT;
                        float solvedU = candU;
                        float solvedV = candV;

                        for (int iter = 0; iter < DualAxisBisectionIterations; iter++)
                        {
                            float mid = 0.5f * (lo + hi);
                            float mu = ou + du * mid;
                            float my = oy + dy * mid;
                            float mv = ov + dv * mid;

                            if (TryEvaluateDualAxisHeightDelta(mu, my, mv, in state, planeHeightY, out float midU, out float midV, out float midDist))
                            {
                                if (midDist > 0f)
                                {
                                    lo = mid;
                                }
                                else
                                {
                                    hi = mid;
                                    solvedU = midU;
                                    solvedV = midV;
                                }
                            }
                            else
                            {
                                hi = mid;
                            }
                        }

                        // Bước 4: Kiểm chứng ngược lại bằng ApplyCurve để loại bỏ tia sượt ngoài rìa bầu trời
                        Vector2 solvedXZ = state.OriginXZ + state.ForwardXZ * solvedU + state.RightXZ * solvedV;
                        Vector3 checkCurved = ApplyCurve(new Vector3(solvedXZ.x, planeHeightY, solvedXZ.y), in state);
                        Vector3 rayHit = ray.GetPoint(0.5f * (lo + hi));

                        if (Vector3.Distance(checkCurved, rayHit) <= DualAxisRoundTripTolerance)
                        {
                            hitU = solvedU;
                            hitV = solvedV;
                            return true;
                        }
                    }

                    hasPrevValid = true;
                    prevT = currT;
                    prevDist = currDist;
                }
                else
                {
                    hasPrevValid = false;
                }
            }

            return false;
        }

        private static bool TryEvaluateDualAxisHeightDelta(
            float curvedU,
            float rayY,
            float curvedV,
            in WorldCurveState state,
            float planeHeightY,
            out float flatU,
            out float flatV,
            out float signedHeightDelta)
        {
            // Bước 1: Nghịch đảo trục tiến/lùi để thu được tọa độ u phẳng và độ cao trung gian y1
            if (!TryInvertAxisCoordinate(curvedU, planeHeightY, state.ForwardAxis, out flatU, out float y1))
            {
                flatV = 0f;
                signedHeightDelta = 0f;
                return false;
            }

            // Bước 2: Nghịch đảo trục trái/phải với độ cao trung gian y1 để ra độ cao bề mặt cong cuối cùng
            if (!TryInvertAxisCoordinate(curvedV, y1, state.LateralAxis, out flatV, out float surfaceY))
            {
                signedHeightDelta = 0f;
                return false;
            }

            // Bước 3: Khoảng cách có dấu giữa tia và mặt cong (> 0 là tia nằm phía trên mặt đất)
            signedHeightDelta = rayY - surfaceY;
            return true;
        }

        private static bool TryInvertAxisCoordinate(
            float curvedCoord,
            float inputHeight,
            in WorldCurveAxisSettings axis,
            out float flatCoord,
            out float outputHeight)
        {
            float shifted = curvedCoord - axis.StartOffset;
            bool inFlatHalf =
                axis.Mode == WorldCurveAxisMode.Disabled ||
                (axis.Mode == WorldCurveAxisMode.PositiveOnly && shifted <= 0f) ||
                (axis.Mode == WorldCurveAxisMode.NegativeOnly && shifted >= 0f);

            if (inFlatHalf)
            {
                flatCoord = curvedCoord;
                outputHeight = inputHeight;
                return true;
            }

            float baseRadius = Mathf.Max(0.01f, axis.Radius);
            float effectiveRadius = Mathf.Max(0.01f, baseRadius + inputHeight);
            float maxSin = Mathf.Sin(axis.MaxAngleRadians);
            float sinTheta = shifted / effectiveRadius;

            if (axis.Mode == WorldCurveAxisMode.PositiveOnly)
            {
                if (sinTheta < 0f || sinTheta > maxSin)
                {
                    flatCoord = 0f;
                    outputHeight = 0f;
                    return false;
                }
            }
            else if (axis.Mode == WorldCurveAxisMode.NegativeOnly)
            {
                if (sinTheta > 0f || sinTheta < -maxSin)
                {
                    flatCoord = 0f;
                    outputHeight = 0f;
                    return false;
                }
            }
            else
            {
                if (Mathf.Abs(sinTheta) > maxSin)
                {
                    flatCoord = 0f;
                    outputHeight = 0f;
                    return false;
                }
            }

            float theta = Mathf.Asin(Mathf.Clamp(sinTheta, -1f, 1f));
            flatCoord = axis.StartOffset + baseRadius * theta;
            outputHeight = effectiveRadius * Mathf.Cos(theta) - baseRadius;
            return true;
        }
    }
}

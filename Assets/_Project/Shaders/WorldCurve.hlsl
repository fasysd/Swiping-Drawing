#ifndef SWIPING_WORLD_CURVE_INCLUDED
#define SWIPING_WORLD_CURVE_INCLUDED

// Dữ liệu toàn cục điều khiển bởi WorldCurveController theo hệ trục của Camera
float _WorldCurveEnabled;
float4 _WorldCurveBasis0;        // xy = OriginXZ, zw = ForwardXZ (đã chuẩn hóa)
float4 _WorldCurveBasis1;        // xy = RightXZ (đã chuẩn hóa), zw = dự phòng
float4 _WorldCurveForwardParams; // x = Mode (0..3), y = Radius, z = StartOffset, w = MaxAngleRad
float4 _WorldCurveLateralParams; // x = Mode (0..3), y = Radius, z = StartOffset, w = MaxAngleRad

bool IsWorldCurveCoordActive(float shifted, float mode)
{
    if (mode < 0.5)
    {
        return false;
    }
    if (mode < 1.5)
    {
        return true;
    }
    if (mode < 2.5)
    {
        return shifted > 0.0;
    }
    return shifted < 0.0;
}

void ApplyWorldCurveAxis(
    float coord,
    float height,
    float4 axisParams,
    out float outCoord,
    out float outHeight,
    out float angleRad)
{
    float shifted = coord - axisParams.z;
    if (!IsWorldCurveCoordActive(shifted, axisParams.x))
    {
        outCoord = coord;
        outHeight = height;
        angleRad = 0.0;
        return;
    }

    float baseRadius = max(0.01, axisParams.y);
    float maxAngle = axisParams.w;
    angleRad = clamp(shifted / baseRadius, -maxAngle, maxAngle);

    float effectiveRadius = max(0.01, baseRadius + height);
    float s, c;
    sincos(angleRad, s, c);

    outCoord = axisParams.z + effectiveRadius * s;
    outHeight = effectiveRadius * c - baseRadius;
}

float3 ApplyWorldCurveWS(float3 positionWS, out float forwardAngleRad, out float lateralAngleRad)
{
    forwardAngleRad = 0.0;
    lateralAngleRad = 0.0;

    if (_WorldCurveEnabled < 0.5)
    {
        return positionWS;
    }

    float2 originXZ = _WorldCurveBasis0.xy;
    float2 forwardXZ = _WorldCurveBasis0.zw;
    float2 rightXZ = _WorldCurveBasis1.xy;

    // Bước 1: Chuyển tọa độ mặt đất sang hệ trục cục bộ theo Camera (u = tiến/lùi, v = trái/phải)
    float2 deltaXZ = positionWS.xz - originXZ;
    float u = dot(deltaXZ, forwardXZ);
    float v = dot(deltaXZ, rightXZ);

    // Bước 2: Uốn cong theo trục ngang Camera (trước/sau)
    float u1, y1;
    ApplyWorldCurveAxis(u, positionWS.y, _WorldCurveForwardParams, u1, y1, forwardAngleRad);

    // Bước 3: Uốn cong theo trục dọc Camera (trái/phải)
    float v2, y2;
    ApplyWorldCurveAxis(v, y1, _WorldCurveLateralParams, v2, y2, lateralAngleRad);

    // Bước 4: Đưa tọa độ đã uốn trở lại World Space
    float2 curvedXZ = originXZ + forwardXZ * u1 + rightXZ * v2;
    return float3(curvedXZ.x, y2, curvedXZ.y);
}

float3 RotateWorldNormalWS(float3 normalWS, float forwardAngleRad, float lateralAngleRad)
{
    if (_WorldCurveEnabled < 0.5)
    {
        return normalWS;
    }

    float2 forwardXZ = _WorldCurveBasis0.zw;
    float2 rightXZ = _WorldCurveBasis1.xy;

    float nu = dot(normalWS.xz, forwardXZ);
    float nv = dot(normalWS.xz, rightXZ);
    float ny = normalWS.y;

    // Xoay pháp tuyến theo góc cong trục trước/sau
    if (abs(forwardAngleRad) > 0.00001)
    {
        float sf, cf;
        sincos(forwardAngleRad, sf, cf);
        float nu1 = nu * cf + ny * sf;
        float ny1 = ny * cf - nu * sf;
        nu = nu1;
        ny = ny1;
    }

    // Xoay tiếp pháp tuyến theo góc cong trục trái/phải
    if (abs(lateralAngleRad) > 0.00001)
    {
        float sl, cl;
        sincos(lateralAngleRad, sl, cl);
        float nv2 = nv * cl + ny * sl;
        float ny2 = ny * cl - nv * sl;
        nv = nv2;
        ny = ny2;
    }

    float2 rotatedXZ = forwardXZ * nu + rightXZ * nv;
    return normalize(float3(rotatedXZ.x, ny, rotatedXZ.y));
}

#endif

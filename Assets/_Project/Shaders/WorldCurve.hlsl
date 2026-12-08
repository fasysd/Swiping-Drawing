#ifndef SWIPING_WORLD_CURVE_INCLUDED
#define SWIPING_WORLD_CURVE_INCLUDED

// Toàn cục điều khiển bởi WorldCurveController trên Camera
float _WorldCurveEnabled;
float _WorldCurveOriginZ;
float _WorldCurveRadius;

float3 ApplyWorldCurveWS(float3 positionWS, out float angleRad)
{
    angleRad = 0.0;
    if (_WorldCurveEnabled < 0.5 || _WorldCurveRadius <= 0.01)
    {
        return positionWS;
    }

    // Chỉ uốn cong phần phía trước đỉnh cong (dz > 0) để tạo đường chân trời + bầu trời;
    // phần phía sau (dz <= 0) giữ phẳng hoàn toàn để sprite gần Camera không bị ngả/bẹp góc nhìn.
    float radius = _WorldCurveRadius;
    float dz = positionWS.z - _WorldCurveOriginZ;
    if (dz <= 0.0)
    {
        return positionWS;
    }

    angleRad = clamp(dz / radius, 0.0, 1.55);
    float r = radius + positionWS.y;

    float s, c;
    sincos(angleRad, s, c);

    float3 curvedWS;
    curvedWS.x = positionWS.x;
    curvedWS.y = r * c - radius;
    curvedWS.z = _WorldCurveOriginZ + r * s;
    return curvedWS;
}

float3 RotateWorldNormalYZ(float3 normalWS, float angleRad)
{
    if (_WorldCurveEnabled < 0.5 || _WorldCurveRadius <= 0.01)
    {
        return normalWS;
    }

    float s, c;
    sincos(angleRad, s, c);
    float ny = normalWS.y * c - normalWS.z * s;
    float nz = normalWS.y * s + normalWS.z * c;
    return normalize(float3(normalWS.x, ny, nz));
}

#endif

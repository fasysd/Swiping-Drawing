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

    // Uốn quanh hình trụ có trục song song với trục X, tâm (y = -radius, z = originZ)
    float radius = _WorldCurveRadius;
    float dz = positionWS.z - _WorldCurveOriginZ;
    angleRad = clamp(dz / radius, -1.55, 1.55);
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

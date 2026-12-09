#ifndef SWIPING_WORLD_CURVE_INCLUDED
#define SWIPING_WORLD_CURVE_INCLUDED

// Toàn cục điều khiển bởi WorldCurveController trên Camera
float _WorldCurveEnabled;
float4 _WorldCurveBasis0;        // xy = OriginXZ, zw = ForwardXZ
float4 _WorldCurveBasis1;        // xy = RightXZ
float4 _WorldCurveForwardParams; // x = Mode (0:Disabled, 1:Symmetric, 2:PositiveOnly, 3:NegativeOnly), y = Radius, z = StartOffset, w = MaxAngleRad
float4 _WorldCurveLateralParams; // x = Mode, y = Radius, z = StartOffset, w = MaxAngleRad

void EvaluateAxisBend(
    float coord,
    float height,
    float4 axisParams,
    out float outCoord,
    out float outHeight,
    out float angleRad)
{
    int mode = (int)round(axisParams.x);
    float baseRadius = max(0.01, axisParams.y);
    float startOffset = axisParams.z;
    float maxAngle = axisParams.w;

    float shifted = coord - startOffset;
    bool inCurvedRegion = (mode == 1)
        || (mode == 2 && shifted > 0.0)
        || (mode == 3 && shifted < 0.0);

    if (mode == 0 || !inCurvedRegion)
    {
        outCoord = coord;
        outHeight = height;
        angleRad = 0.0;
        return;
    }

    angleRad = clamp(shifted / baseRadius, -maxAngle, maxAngle);
    float effectiveRadius = max(0.01, baseRadius + height);

    float s, c;
    sincos(angleRad, s, c);

    outCoord = startOffset + effectiveRadius * s;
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

    float2 deltaXZ = positionWS.xz - originXZ;
    float u = dot(deltaXZ, forwardXZ);
    float v = dot(deltaXZ, rightXZ);

    float u1, y1;
    EvaluateAxisBend(u, positionWS.y, _WorldCurveForwardParams, u1, y1, forwardAngleRad);

    float v2, y2;
    EvaluateAxisBend(v, y1, _WorldCurveLateralParams, v2, y2, lateralAngleRad);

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

    if (abs(forwardAngleRad) > 1e-5)
    {
        float sf, cf;
        sincos(forwardAngleRad, sf, cf);
        float nu1 = nu * cf + ny * sf;
        float ny1 = ny * cf - nu * sf;
        nu = nu1;
        ny = ny1;
    }

    if (abs(lateralAngleRad) > 1e-5)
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

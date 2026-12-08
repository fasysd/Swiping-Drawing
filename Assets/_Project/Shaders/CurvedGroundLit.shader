Shader "Swiping/CurvedGroundLit"
{
    Properties
    {
        _BaseMap("Base Map", 2D) = "white" {}
        _BaseColor("Base Color", Color) = (0.24, 0.29, 0.25, 1)
        _GridColor("Grid Color", Color) = (0.19, 0.24, 0.20, 1)
        _GridScale("Grid Scale", Float) = 0.5
        _GridLineWidth("Grid Line Width", Range(0.01, 0.25)) = 0.04
        _GridEnabled("Enable Subtle Grid", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/_Project/Shaders/WorldCurve.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float2 flatXZ : TEXCOORD3;
                float fogFactor : TEXCOORD4;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _GridColor;
                float _GridScale;
                float _GridLineWidth;
                float _GridEnabled;
            CBUFFER_END

            Varyings Vert(Attributes IN)
            {
                Varyings OUT;
                float3 rawWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 rawNormalWS = TransformObjectToWorldNormal(IN.normalOS);

                float forwardAngleRad;
                float lateralAngleRad;
                float3 curvedWS = ApplyWorldCurveWS(rawWS, forwardAngleRad, lateralAngleRad);
                float3 curvedNormalWS = RotateWorldNormalWS(rawNormalWS, forwardAngleRad, lateralAngleRad);

                OUT.positionWS = curvedWS;
                OUT.normalWS = curvedNormalWS;
                OUT.positionHCS = TransformWorldToHClip(curvedWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.flatXZ = rawWS.xz;
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                half3 albedo = tex.rgb;

                // Kẻ lưới mờ dựa trên tọa độ phẳng gốc để thấy rõ mặt đất hình trụ cuộn khi di chuyển
                if (_GridEnabled > 0.5)
                {
                    float2 gridUV = abs(frac(IN.flatXZ * _GridScale - 0.5) - 0.5) / max(fwidth(IN.flatXZ * _GridScale), 0.0001);
                    float lineDist = min(gridUV.x, gridUV.y);
                    float gridMask = 1.0 - saturate(lineDist - _GridLineWidth * 10.0);
                    albedo = lerp(albedo, _GridColor.rgb, gridMask * 0.55);
                }

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 normalWS = normalize(IN.normalWS);

                half ndotl = saturate(dot(normalWS, mainLight.direction));
                half3 directLight = mainLight.color * (ndotl * mainLight.distanceAttenuation * mainLight.shadowAttenuation);
                half3 ambientLight = SampleSH(normalWS);

                half3 finalRGB = albedo * (directLight + ambientLight);
                finalRGB = MixFog(finalRGB, IN.fogFactor);
                return half4(finalRGB, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex VertDepth
            #pragma fragment FragDepth

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/_Project/Shaders/WorldCurve.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            Varyings VertDepth(Attributes IN)
            {
                Varyings OUT;
                float3 rawWS = TransformObjectToWorld(IN.positionOS.xyz);
                float forwardAngleRad;
                float lateralAngleRad;
                float3 curvedWS = ApplyWorldCurveWS(rawWS, forwardAngleRad, lateralAngleRad);
                OUT.positionHCS = TransformWorldToHClip(curvedWS);
                return OUT;
            }

            half4 FragDepth(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}

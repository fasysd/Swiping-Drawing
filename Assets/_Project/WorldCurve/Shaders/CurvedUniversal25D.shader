Shader "Swiping/CurvedUniversal25D"
{
    Properties
    {
        [PerRendererData] _MainTex("Main Texture", 2D) = "white" {}
        _Color("Tint Color", Color) = (1, 1, 1, 1)
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5

        // Chế độ hiển thị được quản lý tự động bởi CurvedUniversal25DShaderGUI
        _SurfaceMode("Surface Mode", Float) = 1
        _ReceiveLighting("Receive Lighting", Float) = 1.0
        _ReceiveShadows("Receive Shadows", Float) = 1.0
        _CastShadows("Cast Shadows", Float) = 1.0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull Mode", Float) = 0
        _MinLightWrap("Sprite Light Wrap", Range(0.0, 1.0)) = 0.35

        // Lưới kẻ mờ tùy chọn (hữu ích khi test mặt đất chưa có texture)
        [Toggle(_GRID_ON)] _GridEnabled("Enable Subtle Grid", Float) = 0
        _GridColor("Grid Color", Color) = (0.16, 0.20, 0.17, 1)
        _GridScale("Grid Scale", Float) = 0.5
        _GridLineWidth("Grid Line Width", Range(0.01, 0.25)) = 0.04

        // Phát sáng HDR / Bloom (dùng cho Effect ở cả ngày lẫn đêm)
        [Toggle(_EMISSION_ON)] _EmissionEnabled("Enable HDR Bloom Emission", Float) = 0
        [HDR] _EmissionColor("Emission Color", Color) = (1, 1, 1, 1)
        _EmissionStrength("Emission Strength", Range(0.0, 5.0)) = 1.6

        // Trạng thái Render nội bộ (do ShaderGUI đồng bộ theo _SurfaceMode)
        [HideInInspector] _SrcBlend("Src Blend", Float) = 1
        [HideInInspector] _DstBlend("Dst Blend", Float) = 0
        [HideInInspector] _ZWrite("ZWrite", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "TransparentCutout"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "AlphaTest"
            "IgnoreProjector" = "True"
        }

        Cull [_Cull]

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _UNLIT_ON
            #pragma shader_feature_local _GRID_ON
            #pragma shader_feature_local_fragment _EMISSION_ON
            #pragma shader_feature_local_fragment _RECEIVE_SHADOWS_OFF
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "WorldCurve.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float2 flatXZ : TEXCOORD3;
                float fogFactor : TEXCOORD4;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _Cutoff;
                float _SurfaceMode;
                half _MinLightWrap;
                half4 _GridColor;
                float _GridScale;
                float _GridLineWidth;
                float _EmissionEnabled;
                half4 _EmissionColor;
                half _EmissionStrength;
            CBUFFER_END

            Varyings Vert(Attributes IN)
            {
                Varyings OUT;
                float3 rawWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 rawNormalWS = TransformObjectToWorldNormal(IN.normalOS);

                float forwardAngleRad, lateralAngleRad;
                float3 curvedWS = ApplyWorldCurveWS(rawWS, forwardAngleRad, lateralAngleRad);
                float3 curvedNormalWS = RotateWorldNormalWS(rawNormalWS, forwardAngleRad, lateralAngleRad);

                OUT.positionWS = curvedWS;
                OUT.normalWS = curvedNormalWS;
                OUT.positionHCS = TransformWorldToHClip(curvedWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color * _Color;
                OUT.flatXZ = rawWS.xz;
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 Frag(Varyings IN, half facing : VFACE) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) * IN.color;

                #ifdef _ALPHATEST_ON
                    clip(tex.a - _Cutoff);
                #endif

                half3 albedo = tex.rgb;

                #ifdef _GRID_ON
                    float2 gridUV = abs(frac(IN.flatXZ * _GridScale - 0.5) - 0.5) / max(fwidth(IN.flatXZ * _GridScale), 0.0001);
                    float lineDist = min(gridUV.x, gridUV.y);
                    float gridMask = 1.0 - saturate(lineDist - _GridLineWidth * 10.0);
                    albedo = lerp(albedo, _GridColor.rgb, gridMask * 0.55);
                #endif

                half3 emissionRGB = half3(0.0h, 0.0h, 0.0h);
                #ifdef _EMISSION_ON
                    emissionRGB = albedo * _EmissionColor.rgb * _EmissionStrength;
                #endif

                #ifdef _UNLIT_ON
                    #ifdef _RECEIVE_SHADOWS_OFF
                        half3 finalRGB = MixFog(albedo + emissionRGB, IN.fogFactor);
                    #else
                        float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                        Light mainLight = GetMainLight(shadowCoord);
                        half shadowFactor = lerp(0.55h, 1.0h, mainLight.shadowAttenuation);
                        half3 finalRGB = MixFog(albedo * shadowFactor + emissionRGB, IN.fogFactor);
                    #endif
                    return half4(finalRGB, tex.a);
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                    Light mainLight = GetMainLight(shadowCoord);
                    half3 normalWS = normalize(IN.normalWS) * (facing > 0 ? 1.0h : -1.0h);

                    half shadowAtten = 1.0h;
                    #ifndef _RECEIVE_SHADOWS_OFF
                        shadowAtten = mainLight.shadowAttenuation;
                    #endif

                    half wrap = saturate(_MinLightWrap);
                    half ndotl = saturate(abs(dot(normalWS, mainLight.direction)) * (1.0h - wrap) + wrap);
                    half3 directLight = mainLight.color * (ndotl * mainLight.distanceAttenuation * shadowAtten);

                    // Cộng dồn ánh sáng từ các Point Light / Spot Light (ví dụ đèn phát sáng từ Effect vào ban đêm)
                    #if defined(_ADDITIONAL_LIGHTS)
                        uint additionalLightsCount = GetAdditionalLightsCount();
                        for (uint lightIndex = 0u; lightIndex < additionalLightsCount; ++lightIndex)
                        {
                            Light additionalLight = GetAdditionalLight(lightIndex, IN.positionWS);
                            half addNdotl = saturate(abs(dot(normalWS, additionalLight.direction)) * (1.0h - wrap) + wrap);
                            directLight += additionalLight.color * (addNdotl * additionalLight.distanceAttenuation * additionalLight.shadowAttenuation);
                        }
                    #endif

                    half3 ambientLight = SampleSH(normalWS);

                    half3 finalRGB = albedo * (directLight + ambientLight) + emissionRGB;
                    finalRGB = MixFog(finalRGB, IN.fogFactor);
                    return half4(finalRGB, tex.a);
                #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex VertShadow
            #pragma fragment FragShadow
            #pragma shader_feature_local _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "WorldCurve.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _Cutoff;
                float _SurfaceMode;
                half _MinLightWrap;
                half4 _GridColor;
                float _GridScale;
                float _GridLineWidth;
                float _EmissionEnabled;
                half4 _EmissionColor;
                half _EmissionStrength;
            CBUFFER_END

            float3 _LightDirection;
            float3 _LightPosition;

            Varyings VertShadow(Attributes IN)
            {
                Varyings OUT;
                float3 rawWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 rawNormalWS = TransformObjectToWorldNormal(IN.normalOS);

                float forwardAngleRad, lateralAngleRad;
                float3 curvedWS = ApplyWorldCurveWS(rawWS, forwardAngleRad, lateralAngleRad);
                float3 curvedNormalWS = RotateWorldNormalWS(rawNormalWS, forwardAngleRad, lateralAngleRad);

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(curvedWS, curvedNormalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                OUT.positionHCS = positionCS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half4 FragShadow(Varyings IN) : SV_Target
            {
                #ifdef _ALPHATEST_ON
                    half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) * IN.color;
                    clip(tex.a - _Cutoff);
                #else
                    if (_SurfaceMode > 1.5)
                    {
                        half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) * IN.color;
                        clip(tex.a - 0.01h);
                    }
                #endif
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite [_ZWrite]
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex VertDepth
            #pragma fragment FragDepth
            #pragma shader_feature_local _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WorldCurve.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _Cutoff;
                float _SurfaceMode;
                half _MinLightWrap;
                half4 _GridColor;
                float _GridScale;
                float _GridLineWidth;
                float _EmissionEnabled;
                half4 _EmissionColor;
                half _EmissionStrength;
            CBUFFER_END

            Varyings VertDepth(Attributes IN)
            {
                Varyings OUT;
                float3 rawWS = TransformObjectToWorld(IN.positionOS.xyz);
                float forwardAngleRad, lateralAngleRad;
                float3 curvedWS = ApplyWorldCurveWS(rawWS, forwardAngleRad, lateralAngleRad);
                OUT.positionHCS = TransformWorldToHClip(curvedWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half4 FragDepth(Varyings IN) : SV_Target
            {
                #ifdef _ALPHATEST_ON
                    half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) * IN.color;
                    clip(tex.a - _Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }
    }

    CustomEditor "Swiping.WorldCurve.Editor.CurvedUniversal25DShaderGUI"
}

Shader "Swiping/CurvedParticlesUnlit"
{
    Properties
    {
        _MainTex("Particle Texture", 2D) = "white" {}
        [HDR] _Color("Tint Color", Color) = (1, 1, 1, 1)
        _Intensity("HDR Intensity", Range(0.0, 8.0)) = 1.0

        [Header(Blending)]
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Dst Blend", Float) = 10
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull Mode", Float) = 0

        [Header(Soft Particles)]
        [Toggle(_SOFTPARTICLES_ON)] _SoftParticlesEnabled("Enable Soft Particles", Float) = 0
        _SoftParticlesFade("Soft Particles Fade Distance", Range(0.01, 5.0)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Cull [_Cull]
        ZWrite Off
        Blend [_SrcBlend] [_DstBlend]

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _SOFTPARTICLES_ON
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #if defined(_SOFTPARTICLES_ON)
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #endif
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
                float fogFactor : TEXCOORD1;
                #if defined(_SOFTPARTICLES_ON)
                    float4 screenPos : TEXCOORD2;
                #endif
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _Intensity;
                float _SoftParticlesFade;
            CBUFFER_END

            Varyings Vert(Attributes IN)
            {
                Varyings OUT;

                // Bước 1: Chuyển đỉnh hạt sang không gian World và uốn cong theo WorldCurve
                float3 rawWS = TransformObjectToWorld(IN.positionOS.xyz);
                float forwardAngleRad, lateralAngleRad;
                float3 curvedWS = ApplyWorldCurveWS(rawWS, forwardAngleRad, lateralAngleRad);

                // Bước 2: Chuyển sang Clip Space và truyền UV, màu hạt (Vertex Color) cùng hệ số sương mù
                OUT.positionHCS = TransformWorldToHClip(curvedWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color;
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);

                #if defined(_SOFTPARTICLES_ON)
                    OUT.screenPos = ComputeScreenPos(OUT.positionHCS);
                #endif

                return OUT;
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                // Bước 1: Lấy mẫu texture hạt và nhân với màu Tint, Vertex Color (Start Color / Color over Lifetime) và độ sáng HDR
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half4 col = tex * _Color * IN.color;
                col.rgb *= _Intensity;

                // Bước 2: Làm mềm viền hạt khi giao cắt với mặt đất/vật thể nếu bật Soft Particles
                #if defined(_SOFTPARTICLES_ON)
                    float2 screenUV = IN.screenPos.xy / max(IN.screenPos.w, 1e-5);
                    float rawDepth = SampleSceneDepth(screenUV);
                    float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                    float particleEyeDepth = LinearEyeDepth(IN.positionHCS.z, _ZBufferParams);
                    float fade = saturate((sceneEyeDepth - particleEyeDepth) / max(_SoftParticlesFade, 0.01));
                    col.a *= fade;
                #endif

                // Bước 3: Pha trộn sương mù URP (giữ chuẩn cho cả AlphaBlend và Additive)
                col.rgb = MixFog(col.rgb, IN.fogFactor);
                return col;
            }
            ENDHLSL
        }
    }

    FallBack Off
}

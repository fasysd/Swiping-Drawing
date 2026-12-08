Shader "Swiping/SpriteParallaxUnlit"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture", 2D) = "white" {}
        _Color("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "False"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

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
            CBUFFER_END

            Varyings Vert(Attributes IN)
            {
                Varyings OUT;
                // Bước 1: Chuyển đỉnh từ Object Space sang Clip Space (không áp dụng WorldCurve cho nền trời)
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                // Bước 2: Áp dụng Tiling & Offset (_MainTex_ST) do TextureParallaxOffset cập nhật qua MaterialPropertyBlock
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                // Bước 3: Nhân màu đỉnh của SpriteRenderer với màu Tint của Material
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                // Bước 4: Lấy mẫu Texture theo UV đã dịch chuyển và nhân với màu tổng hợp
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) * IN.color;
                return tex;
            }
            ENDHLSL
        }
    }
}

Shader "Aftertone/URP/CCTVFeed"
{
    Properties
    {
        _BaseMap ("Feed Texture", 2D) = "black" {}
        _TintColor ("CCTV Tint", Color) = (0.78, 0.92, 0.85, 1)
        _Desaturate ("Desaturate", Range(0, 1)) = 0.78
        _ScanlineDensity ("Scanline Density", Float) = 180.0
        _ScanlineStrength ("Scanline Strength", Range(0, 0.5)) = 0.16
        _NoiseStrength ("Noise Strength", Range(0, 0.5)) = 0.12
        _VignetteStrength ("Vignette Strength", Range(0, 1)) = 0.38
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 100

        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _TintColor;
                half _Desaturate;
                half _ScanlineDensity;
                half _ScanlineStrength;
                half _NoiseStrength;
                half _VignetteStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb;

                half lum = dot(col, half3(0.299h, 0.587h, 0.114h));
                col = lerp(col, lum.xxx, _Desaturate);
                col *= _TintColor.rgb;

                half scan = sin(IN.uv.y * _ScanlineDensity + _Time.y * 8.0) * 0.5h + 0.5h;
                col *= 1.0h - (scan * _ScanlineStrength);

                float timeSeed = floor(_Time.y * 18.0);
                half grain = (Hash21(IN.uv * 240.0 + timeSeed) - 0.5h) * _NoiseStrength;
                col += grain;

                float2 centered = IN.uv - 0.5;
                half vig = 1.0h - saturate(dot(centered, centered) * 2.2 * _VignetteStrength);
                col *= vig;

                return half4(saturate(col), 1.0h);
            }
            ENDHLSL
        }
    }
}
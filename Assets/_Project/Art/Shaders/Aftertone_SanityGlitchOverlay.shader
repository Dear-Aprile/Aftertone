Shader "Aftertone/URP/SanityGlitchOverlay"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _NoiseIntensity ("Static Noise", Range(0, 1)) = 0.08
        _ScanlineIntensity ("Scanline Intensity", Range(0, 1)) = 0.12
        _GlitchIntensity ("RGB Glitch Bars", Range(0, 1)) = 0.0
        _VignetteIntensity ("Crimson Vignette", Range(0, 1)) = 0.0
        _SpikeFlash ("Shock Glitch Spike", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "SanityGlitchOverlay"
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

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _NoiseIntensity;
                half _ScanlineIntensity;
                half _GlitchIntensity;
                half _VignetteIntensity;
                half _SpikeFlash;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                return OUT;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;
                half texAlpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
                float tStep = floor(_Time.y * 24.0);
                float glitchPower = saturate(_GlitchIntensity + _SpikeFlash);

                // 1. 가로 스캔라인 (미세 이동)
                float scan = sin(uv.y * 720.0 + _Time.y * 12.0) * 0.5 + 0.5;
                half scanAlpha = scan * _ScanlineIntensity * 0.22h;

                // 2. 고주파 필름 정전기 노이즈
                float grain = Hash21(floor(uv * float2(420.0, 240.0)) + tStep);
                half noiseAlpha = (grain > 0.65 ? grain : 0.0) * _NoiseIntensity * 0.34h;

                // 3. 수평 글리치 바 + RGB 색분리 찢어짐
                float bandId = floor(uv.y * 26.0);
                float bandRand = Hash21(float2(bandId, tStep));
                float bandActive = step(1.0 - glitchPower * 0.42, bandRand);

                float fineLine = Hash21(float2(floor(uv.y * 160.0), tStep * 1.7));
                float tearMask = bandActive * step(0.45, fineLine);

                half3 rgbTint = (Hash21(float2(bandId + 7.1, tStep)) > 0.5)
                    ? half3(0.95h, 0.14h, 0.20h)
                    : half3(0.22h, 0.85h, 0.96h);

                half glitchAlpha = tearMask * glitchPower * 0.58h;

                // 4. 심박 연동 암흑/붉은 외곽 비네트 압박
                float2 centered = uv - 0.5;
                float dist = length(centered) * 1.42;
                float pulse = 0.88 + 0.12 * sin(_Time.y * 5.2);
                half vigMask = saturate((dist - 0.48) * 1.55) * _VignetteIntensity * pulse;
                half3 vigCol = lerp(half3(0.02h, 0.02h, 0.04h), half3(0.32h, 0.03h, 0.04h), saturate(_VignetteIntensity));

                // 5. 발각·환각 순간 쇼크 플래시
                half spikeAlpha = _SpikeFlash * 0.28h * (0.5h + 0.5h * grain);

                half3 finalCol = half3(0.0h, 0.0h, 0.0h);
                finalCol += half3(grain, grain, grain) * noiseAlpha;
                finalCol = lerp(finalCol, vigCol, saturate(vigMask));
                finalCol = lerp(finalCol, rgbTint, saturate(glitchAlpha * 1.6h));
                finalCol += half3(0.85h, 0.90h, 1.0h) * spikeAlpha;

                half totalAlpha = saturate(scanAlpha + noiseAlpha + glitchAlpha + vigMask * 0.72h + spikeAlpha) * texAlpha;
                return half4(finalCol, totalAlpha);
            }
            ENDHLSL
        }
    }
}
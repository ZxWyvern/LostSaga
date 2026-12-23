Shader "LostInFolds/EraserWhiteWave"
{
    Properties
    {
        _BaseColor("Eraser Paper Color", Color) = (0.957, 0.922, 0.867, 1)
        _EdgeColor("Warning Edge Color", Color) = (0.753, 0.224, 0.169, 1)
        _InkColor("Shred Ink Color", Color) = (0.169, 0.169, 0.169, 1)
        _DustColor("Rubber Dust Color", Color) = (0.788, 0.659, 0.510, 1)
        _WaveProgress("Wave Progress", Range(0, 1)) = 0.0
        _EdgeSoftness("Edge Softness", Range(0.01, 0.4)) = 0.12
        _EdgeThickness("Warning Edge Width", Range(0.0, 0.2)) = 0.05
        _ShredScale("Paper Shred Noise Scale", Float) = 26.0
        _ShredAmplitude("Paper Shred Amplitude", Range(0.0, 0.15)) = 0.045
        _WaveDirection("Wave Direction (0=X, 1=Y)", Float) = 0.0
        _PulseSpeed("Pulse Speed", Float) = 6.0
        [Toggle] _DisableFlash("Disable White Flash", Float) = 0.0
        _Opacity("Max Opacity", Range(0, 1)) = 0.92
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+10"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "EraserWave"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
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
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EdgeColor;
                half4 _InkColor;
                half4 _DustColor;
                half _WaveProgress;
                half _EdgeSoftness;
                half _EdgeThickness;
                float _ShredScale;
                half _ShredAmplitude;
                half _WaveDirection;
                half _PulseSpeed;
                half _DisableFlash;
                half _Opacity;
            CBUFFER_END

            half EraserHash(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            half EraserNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(EraserHash(i), EraserHash(i + float2(1.0, 0.0)), u.x),
                    lerp(EraserHash(i + float2(0.0, 1.0)), EraserHash(i + float2(1.0, 1.0)), u.x),
                    u.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half coord = _WaveDirection > 0.5 ? input.uv.y : input.uv.x;
                half crossCoord = _WaveDirection > 0.5 ? input.uv.x : input.uv.y;

                // Tactile torn-paper / rubber-scrub displacement along the advancing front.
                half scrubMotion = _DisableFlash < 0.5 ? _Time.y * 2.2 : 0.0;
                half shredA = EraserNoise(float2(crossCoord * _ShredScale, _WaveProgress * 14.0 + scrubMotion * 0.2));
                half shredB = EraserNoise(float2(crossCoord * _ShredScale * 2.3, _WaveProgress * 22.0));
                half shredOffset = ((shredA * 0.65 + shredB * 0.35) - 0.5) * 2.0 * _ShredAmplitude;

                half perturbedFront = clamp(_WaveProgress + shredOffset, 0.0, 1.05);
                half edgeStart = perturbedFront - _EdgeSoftness;
                half wipeMask = 1.0 - smoothstep(edgeStart, perturbedFront, coord);

                // Rubber-eraser scrub streaks & paper-shred crumbs in the wiped zone.
                half streak = EraserNoise(float2(coord * 18.0 + crossCoord * 6.0, crossCoord * 36.0));
                half dustCrumbs = smoothstep(0.78, 0.94, EraserHash(floor(input.uv * 72.0)));

                // Editor Red (#C0392B) danger rim + crisp Charcoal Ink (#2B2B2B) inner tear edge.
                half distToFront = abs(coord - perturbedFront);
                half edgeBand = 1.0 - smoothstep(0.0, max(_EdgeThickness, 0.001), distToFront);
                half innerTear = 1.0 - smoothstep(0.0, max(_EdgeThickness * 0.35, 0.001), abs(coord - (perturbedFront - _EdgeThickness * 0.55)));

                // Accessibility: disable strobing/pulse and harsh white surge when _DisableFlash is enabled.
                half pulse = 1.0;
                half3 safeBase = lerp(_BaseColor.rgb, _DustColor.rgb, 0.32);
                half3 waveBaseColor = _DisableFlash > 0.5 ? safeBase : _BaseColor.rgb;
                if (_DisableFlash < 0.5)
                {
                    pulse = 0.68 + 0.32 * sin(_Time.y * _PulseSpeed);
                }
                else
                {
                    pulse = 0.85;
                }

                half3 wipedColor = lerp(waveBaseColor, _DustColor.rgb, streak * 0.28);
                wipedColor = lerp(wipedColor, _InkColor.rgb, dustCrumbs * 0.18 * wipeMask);
                wipedColor = lerp(wipedColor, _InkColor.rgb, innerTear * 0.45);

                half3 color = lerp(wipedColor, _EdgeColor.rgb, saturate(edgeBand * pulse));
                half opacityScale = _DisableFlash > 0.5 ? (_Opacity * 0.82) : _Opacity;
                half alpha = saturate((wipeMask + edgeBand * 0.5) * opacityScale);

                // Ensure completely hidden when progress is zero.
                alpha *= step(0.001, _WaveProgress);

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}

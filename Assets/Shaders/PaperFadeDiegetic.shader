Shader "LostInFolds/PaperFadeDiegetic"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Tint Color", Color) = (1, 1, 1, 1)
        _PaperColor("Warm Cream Fade Color", Color) = (0.957, 0.922, 0.867, 1)
        _InkColor("Charcoal Ink Color", Color) = (0.169, 0.169, 0.169, 1)
        _FadeAmount("Diegetic Fade Amount", Range(0, 1)) = 0.0
        _AlphaFadeStrength("Critical Alpha Reduction", Range(0, 0.6)) = 0.25
        _GrainStrength("Paper Fiber Strength", Range(0, 0.25)) = 0.07
        _SketchStrength("Pencil Scratch Strength", Range(0, 1)) = 0.45
        _RimOutlineStrength("Charcoal Ink Rim", Range(0, 1)) = 0.3
        _HitFlashColor("Hit Flash Color", Color) = (0.753, 0.224, 0.169, 1)
        _HitFlashAmount("Hit Flash Amount", Range(0, 1)) = 0.0
        [Toggle] _DisableFlash("Disable White Flash", Float) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "UnlitDiegetic"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half4 color : COLOR;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _PaperColor;
                half4 _InkColor;
                half _FadeAmount;
                half _AlphaFadeStrength;
                half _GrainStrength;
                half _SketchStrength;
                half _RimOutlineStrength;
                half4 _HitFlashColor;
                half _HitFlashAmount;
                half _DisableFlash;
            CBUFFER_END

            half PaperHash(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            half PaperNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(PaperHash(i), PaperHash(i + float2(1.0, 0.0)), u.x),
                    lerp(PaperHash(i + float2(0.0, 1.0)), PaperHash(i + float2(1.0, 1.0)), u.x),
                    u.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor * input.color;

                // Tactile paper tooth so cut-out character matches the world cardboard.
                half tooth = PaperNoise(input.uv * 42.0);
                half3 paperTex = saturate(tex.rgb + (tooth - 0.5) * 2.0 * _GrainStrength);

                // Desaturate toward sketch luminance, then blend into Warm Cream (#F4EBDD).
                half luma = dot(paperTex, half3(0.299, 0.587, 0.114));
                half fade = saturate(_FadeAmount);
                half3 desaturated = lerp(paperTex, half3(luma, luma, luma), saturate(fade * 0.92));
                half3 fadedRgb = lerp(desaturated, _PaperColor.rgb, saturate(fade * 0.75));

                // 4-Stage Diegetic HP pencil-scratch progression (activates from Stage 2+ / fade > 0.2).
                half scratchGate = smoothstep(0.18, 0.85, fade);
                half scratchA = smoothstep(0.55, 0.92, sin((input.uv.x * 55.0 + input.uv.y * 55.0) + tooth * 4.0));
                half scratchB = smoothstep(0.65, 0.95, sin((input.uv.x * 48.0 - input.uv.y * 52.0) - tooth * 3.0));
                half scratchMask = max(scratchA, scratchB * smoothstep(0.45, 0.95, fade)) * scratchGate * _SketchStrength * 0.38;
                fadedRgb = lerp(fadedRgb, _InkColor.rgb, scratchMask);

                // Subtle Charcoal Ink (#2B2B2B) silhouette rim so Kimi stays crisp even when pale.
                half3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                half fresnel = 1.0 - abs(dot(normalize(input.normalWS), viewDirWS));
                half inkRim = smoothstep(0.62, 0.9, fresnel) * _RimOutlineStrength * (1.0 - fade * 0.35);
                fadedRgb = lerp(fadedRgb, _InkColor.rgb, saturate(inkRim));

                // Respect DisableWhiteFlash toggle: replace bright flash with gentle matte ink/red crease tint.
                half effectiveFlash = _DisableFlash > 0.5 ? (_HitFlashAmount * 0.28) : _HitFlashAmount;
                half3 flashColor = _DisableFlash > 0.5 ? lerp(_InkColor.rgb, _HitFlashColor.rgb, 0.45) : _HitFlashColor.rgb;
                half3 finalRgb = lerp(fadedRgb, flashColor, saturate(effectiveFlash));

                // Subtle critical-HP pulse when fade > 0.75 (only if flashes are enabled).
                half criticalPulse = 1.0;
                if (_DisableFlash < 0.5 && fade > 0.75)
                {
                    criticalPulse = 0.88 + 0.12 * sin(_Time.y * 7.5);
                }

                half finalAlpha = tex.a * (1.0 - fade * _AlphaFadeStrength) * criticalPulse;
                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}

Shader "LostInFolds/PaperFadeDiegetic"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Tint Color", Color) = (1, 1, 1, 1)
        _PaperColor("Warm Cream Fade Color", Color) = (0.957, 0.922, 0.867, 1)
        _FadeAmount("Diegetic Fade Amount", Range(0, 1)) = 0.0
        _AlphaFadeStrength("Critical Alpha Reduction", Range(0, 0.6)) = 0.25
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
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _PaperColor;
                half _FadeAmount;
                half _AlphaFadeStrength;
                half4 _HitFlashColor;
                half _HitFlashAmount;
                half _DisableFlash;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor * input.color;

                // Desaturate toward sketch luminance, then blend into Warm Cream (#F4EBDD).
                half luma = dot(tex.rgb, half3(0.299, 0.587, 0.114));
                half3 desaturated = lerp(tex.rgb, half3(luma, luma, luma), saturate(_FadeAmount * 0.9));
                half3 fadedRgb = lerp(desaturated, _PaperColor.rgb, saturate(_FadeAmount * 0.72));

                // Respect DisableWhiteFlash toggle: replace bright flash with gentle matte tint.
                half effectiveFlash = _DisableFlash > 0.5 ? (_HitFlashAmount * 0.25) : _HitFlashAmount;
                half3 finalRgb = lerp(fadedRgb, _HitFlashColor.rgb, saturate(effectiveFlash));

                half finalAlpha = tex.a * (1.0 - saturate(_FadeAmount) * _AlphaFadeStrength);
                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}

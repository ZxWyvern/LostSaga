Shader "PaperGrass/Ground"
{
    // Ported from Dylearn's Floor.gdshader (MIT). See CREDITS.md.
    Properties
    {
        _Albedo1 ("Colour 1", Color) = (0.443137, 0.635294, 0, 1)
        _Albedo2 ("Colour 2", Color) = (0.556863, 0.678431, 0.211765, 1)
        [NoScaleOffset] _Albedo2Noise ("Noise 2", 2D) = "black" {}
        _Albedo2Scale ("Scale 2", Range(0, 1)) = 0.11
        _Albedo2Threshold ("Threshold 2", Range(0, 1)) = 0.537
        _Albedo3 ("Colour 3", Color) = (0.501961, 0.654902, 0.223529, 1)
        [NoScaleOffset] _Albedo3Noise ("Noise 3", 2D) = "black" {}
        _Albedo3Scale ("Scale 3", Range(0, 0.1)) = 0.1
        _Albedo3Threshold ("Threshold 3", Range(0, 1)) = 0.471
        [IntRange] _Cuts ("Toon Cuts", Range(1, 8)) = 3
        _Wrap ("Wrap", Range(-2, 2)) = 0
        _Steepness ("Steepness", Range(1, 8)) = 1
        [PerRendererData] _Grow ("Grow (0 = gone, 1 = grown)", Float) = 1
        [PerRendererData] _FieldHalfSize ("Field Half Size", Vector) = (0, 0, 0, 0)
        [PerRendererData] _EdgeFade ("Edge Fade (-x, +x, -z, +z)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+20" }

        Pass
        {
            Name "Ground"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "GrassCommon.hlsl"

            TEXTURE2D(_Albedo2Noise);
            TEXTURE2D(_Albedo3Noise);

            CBUFFER_START(UnityPerMaterial)
            half4 _Albedo1, _Albedo2, _Albedo3;
            float4 _FieldHalfSize, _EdgeFade;
            float _Albedo2Scale, _Albedo2Threshold, _Albedo3Scale, _Albedo3Threshold;
            float _Cuts, _Wrap, _Steepness, _Grow;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 fieldPosOpacity : TEXCOORD2;
                float2 restXZ : TEXCOORD3; // Where the painted pattern belongs, also while the page turns.
            };

            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.restXZ = output.positionWS.xz;
                float side = sign(TransformObjectToWorld(float3(0, 0, 0)).z - _PageHinge.x);
                output.positionWS = GetPageTurnPosition(output.positionWS, side, 0.06, output.fieldPosOpacity.z);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                // Unity's plane mesh reaches from -5 to 5.
                output.fieldPosOpacity.xy = positionOS.xz / 5.0 * _FieldHalfSize.xy;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 patch = float2(input.restXZ.x, -input.restXZ.y);
                float noise2 = SAMPLE_NOISE(_Albedo2Noise, patch * _Albedo2Scale);
                clip(GetPatchGrowth(noise2, _Grow) - 0.05);
                float3 albedo = _Albedo1.rgb;
                if (noise2 > _Albedo2Threshold) albedo = _Albedo2.rgb;
                if (SAMPLE_NOISE(_Albedo3Noise, patch * _Albedo3Scale) > _Albedo3Threshold) albedo = _Albedo3.rgb;

                float amount = GetDiffuseAmount(normalize(input.normalWS), input.positionWS, _Wrap, _Steepness, false);
                float3 color = GodotLitColor(albedo, ToonStep(amount, _Cuts));
                float3 paper = ToCraftPaper(color) * (1.0 - _PaperLayerShade * 0.5) * (1.0 + PaperGrainNoise(patch * 60.0) * _PaperGrain);

                // Soaks into the paper like watercolour: paper fibres show up first.
                float edgeNoise = SAMPLE_NOISE(_Albedo3Noise, patch * _Albedo3Scale * 3.0);
                float coverage = GetEdgeCoverage(input.fieldPosOpacity.xy, _FieldHalfSize.xy, _EdgeFade, edgeNoise);
                coverage = 1.0 - (1.0 - coverage) * (1.0 - coverage); // The wash of colour reaches further out than the blades.
                coverage = saturate(coverage + PaperGrainNoise(patch * 25.0) * 0.5 * coverage * (1.0 - coverage));
                // Thin paint is brighter; the dark lit colour would turn grey over white paper.
                float3 wash = albedo * _MainLightColor.rgb * lerp(0.55, 1.1, amount);
                return half4(lerp(wash, lerp(color, paper, _PaperAmount), coverage), coverage * input.fieldPosOpacity.z);
            }
            ENDHLSL
        }
    }
}

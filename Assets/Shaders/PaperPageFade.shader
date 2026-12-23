Shader "LostInFolds/PaperPageFade"
{
    // Stand-in for any prop material while its page is turned: gets squashed by the sheet and fades out.
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Side ("Page (1 = right, -1 = left, 0 = across)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Geometry+30" }

        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Assets/PaperGrass/Shaders/PageTurn.hlsl"

        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        half4 _BaseColor;
        float _Side;
        CBUFFER_END

        // Height differences survive as a hint, so squashed faces keep their order instead of flickering.
        float3 GetPosition(float3 positionOS, out float opacity)
        {
            float3 positionWS = TransformObjectToWorld(positionOS);
            float layer = 0.08 + saturate((positionWS.y - _PageHinge.y) / 12.0) * 0.12;
            return GetPageTurnPosition(positionWS, _Side, layer, opacity);
        }
        ENDHLSL

        Pass
        {
            Name "Fade"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 uvOpacity : TEXCOORD2;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionWS = GetPosition(positionOS, output.uvOpacity.z);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                output.uvOpacity.xy = TRANSFORM_TEX(uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(input.uvOpacity.z - 0.01);
                // Flat faces are straight between their corners, so they would poke through the curved sheet above them.
                if (IsPageTurning() && _Side != 0.0 && !IsOnLiftingPage(_Side))
                {
                    clip(GetPageCeiling(input.positionWS) - input.positionWS.y - 0.03);
                }

                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uvOpacity.xy) * _BaseColor;
                float3 normal = normalize(input.normalWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 lighting = light.color * saturate(dot(normal, light.direction)) * light.shadowAttenuation + SampleSH(normal);
                return half4(albedo.rgb * lighting, input.uvOpacity.z);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float opacity : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                float3 positionWS = GetPosition(positionOS, output.opacity);
                output.positionCS = ApplyShadowClamping(TransformWorldToHClip(
                    ApplyShadowBias(positionWS, TransformObjectToWorldNormal(normalOS), _LightDirection)));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(input.opacity - 0.5);
                return 0;
            }
            ENDHLSL
        }
    }
}

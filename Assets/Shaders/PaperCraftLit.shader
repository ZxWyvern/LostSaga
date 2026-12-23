Shader "LostInFolds/PaperCraftLit"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (0.957, 0.922, 0.867, 1)
        _ShadowTint("Shadow Tint", Color) = (0.788, 0.659, 0.510, 1)
        _InkColor("Ink Edge Color", Color) = (0.169, 0.169, 0.169, 1)
        _GrainStrength("Paper Grain Strength", Range(0, 0.25)) = 0.06
        _GrainScale("Paper Grain Scale", Float) = 48.0
        _WrapAmount("Directional Wrap", Range(0, 1)) = 0.45
        _InkEdgeStrength("Subtle Ink Edge", Range(0, 1)) = 0.12
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float fogCoord : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadowTint;
                half4 _InkColor;
                half _GrainStrength;
                float _GrainScale;
                half _WrapAmount;
                half _InkEdgeStrength;
            CBUFFER_END

            // Lightweight GLES3/WebGL2-safe hash for paper fiber grain.
            half PaperHash(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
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
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;

                // Subtle procedural paper grain anchored to world XZ/XY so tiles feel tactile.
                float2 grainCoord = floor((input.positionWS.xz + input.positionWS.y * 0.5) * _GrainScale);
                half grain = (PaperHash(grainCoord) - 0.5) * 2.0 * _GrainStrength;
                half3 paperAlbedo = saturate(albedo.rgb + grain);

                half3 normalWS = normalize(input.normalWS);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));

                half nDotL = dot(normalWS, mainLight.direction);
                half wrapDiffuse = saturate((nDotL + _WrapAmount) / (1.0 + _WrapAmount));
                half shadowFactor = wrapDiffuse * mainLight.shadowAttenuation;

                half3 ambient = SampleSH(normalWS) * 0.45;
                half3 litColor = lerp(paperAlbedo * _ShadowTint.rgb, paperAlbedo * mainLight.color, shadowFactor);
                litColor += paperAlbedo * ambient;

                // Subtle hand-drawn charcoal edge rim for crisp figure-ground readability.
                half3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                half fresnel = 1.0 - saturate(dot(normalWS, viewDirWS));
                half edgeMask = smoothstep(0.68, 0.92, fresnel) * _InkEdgeStrength;
                litColor = lerp(litColor, _InkColor.rgb, edgeMask);

                litColor = MixFog(litColor, input.fogCoord);
                return half4(litColor, albedo.a);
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

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, float3(0, 1, 0)));
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Simple Lit"
}

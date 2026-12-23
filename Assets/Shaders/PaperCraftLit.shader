Shader "LostInFolds/PaperCraftLit"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (0.957, 0.922, 0.867, 1)
        _ShadowTint("Shadow Tint", Color) = (0.788, 0.659, 0.510, 1)
        _InkColor("Ink Edge Color", Color) = (0.169, 0.169, 0.169, 1)
        _GrainStrength("Paper Grain Strength", Range(0, 0.25)) = 0.08
        _GrainScale("Paper Grain Scale", Float) = 48.0
        _FiberAnisotropy("Cardboard Fiber Directionality", Range(0, 1)) = 0.45
        _WrapAmount("Directional Wrap", Range(0, 1)) = 0.45
        _CreaseStrength("Fold Crease Hatching", Range(0, 1)) = 0.28
        _InkEdgeStrength("Subtle Ink Edge", Range(0, 1)) = 0.22
        _InkBleed("Ink Bleed Softness", Range(0, 0.2)) = 0.05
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
                half _FiberAnisotropy;
                half _WrapAmount;
                half _CreaseStrength;
                half _InkEdgeStrength;
                half _InkBleed;
            CBUFFER_END

            // Lightweight GLES3/WebGL2-safe hash and smooth value noise for paper fiber grain.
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

                half a = PaperHash(i);
                half b = PaperHash(i + float2(1.0, 0.0));
                half c = PaperHash(i + float2(0.0, 1.0));
                half d = PaperHash(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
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

                // Multi-layered tactile paper pulp + directional cardboard fiber weave.
                float2 baseCoord = (input.positionWS.xz + input.positionWS.y * 0.5) * _GrainScale;
                half pulp = PaperNoise(baseCoord * 0.35);
                half fiberA = PaperNoise(float2(baseCoord.x * 1.4, baseCoord.y * 0.35));
                half fiberB = PaperNoise(float2(baseCoord.x * 0.35, baseCoord.y * 1.4));
                half weave = lerp(pulp, (fiberA * 0.6 + fiberB * 0.4), _FiberAnisotropy);
                half specks = PaperHash(floor(baseCoord * 0.85));
                half grain = ((weave - 0.5) * 1.8 + (specks - 0.5) * 0.45) * _GrainStrength;
                half3 paperAlbedo = saturate(albedo.rgb + grain);

                half3 normalWS = normalize(input.normalWS);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));

                half nDotL = dot(normalWS, mainLight.direction);
                half wrapDiffuse = saturate((nDotL + _WrapAmount) / (1.0 + _WrapAmount));
                half shadowFactor = wrapDiffuse * mainLight.shadowAttenuation;

                // Subtle pencil cross-hatching in shadowed areas for sketchbook depth.
                half hatchLine = sin((baseCoord.x + baseCoord.y) * 0.9 + pulp * 3.0);
                half hatchMask = smoothstep(0.35, 0.85, hatchLine) * (1.0 - shadowFactor) * _CreaseStrength * 0.25;

                half3 ambient = SampleSH(normalWS) * 0.42;
                half3 shadowColor = lerp(paperAlbedo * _ShadowTint.rgb, _InkColor.rgb, hatchMask);
                half3 litColor = lerp(shadowColor, paperAlbedo * mainLight.color, shadowFactor);
                litColor += paperAlbedo * ambient;

                // Hand-inked Charcoal (#2B2B2B) rim outline with organic paper-tooth wobble.
                half3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                half fresnel = 1.0 - saturate(dot(normalWS, viewDirWS));
                half wobble = (pulp - 0.5) * _InkBleed;
                half edgeMask = smoothstep(0.62 + wobble, 0.88 + wobble, fresnel) * _InkEdgeStrength;
                litColor = lerp(litColor, _InkColor.rgb, saturate(edgeMask));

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

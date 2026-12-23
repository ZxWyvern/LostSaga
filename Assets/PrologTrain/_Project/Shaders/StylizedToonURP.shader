Shader "ATrain/Stylized Toon URP"
{
    Properties
    {
        [Header(Albedo)]
        [MainTexture] _BaseMap ("Albedo Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Albedo Color", Color) = (1, 1, 1, 1)
        _AlbedoAffect ("Albedo Affect (Richness)", Range(0.0, 1.0)) = 0.0
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Alpha Clipping", Float) = 0.0
        _Cutoff ("Alpha Cutoff", Range(0.0, 1.0)) = 0.5

        [Header(Stepped Lighting)]
        [Toggle] _UseStepped ("Use Stepped Lighting", Float) = 1.0
        _Steps ("Light Steps", Range(1.0, 12.0)) = 3.0
        _StepSmoothness ("Step Smoothness", Range(0.001, 0.5)) = 0.3
        _ShadowTint ("Shadow Tint", Color) = (0.15, 0.12, 0.25, 1.0)
        _ShadowTintAmount ("Shadow Tint Amount", Range(0.0, 1.0)) = 0.4
        _AmbientStrength ("Ambient GI Strength", Range(0.0, 1.0)) = 0.45

        [Header(Specular)]
        _Specular ("Specular Strength", Range(0.0, 1.0)) = 0.0
        _SpecularPower ("Specular Power", Range(1.0, 128.0)) = 50.0
        _SpecularColor ("Specular Color", Color) = (1, 1, 1, 1)

        [Header(Normal)]
        [Normal] _BumpMap ("Normal Texture", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0.0, 2.0)) = 0.0

        [Header(Rim Light)]
        [Toggle] _UseRim ("Use Rim Light", Float) = 1.0
        [HDR] _RimColor ("Rim Color", Color) = (1, 1, 1, 1)
        _RimAmount ("Rim Amount (Power)", Range(0.1, 10.0)) = 2.0
        _RimSmoothness ("Rim Smoothness", Range(0.001, 1.0)) = 0.2
        _RimMaskShadow ("Rim Mask Shadow", Range(0.0, 1.0)) = 1.0
        _RimBlend ("Rim Blend", Range(0.0, 1.0)) = 1.0

        [Header(Surface Options)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 2.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "IgnoreProjector" = "True"
        }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            // Material keywords
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            // URP 17 lighting, shadows, Forward+ Cluster & fog keywords
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BumpMap_ST;
                half4  _BaseColor;
                half4  _ShadowTint;
                half4  _SpecularColor;
                half4  _RimColor;

                half   _Cutoff;
                half   _AlbedoAffect;

                half   _UseStepped;
                half   _Steps;
                half   _StepSmoothness;
                half   _ShadowTintAmount;
                half   _AmbientStrength;

                half   _Specular;
                half   _SpecularPower;

                half   _NormalStrength;

                half   _UseRim;
                half   _RimAmount;
                half   _RimSmoothness;
                half   _RimMaskShadow;
                half   _RimBlend;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                float2 staticLightmapUV : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                half3  normalWS    : TEXCOORD2;
                half4  tangentWS   : TEXCOORD3;
                float4 shadowCoord : TEXCOORD4;
                half   fogCoord    : TEXCOORD5;
                DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 6);
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            half FresnelTerm(half powerVal, half3 normalWS, half3 viewDirWS)
            {
                half ndotv = saturate(dot(normalWS, viewDirWS));
                return pow(1.0h - ndotv, max(powerVal, 0.01h));
            }

            half3 EvaluateToonLight(
                Light light,
                half3 albedoRGB,
                half3 normalWS,
                half3 viewDirWS,
                bool isMainLight)
            {
                half ndotl = saturate(dot(normalWS, (half3)light.direction));
                half attenuation = (half)(light.distanceAttenuation * light.shadowAttenuation);

                // Pisahkan warna (hue) & luminansi agar lampu HDR tinggi terkompresi mulus tanpa blowout
                half3 rawLightCol = (half3)light.color;
                half rawLum = max(dot(rawLightCol, half3(0.2126h, 0.7152h, 0.0722h)), 0.0001h);
                half3 lightHue = rawLightCol / rawLum;

                half attenEnergy = rawLum * attenuation;
                half softEnergy = isMainLight
                    ? attenuation
                    : (attenEnergy / (1.0h + attenEnergy * 0.85h));

                half lightVal = ndotl * saturate(softEnergy);

                if (_UseStepped > 0.5h)
                {
                    half stepCount = max(_Steps, 1.0h);
                    half lightMult = lightVal * stepCount;
                    half stepBase = floor(lightMult);
                    half lightFactor = lightMult - stepBase;
                    half smoothBand = clamp(_StepSmoothness, 0.0005h, 0.499h);

                    lightFactor = smoothstep(0.5h - smoothBand, 0.5h + smoothBand, lightFactor);
                    lightVal = (stepBase + lightFactor) / stepCount;
                }

                half cappedBrightness = isMainLight
                    ? min(rawLum, 2.5h)
                    : (attenEnergy / (1.0h + attenEnergy * 0.75h));

                half3 effectiveLightCol = lightHue * cappedBrightness;
                half3 litTerm = effectiveLightCol * lightVal;

                half3 shadowTerm = isMainLight
                    ? (_ShadowTint.rgb * (1.0h - lightVal) * _ShadowTintAmount)
                    : half3(0.0h, 0.0h, 0.0h);

                half3 combinedDiffuse = shadowTerm + litTerm;

                if (isMainLight && _UseRim > 0.5h)
                {
                    half rimVal = FresnelTerm(_RimAmount, normalWS, viewDirWS);
                    half rimHalf = max(_RimSmoothness * 0.5h, 0.0005h);
                    rimVal = smoothstep(0.5h - rimHalf, 0.5h + rimHalf, rimVal);
                    rimVal = lerp(rimVal, rimVal * lightVal, _RimMaskShadow);
                    combinedDiffuse += _RimColor.rgb * rimVal * _RimBlend;
                }

                half3 shaded = albedoRGB * combinedDiffuse;
                half3 result = lerp(shaded, albedoRGB * shaded, _AlbedoAffect);

                if (_Specular > 0.001h)
                {
                    half3 halfVec = normalize((half3)light.direction + viewDirWS);
                    half ndoth = saturate(dot(normalWS, halfVec));
                    half specMask = pow(ndoth, max(_SpecularPower, 1.0h)) * lightVal;
                    result += _SpecularColor.rgb * effectiveLightCol * specMask * _Specular;
                }

                return result;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS = posInput.positionCS;
                output.positionWS = posInput.positionWS;
                output.normalWS = (half3)normInput.normalWS;

                real sign = input.tangentOS.w * GetOddNegativeScale();
                output.tangentWS = half4((half3)normInput.tangentWS, (half)sign);

                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    output.shadowCoord = GetShadowCoord(posInput);
                #endif

                OUTPUT_LIGHTMAP_UV(input.staticLightmapUV, unity_LightmapST, output.staticLightmapUV);
                OUTPUT_SH(normInput.normalWS, output.vertexSH);
                output.fogCoord = (half)ComputeFogFactor(posInput.positionCS.z);

                return output;
            }

            half4 Frag(Varyings input, FRONT_FACE_TYPE isFrontFace : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;

                #if defined(_ALPHATEST_ON)
                    clip(albedo.a - _Cutoff);
                #endif

                half3 normalWS = NormalizeNormalPerPixel(input.normalWS);
                normalWS *= IS_FRONT_VFACE(isFrontFace, 1.0h, -1.0h);

                if (_NormalStrength > 0.001h)
                {
                    float2 normalUV = TRANSFORM_TEX(input.uv, _BumpMap);
                    half4 packedNormal = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, normalUV);
                    half3 normalTS = UnpackNormalScale(packedNormal, _NormalStrength);
                    half3 bitangentWS = input.tangentWS.w * cross(normalWS, input.tangentWS.xyz);
                    half3x3 tangentToWorld = half3x3(input.tangentWS.xyz, bitangentWS, normalWS);
                    normalWS = NormalizeNormalPerPixel(TransformTangentToWorld(normalTS, tangentToWorld));
                }

                half3 viewDirWS = (half3)GetWorldSpaceNormalizeViewDir(input.positionWS);
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewDirWS;
                inputData.normalizedScreenSpaceUV = screenUV;

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    inputData.shadowCoord = input.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #else
                    inputData.shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
                #endif

                inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, normalWS);

                half4 shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);
                AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(screenUV);
                uint meshRenderingLayers = GetMeshRenderingLayer();

                Light mainLight = GetMainLight(inputData, shadowMask, aoFactor);
                MixRealtimeAndBakedGI(mainLight, normalWS, inputData.bakedGI);

                half3 color = inputData.bakedGI * albedo.rgb * _AmbientStrength;

                #ifdef _LIGHT_LAYERS
                if (IsMatchingLightLayer(mainLight.layerMask, meshRenderingLayers))
                #endif
                {
                    color += EvaluateToonLight(mainLight, albedo.rgb, normalWS, viewDirWS, true);
                }

                #if defined(_ADDITIONAL_LIGHTS)
                    uint pixelLightCount = GetAdditionalLightsCount();

                    #if USE_CLUSTER_LIGHT_LOOP
                    [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                    {
                        CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                        Light addLight = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor);
                        #ifdef _LIGHT_LAYERS
                        if (IsMatchingLightLayer(addLight.layerMask, meshRenderingLayers))
                        #endif
                        {
                            color += EvaluateToonLight(addLight, albedo.rgb, normalWS, viewDirWS, false);
                        }
                    }
                    #endif

                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor);
                        #ifdef _LIGHT_LAYERS
                        if (IsMatchingLightLayer(addLight.layerMask, meshRenderingLayers))
                        #endif
                        {
                            color += EvaluateToonLight(addLight, albedo.rgb, normalWS, viewDirWS, false);
                        }
                    LIGHT_LOOP_END
                #endif

                color = MixFog(color, input.fogCoord);
                return half4(color, albedo.a);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }

    FallBack "Universal Render Pipeline/Lit"
}

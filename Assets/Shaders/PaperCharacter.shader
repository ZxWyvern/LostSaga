Shader "LostInFolds/PaperCharacter"
{
    // Folded-paper look for animated characters: faceted planes, stepped light, chunky low-res paper grain
    // fixed to the mesh (never swims while moving), and an ink outline.
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Paper Color", Color) = (0.957, 0.922, 0.867, 1)
        _ShadowTint("Shadow Tint", Color) = (0.62, 0.56, 0.55, 1)
        _InkColor("Ink Color", Color) = (0.169, 0.169, 0.169, 1)
        _GrainStrength("Paper Grain Strength", Range(0, 0.4)) = 0.14
        _GrainScale("Grain Cells Per Mesh Unit", Float) = 9
        _LightSteps("Light Steps", Range(2, 6)) = 3
        _OutlineWidth("Ink Outline (px at 1080p)", Range(0, 8)) = 2.5
        _FadedPaperColor("Faded Paper Color (low health)", Color) = (0.957, 0.922, 0.867, 1)
        _HitFlashColor("Hit Flash Color", Color) = (0.753, 0.224, 0.169, 1)
        [PerRendererData] _FadeAmount("Health Fade", Range(0, 1)) = 0
        [PerRendererData] _HitFlashAmount("Hit Flash", Range(0, 1)) = 0
        [PerRendererData] _DisableFlash("Disable Flash", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadowTint;
            half4 _InkColor;
            half _GrainStrength;
            float _GrainScale;
            half _LightSteps;
            half _OutlineWidth;
            half4 _FadedPaperColor;
            half4 _HitFlashColor;
            half _FadeAmount;
            half _HitFlashAmount;
            half _DisableFlash;
        CBUFFER_END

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
            float3 positionOS : TEXCOORD3;
            float fogCoord : TEXCOORD4;
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.positionOS = input.positionOS.xyz;
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            output.fogCoord = ComputeFogFactor(output.positionCS.z);
            return output;
        }

        // One flat normal per triangle, always facing the viewer so single-sided strips (hair) light correctly.
        float3 FacetNormal(Varyings input)
        {
            float3 facet = normalize(cross(ddx(input.positionWS), ddy(input.positionWS)));
            return dot(facet, GetWorldSpaceViewDir(input.positionWS)) < 0.0 ? -facet : facet;
        }

        half CellHash(float3 cell)
        {
            float3 p = frac(cell * 0.1031);
            p += dot(p, p.zyx + 31.32);
            return frac((p.x + p.y) * p.z);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            // Marks Kimi's pixels so the paper backing never draws over them.
            Stencil { Ref 1 Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            half4 Frag(Varyings input) : SV_Target
            {
                half3 paper = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;

                // Offset keeps flat faces away from cell borders, where the hash would flicker.
                float3 grainPos = input.positionOS * _GrainScale + 0.37;
                half fine = CellHash(floor(grainPos));
                half coarse = CellHash(floor(grainPos * 0.31) + 17.0);
                paper *= 1.0 + ((fine - 0.5) * 0.65 + (coarse - 0.5) * 0.35) * 2.0 * _GrainStrength;

                float3 normalWS = FacetNormal(input);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half light = saturate(dot(normalWS, mainLight.direction) * 0.5 + 0.5);
                light *= lerp(0.55, 1.0, mainLight.shadowAttenuation);
                half steps = max(2.0, round(_LightSteps));
                light = min(floor(light * steps), steps - 1.0) / (steps - 1.0);

                // Lost health drains the colour, then bleaches the paper (same stages as PaperFadeDiegetic).
                half luminance = dot(paper, half3(0.299, 0.587, 0.114));
                paper = lerp(paper, luminance.xxx, _FadeAmount * 0.92);
                paper = lerp(paper, _FadedPaperColor.rgb, _FadeAmount * 0.75);

                half3 color = paper * lerp(_ShadowTint.rgb, half3(1.0, 1.0, 1.0), light);
                color = lerp(color, _HitFlashColor.rgb, _HitFlashAmount * (_DisableFlash > 0.5 ? 0.28 : 0.85));
                return half4(MixFog(color, input.fogCoord), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "InkOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            // Keep the outline behind the paper itself, including single-sided strips seen from the back.
            Offset 2, 2
            Stencil { Ref 1 Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma multi_compile_fog

            Varyings OutlineVert(Attributes input)
            {
                Varyings output = Vert(input);
                float2 direction = TransformWorldToHClipDir(output.normalWS).xy;
                direction.x *= _ScreenParams.x / _ScreenParams.y;
                direction = direction / max(length(direction), 1e-4);
                direction.x *= _ScreenParams.y / _ScreenParams.x;
                output.positionCS.xy += direction * (_OutlineWidth * 2.0 / 1080.0) * output.positionCS.w;
                return output;
            }

            half4 OutlineFrag(Varyings input) : SV_Target
            {
                return half4(MixFog(_InkColor.rgb, input.fogCoord), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            Cull Off
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            float3 _LightDirection;

            float4 ShadowVert(Attributes input) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                return ApplyShadowClamping(positionCS);
            }

            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull Off
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment DepthFrag
            half DepthFrag(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment DepthNormalsFrag
            half4 DepthNormalsFrag(Varyings input) : SV_Target { return half4(normalize(input.normalWS), 0.0); }
            ENDHLSL
        }
    }

    FallBack Off
}

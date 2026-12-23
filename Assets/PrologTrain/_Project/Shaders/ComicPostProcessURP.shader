Shader "ATrain/Comic Post Process URP"
{
    Properties
    {
        [Header(Master Control)]
        _MasterIntensity ("Master Comic Effect", Range(0.0, 1.0)) = 1.0

        [Header(Ink Outlines Depth and Normals)]
        _OutlineColor ("Ink Outline Color", Color) = (0.03, 0.03, 0.05, 1.0)
        _OutlineOpacity ("Ink Outline Opacity", Range(0.0, 1.0)) = 0.85
        _OutlineThickness ("Outline Thickness (px)", Range(0.5, 3.0)) = 1.2
        _DepthSensitivity ("Depth Edge Sensitivity", Range(0.1, 10.0)) = 2.2
        _NormalSensitivity ("Normal Edge Sensitivity", Range(0.1, 8.0)) = 1.6
        _OutlineDistanceFade ("Distance Fade (Meters)", Range(10.0, 400.0)) = 160.0

        [Header(UI and High Contrast Color Ink)]
        _ColorOutlineOpacity ("UI / Color Ink Opacity", Range(0.0, 1.0)) = 0.55
        _ColorOutlineThreshold ("UI / Color Edge Threshold", Range(0.1, 0.8)) = 0.30

        [Header(Graphic Novel Color and Posterize)]
        _ComicContrast ("Comic Contrast", Range(0.8, 1.4)) = 1.05
        _ComicSaturation ("Comic Saturation", Range(0.5, 1.5)) = 1.10
        _PosterizeLevels ("Color Posterize Levels", Range(4.0, 24.0)) = 12.0
        _PosterizeBlend ("Posterize Blend", Range(0.0, 1.0)) = 0.16

        [Header(Optional Shadow Hatching)]
        _ShadowHatchIntensity ("Shadow Hatch Intensity", Range(0.0, 0.4)) = 0.0
        _ShadowHatchThreshold ("Shadow Hatch Threshold", Range(0.02, 0.35)) = 0.15
        _ShadowHatchFrequency ("Shadow Hatch Density", Range(0.2, 2.0)) = 0.65

        [Header(Comic Print Framing)]
        _VignetteIntensity ("Comic Vignette", Range(0.0, 0.6)) = 0.16
        _PaperGrainStrength ("Subtle Paper Grain", Range(0.0, 0.05)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }

        Cull Off
        ZWrite Off
        ZTest Always

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _OutlineColor;
            half  _MasterIntensity;
            half  _OutlineOpacity;
            float _OutlineThickness;
            half  _DepthSensitivity;
            half  _NormalSensitivity;
            float _OutlineDistanceFade;

            half  _ColorOutlineOpacity;
            half  _ColorOutlineThreshold;

            half  _ComicContrast;
            half  _ComicSaturation;
            half  _PosterizeLevels;
            half  _PosterizeBlend;

            half  _ShadowHatchIntensity;
            half  _ShadowHatchThreshold;
            float _ShadowHatchFrequency;

            half  _VignetteIntensity;
            half  _PaperGrainStrength;
        CBUFFER_END
        ENDHLSL

        // Pass 0: Sebelum Transparents & UI -> Garis tinta 3D tidak akan tembus ke atas teks/tombol UI
        Pass
        {
            Name "ComicSceneOutlines"

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment FragSceneOutlines

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            float SampleLinearEyeDepthSafe(float2 uv)
            {
                float rawDepth = SampleSceneDepth(saturate(uv));
                return LinearEyeDepth(rawDepth, _ZBufferParams);
            }

            half ComputeSceneInkOutline(float2 uv, float2 screenSize)
            {
                if (_OutlineOpacity <= 0.001h)
                {
                    return 0.0h;
                }

                float2 texel = _OutlineThickness / max(screenSize, float2(1.0, 1.0));

                float2 uvTL = uv + float2(-texel.x,  texel.y);
                float2 uvTR = uv + float2( texel.x,  texel.y);
                float2 uvBL = uv + float2(-texel.x, -texel.y);
                float2 uvBR = uv + float2( texel.x, -texel.y);

                float dCenter = SampleLinearEyeDepthSafe(uv);
                float dTL = SampleLinearEyeDepthSafe(uvTL);
                float dTR = SampleLinearEyeDepthSafe(uvTR);
                float dBL = SampleLinearEyeDepthSafe(uvBL);
                float dBR = SampleLinearEyeDepthSafe(uvBR);

                float depthRoberts = sqrt(pow(dTL - dBR, 2.0) + pow(dTR - dBL, 2.0));
                float depthNormScale = max(dCenter, 0.25) * 0.28;
                float depthGradient = depthRoberts / depthNormScale;
                half depthEdge = smoothstep(0.14h, 0.45h, (half)(depthGradient * _DepthSensitivity));

                half3 nTL = SampleSceneNormals(saturate(uvTL));
                half3 nTR = SampleSceneNormals(saturate(uvTR));
                half3 nBL = SampleSceneNormals(saturate(uvBL));
                half3 nBR = SampleSceneNormals(saturate(uvBR));

                half3 diffA = nTL - nBR;
                half3 diffB = nTR - nBL;
                half normalGradient = sqrt(dot(diffA, diffA) + dot(diffB, diffB));
                half normalEdge = smoothstep(0.35h, 0.78h, (half)(normalGradient * _NormalSensitivity));

                half distFade = (half)(1.0 - smoothstep(_OutlineDistanceFade * 0.55, _OutlineDistanceFade, dCenter));

                return saturate(max(depthEdge, normalEdge)) * distFade * _OutlineOpacity;
            }

            half4 FragSceneOutlines(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                half4 src = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                if (_MasterIntensity <= 0.001h)
                {
                    return src;
                }

                half inkEdge = ComputeSceneInkOutline(uv, _ScreenParams.xy) * _MasterIntensity;
                half3 finalRGB = lerp(src.rgb, _OutlineColor.rgb, inkEdge);
                return half4(finalRGB, src.a);
            }
            ENDHLSL
        }

        // Pass 1: Setelah Post Processing -> Mengena 3D + UI Camera Space (warna komik, tepi UI, hatch, vignette)
        Pass
        {
            Name "ComicPostProcess"

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment FragComicColorAndUI

            half3 SamplePerceptualSafe(float2 uv)
            {
                half3 lin = max(SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, saturate(uv)).rgb, 0.0h);
                return pow(saturate(lin), 1.0h / 2.2h);
            }

            half ComputeColorInkEdge(float2 uv, float2 screenSize)
            {
                if (_ColorOutlineOpacity <= 0.001h)
                {
                    return 0.0h;
                }

                float2 texel = clamp(_OutlineThickness * 0.65, 0.75, 1.8) / max(screenSize, float2(1.0, 1.0));

                half3 cTL = SamplePerceptualSafe(uv + float2(-texel.x,  texel.y));
                half3 cTR = SamplePerceptualSafe(uv + float2( texel.x,  texel.y));
                half3 cBL = SamplePerceptualSafe(uv + float2(-texel.x, -texel.y));
                half3 cBR = SamplePerceptualSafe(uv + float2( texel.x, -texel.y));

                half3 diffA = abs(cTL - cBR);
                half3 diffB = abs(cTR - cBL);
                half maxChA = max(diffA.r, max(diffA.g, diffA.b));
                half maxChB = max(diffB.r, max(diffB.g, diffB.b));
                half colorGradient = sqrt(maxChA * maxChA + maxChB * maxChB);

                return smoothstep(_ColorOutlineThreshold, _ColorOutlineThreshold + 0.20h, colorGradient) * _ColorOutlineOpacity;
            }

            half ComputeShadowHatch(float2 pixelPos, half perceptualLuma)
            {
                if (_ShadowHatchIntensity <= 0.001h)
                {
                    return 0.0h;
                }

                half shadowMask = 1.0h - smoothstep(_ShadowHatchThreshold * 0.35h, _ShadowHatchThreshold, perceptualLuma);
                if (shadowMask <= 0.01h)
                {
                    return 0.0h;
                }

                float diagCoord = (pixelPos.x + pixelPos.y) * _ShadowHatchFrequency;
                float hatchWave = sin(diagCoord);
                half hatchLine = (half)smoothstep(0.55, 0.85, hatchWave);

                return hatchLine * shadowMask * _ShadowHatchIntensity;
            }

            half4 FragComicColorAndUI(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                half4 src = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                if (_MasterIntensity <= 0.001h)
                {
                    return src;
                }

                // 0. Deteksi tepi warna kontras tinggi (membingkai tombol/logo UI & garis tegas komik sebelum hatch)
                half uiColorInk = ComputeColorInkEdge(uv, _ScreenParams.xy);

                // Konversi ke ruang perseptual (sRGB) supaya shadow biru & UI akurat
                half3 safeLinear = max(src.rgb, 0.0h);
                half3 perceptual = pow(saturate(safeLinear), 1.0h / 2.2h);

                // 1. Comic Contrast & Saturation di ruang perseptual
                perceptual = saturate((perceptual - 0.5h) * _ComicContrast + 0.5h);
                half pLuma = dot(perceptual, half3(0.2126h, 0.7152h, 0.0722h));
                perceptual = saturate(lerp(pLuma.xxx, perceptual, _ComicSaturation));

                // 2. Smooth Posterize aman (ratio di-clamp agar tepi tidak memunculkan warna aneh)
                if (_PosterizeBlend > 0.001h && pLuma > 0.02h)
                {
                    half levels = max(_PosterizeLevels, 2.0h);
                    half steppedLuma = floor(pLuma * levels + 0.5h) / levels;
                    half lumaRatio = clamp(steppedLuma / pLuma, 0.75h, 1.25h);
                    half3 posterized = saturate(perceptual * lumaRatio);
                    perceptual = lerp(perceptual, posterized, _PosterizeBlend);
                }

                // 3. Optional Deep Shadow Hatch (juga mewarnai panel tombol gelap secara seragam)
                float2 pixelPos = uv * _ScreenParams.xy;
                half hatch = ComputeShadowHatch(pixelPos, pLuma);
                perceptual *= (1.0h - hatch);

                // Kembalikan ke Linear space & padukan outline tepi warna UI
                half3 col = pow(max(perceptual, 0.0h), 2.2h);
                col = max(col, safeLinear * 0.25h);
                col = lerp(col, _OutlineColor.rgb, uiColorInk);

                // 4. Optional Paper Grain & Vignette
                if (_PaperGrainStrength > 0.0005h)
                {
                    float grainSeed = dot(floor(pixelPos * 0.5), float2(12.9898, 78.233));
                    half grain = (frac(sin(grainSeed) * 43758.5453) - 0.5h) * _PaperGrainStrength;
                    col = max(0.0h, col + grain);
                }

                if (_VignetteIntensity > 0.001h)
                {
                    float2 centered = uv - 0.5;
                    half distSq = (half)dot(centered, centered);
                    half vig = smoothstep(0.22h, 0.70h, distSq);
                    col *= (1.0h - vig * _VignetteIntensity);
                }

                half3 finalRGB = lerp(src.rgb, col, _MasterIntensity);
                return half4(finalRGB, src.a);
            }
            ENDHLSL
        }
    }
}

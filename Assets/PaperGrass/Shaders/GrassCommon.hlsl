#ifndef PAPER_GRASS_COMMON_INCLUDED
#define PAPER_GRASS_COMMON_INCLUDED
// Ported from Dylearn's Stylised 3D Pixel Grass (MIT). See CREDITS.md.
// All pattern maths runs in "Godot space" (z flipped), so noise, wind and clouds land where they do in the original.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "PageTurn.hlsl"

TEXTURE2D(_CloudNoise);
// Noise uses URP's shared sampler_LinearRepeat, which matches Godot's default for 3D shaders.

float _GrassTime;
float _CloudScale;
float _CloudWorldY;
float _CloudSpeed;
float _CloudContrast;
float _CloudThreshold;
float2 _CloudDirection;
float _CloudShadowMin;
float _CloudDivergeAngle;

// Paper look, 0 = exactly the original.
float _PaperAmount;
float _PaperGrain;
float _PaperCutEdge;
float _PaperFold;
float _PaperLayerShade;
float _PaperSheetGap;
float _PaperShadow;
float _PaperMatte;
float4 _PaperColor;

// Godot's ambient (default clear colour x 2.0 background energy) and its small sky reflection.
#define GODOT_AMBIENT 0.1465
#define GODOT_AMBIENT_SPECULAR 0.003

#define CLOUD_NOISE_AVERAGE 0.508865

float3 ToGodot(float3 v) { return float3(v.x, v.y, -v.z); }

// Godot's v axis starts at the top row of a texture, Unity's at the bottom row.
#define SAMPLE_NOISE(noise, uv) SAMPLE_TEXTURE2D_LOD(noise, sampler_LinearRepeat, float2((uv).x, -(uv).y), 0).r

// Grass appears patch by patch while grow goes from 0 to 1. The noise value decides which patch comes first.
float GetPatchGrowth(float noise, float grow)
{
    return saturate((grow * 1.5 - saturate((noise - 0.2) / 0.6)) / 0.5);
}

// How much grass there is near the border of a field: 0 = bare paper, 1 = full grass. The noise makes the border wander.
// edgeFade holds the fade width at the -x, +x, -z and +z side; 0 is a hard edge.
float GetEdgeCoverage(float2 fieldPos, float2 halfSize, float4 edgeFade, float noise)
{
    float4 inside = float4(halfSize.x + fieldPos.x, halfSize.x - fieldPos.x, halfSize.y + fieldPos.y, halfSize.y - fieldPos.y);
    float4 sides = edgeFade > 0.0 ? saturate(inside / max(edgeFade, 0.0001)) : 1.0;
    float coverage = sides.x * sides.y * sides.z * sides.w;
    coverage += (noise - 0.5) * 3.0 * coverage * (1.0 - coverage);
    return smoothstep(0.0, 1.0, coverage);
}

float2 RotateVec2(float2 v, float degreesAngle)
{
    float s, c;
    sincos(radians(degreesAngle), s, c);
    return float2(v.x * c - v.y * s, v.x * s + v.y * c);
}

float GetCloudNoise(float3 godotPos, float3 godotLightDir, bool blurred)
{
    float t = (_CloudWorldY - godotPos.y) / godotLightDir.y;
    float2 hit = (godotPos + t * godotLightDir).xz;
    float invScale = 1.0 / _CloudScale;
    float2 offset1 = _GrassTime * _CloudSpeed * normalize(RotateVec2(_CloudDirection, _CloudDivergeAngle));
    float2 offset2 = _GrassTime * _CloudSpeed * normalize(RotateVec2(_CloudDirection, -_CloudDivergeAngle));
    float sample1 = SAMPLE_NOISE(_CloudNoise, hit * invScale + offset1);
    float sample2 = SAMPLE_NOISE(_CloudNoise, hit * (invScale * 0.8) + offset2 * 0.89 * PI / 3.0);
    if (blurred)
    {
        sample1 = sample2 = CLOUD_NOISE_AVERAGE;
    }

    float light = saturate(sample1 * sample2 + _CloudThreshold);
    light = (light - 0.5) * _CloudContrast + 0.5;
    return clamp(light + _CloudThreshold, _CloudShadowMin, 1.0);
}

float ToonStep(float amount, float cuts)
{
    return saturate(ceil(amount * cuts) / cuts);
}

// Toon steps with a small gradient around each threshold.
float HybridToonStep(float amount, float cuts, float gradientSize)
{
    float cut = 1.0 / cuts;
    float nearest = floor(amount / cut + 0.5);
    if (gradientSize <= 0.0 || nearest < 0.0 || nearest > cuts)
    {
        return ToonStep(amount, cuts);
    }

    float threshold = nearest * cut;
    float halfWidth = 0.5 * cut * gradientSize;
    float low = max(0.0, threshold - halfWidth);
    float high = min(1.0, threshold + halfWidth);
    float blend = high > low ? smoothstep(low, high, amount) : step(threshold, amount);
    return saturate(lerp(threshold, min(threshold + cut, 1.0), blend));
}

float GetDiffuseAmount(float3 normalWS, float3 shadowPositionWS, float wrap, float steepness, bool blurredClouds)
{
    Light light = GetMainLight(TransformWorldToShadowCoord(shadowPositionWS));
    float amount = (dot(normalWS, light.direction) + (light.shadowAttenuation - 1.0) + wrap) * steepness;
    return min(amount, GetCloudNoise(ToGodot(shadowPositionWS), ToGodot(light.direction), blurredClouds));
}

// Godot multiplies its light() result by albedo once more, which gives the deep, saturated greens.
float3 GodotLitColor(float3 albedo, float diffuse)
{
    return albedo * albedo * _MainLightColor.rgb * diffuse + albedo * GODOT_AMBIENT + GODOT_AMBIENT_SPECULAR;
}

float PaperHash(float2 p)
{
    p = frac(p * float2(0.1031, 0.1030) + 0.37);
    p += dot(p, p.yx + 33.33);
    return frac((p.x + p.y) * p.x);
}

// Coloured craft paper is less glossy and a little chalkier than paint.
float3 ToCraftPaper(float3 color)
{
    float luminance = dot(color, float3(0.2126, 0.7152, 0.0722));
    return lerp(color, luminance * _PaperColor.rgb * 1.25 + 0.012, _PaperMatte) * 1.12;
}

// Blocky speckle plus short fibres, from -1 to 1. Stays pinned to the surface it is given.
float PaperGrainNoise(float2 cell)
{
    float speckle = PaperHash(floor(cell));
    float fibre = PaperHash(floor(float2(cell.x * 0.22, cell.y) + 17.0));
    return (speckle * 0.6 + fibre * 0.4) * 2.0 - 1.0;
}
#endif

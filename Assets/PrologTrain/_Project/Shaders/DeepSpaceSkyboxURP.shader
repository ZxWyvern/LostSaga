Shader "ATrain/DeepSpaceSkyboxURP"
{
    Properties
    {
        [Header(Space Backdrop)]
        _VoidColor ("Deep Void Color", Color) = (0.004, 0.007, 0.018, 1.0)
        _HorizonGlowColor ("Galactic Band Color", Color) = (0.025, 0.065, 0.180, 1.0)
        _NebulaPrimaryColor ("Nebula Primary (Cyan)", Color) = (0.100, 0.480, 0.780, 1.0)
        _NebulaSecondaryColor ("Nebula Secondary (Violet)", Color) = (0.360, 0.130, 0.560, 1.0)
        _NebulaIntensity ("Nebula Intensity", Range(0.0, 4.0)) = 1.65
        _NebulaScale ("Nebula Scale", Range(0.5, 6.0)) = 2.0
        _NebulaContrast ("Nebula Contrast", Range(0.5, 5.0)) = 2.65
        _DustLaneStrength ("Dark Dust Lane Strength", Range(0.0, 1.0)) = 0.78
        _BandDirection ("Galactic Plane Normal", Vector) = (0.45, 0.85, 0.28, 0.0)
        _BandWidth ("Galactic Band Sharpness", Range(0.5, 6.0)) = 2.9

        [Header(Starfield)]
        _StarIntensity ("Star Brightness", Range(0.0, 8.0)) = 2.85
        _StarDensitySmall ("Small Star Grid Density", Range(20.0, 160.0)) = 94.0
        _StarDensityMedium ("Medium Star Grid Density", Range(10.0, 80.0)) = 42.0
        _StarDensityHero ("Hero Star Grid Density", Range(4.0, 40.0)) = 14.0
        _TwinkleSpeed ("Twinkle Speed", Range(0.0, 6.0)) = 1.6
        _TwinkleAmount ("Twinkle Amount", Range(0.0, 1.0)) = 0.35
        _CoolStarColor ("Cool Star Tint", Color) = (0.70, 0.90, 1.0, 1.0)
        _WarmStarColor ("Warm Star Tint", Color) = (1.0, 0.85, 0.66, 1.0)
        _DriftSpeed ("Subtle Sky Drift", Range(0.0, 0.05)) = 0.002
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            Name "DeepSpaceSkybox"

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _VoidColor;
                half4 _HorizonGlowColor;
                half4 _NebulaPrimaryColor;
                half4 _NebulaSecondaryColor;
                half4 _CoolStarColor;
                half4 _WarmStarColor;
                float4 _BandDirection;

                half _NebulaIntensity;
                float _NebulaScale;
                half _NebulaContrast;
                half _DustLaneStrength;
                float _BandWidth;

                half _StarIntensity;
                float _StarDensitySmall;
                float _StarDensityMedium;
                float _StarDensityHero;
                float _TwinkleSpeed;
                half _TwinkleAmount;
                float _DriftSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash31(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float Noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                float3 u = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(i + float3(0.0, 0.0, 0.0));
                float n100 = Hash31(i + float3(1.0, 0.0, 0.0));
                float n010 = Hash31(i + float3(0.0, 1.0, 0.0));
                float n110 = Hash31(i + float3(1.0, 1.0, 0.0));
                float n001 = Hash31(i + float3(0.0, 0.0, 1.0));
                float n101 = Hash31(i + float3(1.0, 0.0, 1.0));
                float n011 = Hash31(i + float3(0.0, 1.0, 1.0));
                float n111 = Hash31(i + float3(1.0, 1.0, 1.0));

                float nx00 = lerp(n000, n100, u.x);
                float nx10 = lerp(n010, n110, u.x);
                float nx01 = lerp(n001, n101, u.x);
                float nx11 = lerp(n011, n111, u.x);

                float nxy0 = lerp(nx00, nx10, u.y);
                float nxy1 = lerp(nx01, nx11, u.y);

                return lerp(nxy0, nxy1, u.z);
            }

            float Fbm4(float3 p)
            {
                float sum = 0.0;
                float amp = 0.5;
                float3 shift = float3(19.7, 37.3, 11.1);
                for (int i = 0; i < 4; i++)
                {
                    sum += amp * Noise3D(p);
                    p = p * 2.03 + shift;
                    amp *= 0.5;
                }
                return sum;
            }

            void CubeFaceEquiUV(float3 dir, out float2 uv, out float faceId)
            {
                float3 ad = abs(dir);
                if (ad.x >= ad.y && ad.x >= ad.z)
                {
                    uv = dir.yz / ad.x;
                    faceId = dir.x > 0.0 ? 0.0 : 1.0;
                }
                else if (ad.y >= ad.x && ad.y >= ad.z)
                {
                    uv = dir.xz / ad.y;
                    faceId = dir.y > 0.0 ? 2.0 : 3.0;
                }
                else
                {
                    uv = dir.xy / ad.z;
                    faceId = dir.z > 0.0 ? 4.0 : 5.0;
                }
                uv = atan(uv) / 0.785398163;
            }

            half3 EvaluateStarLayer(
                float2 cubeUV,
                float faceId,
                float density,
                float seedOffset,
                float threshold,
                float radiusScale,
                float hdrBoost,
                bool addCrossFlare)
            {
                float2 p = cubeUV * density + float2(faceId * 37.0 + seedOffset, faceId * 53.0 - seedOffset);
                float2 cell = floor(p);
                float2 f = frac(p);

                float3 rnd = Hash33(float3(cell, seedOffset + faceId * 13.0));
                if (rnd.x < threshold)
                {
                    return half3(0.0h, 0.0h, 0.0h);
                }

                // Keep star center strictly within [0.26, 0.74] so safe radius <= 0.25 never clips cell border
                float2 center = float2(0.26, 0.26) + rnd.yz * 0.48;
                float2 delta = f - center;
                float dist = length(delta);

                // Radial mask hits exact zero before cell edge (dist >= 0.24) -> zero square seams!
                float cellMask = 1.0 - smoothstep(0.09, 0.235, dist);
                if (cellMask <= 0.001)
                {
                    return half3(0.0h, 0.0h, 0.0h);
                }

                float radius = (0.036 + 0.078 * frac(rnd.x * 17.31)) * radiusScale;
                float core = smoothstep(radius, radius * 0.06, dist);
                float halo = exp(-dist * (14.0 / max(radiusScale, 0.2))) * 0.28 * cellMask;

                float flare = 0.0;
                if (addCrossFlare)
                {
                    float fx = exp(-abs(delta.y) * 58.0) * exp(-abs(delta.x) * 14.0);
                    float fy = exp(-abs(delta.x) * 58.0) * exp(-abs(delta.y) * 14.0);
                    flare = (fx + fy) * 0.42 * cellMask;
                }

                float phase = rnd.y * 6.2831853 + rnd.z * 3.1415926;
                half twinkle = (half)(1.0 - _TwinkleAmount + _TwinkleAmount * (0.5 + 0.5 * sin(_Time.y * _TwinkleSpeed + phase)));

                float temp = frac(rnd.z * 11.7);
                half3 tint = lerp(_CoolStarColor.rgb, _WarmStarColor.rgb, (half)smoothstep(0.42, 0.92, temp));
                if (temp < 0.28)
                {
                    tint = lerp(half3(1.0h, 1.0h, 1.0h), _CoolStarColor.rgb, 0.65h);
                }

                half energy = (half)((core + halo + flare) * hdrBoost) * twinkle;
                return tint * energy;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dirWS = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 rawDir = normalize(input.dirWS);

                float angle = _Time.y * _DriftSpeed;
                float s, c;
                sincos(angle, s, c);
                float3 dir = float3(
                    rawDir.x * c - rawDir.z * s,
                    rawDir.y,
                    rawDir.x * s + rawDir.z * c);

                float3 bandAxis = normalize(_BandDirection.xyz + float3(0.0001, 0.0001, 0.0001));
                float bandDot = dot(dir, bandAxis);
                half galacticMask = (half)exp(-pow(bandDot * _BandWidth, 2.0));

                // Sculpted domain-warped 3D nebula filaments against deep near-black space
                float3 nebPos = dir * _NebulaScale;
                float warp1 = Fbm4(nebPos + float3(1.7, -2.3, 4.1));
                float warp2 = Fbm4(nebPos * 1.55 + float3(warp1 * 1.45, -warp1 * 1.05, 2.4));
                float nebDetail = Fbm4(nebPos * 2.8 + float3(-warp2, warp1, warp2 * 0.75));

                half nebField = pow(smoothstep(0.32h, 0.85h, (half)warp2), _NebulaContrast);
                half ridge = saturate((half)(1.0 - abs(nebDetail * 2.0 - 1.0)));
                ridge = pow(ridge, 3.2h);

                float dustNoise = Fbm4(nebPos * 2.3 + float3(8.3, -4.2, 1.9));
                half dustMask = 1.0h - _DustLaneStrength * smoothstep(0.42h, 0.70h, (half)dustNoise) * galacticMask;

                half3 col = _VoidColor.rgb;
                col += _HorizonGlowColor.rgb * galacticMask * pow(saturate((half)warp1), 1.4h);
                col += _NebulaPrimaryColor.rgb * (nebField * 0.90h + ridge * 0.85h) * (0.18h + 1.05h * galacticMask) * _NebulaIntensity;
                col += _NebulaSecondaryColor.rgb * pow(smoothstep(0.38h, 0.88h, (half)nebDetail), 2.2h) * (0.20h + 0.85h * galacticMask) * _NebulaIntensity;
                col *= dustMask;

                float2 cubeUV;
                float faceId;
                CubeFaceEquiUV(dir, cubeUV, faceId);

                half galacticStarBoost = 0.65h + 0.65h * galacticMask;
                col += EvaluateStarLayer(cubeUV, faceId, _StarDensitySmall, 11.3, 0.60, 0.70, 0.95, false) * _StarIntensity * galacticStarBoost;
                col += EvaluateStarLayer(cubeUV, faceId, _StarDensityMedium, 43.7, 0.80, 0.92, 1.55, false) * _StarIntensity * galacticStarBoost;
                col += EvaluateStarLayer(cubeUV, faceId, _StarDensityHero, 97.1, 0.88, 1.08, 2.65, true) * _StarIntensity;

                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }

    Fallback Off
}

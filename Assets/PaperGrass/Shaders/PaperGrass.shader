Shader "PaperGrass/Grass"
{
    // Ported from Dylearn's Grass.gdshader (MIT). See CREDITS.md.
    Properties
    {
        [Header(Main)]
        [NoScaleOffset] _BladeTex ("Grass Sprite", 2D) = "white" {}
        _Albedo1 ("Colour 1", Color) = (0.443137, 0.635294, 0, 1)
        [Header(Patch 2)]
        _Albedo2 ("Colour 2", Color) = (0.556863, 0.678431, 0.211765, 1)
        [NoScaleOffset] _Albedo2Noise ("Noise", 2D) = "black" {}
        _Albedo2Scale ("Scale", Range(0, 1)) = 0.11
        _Albedo2Threshold ("Threshold", Range(0, 1)) = 0.537
        [Header(Patch 3)]
        _Albedo3 ("Colour 3", Color) = (0.501961, 0.654902, 0.223529, 1)
        [NoScaleOffset] _Albedo3Noise ("Noise", 2D) = "black" {}
        _Albedo3Scale ("Scale", Range(0, 0.1)) = 0.1
        _Albedo3Threshold ("Threshold", Range(0, 1)) = 0.471
        [Header(Accent 1)]
        [NoScaleOffset] _AccentTex1 ("Sprite", 2D) = "white" {}
        _AccentAlbedo1 ("Colour", Color) = (0.603922, 0.717647, 0, 1)
        _AccentHeight1 ("Height", Range(0, 1)) = 0.1
        _AccentScale1 ("Size", Range(0, 2)) = 1
        [Header(Accent 2)]
        [NoScaleOffset] _AccentTex2 ("Sprite", 2D) = "white" {}
        _AccentAlbedo2 ("Colour", Color) = (0.423529, 0.603922, 0, 1)
        _AccentHeight2 ("Height", Range(0, 1)) = 0.185
        _AccentScale2 ("Size", Range(0, 2)) = 1
        [Header(Animation)]
        _Framerate ("Frames Per Second", Float) = 5
        [Toggle] _Quantised ("Stepped Frame Rate", Float) = 1
        _WorldSwayAngle ("Wind Sway Angle", Range(0, 180)) = 60
        _FakePerspective ("Fake Perspective", Range(-0.15, 0.6)) = 0.3
        [NoScaleOffset] _WindNoise ("Wind Noise", 2D) = "gray" {}
        _WindThreshold ("Wind Threshold", Range(-1, 1)) = 0.365
        _WindScale ("Wind Scale", Range(0, 0.1)) = 0.071
        _WindSpeed ("Wind Speed", Range(0, 0.2)) = 0.025
        _WindDirection ("Wind Direction (x, -z)", Vector) = (0, 1, 0, 0)
        _WindDivergeAngle ("Wind Diverge Angle", Range(0, 45)) = 10
        _ViewSwaySpeed ("Idle Sway Speed", Range(0, 5)) = 0.1
        _ViewSwayAngle ("Idle Sway Angle", Range(0, 45)) = 10
        [Header(Characters)]
        _DisplaceAngleZ ("Push Angle Sideways", Range(0, 360)) = 60
        _DisplaceAngleX ("Push Angle Forward", Range(0, 360)) = 62.7
        _RadiusExponent ("Radius Exponent", Range(0, 10)) = 0.9
        [Header(Lighting)]
        [IntRange] _Cuts ("Toon Cuts", Range(1, 8)) = 3
        _Wrap ("Wrap", Range(-2, 2)) = 0
        _Steepness ("Steepness", Range(1, 8)) = 1
        _GradientSize ("Toon Gradient", Range(0, 1)) = 0.255
        [Toggle] _CloudSpeckle ("Speckled Cloud Shadows (as in Godot)", Float) = 1
        [PerRendererData] _Grow ("Grow (0 = gone, 1 = grown)", Float) = 1
        [PerRendererData] _FieldHalfSize ("Field Half Size", Vector) = (0, 0, 0, 0)
        [PerRendererData] _EdgeFade ("Edge Fade (-x, +x, -z, +z)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }

        Pass
        {
            Name "Grass"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "GrassCommon.hlsl"

            #define MAX_CHARACTERS 64

            TEXTURE2D(_BladeTex);
            TEXTURE2D(_AccentTex1);
            TEXTURE2D(_AccentTex2);
            TEXTURE2D(_Albedo2Noise);
            TEXTURE2D(_Albedo3Noise);
            TEXTURE2D(_WindNoise);

            CBUFFER_START(UnityPerMaterial)
            float4 _BladeTex_TexelSize;
            half4 _Albedo1, _Albedo2, _Albedo3, _AccentAlbedo1, _AccentAlbedo2;
            float4 _WindDirection, _FieldHalfSize, _EdgeFade;
            float _Albedo2Scale, _Albedo2Threshold, _Albedo3Scale, _Albedo3Threshold;
            float _AccentHeight1, _AccentScale1;
            float _AccentHeight2, _AccentScale2;
            float _Framerate, _Quantised, _WorldSwayAngle, _FakePerspective;
            float _WindThreshold, _WindScale, _WindSpeed, _WindDivergeAngle;
            float _ViewSwaySpeed, _ViewSwayAngle;
            float _DisplaceAngleZ, _DisplaceAngleX, _RadiusExponent;
            float _Cuts, _Wrap, _Steepness, _GradientSize, _CloudSpeckle, _Grow;
            CBUFFER_END

            // xyz = world position, w = radius.
            float4 _GrassCharacters[MAX_CHARACTERS];
            int _GrassCharacterCount;

            struct Attributes
            {
                float3 origin : POSITION;    // Where the blade stands.
                float2 corner : TEXCOORD0;   // Quad corner in metres.
                float3 uvId : TEXCOORD1;     // Sprite uv (v = 0 at the top, like Godot); z = accent kind + blade random.
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                nointerpolation float3 origin : TEXCOORD1;
                nointerpolation float4 blade : TEXCOORD2; // Wind, forward push, accent kind, blade random.
                nointerpolation float opacity : TEXCOORD3;
            };

            float LocationSeed(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453123); }

            // Same layout as the original; mul(vector, matrix) here equals matrix * vector in the Godot shader.
            float3x3 RotateAroundAxis(float3 axis, float angle)
            {
                axis = normalize(axis);
                float s, c;
                sincos(angle, s, c);
                float oc = 1.0 - c;
                return float3x3(
                    oc * axis.x * axis.x + c, oc * axis.x * axis.y - axis.z * s, oc * axis.z * axis.x + axis.y * s,
                    oc * axis.x * axis.y + axis.z * s, oc * axis.y * axis.y + c, oc * axis.y * axis.z - axis.x * s,
                    oc * axis.z * axis.x - axis.y * s, oc * axis.y * axis.z + axis.x * s, oc * axis.z * axis.z + c);
            }

            float2 GetCharacterPush(float3 origin, float3 cameraBack)
            {
                float2 push = 0.0;
                float2 forwardAxis = normalize(cameraBack.xz);
                float2 sideAxis = normalize(float2(cameraBack.z, -cameraBack.x));
                for (int i = 0; i < _GrassCharacterCount; i++)
                {
                    float3 toGrass = origin - ToGodot(_GrassCharacters[i].xyz);
                    float closeness = 1.0 - length(toGrass) / max(_GrassCharacters[i].w, 0.0001);
                    if (closeness > 0.0)
                    {
                        float strength = saturate(pow(abs(closeness), _RadiusExponent));
                        float2 direction = toGrass.xz / max(length(toGrass.xz), 0.0001);
                        push += strength * float2(dot(sideAxis, direction), dot(forwardAxis, direction));
                    }
                }

                return clamp(push, -1.0, 1.0);
            }

            Varyings Vert(Attributes input)
            {
                float3 v = float3(input.corner, 0.0);
                float accent = floor(input.uvId.z);
                if (accent == 1.0)
                {
                    v.y += _AccentHeight1;
                    v *= _AccentScale1;
                }
                else if (accent == 2.0)
                {
                    v.y += _AccentHeight2;
                    v *= _AccentScale2;
                }

                float3 originWS = TransformObjectToWorld(input.origin);
                float3 origin = ToGodot(originWS);
                v.y *= GetPatchGrowth(SAMPLE_NOISE(_Albedo2Noise, origin.xz * _Albedo2Scale), _Grow) * max(1.0, _Grow);

                // Towards the border of the field blades get rarer, shorter and more see-through.
                float edgeNoise = SAMPLE_NOISE(_Albedo3Noise, origin.xz * _Albedo3Scale * 3.0);
                float coverage = GetEdgeCoverage(input.origin.xz, _FieldHalfSize.xy, _EdgeFade, edgeNoise);
                v *= coverage > frac(input.uvId.z) * 0.9 ? 1.0 : 0.0;
                v.y *= lerp(0.45, 1.0, coverage);

                float3 right = ToGodot(UNITY_MATRIX_I_V._m00_m10_m20);
                float3 up = ToGodot(UNITY_MATRIX_I_V._m01_m11_m21);
                float3 back = ToGodot(UNITY_MATRIX_I_V._m02_m12_m22);

                // Every blade updates at the same low rate but at its own moment.
                float seed = 10.0 * LocationSeed(origin.xy);
                float time = _GrassTime;
                if (_Quantised > 0.5)
                {
                    time = floor((time + fmod(seed, 1.0 / _Framerate)) * _Framerate + 0.5) / _Framerate;
                }

                float2 windDir = _WindDirection.xy;
                float2 scroll1 = time * _WindSpeed * normalize(RotateVec2(windDir, _WindDivergeAngle));
                float2 scroll2 = time * _WindSpeed * normalize(RotateVec2(windDir, -_WindDivergeAngle));
                float wind1 = SAMPLE_NOISE(_WindNoise, origin.xz * _WindScale + scroll1);
                float wind2 = SAMPLE_NOISE(_WindNoise, origin.xz * (_WindScale * 0.8) + scroll2 * 0.89 * PI / 3.0);
                float wind = (saturate(wind1 * wind2 + _WindThreshold) - 0.5) * 2.0;

                float3 windAxis = float3(windDir.y, 0.0, -windDir.x);
                windAxis = float3(dot(windAxis, right), dot(windAxis, up), dot(windAxis, back));
                float idleSway = sin((time + seed) * _ViewSwaySpeed * 2.0 * PI) * radians(_ViewSwayAngle);
                float2 push = GetCharacterPush(origin, back);

                v = mul(v, RotateAroundAxis(float3(0, 0, 1), idleSway));
                v = mul(v, RotateAroundAxis(float3(1, 0, 0), push.y * radians(_DisplaceAngleX)));
                v = mul(v, RotateAroundAxis(float3(0, 0, 1), push.x * radians(_DisplaceAngleZ)));
                v = mul(v, RotateAroundAxis(windAxis, wind * radians(_WorldSwayAngle)));

                Varyings output;
                output.positionCS = TransformWorldToHClip(ToGodot(origin + right * v.x + up * v.y + back * v.z));
                output.uv = input.uvId.xy;
                output.origin = originWS;
                output.opacity = smoothstep(0.0, 0.7, coverage);
                output.blade = float4(wind * _FakePerspective * dot(back.xz, windDir), push.y, accent, frac(input.uvId.z));
                return output;
            }

            float SpriteAlpha(float2 uv, float accent)
            {
                if (any(uv < 0.0) || any(uv > 1.0)) return 0.0;
                uv.y = 1.0 - uv.y;
                if (accent > 1.5) return SAMPLE_TEXTURE2D_LOD(_AccentTex2, sampler_PointClamp, uv, 0).a;
                if (accent > 0.5) return SAMPLE_TEXTURE2D_LOD(_AccentTex1, sampler_PointClamp, uv, 0).a;
                return SAMPLE_TEXTURE2D_LOD(_BladeTex, sampler_PointClamp, uv, 0).a;
            }

            // In Godot, pixels right next to a cut-out edge read the clouds from the blurriest mip level, because the
            // discarded neighbours break the texture derivatives. It gives cloud shadows their speckle, so keep it.
            bool TouchesCutOut(float2 pixel, float2 uv, float accent)
            {
                float2 side = frac(floor(pixel) * 0.5) < 0.25 ? 1.0 : -1.0;
                float2 dx = side.x * ddx(uv);
                float2 dy = side.y * ddy(uv);
                return min(SpriteAlpha(uv + dx, accent), min(SpriteAlpha(uv + dy, accent), SpriteAlpha(uv + dx + dy, accent))) < 0.999;
            }

            // 1, 2 or 3: which colour of grass grows here.
            float GetColourLayer(float2 ground)
            {
                float layer = 1.0;
                if (SAMPLE_NOISE(_Albedo2Noise, ground * _Albedo2Scale) > _Albedo2Threshold) layer = 2.0;
                if (SAMPLE_NOISE(_Albedo3Noise, ground * _Albedo3Scale) > _Albedo3Threshold) layer = 3.0;
                return layer;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float accent = input.blade.z;
                float2 uv = input.uv;
                // Leaning towards or away from the camera widens or narrows the top of the blade.
                uv.x -= 0.5;
                uv.x *= (1.0 - uv.y) * input.blade.x + 1.0;
                uv.x *= (1.0 - uv.y) * -input.blade.y + 1.0;
                uv.x = saturate(uv.x + 0.5);

                float shape = SpriteAlpha(uv, accent);
                float2 texel = _BladeTex_TexelSize.xy * 1.5;
                float left = SpriteAlpha(uv - float2(texel.x, 0), accent);
                float right = SpriteAlpha(uv + float2(texel.x, 0), accent);
                float above = SpriteAlpha(uv - float2(0, texel.y), accent);
                float below = SpriteAlpha(uv + float2(0, texel.y), accent);

                // Accent plants get a white paper border, like a sticker cut out with scissors.
                float sticker = accent > 0.5 && _PaperAmount > 0.5
                    ? step(0.99, max(max(left, right), max(above, below))) * step(shape, 0.99) : 0.0;
                bool speckled = _CloudSpeckle > 0.5 && TouchesCutOut(input.positionCS.xy, uv, accent);
                clip(max(shape, sticker) - 0.999);

                float2 ground = ToGodot(input.origin).xz;
                float layer = GetColourLayer(ground);
                float3 albedo = layer > 2.5 ? _Albedo3.rgb : layer > 1.5 ? _Albedo2.rgb : _Albedo1.rgb;
                if (accent > 1.5) albedo = _AccentAlbedo2.rgb;
                else if (accent > 0.5) albedo = _AccentAlbedo1.rgb;

                // The original instances lie flat, so blades are lit like the ground and shadowed at their root.
                float amount = GetDiffuseAmount(float3(0, 1, 0), input.origin, _Wrap, _Steepness, speckled);
                float3 color = GodotLitColor(albedo, HybridToonStep(amount, _Cuts, _GradientSize));

                if (_PaperAmount > 0.0)
                {
                    float height = 1.0 - input.uv.y;
                    float random = input.blade.w;
                    float cutEdge = saturate(1.0 - min(above, min(left, right))) * smoothstep(0.35, 0.6, height);

                    // Every colour patch is its own sheet of paper: its far rim shows the white cut edge and
                    // drops a small shadow on the sheet behind it.
                    float2 away = -normalize(ToGodot(UNITY_MATRIX_I_V._m02_m12_m22).xz) * _PaperSheetGap;
                    float isRim = GetColourLayer(ground + away) != layer ? 1.0 : 0.0;
                    float isShaded = GetColourLayer(ground - away * 1.5) != layer ? 1.0 : 0.0;
                    float3 paperWhite = GodotLitColor(_PaperColor.rgb, saturate(amount + 0.35));

                    float3 paper = color * (1.0 + (random - 0.5) * 0.12);
                    paper *= 1.0 + (uv.x < 0.5 ? 1.0 : -1.0) * _PaperFold;
                    paper *= lerp(1.0 - _PaperLayerShade * 0.5, 1.0, smoothstep(0.35, 0.85, height));
                    paper *= 1.0 + PaperGrainNoise(input.uv * float2(24, 36) + random * 97.0) * _PaperGrain;
                    paper *= 1.0 - isShaded * (1.0 - isRim) * _PaperLayerShade;
                    paper = lerp(paper, paper * 1.25, cutEdge * (1.0 - isRim));
                    paper = lerp(paper, paperWhite, (1.0 - above) * smoothstep(0.45, 0.6, height) * isRim * _PaperCutEdge);
                    paper = lerp(paper, paperWhite, sticker);
                    color = lerp(color, paper, _PaperAmount);
                }

                return half4(color, input.opacity);
            }
            ENDHLSL
        }
    }
}

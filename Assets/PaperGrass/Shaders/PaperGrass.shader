Shader "PaperGrass/Grass"
{
    // Ported from Dylearn's Grass.gdshader (MIT). See CREDITS.md.
    Properties
    {
        [Header(Main)]
        [NoScaleOffset] _BladeTex ("Grass Sprite", 2D) = "white" {}
        [NoScaleOffset] _BladeCutTex ("Paper Cut-out", 2D) = "black" {}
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
        [NoScaleOffset] _AccentCutTex1 ("Paper Cut-out", 2D) = "black" {}
        _AccentAlbedo1 ("Colour", Color) = (0.603922, 0.717647, 0, 1)
        _AccentHeight1 ("Height", Range(0, 1)) = 0.1
        _AccentScale1 ("Size", Range(0, 2)) = 1
        [Header(Accent 2)]
        [NoScaleOffset] _AccentTex2 ("Sprite", 2D) = "white" {}
        [NoScaleOffset] _AccentCutTex2 ("Paper Cut-out", 2D) = "black" {}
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
            TEXTURE2D(_BladeCutTex);
            TEXTURE2D(_AccentCutTex1);
            TEXTURE2D(_AccentCutTex2);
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
                nointerpolation float3 paper : TEXCOORD3; // Opacity, light amount, rim of a colour patch.
                nointerpolation float3 color : TEXCOORD4;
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

            // 1, 2 or 3: which colour of grass grows here.
            float GetColourLayer(float2 ground)
            {
                float layer = 1.0;
                if (SAMPLE_NOISE(_Albedo2Noise, ground * _Albedo2Scale) > _Albedo2Threshold) layer = 2.0;
                if (SAMPLE_NOISE(_Albedo3Noise, ground * _Albedo3Scale) > _Albedo3Threshold) layer = 3.0;
                return layer;
            }

            float3 GetAlbedo(float layer, float accent)
            {
                if (accent > 1.5) return _AccentAlbedo2.rgb;
                if (accent > 0.5) return _AccentAlbedo1.rgb;
                return layer > 2.5 ? _Albedo3.rgb : layer > 1.5 ? _Albedo2.rgb : _Albedo1.rgb;
            }

            // Everything about a paper blade that is the same for all its pixels, so it only runs per vertex.
            void ShadePaperBlade(float3 originWS, float accent, float random, out float3 color, out float amount, out float isRim)
            {
                float2 ground = ToGodot(originWS).xz;
                float layer = GetColourLayer(ground);
                // The original instances lie flat, so blades are lit like the ground and shadowed at their root.
                amount = GetDiffuseAmount(float3(0, 1, 0), originWS, _Wrap, _Steepness, false);
                color = ToCraftPaper(GodotLitColor(GetAlbedo(layer, accent), HybridToonStep(amount, _Cuts, _GradientSize)));

                // Every blade is cut from a slightly different sheet, some warmer and some cooler.
                float tone = frac(random * 7.31) - 0.5;
                color *= 1.0 + (random - 0.5) * 0.3;
                color *= 1.0 + tone * float3(0.22, 0.0, -0.1);

                // Every colour patch is its own layer: a lighter far rim and a shadow on the layer behind it.
                float2 away = -normalize(ToGodot(UNITY_MATRIX_I_V._m02_m12_m22).xz) * _PaperSheetGap;
                isRim = GetColourLayer(ground + away) != layer ? 1.0 : 0.0;
                float isShaded = GetColourLayer(ground - away * 1.5) != layer ? 1.0 : 0.0;
                color *= 1.0 - isShaded * (1.0 - isRim) * _PaperLayerShade;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                float3 originWS = TransformObjectToWorld(input.origin);
                float3 origin = ToGodot(originWS);

                // Blades off screen or missing near the border collapse to nothing before any expensive work.
                float4 rootCS = TransformWorldToHClip(originWS);
                float2 margin = abs(float2(UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m11));
                float edgeNoise = SAMPLE_NOISE(_Albedo3Noise, origin.xz * _Albedo3Scale * 3.0);
                float coverage = GetEdgeCoverage(input.origin.xz, _FieldHalfSize.xy, _EdgeFade, edgeNoise);
                if (any(abs(rootCS.xy) > rootCS.w + margin) || coverage <= frac(input.uvId.z) * 0.9)
                {
                    return output;
                }

                // While a page turns, blades fold into the lifting sheet or duck under the one coming down.
                float standing = 1.0;
                if (IsPageTurning())
                {
                    standing = IsOnLiftingPage(TransformObjectToWorld(float3(0, 0, 0)).z - _PageHinge.x)
                        ? 1.0 - _PageTurn.z
                        : saturate((GetPageCeiling(originWS) - originWS.y - 0.05) / 0.5);
                    if (standing <= 0.01)
                    {
                        return output;
                    }
                }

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

                v.y *= GetPatchGrowth(SAMPLE_NOISE(_Albedo2Noise, origin.xz * _Albedo2Scale), _Grow) * max(1.0, _Grow);

                // Towards the border of the field blades get rarer, shorter and more see-through.
                v.y *= lerp(0.45, 1.0, coverage) * standing;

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

                output.positionCS = TransformWorldToHClip(ToGodot(origin + right * v.x + up * v.y + back * v.z));
                output.uv = input.uvId.xy;
                output.origin = originWS;
                output.paper.x = smoothstep(0.0, 0.5, coverage);
                output.blade = float4(wind * _FakePerspective * dot(back.xz, windDir), push.y, accent, frac(input.uvId.z));
                if (_PaperAmount >= 0.5)
                {
                    ShadePaperBlade(originWS, accent, output.blade.w, output.color, output.paper.y, output.paper.z);
                }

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

            // The sprite as if cut out with scissors. x = side of the leaf's fold (-1 to 1), y = shape, 0 to 1 across the outline.
            float2 CutShape(float2 uv, float accent)
            {
                if (any(uv < 0.0) || any(uv > 1.0)) return 0.0;
                uv.y = 1.0 - uv.y;
                float2 cut;
                if (accent > 1.5) cut = SAMPLE_TEXTURE2D_LOD(_AccentCutTex2, sampler_LinearClamp, uv, 0).rg;
                else if (accent > 0.5) cut = SAMPLE_TEXTURE2D_LOD(_AccentCutTex1, sampler_LinearClamp, uv, 0).rg;
                else cut = SAMPLE_TEXTURE2D_LOD(_BladeCutTex, sampler_LinearClamp, uv, 0).rg;
                return float2(cut.x * 2.0 - 1.0, cut.y);
            }

            // The Godot look, unchanged.
            half4 OriginalBlade(Varyings input, float2 uv)
            {
                float accent = input.blade.z;
                bool speckled = _CloudSpeckle > 0.5 && TouchesCutOut(input.positionCS.xy, uv, accent);
                clip(SpriteAlpha(uv, accent) - 0.999);

                float3 albedo = GetAlbedo(GetColourLayer(ToGodot(input.origin).xz), accent);
                // The original instances lie flat, so blades are lit like the ground and shadowed at their root.
                float amount = GetDiffuseAmount(float3(0, 1, 0), input.origin, _Wrap, _Steepness, speckled);
                return half4(GodotLitColor(albedo, HybridToonStep(amount, _Cuts, _GradientSize)), input.paper.x);
            }

            half4 PaperBlade(Varyings input, float2 uv)
            {
                float accent = input.blade.z;
                float random = input.blade.w;
                float height = 1.0 - input.uv.y;
                float2 cutOut = CutShape(uv, accent);
                float shape = cutOut.y;
                float border = accent > 0.5 ? 0.22 : 0.45; // Accent plants keep a margin of cream paper, like a sticker.
                float smoothing = max(fwidth(shape), 0.001);
                float inside = smoothstep(border - smoothing * 0.5, border + smoothing * 0.5, shape);
                // The sheet floats a little above the ones behind it and drops a soft shadow on them.
                float shadow = smoothstep(0.2, 0.8, CutShape(uv + float2(-0.05, -0.045), accent).y) * smoothstep(0.35, 0.6, height) * _PaperShadow;
                float total = inside + shadow * (1.0 - inside);
                float alpha = total * input.paper.x;
                clip(alpha - 0.02);

                float amount = input.paper.y;
                float isRim = input.paper.z;
                float3 color = input.color;
                color *= 1.0 - cutOut.x * _PaperFold;
                color *= lerp(1.0 - _PaperLayerShade, 1.0, smoothstep(0.4, 0.9, height));
                color *= 1.0 + PaperGrainNoise(input.uv * float2(24, 36) + random * 97.0) * _PaperGrain;

                // Freshly cut paper shows its pale core along the outline.
                float3 paperWhite = GodotLitColor(_PaperColor.rgb, saturate(amount + 0.35));
                float cut = (1.0 - smoothstep(border, border + 0.2, shape)) * smoothstep(0.45, 0.65, height);
                color = lerp(color, color * 1.35 + paperWhite * 0.06, cut * _PaperCutEdge * (1.0 + isRim));
                if (accent > 0.5) color = lerp(paperWhite, color, smoothstep(0.4, 0.4 + max(smoothing, 0.05), shape));
                // Half see-through dark green would look grey on white paper.
                color *= lerp(1.6, 1.0, input.paper.x);
                color = lerp(float3(0.004, 0.012, 0.004), color, inside / max(total, 0.001));
                return half4(color, alpha);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                // Leaning towards or away from the camera widens or narrows the top of the blade.
                uv.x -= 0.5;
                uv.x *= (1.0 - uv.y) * input.blade.x + 1.0;
                uv.x *= (1.0 - uv.y) * -input.blade.y + 1.0;
                uv.x = saturate(uv.x + 0.5);

                if (_PaperAmount < 0.5) return OriginalBlade(input, uv);
                return PaperBlade(input, uv);
            }
            ENDHLSL
        }
    }
}

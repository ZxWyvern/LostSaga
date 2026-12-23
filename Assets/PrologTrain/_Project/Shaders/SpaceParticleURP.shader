Shader "ATrain/SpaceParticleURP"
{
    Properties
    {
        [HDR] _TintColor ("Tint Color", Color) = (0.75, 0.90, 1.0, 1.0)
        _CoreSharpness ("Core Sharpness", Range(1.0, 8.0)) = 3.2
        _CoreBoost ("Core HDR Boost", Range(0.5, 6.0)) = 2.0
        _NearFadeStart ("Near Fade Start (m)", Range(0.0, 10.0)) = 1.5
        _NearFadeEnd ("Near Fade End (m)", Range(0.5, 20.0)) = 4.5
        _FarFadeStart ("Far Fade Start (m)", Range(50.0, 400.0)) = 180.0
        _FarFadeEnd ("Far Fade End (m)", Range(80.0, 600.0)) = 320.0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha One
        Cull Off
        ZWrite Off

        Pass
        {
            Name "SpaceParticleAdditive"

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TintColor;
                half _CoreSharpness;
                half _CoreBoost;
                float _NearFadeStart;
                float _NearFadeEnd;
                float _FarFadeStart;
                float _FarFadeEnd;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float camDist : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.uv = input.uv;
                output.color = input.color;
                output.camDist = distance(_WorldSpaceCameraPos, posInputs.positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 centered = input.uv * 2.0 - 1.0;
                half r2 = (half)dot(centered, centered);
                if (r2 >= 1.0h)
                {
                    discard;
                }

                half radial = saturate(1.0h - sqrt(r2));
                half glow = pow(radial, _CoreSharpness);
                half hotCore = pow(radial, _CoreSharpness * 2.4h) * _CoreBoost;

                half nearFade = (half)smoothstep(_NearFadeStart, max(_NearFadeEnd, _NearFadeStart + 0.1), input.camDist);
                half farFade = (half)(1.0 - smoothstep(_FarFadeStart, max(_FarFadeEnd, _FarFadeStart + 1.0), input.camDist));
                half alpha = saturate((glow + hotCore * 0.35h) * input.color.a * _TintColor.a * nearFade * farFade);

                half3 rgb = input.color.rgb * _TintColor.rgb * (glow + hotCore);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }

    Fallback Off
}

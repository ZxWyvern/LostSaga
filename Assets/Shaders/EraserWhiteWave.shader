Shader "LostInFolds/EraserWhiteWave"
{
    Properties
    {
        _BaseColor("Eraser Paper Color", Color) = (0.957, 0.922, 0.867, 1)
        _EdgeColor("Warning Edge Color", Color) = (0.753, 0.224, 0.169, 1)
        _WaveProgress("Wave Progress", Range(0, 1)) = 0.0
        _EdgeSoftness("Edge Softness", Range(0.01, 0.4)) = 0.12
        _EdgeThickness("Warning Edge Width", Range(0.0, 0.2)) = 0.05
        _WaveDirection("Wave Direction (0=X, 1=Y)", Float) = 0.0
        _PulseSpeed("Pulse Speed", Float) = 6.0
        [Toggle] _DisableFlash("Disable White Flash", Float) = 0.0
        _Opacity("Max Opacity", Range(0, 1)) = 0.92
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+10"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "EraserWave"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EdgeColor;
                half _WaveProgress;
                half _EdgeSoftness;
                half _EdgeThickness;
                half _WaveDirection;
                half _PulseSpeed;
                half _DisableFlash;
                half _Opacity;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half coord = _WaveDirection > 0.5 ? input.uv.y : input.uv.x;
                half edgeStart = _WaveProgress - _EdgeSoftness;
                half wipeMask = 1.0 - smoothstep(edgeStart, _WaveProgress, coord);

                // Narrow band at the advancing front for clear spatial readability.
                half distToFront = abs(coord - _WaveProgress);
                half edgeBand = 1.0 - smoothstep(0.0, max(_EdgeThickness, 0.001), distToFront);

                // Accessibility: disable strobing/pulse when _DisableFlash is enabled.
                half pulse = 1.0;
                if (_DisableFlash < 0.5)
                {
                    pulse = 0.65 + 0.35 * sin(_Time.y * _PulseSpeed);
                }

                half3 color = lerp(_BaseColor.rgb, _EdgeColor.rgb, saturate(edgeBand * pulse));
                half alpha = saturate((wipeMask + edgeBand * 0.45) * _Opacity);

                // Ensure completely hidden when progress is zero.
                alpha *= step(0.001, _WaveProgress);

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}

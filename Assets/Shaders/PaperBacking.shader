Shader "LostInFolds/PaperBacking"
{
    // Flat paper silhouette standing behind a character. Drawn after the character and masked by stencil,
    // so it only shows around the body no matter how the limbs reach through its plane.
    Properties
    {
        [MainColor] _BaseColor("Paper Color", Color) = (1, 0.985, 0.955, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }

        Pass
        {
            Name "Backing"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            Stencil { Ref 1 Comp NotEqual Pass Replace }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float fogCoord : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.fogCoord = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(MixFog(_BaseColor.rgb, input.fogCoord), 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}

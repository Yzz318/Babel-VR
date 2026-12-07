Shader "Babel/Art/Paper Water"
{
    Properties
    {
        [MainColor] _BaseColor("Water Pigment", Color) = (0.05, 0.24, 0.25, 1)
        _FoamColor("Printed Ripple Pigment", Color) = (0.27, 0.54, 0.49, 1)
        [MainTexture] _BaseMap("Pigment and Ripples", 2D) = "white" {}
        _Vertical("Waterfall", Float) = 0
        _FlowSpeed("Flow Speed", Float) = 0.18
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _FoamColor;
                half _Vertical, _FlowSpeed;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(positionWS);
                // The falling sheet turns the printed ripples into vertical strokes.
                float2 fallUV = float2(input.uv.y * 0.65, input.uv.x);
                output.uv = lerp(positionWS.xz, fallUV, _Vertical);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                uv += lerp(float2(0.32, -0.18), float2(1, 0), _Vertical) * (_Time.y * _FlowSpeed);
                half2 pigment = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rg;
                half3 water = lerp(_BaseColor.rgb, _FoamColor.rgb, pigment.g * 0.66h);
                return half4(water * lerp(0.57h, 1.13h, pigment.r), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

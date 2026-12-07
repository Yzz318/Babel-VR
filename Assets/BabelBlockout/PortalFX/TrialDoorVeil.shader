Shader "BabelBlockout/Trial Door Veil"
{
    Properties
    {
        [HDR] _Color("Portal cyan", Color) = (.08, 1.2, 1.8, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 p = input.uv * 2 - 1;
                // Straight jambs with a rounded arch, fitting the existing narrow doorway.
                float boundary = p.y > .25 ? length(float2(p.x, (p.y-.25)/.75)) : abs(p.x);
                clip(1-boundary);
                float edge = pow(saturate(boundary), 7);
                float flow = .5+.5*sin(p.y*21+sin(p.x*7+_Time.y)*2-_Time.y*2.3);
                float wisps = pow(flow, 5)*(.5+.5*sin(p.x*13+_Time.y*1.5));
                float alpha = (.045 + edge*.25 + wisps*.11)*smoothstep(-1,-.9,p.y);
                return half4(_Color.rgb*(.8+edge+wisps*.5), alpha);
            }
            ENDHLSL
        }
    }
}

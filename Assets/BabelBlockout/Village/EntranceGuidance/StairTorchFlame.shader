Shader "Babel/Stair Torch Flame"
{
    Properties
    {
        _Color("Warm fire", Color) = (2.4, 0.85, 0.12, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes
            {
                float3 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float height : TEXCOORD0;
                float phase : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
            CBUFFER_END
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 origin = TransformObjectToWorld(float3(0,0,0));
                float phase = origin.x * 1.7 + origin.z * 2.3;
                float h = saturate(v.positionOS.y);
                float3 p = v.positionOS;
                p.x += sin(_Time.y * 3.7 + h * 4 + phase) * h * h * .12;
                p.z += sin(_Time.y * 2.9 + h * 5 + phase) * h * h * .075;
                p.y *= 1 + sin(_Time.y * 4.2 + phase) * .055 * h;
                o.positionCS = TransformObjectToHClip(p);
                o.height = h;
                o.phase = phase;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 color = lerp(half3(2.9,1.9,.55), _Color.rgb, smoothstep(.08,.7,i.height));
                color = lerp(color,half3(1.5,.22,.025),smoothstep(.7,1,i.height));
                return half4(color * (1 + .045 * sin(_Time.y * 4.2 + i.phase)),1);
            }
            ENDHLSL
        }
    }
}

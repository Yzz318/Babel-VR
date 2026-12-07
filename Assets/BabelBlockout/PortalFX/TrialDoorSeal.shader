Shader "BabelBlockout/Trial Door Seal"
{
    Properties
    {
        _BaseColor("Lapis stone", Color) = (.025,.052,.10,1)
        _RuneColor("Sleeping bronze inscription", Color) = (.19,.12,.045,1)
        _Wake("Awakening", Range(0,1)) = 0
        _Dissolve("Dissolve", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RuneColor;
                float _Wake;
                float _Dissolve;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS:SV_POSITION; float3 normalWS:TEXCOORD1; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }
            float Hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            half4 Frag(Varyings input):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 p = input.uv*2-1;
                float boundary = p.y > .25 ? length(float2(p.x,(p.y-.25)/.75)) : abs(p.x);
                clip(1-boundary);
                float grain = Hash(floor(input.uv*float2(135,200)));
                float erosion = grain*.55 + input.uv.y*.45;
                clip(1-_Dissolve-erosion);
                float2 q = float2(p.x,p.y*1.46);
                float radius = length(q);
                float ring = 1-smoothstep(.014,.025,abs(radius-.46));
                float diamond = 1-smoothstep(.014,.025,abs(abs(q.x)+abs(q.y)-.30));
                float angle = atan2(q.y,q.x);
                float spokes = (1-smoothstep(.025,.065,abs(sin(angle*3)))) *
                    smoothstep(.40,.44,radius)*(1-smoothstep(.62,.67,radius));
                float rune = saturate(ring+diamond+spokes);
                float border = (1-smoothstep(.008,.023,abs(boundary-.90)))*smoothstep(-.99,-.85,p.y);
                float band = smoothstep(.96,.99,abs(sin(p.y*14)))*.11;
                Light light = GetMainLight();
                float3 n = normalize(input.normalWS);
                half3 illumination = max(SampleSH(n),half3(.25,.25,.28)) + light.color*abs(dot(n,light.direction))*.5;
                half3 stone = _BaseColor.rgb*(.78+grain*.32-band)*illumination;
                half3 inscription = lerp(_RuneColor.rgb,half3(.10,2.4,3.6),_Wake);
                half3 color = stone + inscription*(rune+border*.35);
                float edge = (1-smoothstep(0,.10,1-_Dissolve-erosion))*step(.01,_Dissolve);
                color += half3(.12,1.8,2.7)*edge;
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}

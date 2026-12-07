Shader "Babel/Starry Night Sky"
{
    Properties { _Exposure("Exposure",Float)=1 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes
            {
                float3 positionOS:POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS:SV_POSITION; float3 direction:TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            float _Exposure;
            float hash(float3 p) { return frac(sin(dot(p,float3(127.1,311.7,74.7)))*43758.5453); }
            float noise(float3 p)
            {
                float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(lerp(hash(i),hash(i+float3(1,0,0)),f.x),lerp(hash(i+float3(0,1,0)),hash(i+float3(1,1,0)),f.x),f.y),
                    lerp(lerp(hash(i+float3(0,0,1)),hash(i+float3(1,0,1)),f.x),lerp(hash(i+float3(0,1,1)),hash(i+1),f.x),f.y),f.z);
            }
            Varyings vert(Attributes v)
            {
                Varyings o=(Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS=TransformObjectToHClip(v.positionOS);o.direction=v.positionOS;return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d=normalize(i.direction);
                float elevation=saturate(d.y);
                float3 color=lerp(float3(.035,.065,.10),float3(.006,.014,.045),pow(elevation,.45));
                float2 uv=float2(atan2(d.x,d.z)/6.283185+.5,asin(clamp(d.y,-1,1))/3.141593+.5);
                float2 cells=uv*float2(480,240);
                float h=hash(float3(floor(cells),19));
                float star=(1-smoothstep(.025,.16,length(frac(cells)-.5)))*step(.996,h)*smoothstep(0,.18,d.y);
                float3 p=d*5+float3(4,1,8);
                float cloud=noise(p)*.58+noise(p*2.03)*.28+noise(p*4.11)*.14;
                float cloudMask=smoothstep(.53,.70,cloud)*smoothstep(-.1,.15,d.y);
                color=lerp(color,float3(.025,.052,.083),cloudMask*.82);
                color+=star*float3(1.1,1.2,1.35)*(1-cloudMask);
                float3 moonDir=normalize(float3(-.5,.63,.58));
                float m=distance(d,moonDir);
                color+=float3(.3,.4,.56)*exp(-m*m*350);
                color+=float3(1.3,1.45,1.6)*(1-smoothstep(.017,.018,m))*(.86+.14*noise(d*260));
                return half4(color*_Exposure,1);
            }
            ENDHLSL
        }
    }
}

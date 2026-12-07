Shader "Babel/Flowing Garden Water"
{
    Properties
    {
        _BaseColor("Water",Color)=(.025,.08,.10,.68)
        _FoamColor("Foam",Color)=(.34,.48,.53,1)
        _Vertical("Waterfall",Float)=1
        _FlowSpeed("Flow Speed",Float)=1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes
            {
                float3 positionOS:POSITION; float2 uv:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 positionWS:TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor,_FoamColor;float _Vertical,_FlowSpeed;
            CBUFFER_END
            float hash21(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),lerp(hash21(i+float2(0,1)),hash21(i+1),f.x),f.y);
            }
            Varyings vert(Attributes v)
            {
                Varyings o=(Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p=v.positionOS;
                p.z+=sin(v.uv.y*26+_Time.y*3.5)*.014*_Vertical;
                o.positionCS=TransformObjectToHClip(p);o.uv=v.uv;o.positionWS=TransformObjectToWorld(p);return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t=_Time.y*_FlowSpeed;
                float3 V=normalize(GetCameraPositionWS()-i.positionWS);
                if(_Vertical>.5)
                {
                    // Noise stretched along the fall produces thin, irregular water threads.
                    float stream=noise(float2(i.uv.x*43,i.uv.y*4.5+t*1.35))*.65+noise(float2(i.uv.x*101+7,i.uv.y*10+t*2.1))*.35;
                    float threads=.14+smoothstep(.45,.84,stream)*.43;
                    float impact=(1-smoothstep(.015,.17,i.uv.y))*(.28+noise(i.uv*float2(20,45)+t)*.35);
                    float edge=smoothstep(0,.055,i.uv.x)*smoothstep(0,.055,1-i.uv.x);
                    float3 c=lerp(_BaseColor.rgb,_FoamColor.rgb,threads+impact);
                    return half4(c,edge*clamp(_BaseColor.a+threads*.28+impact*.2,.3,.9));
                }
                float2 p=i.positionWS.xz;
                float a=dot(p,float2(.86,.51))*2.6+t*.48;
                float b=dot(p,float2(-.36,.93))*4.1-t*.34;
                float2 slope=float2(.86,.51)*cos(a)*.025+float2(-.36,.93)*cos(b)*.014;
                float3 N=normalize(float3(-slope.x,1,-slope.y));
                float fresnel=pow(1-saturate(dot(N,V)),5);
                float3 R=reflect(-V,N);
                float3 sky=lerp(float3(.012,.025,.047),float3(.10,.15,.20),saturate(.8-R.y));
                float3 c=lerp(_BaseColor.rgb,sky,.18+fresnel*.6);
                Light main=GetMainLight();float3 H=normalize(main.direction+V);
                c+=main.color*pow(saturate(dot(N,H)),220)*.8;
                #if defined(_ADDITIONAL_LIGHTS)
                uint count=GetAdditionalLightsCount();
                for(uint j=0;j<count;j++)
                {Light l=GetAdditionalLight(j,i.positionWS);float3 h=normalize(l.direction+V);c+=l.color*l.distanceAttenuation*pow(saturate(dot(N,h)),180)*.38;}
                #endif
                return half4(c,_BaseColor.a+fresnel*.12);
            }
            ENDHLSL
        }
    }
}

Shader "Babel/Village/Mystery Accents"
{
    Properties
    {
        _Grain("Paper Fibers", 2D) = "gray" {}
        _Gain("Brightness", Range(0, 3)) = 1
        _Response("Glyphs / Tower / Stair Path / Pool", Vector) = (0, 0, 0, 0)
        _Steady("Constant Brightness", Range(0, 1)) = 0
        _Breath("Pulse Amount", Range(0, .25)) = 0
        [Enum(Halo,0,Stroke,1,Mist,2,Shaft,3,Mote,4)] _Shape("Shape", Float) = 0
        [Toggle] _TrialTrail("Use Active Trial Gain", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Name "Paper light"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
            ColorMask RGB
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            CBUFFER_START(UnityPerMaterial)
                float4 _Response;
                half _Gain, _Steady, _Breath, _Shape, _TrialTrail;
            CBUFFER_END
            // Only the village's progress reader drives these values.
            float4 _BabelMysteryGains;
            float4 _BabelMysteryTrial;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 light : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 position = TransformObjectToWorld(input.positionOS);
                float4 gains = _BabelMysteryGains;
                if (!any(gains))
                    gains = float4(.24, .28, .36, 2.6); // Edit Mode preview.
                half gain = _Steady + dot(_Response, gains);
                if (_TrialTrail > .5)
                    gain *= _BabelMysteryTrial[(int)input.uv.w];

                float phase = input.uv.z;
                if (_Shape > 3.5)
                {
                    float drift = phase * 31.7 + _Time.y * (.22 + .14 * phase);
                    position += float3(sin(drift), sin(drift * 1.37), cos(drift * .84)) * float3(.32, .22, .28);
                    // Use one world-space quad for both eyes.
                    float3 right = GetViewToWorldMatrix()._m00_m10_m20;
                    float3 up = GetViewToWorldMatrix()._m01_m11_m21;
                    position += (right * input.uv.x + up * input.uv.y) * (.028 + .037 * phase);
                    gain *= smoothstep(1.1, 3.2, distance(position, GetCameraPositionWS()));
                    gain *= .72 + .28 * sin(drift * 1.11);
                }
                gain *= 1 + _Breath * sin(_Time.y * 1.2 + phase);
                output.positionCS = TransformWorldToHClip(position);
                output.uv = input.uv.xy;
                output.light = input.color.rgb * (input.color.a * _Gain * gain);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.uv;
                half mask;
                if (_Shape < .5 || _Shape > 3.5)
                {
                    mask = saturate(1 - dot(uv, uv));
                    mask *= mask;
                }
                else if (_Shape < 1.5)
                {
                    half edge = saturate(1 - abs(uv.x));
                    mask = edge * (.32h + .68h * edge);
                }
                else if (_Shape < 2.5)
                {
                    float2 drift = float2(.016, -.008) * _Time.y;
                    half fibers = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, uv * float2(.64, 1.7) + drift).r;
                    half bands = .50h + .50h * sin(uv.y * 11 + uv.x * 3 + 1.6 * fibers - _Time.y * .23);
                    float envelope = saturate(1 - dot(uv, uv));
                    mask = envelope * envelope * lerp(.32h, .76h, fibers) * bands;
                }
                else
                {
                    half edge = saturate(1 - abs(uv.x));
                    half lengthFade = smoothstep(0, .17, uv.y) * (1 - smoothstep(.18, 1, uv.y));
                    half fiber = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, uv * float2(.78, .48)).r;
                    mask = edge * edge * lengthFade * lerp(.55h, 1.15h, fiber);
                }
                return half4(input.light * mask, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

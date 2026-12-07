Shader "Babel/Village/Ritual Light"
{
    Properties
    {
        [NoScaleOffset] _Grain("Paper Fibers", 2D) = "gray" {}
        [Enum(Column,0,Inscription,1,Flame,2,Ember,3,Smoke,4,Shadow,5,Water,6)] _Shape("Shape", Float) = 0
        _Gain("Brightness", Float) = 1
        _ColumnOrigin("Column Origin", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Name "Ritual light and shadow"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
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
                float4 _ColumnOrigin;
                half _Shape, _Gain;
            CBUFFER_END

            float4 _BabelMysteryGains;
            float4 _BabelRitualStage;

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
                float4 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 position = TransformObjectToWorld(input.positionOS);
                float4 gains = _BabelMysteryGains;
                float4 stage = _BabelRitualStage;
                if (!any(gains))
                {
                    gains = float4(.24, .28, .36, 2.6);
                    stage.y = .85;
                }

                float seed = input.uv.z;
                half strength = input.color.a * _Gain;
                if (_Shape < .5)
                {
                    float awakening = saturate((gains.y - .28) / 3.47);
                    float3 scale = lerp(float3(.54, .56, .54), float3(1.65, 1.12, 1.65), awakening);
                    position = _ColumnOrigin.xyz + (position - _ColumnOrigin.xyz) * scale;
                    half flicker = sin(_Time.y * 7.1) * .12 + sin(_Time.y * 12.4) * .08;
                    strength *= gains.y * (1 + flicker / max(.58, gains.y));
                }
                else if (_Shape < 1.5)
                {
                    // Negative rings use the stair or glyph gain directly.
                    float ring = input.uv.w;
                    half lit = smoothstep(ring, ring + 1, stage.x);
                    strength *= ring < -1.5 ? gains.x : ring < -.5 ? gains.z :
                        (.025 + .975 * lit) * (.46 + .54 * gains.y);
                }
                else if (_Shape < 2.5)
                {
                    strength *= stage.y;
                }
                else if (_Shape < 3.5)
                {
                    float age = frac(seed + _Time.y * (.31 + .11 * frac(seed * 11)));
                    position.y += age * (1.25 + .95 * frac(seed * 31));
                    position.xz += .35 * age * float2(sin(seed * 51 + age * 3), cos(seed * 43 + age * 4));
                    float3 right = GetViewToWorldMatrix()._m00_m10_m20;
                    float3 up = GetViewToWorldMatrix()._m01_m11_m21;
                    float size = .019 + .031 * frac(seed * 71);
                    position += size * (right * input.uv.x + up * input.uv.y * 2.1);
                    strength *= smoothstep(0, .13, age) * (1 - smoothstep(.35, 1, age)) * stage.y;
                    strength *= smoothstep(.65, 1.5, distance(GetCameraPositionWS(), position));
                }
                else if (_Shape < 4.5)
                {
                    position.x += .16 * sin(seed * 17 + _Time.y * .5);
                    position.y += .09 * sin(seed * 9 + _Time.y * .36);
                }
                else if (_Shape > 5.5)
                {
                    strength *= gains.w;
                }
                output.positionCS = TransformWorldToHClip(position);
                output.uv = input.uv;
                output.color = half4(input.color.rgb, strength);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float x = input.uv.x;
                float y = input.uv.y;
                float seed = input.uv.z;
                half3 tint = input.color.rgb;
                half mask;
                if (_Shape < .5)
                {
                    half fibers = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, float2(x * 1.4, y * 4 - _Time.y * .31)).r;
                    half center = saturate(1 - abs(x));
                    half threads = .84 + .16 * sin(x * 16 + y * 10 - _Time.y * 2);
                    half tip = 1 - smoothstep(.31, 1, y);
                    mask = center * center * tip * threads * lerp(.61, 1.1, fibers);
                }
                else if (_Shape < 1.5)
                {
                    half edge = saturate(1 - abs(x));
                    mask = smoothstep(0, .8, edge);
                }
                else if (_Shape < 2.5)
                {
                    float t = _Time.y * 5.2 + seed * 23;
                    float sway = y * (.25 * sin(t + y * 4) + .14 * sin(t * 1.6 - y * 6));
                    float shell = .79 * pow(saturate(1 - y), .53) * (.90 + .10 * sin(y * 23 - t));
                    float distanceToTip = abs(x - sway);
                    half fibers = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, float2(x * .93, y * 1.42 - _Time.y * .52)).r;
                    mask = smoothstep(-.025, .095, shell - distanceToTip) * smoothstep(0, .10, y);
                    half core = saturate((1 - 1.4 * y) * (1 - distanceToTip * 1.8));
                    tint *= lerp(half3(1, .16, .045), half3(1.4, .94, .48), core);
                    mask *= lerp(.67, 1.15, fibers);
                }
                else if (_Shape < 3.5)
                {
                    mask = saturate(1 - abs(x) - abs(y) * .76);
                }
                else if (_Shape < 4.5)
                {
                    float2 wind = float2(y * .21, -_Time.y * .041);
                    half fibers = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, float2(x * .63 + seed, y * .85) + wind).r;
                    half curls = .57 + .43 * sin(y * 8 + x * 3.4 + fibers * 2.4 - _Time.y * .71 + seed * 8);
                    half edge = saturate(1 - x * x - y * y);
                    mask = edge * edge * lerp(.23, .85, fibers) * curls;
                }
                else if (_Shape < 5.5)
                {
                    mask = (1 - smoothstep(.22, 1, abs(x))) * (1 - smoothstep(.11, 1, y));
                    return half4(0, 0, 0, saturate(mask * input.color.a));
                }
                else
                {
                    half edge = saturate(1 - dot(input.uv.xy, input.uv.xy));
                    half ripple = .54 + .46 * sin(y * 22 + x * 4 + sin(x * 6) - _Time.y * 2.2);
                    mask = edge * smoothstep(0, .3, edge) * ripple;
                }
                return half4(tint * (input.color.a * mask), 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

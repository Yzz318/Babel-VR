Shader "Babel/Village/Mystery Sky"
{
    Properties
    {
        [NoScaleOffset] _Paper("Paper Fibers", 2D) = "white" {}
        _Exposure("Sky Brightness", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Paper);
            SAMPLER(sampler_Paper);
            CBUFFER_START(UnityPerMaterial)
                half _Exposure;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.direction = input.positionOS;
                return output;
            }

            float Mask(float distanceToEdge)
            {
                float width = max(fwidth(distanceToEdge), 0.0001);
                return 1 - smoothstep(-width, width, distanceToEdge);
            }

            float Cloud(float2 offset)
            {
                offset.x *= 0.54;
                return min(length(offset * float2(0.72, 1.65)) - 0.034,
                    min(length(offset - float2(-0.020, 0.015)) - 0.023,
                        length(offset - float2(0.017, 0.009)) - 0.024));
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 direction = normalize(input.direction);
                float azimuth = atan2(direction.x, direction.z) / TWO_PI;
                float2 sky = float2(azimuth + 0.5, direction.y);
                half3 color = lerp(half3(0.048, 0.115, 0.164), half3(0.010, 0.015, 0.055), smoothstep(-0.10, 0.84, sky.y));

                float2 stars = sky * float2(114, 71);
                float2 cell = floor(stars);
                float seed = frac(dot(cell, float2(0.7548777, 0.5698403)));
                float2 tip = abs(frac(stars) - 0.5);
                float star = Mask(tip.x + tip.y * 1.6 - lerp(0.05, 0.16, seed));
                color = lerp(color, half3(0.46, 0.57, 0.69), star * step(0.976, seed) * smoothstep(0, 0.27, sky.y));

                float columns = sky.x * 5 + 0.58;
                float row = 0.37 + 0.075 * sin(floor(columns) * 4.1);
                float2 cloudPoint = float2(frac(columns) - 0.5, sky.y - row);
                color = lerp(color, half3(0.024, 0.042, 0.092), Mask(Cloud(cloudPoint + float2(0.015, 0.009))) * 0.85);
                color = lerp(color, half3(0.077, 0.125, 0.200), Mask(Cloud(cloudPoint)));
                float2 upperCloud = float2(frac(sky.x * 4 - 0.49) - 0.5, sky.y - 0.58) * 1.4;
                color = lerp(color, half3(0.051, 0.082, 0.160), Mask(Cloud(upperCloud)));

                float3 moonDirection = normalize(float3(-0.54, 0.49, 0.84));
                float disk = distance(direction, moonDirection);
                color += half3(0.13, 0.22, 0.31) * (1 - smoothstep(0.029, 0.15, disk));
                color = lerp(color, half3(0.15, 0.23, 0.32), Mask(disk - 0.059) * 0.46);
                color = lerp(color, half3(0.35, 0.55, 0.71), Mask(disk - 0.039));
                color = lerp(color, half3(0.73, 0.86, 0.96), Mask(distance(direction, normalize(moonDirection + float3(-0.008, 0.008, 0))) - 0.035));

                half grain = SAMPLE_TEXTURE2D(_Paper, sampler_Paper, sky * float2(20, 8)).r;
                return half4(color * lerp(0.82h, 1.10h, grain) * _Exposure, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

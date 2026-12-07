Shader "Babel/Paper Hands/Teal Paper"
{
    Properties
    {
        _InkColor("Deep teal ink", Color) = (0.065, 0.29, 0.29, 1)
        _BrushColor("Dry brush teal", Color) = (0.14, 0.40, 0.355, 1)
        _PaperColor("Ivory paper edge", Color) = (0.94, 0.89, 0.76, 1)
        _BrushScale("Brush stroke density", Range(8, 70)) = 22
        _FiberStrength("Paper fiber contrast", Range(0, 0.15)) = 0.055
        _RimWidth("Paper border width", Range(0.08, 0.45)) = 0.38
        [HideInInspector] _Surface("Surface", Float) = 0
        [HideInInspector] _Smoothness("Smoothness", Float) = 0
        [HideInInspector] _Metallic("Metallic", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Back
        ZWrite On

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _InkColor;
            half4 _BrushColor;
            half4 _PaperColor;
            float _BrushScale;
            float _FiberStrength;
            float _RimWidth;
            float _Surface;
            float _Smoothness;
            float _Metallic;
        CBUFFER_END
        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            float2 uv : TEXCOORD2;
            half fog : TEXCOORD3;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };
        Varyings PaperVertex(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
            output.positionCS = position.positionCS;
            output.positionWS = position.positionWS;
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.uv = input.uv;
            output.fog = ComputeFogFactor(position.positionCS.z);
            return output;
        }
        float PaperHash(float2 p)
        {
            float3 p3 = frac(float3(p.xyx) * 0.1031);
            p3 += dot(p3, p3.yzx + 33.33);
            return frac((p3.x + p3.y) * p3.z);
        }
        float PaperNoise(float2 p)
        {
            float2 cell = floor(p);
            float2 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(PaperHash(cell), PaperHash(cell + float2(1, 0)), f.x),
                lerp(PaperHash(cell + float2(0, 1)), PaperHash(cell + 1.0), f.x), f.y);
        }
        ENDHLSL

        Pass
        {
            Name "PaperForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex PaperVertex
            #pragma fragment PaperFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            half4 PaperFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normalWS = normalize(input.normalWS);
                half3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                // Original mesh UVs keep the printed strokes attached to the animated skin.
                // Long, irregular dry-brush marks vary in length instead of repeating stripes.
                float2 uv = input.uv;
                float2 strokeUV = float2(uv.x + uv.y * 0.18, uv.y);
                float broad = PaperNoise(strokeUV * float2(_BrushScale, 5.0));
                float broken = PaperNoise(strokeUV * float2(_BrushScale * 2.7, 17.0));
                float bristles = PaperNoise(strokeUV * float2(270.0, 22.0));
                float pigment = smoothstep(0.25, 0.75, broad * 0.72 + broken * 0.28);
                half3 ink = lerp(_InkColor.rgb, _BrushColor.rgb, pigment);
                ink *= 0.96 + 0.08 * bristles;

                // Fade sub-pixel fibers at a distance rather than shimmering in stereo.
                float2 fiberUV = uv * float2(540.0, 110.0);
                float fiberFade = 1.0 - saturate(max(fwidth(fiberUV.x), fwidth(fiberUV.y)) - 0.35);
                float fibers = (PaperNoise(fiberUV) - 0.5) * fiberFade;
                ink *= 1.0 + fibers * _FiberStrength * 2.0;
                float dry = smoothstep(0.76, 0.93, broken * 0.6 + bristles * 0.4) * 0.065;
                ink = lerp(ink, _PaperColor.rgb, dry);

                // A narrow printed-paper rim follows the true 3D surface silhouette.
                // This changes color only: no outline shell, mesh flattening or camera-facing rotation.
                float facing = saturate(abs(dot(normalWS, viewWS)));
                float irregularEdge = (PaperNoise(uv * 85.0) - 0.5) * 0.025;
                float edgeAA = max(fwidth(facing) * 1.25, 0.018);
                float paperEdge = 1.0 - smoothstep(_RimWidth + irregularEdge - edgeAA,
                    _RimWidth + irregularEdge + edgeAA, facing);
                half3 albedo = lerp(ink, _PaperColor.rgb * (1.0 + fibers * _FiberStrength), paperEdge);

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(input.positionWS));
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif
                Light mainLight = GetMainLight(shadowCoord);
                half diffuse = saturate(dot(normalWS, mainLight.direction) * 0.65h + 0.35h);
                half bands = 0.54h + 0.23h * smoothstep(0.20h, 0.34h, diffuse)
                    + 0.23h * smoothstep(0.62h, 0.76h, diffuse);
                half3 ambient = max(SampleSH(normalWS), half3(0.36h, 0.36h, 0.36h));
                half3 illumination = ambient * 0.85h + mainLight.color * bands *
                    lerp(0.48h, 0.72h, mainLight.shadowAttenuation * mainLight.distanceAttenuation);
                // Matte paper has diffuse shading only; no specular or reflection probe lobe.
                half3 color = albedo * clamp(illumination, 0.57h, 1.15h);
                return half4(MixFog(color, input.fog), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex PaperShadowVertex
            #pragma fragment PaperDepthFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            Varyings PaperShadowVertex(Attributes input)
            {
                Varyings output = PaperVertex(input);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDirectionWS = normalize(_LightPosition - output.positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(output.positionWS, output.normalWS, lightDirectionWS));
                output.positionCS = ApplyShadowClamping(output.positionCS);
                return output;
            }
            half4 PaperDepthFragment(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex PaperVertex
            #pragma fragment PaperDepthFragment
            #pragma multi_compile_instancing
            half PaperDepthFragment(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex PaperVertex
            #pragma fragment PaperNormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            half4 PaperNormalsFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normalWS = normalize(input.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
                    return half4(PackFloat2To888(remappedOctNormalWS), 0);
                #else
                    return half4(normalWS, 0);
                #endif
            }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}

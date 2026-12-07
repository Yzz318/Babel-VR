Shader "Babel/Art/Combined Painted Paper"
{
    Properties
    {
        [MainTexture] _BaseMap("Pigment Mask", 2D) = "white" {}
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _XRMotionVectorsPass("XR Motion Vectors", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Painted Paper"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CombinedPaperVertex
            #pragma fragment CardstockFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/SimpleLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/SimpleLitForwardPass.hlsl"

            // Each source keeps its colors and projection scale in the combined vertices.
            // Reuse the same URP vertex lighting, GI and stereo setup as PaintedPaper.shader.
            struct CombinedAttributes
            {
                Attributes surface;
                float4 pigment : TEXCOORD4;
                float4 ink : TEXCOORD5;
                float4 projection : TEXCOORD6;
            };

            struct CombinedVaryings
            {
                Varyings surface;
                nointerpolation half3 pigment : TEXCOORD10;
                nointerpolation half3 ink : TEXCOORD11;
                nointerpolation float4 projection : TEXCOORD12;
            };

            CombinedVaryings CombinedPaperVertex(CombinedAttributes input)
            {
                CombinedVaryings output;
                output.surface = LitPassVertexSimple(input.surface);
                output.pigment = input.pigment.rgb;
                output.ink = input.ink.rgb;
                output.projection = input.projection;
                return output;
            }

            half4 CardstockFragment(CombinedVaryings combined, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                Varyings input = combined.surface;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                InputData lighting;
                InitializeInputData(input, half3(0, 0, 1), lighting);
                lighting.normalWS *= IS_FRONT_VFACE(facing, 1, -1);
                InitializeBakedGIData(input, lighting);

                float3 position = GetAbsolutePositionWS(input.positionWS);
                float3 dx = ddx(position);
                float3 dy = ddy(position);
                half3 axis = abs(lighting.normalWS);
                bool useY = axis.y >= max(axis.x, axis.z);
                bool useX = axis.x > axis.z;
                float2 uv = useY ? position.xz : (useX ? position.zy : position.xy);
                float2 uvDx = useY ? dx.xz : (useX ? dx.zy : dx.xy);
                float2 uvDy = useY ? dy.xz : (useX ? dy.zy : dy.xy);
                half2 mask = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap,
                    uv * combined.projection.xy + combined.projection.zw,
                    uvDx * combined.projection.xy, uvDy * combined.projection.xy).rg;
                half3 albedo = lerp(combined.ink, combined.pigment * lerp(0.47h, 1.17h, mask.r), mask.g);

                SurfaceData paper = (SurfaceData)0;
                paper.albedo = albedo;
                paper.normalTS = half3(0, 0, 1);
                paper.occlusion = 1;
                paper.alpha = 1;
                // A small constant wash keeps the ink legible on the unlit side of each fold.
                half3 color = UniversalFragmentBlinnPhong(lighting, paper).rgb + albedo * 0.21h;
                return half4(MixFog(color, lighting.fogCoord), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Simple Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Simple Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Simple Lit/DepthNormals"
        UsePass "Universal Render Pipeline/Simple Lit/Meta"
        UsePass "Universal Render Pipeline/Simple Lit/MotionVectors"
        UsePass "Universal Render Pipeline/Simple Lit/XRMotionVectors"
    }
    FallBack Off
}

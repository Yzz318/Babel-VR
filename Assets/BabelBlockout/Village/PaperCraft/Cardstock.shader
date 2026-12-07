Shader "Babel/Village/Cardstock"
{
    Properties
    {
        [MainColor] _BaseColor("Paper Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Paper Fibers (Tiling Per Meter)", 2D) = "white" {}
        [Toggle(_PAPER_FACE_TINT)] _FaceTint("Use Mesh Fold Accent", Float) = 0
        _SpecColor("Fold Accent", Color) = (1, 1, 1, 1)
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _XRMotionVectorsPass("XR Motion Vectors", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Cardstock"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertexSimple
            #pragma fragment CardstockFragment
            #pragma shader_feature_local_fragment _PAPER_FACE_TINT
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

            half4 CardstockFragment(Varyings input, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                InputData lighting;
                InitializeInputData(input, half3(0, 0, 1), lighting);
                lighting.normalWS *= IS_FRONT_VFACE(facing, 1, -1);
                InitializeBakedGIData(input, lighting);

                // Project at a constant world scale, even on stretched blockout geometry.
                // Use gradients from the original projection to keep mip levels stable at folds.
                float3 paperPosition = GetAbsolutePositionWS(input.positionWS);
                float3 dx = ddx(paperPosition);
                float3 dy = ddy(paperPosition);
                half3 axis = abs(lighting.normalWS);
                bool useY = axis.y >= max(axis.x, axis.z);
                bool useX = axis.x > axis.z;
                float2 uv = useY ? paperPosition.xz : (useX ? paperPosition.zy : paperPosition.xy);
                float2 uvDx = useY ? dx.xz : (useX ? dx.zy : dx.xy);
                float2 uvDy = useY ? dy.xz : (useX ? dy.zy : dy.xy);
                half grain = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap,
                    uv * _BaseMap_ST.xy + _BaseMap_ST.zw, uvDx * _BaseMap_ST.xy, uvDy * _BaseMap_ST.xy).r;

                half3 paperColor = _BaseColor.rgb;
                #if defined(_PAPER_FACE_TINT)
                    // The folded meshes store their two ink regions as a mask in UV0.x.
                    half fold = saturate(abs(input.uv.x - _BaseMap_ST.z) / max(abs(_BaseMap_ST.x), 1e-4));
                    paperColor = lerp(paperColor, _SpecColor.rgb, fold);
                #endif

                SurfaceData paper = (SurfaceData)0;
                paper.albedo = paperColor * lerp(0.55h, 1.13h, grain);
                paper.normalTS = half3(0, 0, 1);
                paper.occlusion = 1;
                paper.alpha = 1;
                half3 color = UniversalFragmentBlinnPhong(lighting, paper).rgb;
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

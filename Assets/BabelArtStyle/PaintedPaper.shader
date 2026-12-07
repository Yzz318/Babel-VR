Shader "Babel/Art/Painted Paper"
{
    Properties
    {
        [MainColor] _BaseColor("Paper Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Pigment Mask or Mesh Palette", 2D) = "white" {}
        [Toggle(_PAPER_UV)] _UseMeshUV("Use Mesh UV Palette", Float) = 0
        [Toggle(_PAPER_PROJECTED_COLOR)] _UseProjectedColor("Use World-Space Painted Color", Float) = 0
        _SpecColor("Printed Sepia Ink", Color) = (0.18, 0.09, 0.055, 1)
        [Toggle(_EMISSION)] _UseEmission("Glowing Pigment", Float) = 0
        [HDR] _EmissionColor("Glow", Color) = (0, 0, 0, 0)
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
            #pragma vertex LitPassVertexSimple
            #pragma fragment CardstockFragment
            #pragma shader_feature_local_fragment _PAPER_UV
            #pragma shader_feature_local_fragment _PAPER_PROJECTED_COLOR
            #pragma shader_feature_local_fragment _EMISSION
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

                half3 albedo;
                half wash;
                #if defined(_PAPER_UV)
                    // The atlas follows movable props, regardless of their pose.
                    half3 pigment = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                    albedo = _BaseColor.rgb * pigment;
                    wash = max(pigment.r, max(pigment.g, pigment.b));
                #else
                    // Match village Cardstock's meter-scale projection and explicit mip gradients.
                    float3 position = GetAbsolutePositionWS(input.positionWS);
                    float3 dx = ddx(position);
                    float3 dy = ddy(position);
                    half3 axis = abs(lighting.normalWS);
                    bool useY = axis.y >= max(axis.x, axis.z);
                    bool useX = axis.x > axis.z;
                    float2 uv = useY ? position.xz : (useX ? position.zy : position.xy);
                    float2 uvDx = useY ? dx.xz : (useX ? dx.zy : dx.xy);
                    float2 uvDy = useY ? dy.xz : (useX ? dy.zy : dy.xy);
                    half3 pigment = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap,
                        uv * _BaseMap_ST.xy + _BaseMap_ST.zw,
                        uvDx * _BaseMap_ST.xy, uvDy * _BaseMap_ST.xy).rgb;
                    #if defined(_PAPER_PROJECTED_COLOR)
                        albedo = _BaseColor.rgb * pigment;
                        wash = max(pigment.r, max(pigment.g, pigment.b));
                    #else
                        wash = pigment.r;
                        albedo = lerp(_SpecColor.rgb, _BaseColor.rgb * lerp(0.47h, 1.17h, wash), pigment.g);
                    #endif
                #endif

                SurfaceData paper = (SurfaceData)0;
                paper.albedo = albedo;
                paper.normalTS = half3(0, 0, 1);
                paper.occlusion = 1;
                paper.alpha = 1;
                #if defined(_EMISSION)
                    paper.emission = _EmissionColor.rgb * lerp(0.65h, 1.10h, wash);
                #endif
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

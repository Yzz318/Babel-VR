using UnityEngine;
using UnityEngine.Rendering;

namespace LightGarden
{
    public sealed class LightGardenRendering : MonoBehaviour
    {
        public RenderPipelineAsset lightingPipeline;
        RenderPipelineAsset previous;
        AmbientMode previousAmbientMode;
        Color previousAmbientLight;
        float previousReflection;
        bool previousFog;

        void Awake()
        {
            previous = QualitySettings.renderPipeline;
            previousAmbientMode = RenderSettings.ambientMode;
            previousAmbientLight = RenderSettings.ambientLight;
            previousReflection = RenderSettings.reflectionIntensity;
            previousFog = RenderSettings.fog;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.16f, 0.20f);
            RenderSettings.reflectionIntensity = 0.35f;
            if (lightingPipeline != null) QualitySettings.renderPipeline = lightingPipeline;
        }

        void OnDestroy()
        {
            QualitySettings.renderPipeline = previous;
            RenderSettings.ambientMode = previousAmbientMode;
            RenderSettings.ambientLight = previousAmbientLight;
            RenderSettings.reflectionIntensity = previousReflection;
            RenderSettings.fog = previousFog;
        }
    }
}

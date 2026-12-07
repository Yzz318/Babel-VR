using UnityEngine;
using UnityEngine.Rendering;

namespace BabelBlockout
{
    // The VR performance profile disables local lights. Use a scene-owned profile
    // while this museum is loaded and restore the previous profile on unloading.
    [ExecuteAlways]
    public sealed class MuseumSceneLighting : MonoBehaviour
    {
        public RenderPipelineAsset museumPipeline;
        RenderPipelineAsset previousPipeline;
        bool applied;

        void OnEnable()
        {
            if (museumPipeline == null || applied) return;
            previousPipeline = QualitySettings.renderPipeline;
            QualitySettings.renderPipeline = museumPipeline;
            applied = true;
        }

        void OnDisable()
        {
            if (!applied) return;
            if (QualitySettings.renderPipeline == museumPipeline)
                QualitySettings.renderPipeline = previousPipeline;
            applied = false;
        }
    }
}

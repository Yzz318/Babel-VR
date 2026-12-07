using UnityEngine;
using UnityEngine.SceneManagement;
namespace BabelBlockout.Narrative
{
    public sealed class MazeCheckpoint : MonoBehaviour
    {
        public Transform viewer;
        public PortalArrivalPoint startPoint,keyPoint;
        public MazeGuardian guardian;
        public Shader fadeShader;
        public bool IsResetting => PortalSceneTransition.IsActive || resetting;
        bool resetting;
        public void Caught()
        {
            if(IsResetting||viewer==null)return;
            resetting=true;
            // Reuse the tested stereo fade, tracked-eye alignment and input-release gate.
            // Reloading resets the guardian and keeps session language/key progress intact.
            PortalSceneTransition.Begin(SceneManager.GetActiveScene().path,viewer,fadeShader,.22f,.4f,
                ()=>resetting=false,TrialProgress.ExitKey?keyPoint.arrivalId:startPoint.arrivalId);
        }
    }
}

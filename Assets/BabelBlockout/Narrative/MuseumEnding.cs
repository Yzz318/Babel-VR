using UnityEngine;
using UnityEngine.SceneManagement;
namespace BabelBlockout.Narrative
{
    public sealed class MuseumEnding : MonoBehaviour
    {
        public GameObject completion;
        public Transform viewer;
        public Shader fadeShader;
        void Awake(){if(TrialProgress.ExitKey&&TrialProgress.TruthRevealed)TrialProgress.CompleteGame();completion.SetActive(TrialProgress.GameCompleted);}
        public void StartNewGame()
        {
            if(!TrialProgress.GameCompleted||PortalSceneTransition.IsActive)return;
            TrialProgress.ResetSession();
            PortalSceneTransition.Begin(SceneManager.GetActiveScene().path,viewer,fadeShader,.4f,.6f,null,"MuseumStart");
        }
    }
}

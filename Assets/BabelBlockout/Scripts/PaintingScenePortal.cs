using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;

namespace BabelBlockout
{
    // Walk/fly through the museum painting to arrive in the night garden plaza.
    [RequireComponent(typeof(BoxCollider))]
    public sealed class PaintingScenePortal : MonoBehaviour
    {
        public string destinationScene = "Assets/Scenes/02_Village_Blockout.unity";
        public Transform player;
        BoxCollider portal;
        bool loading;
        void Awake() { portal=GetComponent<BoxCollider>(); }
        void Update()
        {
            if(loading || TrialProgress.GameCompleted || Narrative.ScriptDialogueActor.MuseumNarrationActive) return;
            if(player==null)
            {
                var origin=FindAnyObjectByType<XROrigin>();
                if(origin!=null && origin.Camera!=null)player=origin.Camera.transform;
                else
                {
                    var controller=FindAnyObjectByType<MuseumFlythrough>();
                    if(controller!=null)player=controller.transform;
                }
            }
            if(player==null || !portal.bounds.Contains(player.position))return;
            if(Narrative.ScriptDialogueActor.EnsureMuseumNarration())return;
            if(!Application.CanStreamedLevelBeLoaded(destinationScene))
            {
                Debug.LogError("Painting destination is missing from the scene build list: "+destinationScene);
                enabled=false;return;
            }
            loading=true;
            var effects=GetComponent<PaintingPortalEffects>();
            if(effects!=null)effects.Travel(destinationScene,player,()=>loading=false);
            else SceneManager.LoadSceneAsync(destinationScene,LoadSceneMode.Single);
        }
    }
}

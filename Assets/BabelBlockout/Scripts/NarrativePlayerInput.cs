using System.Linq;
using System.Collections.Generic;
using BabelBlockout.Narrative;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace BabelBlockout
{
    // Sample after XRI has processed this frame's select events. A held press is consumed even
    // when a menu, hidden bubble or interaction prevents paging, so releasing is always required.
    [DefaultExecutionOrder(10000)]
    public sealed class NarrativePlayerInput : MonoBehaviour
    {
        public Transform viewer, controlsBoard;
        public float boardDistance=1.2f, boardBelowEyes=.18f;
        public ArcheryTrial.ArcheryBow bow;
        static NarrativePlayerInput current;
        public static bool ControlsOpen=>current!=null&&current.controlsBoard!=null&&current.controlsBoard.gameObject.activeSelf;
        public static bool LeftGripHeld=>current!=null&&current.leftGrip!=null&&current.leftGrip.IsPressed();
        public bool BoardVisible=>controlsBoard!=null&&controlsBoard.gameObject.activeSelf;
        InputAction leftTrigger,rightTrigger,leftY,leftGrip,rightGrip;
        XRBaseInteractor[] interactors;
        bool primed,leftHeld,rightHeld,yHeld;
        int selectionFrame=-1;
        readonly Dictionary<Renderer,bool> helpHiddenEquipment=new Dictionary<Renderer,bool>();
        void Awake()
        {
            leftTrigger=Button("Dialogue left trigger","<XRController>{LeftHand}/triggerPressed");
            rightTrigger=Button("Dialogue right trigger","<XRController>{RightHand}/triggerPressed");
            leftY=Button("Controls left Y","<XRController>{LeftHand}/secondaryButton");
            leftGrip=Button("Bow left grip","<XRController>{LeftHand}/gripPressed");
            rightGrip=Button("Bow right grip","<XRController>{RightHand}/gripPressed");
            if(controlsBoard!=null)controlsBoard.gameObject.SetActive(false);
        }
        static InputAction Button(string name,string binding)=>new InputAction(name,InputActionType.Button,binding){wantsInitialStateCheck=true};
        void OnEnable()
        {
            if(!Application.isPlaying)return;
            current=this;primed=false;
            foreach(var action in Actions())action.Enable();
            interactors=FindObjectsByType<XRBaseInteractor>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            foreach(var interactor in interactors)interactor.selectEntered.AddListener(Selected);
        }
        void Selected(SelectEnterEventArgs _)=>selectionFrame=Time.frameCount;
        InputAction[] Actions()=>new[]{leftTrigger,rightTrigger,leftY,leftGrip,rightGrip};
        void OnDisable()
        {
            if(leftTrigger==null)return;
            foreach(var action in Actions())action.Disable();
            if(interactors!=null)foreach(var interactor in interactors)if(interactor!=null)interactor.selectEntered.RemoveListener(Selected);
            if(controlsBoard!=null)controlsBoard.gameObject.SetActive(false);
            RestoreEquipment();
            if(current==this)current=null;
        }
        void OnDestroy(){if(leftTrigger!=null)foreach(var action in Actions())action.Dispose();}
        public void SetControlsVisible(bool show)
        {
            if(controlsBoard==null||viewer==null)return;
            if(show){
                var forward=viewer.forward;
                controlsBoard.SetPositionAndRotation(viewer.position+forward*boardDistance-viewer.up*boardBelowEyes,Quaternion.LookRotation(forward,viewer.up));
            }
            if(show&&bow!=null&&bow.BowVisual!=null&&helpHiddenEquipment.Count==0)
                foreach(var renderer in bow.BowVisual.GetComponentsInChildren<Renderer>(true)){
                    helpHiddenEquipment[renderer]=renderer.forceRenderingOff;renderer.forceRenderingOff=true;
                }
            if(!show)RestoreEquipment();
            controlsBoard.gameObject.SetActive(show);
        }
        void RestoreEquipment()
        {
            foreach(var pair in helpHiddenEquipment)if(pair.Key!=null)pair.Key.forceRenderingOff=pair.Value;
            helpHiddenEquipment.Clear();
        }
        bool InteractionBusy()
        {
            if(selectionFrame==Time.frameCount)return true;
            if(FindObjectsByType<XRBaseInteractor>(FindObjectsSortMode.None).Any(i=>i.isActiveAndEnabled&&i.hasSelection))return true;
            // The existing archery bow reads grips directly rather than using an XRI grab.
            return bow!=null&&bow.isActiveAndEnabled&&bow.IsInShootingZone&&(leftGrip.IsPressed()||rightGrip.IsPressed()||bow.DrawAmount>.01f);
        }
        void LateUpdate()
        {
            bool left=leftTrigger.IsPressed(),right=rightTrigger.IsPressed(),y=leftY.IsPressed();
            bool page=(left&&!leftHeld)||(right&&!rightHeld),toggle=y&&!yHeld;
            leftHeld=left;rightHeld=right;yHeld=y;
            if(!primed){primed=true;return;}
            if(PortalSceneTransition.IsActive)return;
            if(toggle)SetControlsVisible(!BoardVisible);
            if(!page||BoardVisible||Time.timeScale<=0||InteractionBusy())return;
            var dialogue=FindObjectsByType<DialoguePresenter>(FindObjectsSortMode.None)
                .Where(d=>d.CanAdvanceFromTrigger).OrderBy(d=>Vector3.SqrMagnitude(d.viewer.position-d.speaker.position)).FirstOrDefault();
            if(dialogue!=null)dialogue.Next();
        }
    }
}

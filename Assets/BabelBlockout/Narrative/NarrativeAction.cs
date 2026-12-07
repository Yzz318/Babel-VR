using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
namespace BabelBlockout.Narrative
{
    // Same select event for XRI ray/direct selection; desktop uses a real collider raycast.
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class NarrativeAction : MonoBehaviour
    {
        public UnityEvent onPressed = new UnityEvent();
        public float reach = 4f;
        XRSimpleInteractable interactable;
        float lastPress = -10;
        void Awake() => interactable = GetComponent<XRSimpleInteractable>();
        void OnEnable() { if (interactable == null) interactable=GetComponent<XRSimpleInteractable>(); interactable.selectEntered.AddListener(Select); }
        void OnDisable() => interactable.selectEntered.RemoveListener(Select);
        void Select(SelectEnterEventArgs _) => Press();
        void Update()
        {
            if (!Application.isEditor || Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame || Camera.main == null) return;
            var ray=Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (Physics.Raycast(ray,out var hit,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<NarrativeAction>()==this) Press();
        }
        public void Press()
        {
            var camera=Camera.main;
            if (!Application.isPlaying || !isActiveAndEnabled || PortalSceneTransition.IsActive || Time.timeScale<=0 || camera==null ||
                Vector3.Distance(camera.transform.position,transform.position)>reach || Time.unscaledTime-lastPress<.3f) return;
            lastPress=Time.unscaledTime; onPressed.Invoke();
        }
    }
}

using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace BabelBlockout.Boss
{
    // Editor-only physical-space proxy: offsets the existing camera's tracking parent, never the origin.
    [DefaultExecutionOrder(31000)]
    public sealed class BossEditorHeadWalking : MonoBehaviour
    {
        public BossChaseController battle;
        public Transform trackingSpace;
        public float speed = 1;
        Vector3 applied;
        void LateUpdate()
        {
#if UNITY_EDITOR
            if(battle.manualSimulation || !battle.BattleActive || Keyboard.current==null) return;
            var k=Keyboard.current;
            var input=new Vector3((k.rightArrowKey.isPressed?1:0)-(k.leftArrowKey.isPressed?1:0),0,(k.upArrowKey.isPressed?1:0)-(k.downArrowKey.isPressed?1:0));
            var offset=Vector3.ClampMagnitude(input,1)*speed*Time.deltaTime;
            trackingSpace.position+=offset;applied+=offset;
#endif
        }
        void OnDisable() { if(trackingSpace)trackingSpace.position-=applied;applied=Vector3.zero; }
    }
}

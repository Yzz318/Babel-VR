using UnityEngine;

namespace BabelBlockout.Boss
{
    public sealed class BossPaperVisual : MonoBehaviour
    {
        public Transform viewer, floating, leftPupil, rightPupil, leftBrow, rightBrow;
        public MeshRenderer[] surfaces;
        public Vector2[] leftSafeOffsets, rightSafeOffsets;
        public bool alert, chasing, flash;
        public float retreat;
        Vector3 floatingRest, lp, rp, lb, rb;
        MaterialPropertyBlock block;
        void Awake()
        { block=new MaterialPropertyBlock(); floatingRest=floating.localPosition; lp=leftPupil.localPosition; rp=rightPupil.localPosition; lb=leftBrow.localPosition; rb=rightBrow.localPosition; }
        void LateUpdate()
        {
            if (!viewer) return;
            if(block==null)block=new MaterialPropertyBlock();
            var away=transform.position-viewer.position; away.y=0;
            if(away.sqrMagnitude>.0001f) transform.rotation=Quaternion.LookRotation(away,Vector3.up);
            floating.localPosition=floatingRest+Vector3.up*(Mathf.Sin(Time.time*2)*.025f+retreat*.35f);
            floating.localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.time*1.8f)*(alert?2: .7f)+retreat*70);
            floating.localScale=Vector3.one*Mathf.Lerp(1,.03f,retreat);
            Track(leftPupil,lp,leftSafeOffsets); Track(rightPupil,rp,rightSafeOffsets);
            float lower=alert?.065f:chasing?.03f:0;
            leftBrow.localPosition=Vector3.Lerp(leftBrow.localPosition,lb-Vector3.up*lower,.2f);
            rightBrow.localPosition=Vector3.Lerp(rightBrow.localPosition,rb-Vector3.up*lower,.2f);
            block.SetColor("_BaseColor",flash?new Color(1,.15f,.08f):alert?new Color(1,.58f,.35f):Color.white);
            foreach(var r in surfaces) r.SetPropertyBlock(block,0);
        }
        void Track(Transform pupil,Vector3 rest,Vector2[] safe)
        {
            var p=floating.InverseTransformPoint(viewer.position)-rest;
            var desired=new Vector2(Mathf.Clamp(p.x*.035f,-.045f,.045f),Mathf.Clamp(p.y*.025f,-.025f,.025f));
            Vector2 chosen=Vector2.zero;float distance=float.MaxValue;
            foreach(var offset in safe) if((offset-desired).sqrMagnitude<distance) { chosen=offset; distance=(offset-desired).sqrMagnitude; }
            pupil.localPosition=rest+(Vector3)chosen;
        }
    }
}

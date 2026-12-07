// PLAY MODE only. Writes screenshots/report to Design/Babel_Blockout/NpcCutoutRig/; no scene saves.
// CLI: unity cmd script run --file AgentScripts/VerifyNpcCutoutRig.cs --entry VerifyNpcCutoutRig.Main --timeout 90
// Run in a fresh 02 Play session. Runtime camera, viewer, control components and joint poses restored in finally.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using BabelBlockout.Narrative;
using UnityEngine;
using Object=UnityEngine.Object;

public static class VerifyNpcCutoutRig
{
    const string Out="Design/Babel_Blockout/NpcCutoutRig/";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static bool Finite(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
    static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
    static bool Finite(Quaternion q)=>Finite(q.x)&&Finite(q.y)&&Finite(q.z)&&Finite(q.w);
    static void Capture(Camera camera,string name)
    {
        var rt=RenderTexture.GetTemporary(1200,1200,24,RenderTextureFormat.ARGB32);
        var active=RenderTexture.active;var previous=camera.targetTexture;var image=new Texture2D(1200,1200,TextureFormat.RGB24,false);
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1200,1200),0,0);image.Apply();File.WriteAllBytes(Out+name+".png",image.EncodeToPNG());}
        finally{camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(image);}
    }
    static void View(Camera camera, Transform actor, float angle, float distance=1.5f, float aimHeight=1.1f)
    {
        // Actor +Z points away from its viewer. Eye height is world-up, independently of the target's height.
        var eyeOffset=actor.TransformDirection(Quaternion.Euler(0,angle,0)*Vector3.back)*distance;
        camera.transform.position=actor.position+eyeOffset+Vector3.up*1.6f;
        camera.transform.LookAt(actor.position+Vector3.up*aimHeight);
    }

    static float Depth(Transform rig, MeshRenderer renderer, bool minimum)
    {
        var bounds=renderer.GetComponent<MeshFilter>().sharedMesh.bounds;
        var matrix=rig.worldToLocalMatrix*renderer.localToWorldMatrix;
        float depth=minimum?float.PositiveInfinity:float.NegativeInfinity;
        for(int i=0;i<8;i++){
            var corner=bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
            float z=matrix.MultiplyPoint3x4(corner).z;
            depth=minimum?Mathf.Min(depth,z):Mathf.Max(depth,z);
        }
        return depth;
    }

    // Use the production cutout shader, alpha test, depth buffer and two-sided meshes.
    // Recolour only for measurement. Black occluders still write their real silhouette to depth.
    static void CheckVisibility(Camera camera, NpcGuideController actor, MeshRenderer[] surfaces,
        NpcGesture gesture, List<object> measurements, string pose="sample")
    {
        const int size=768, participant=30, sibling=29, scenery=28;
        var joints=new[]{actor.leftArm,actor.rightArm,actor.leftForearm,actor.rightForearm,actor.leftHand,actor.rightHand};
        var parts=joints.Select(j=>surfaces.Single(r=>r.transform.parent==j)).ToArray();
        var originalLayers=surfaces.Select(r=>r.gameObject.layer).ToArray();
        var originalBlocks=surfaces.Select(r=>{var block=new MaterialPropertyBlock();r.GetPropertyBlock(block);return block;}).ToArray();
        var originalRims=surfaces.Select(r=>{var block=new MaterialPropertyBlock();r.GetPropertyBlock(block,1);return block;}).ToArray();
        var black=new MaterialPropertyBlock();black.SetColor("_BaseColor", Color.black);
        var bright=new MaterialPropertyBlock();bright.SetColor("_BaseColor", new Color(4,4,4,1));
        var rt=RenderTexture.GetTemporary(size,size,24,RenderTextureFormat.ARGB32);
        var pixels=new Texture2D(size,size,TextureFormat.RGB24,false);
        var active=RenderTexture.active;var target=camera.targetTexture;var mask=camera.cullingMask;
        var clear=camera.clearFlags;var background=camera.backgroundColor;bool fog=RenderSettings.fog;
        int Count(int layerMask)
        {
            camera.cullingMask=layerMask;camera.Render();RenderTexture.active=rt;
            pixels.ReadPixels(new Rect(0,0,size,size),0,0,false);
            var rgb=pixels.GetRawTextureData<byte>();int count=0;
            for(int i=0;i<rgb.Length;i+=3)if(Math.Max(rgb[i],Math.Max(rgb[i+1],rgb[i+2]))>8)count++;
            return count;
        }
        try{
            RenderSettings.fog=false;camera.targetTexture=rt;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            foreach(var r in surfaces){r.SetPropertyBlock(black);r.gameObject.layer=scenery;}
            // Adjacent arm pieces intentionally overlap at the elbow and wrist, including their paper rims.
            foreach(var r in surfaces.Where(r=>parts.Contains(r)||r.transform.parent==actor.leftArm||r.transform.parent==actor.rightArm))r.gameObject.layer=sibling;
            for(int i=0;i<parts.Length;i++){
                var r=parts[i];r.gameObject.layer=participant;r.SetPropertyBlock(bright);
                // Measure the artwork face. Its solid thickness rim may legitimately enter a neighbouring joint.
                r.SetPropertyBlock(black,1);
                foreach(float distance in new[]{1f,2f})foreach(float aimHeight in new[]{1.2f,.8f})foreach(int angle in new[]{0,-30,30}){
                    View(camera,actor.transform,angle,distance,aimHeight);
                    int solo=Count(1<<participant);
                    int withArms=Count((1<<participant)|(1<<sibling));
                    int full=Count((1<<participant)|(1<<sibling)|(1<<scenery));
                    string context=gesture+" / "+angle+"° / "+distance+"m / aim "+aimHeight+"m / "+joints[i].name;
                    Check(solo>=30 && full>=solo*.60f,"Too little limb visible: "+context+" pixels="+full+"/"+solo);
                    if(full!=withArms){
                        var blockers=new List<string>();
                        foreach(var candidate in surfaces.Where(o=>o.gameObject.layer==scenery)){
                            candidate.gameObject.layer=27;
                            int without=Count((1<<participant)|(1<<sibling)|(1<<scenery));
                            if(without>full+2)blockers.Add(candidate.name+" ("+(without-full)+" pixels)");
                            candidate.gameObject.layer=scenery;
                        }
                        throw new Exception("Cutout covers limb: "+context+" pixels="+full+"/"+withArms+" blockers="+string.Join(", ",blockers));
                    }
                    measurements.Add(new{gesture=gesture.ToString(),pose,angle,distance,eyeHeight=1.6f,aimHeight,part=joints[i].name,solo,withArms,full});
                }
                r.SetPropertyBlock(black);r.gameObject.layer=sibling;
            }
        }
        finally{
            for(int i=0;i<surfaces.Length;i++){surfaces[i].gameObject.layer=originalLayers[i];surfaces[i].SetPropertyBlock(originalBlocks[i].isEmpty?null:originalBlocks[i]);surfaces[i].SetPropertyBlock(originalRims[i].isEmpty?null:originalRims[i],1);}
            RenderSettings.fog=fog;camera.targetTexture=target;camera.cullingMask=mask;camera.clearFlags=clear;camera.backgroundColor=background;
            RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(pixels);
        }
    }
    sealed class Coverage
    {
        public Transform surface,joint;public Vector2[] vertices;public int[] triangles;
        public float Gap()
        {
            Vector2 p=surface.InverseTransformPoint(joint.position),closest=vertices[0];float best=float.MaxValue;
            for(int i=0;i<triangles.Length;i+=3){
                Vector2 a=vertices[triangles[i]],b=vertices[triangles[i+1]],c=vertices[triangles[i+2]];
                float area=Cross(b-a,c-a);if(Mathf.Abs(area)<1e-9f)continue;
                float u=Cross(b-a,p-a),v=Cross(c-b,p-b),w=Cross(a-c,p-c);
                if((u>=0&&v>=0&&w>=0)||(u<=0&&v<=0&&w<=0))return 0;
                foreach(var edge in new[]{(a,b),(b,c),(c,a)}){
                    Vector2 d=edge.Item2-edge.Item1;Vector2 q=edge.Item1+d*Mathf.Clamp01(Vector2.Dot(p-edge.Item1,d)/Mathf.Max(d.sqrMagnitude,1e-12f));
                    float distance=(q-p).sqrMagnitude;if(distance<best){best=distance;closest=q;}
                }
            }
            return surface.TransformVector((Vector3)(closest-p)).magnitude;
        }
        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
    }
    public static async Task<object> Main()
    {
        Check(Application.isPlaying,"Play Mode required");Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path=="Assets/Scenes/02_Village_Blockout.unity","Village required");Directory.CreateDirectory(Out);
        var a=Object.FindObjectsByType<NpcGuideController>().Single(n=>n.name=="Paper guide | single narrative actor");
        var joints=new[]{a.leftArm,a.rightArm,a.head,a.mouth,a.leftWing,a.rightWing,a.leftLeg,a.rightLeg,a.leftForearm,a.rightForearm,a.leftHand,a.rightHand};
        Check(joints.All(j=>j!=null)&&a.body!=null&&a.visual.name=="Cutout paper guide rig","Complete cutout references");
        Check(!a.transform.Find("Original paper guide visual").gameObject.activeSelf,"Legacy fallback disabled");
        var surfaces=a.visual.GetComponentsInChildren<MeshRenderer>();var layers=surfaces.ToDictionary(r=>r.gameObject,r=>r.gameObject.layer);Check(surfaces.Length==13,"13 articulated surfaces");
        Check(surfaces.All(r=>r.sharedMaterial!=null&&r.sharedMaterial.shader.isSupported&&r.sharedMaterial.GetFloat("_Cull")==2&&r.GetComponent<MeshFilter>().sharedMesh.vertexCount>0),"Supported double-sided embedded surfaces");
        Check(a.rightForearm.parent==a.rightArm&&a.rightHand.parent==a.rightForearm&&a.leftForearm.parent==a.leftArm&&a.leftHand.parent==a.leftForearm&&a.mouth.parent==a.head,"Joint hierarchy");
        // Parent-space endpoints are captured once and compared in world space throughout animation.
        var offsets=joints.ToDictionary(j=>j,j=>j.localPosition);var parents=joints.ToDictionary(j=>j,j=>j.parent);
        var rotations=joints.Select(j=>j.localRotation).ToArray();var scales=joints.Select(j=>j.localScale).ToArray();
        var bodyPos=a.body.localPosition;var visualPos=a.visual.localPosition;var visualRot=a.visual.localRotation;
        var startPos=a.transform.position;var startRot=a.transform.rotation;var viewer=a.viewer;var point=a.pointTarget;float turn=a.turnSpeed,speed=a.walkSpeed;
        int waypoint=(int)typeof(NpcGuideController).GetField("waypoint",Private).GetValue(a);var gesture=a.Gesture;bool walking=a.Walking;
        var controls=Object.FindObjectsByType<MonoBehaviour>().Where(b=>b is NarrativeDirector||b is DialoguePresenter||b is NarrativePlacement||b is ScriptDialogueActor).ToDictionary(b=>b,b=>b.enabled);
        var bubbleStates=Object.FindObjectsByType<DialoguePresenter>().ToDictionary(d=>d.bubble,g=>g.bubble.activeSelf);
        var cameraGo=new GameObject("Cutout verification camera");var camera=cameraGo.AddComponent<Camera>();camera.CopyFrom(Camera.main);camera.enabled=false;camera.stereoTargetEye=StereoTargetEyeMask.None;camera.fieldOfView=90;camera.nearClipPlane=.03f;
        var viewerGo=new GameObject("Cutout verification viewer");var targetGo=new GameObject("Cutout verification point target");
        var coverage=new List<Coverage>();
        foreach(var joint in new[]{a.leftForearm,a.rightForearm,a.leftHand,a.rightHand})foreach(var bone in new[]{joint.parent,joint}){
            var f=bone.GetComponentsInChildren<MeshFilter>().Single(m=>m.transform.parent==bone);
            coverage.Add(new Coverage{surface=f.transform,joint=joint,vertices=f.sharedMesh.vertices.Select(v=>(Vector2)v).ToArray(),triangles=f.sharedMesh.GetTriangles(0)});
        }
        var armJoints=new[]{a.leftArm,a.rightArm,a.leftForearm,a.rightForearm,a.leftHand,a.rightHand};
        var armSurfaces=surfaces.Where(r=>armJoints.Contains(r.transform.parent)).ToArray();
        var bodySurfaces=surfaces.Except(armSurfaces).ToArray();
        float minimumArmClearance=float.PositiveInfinity;
        var visibility=new List<object>();var results=new List<object>();int samples=0;float maxJointGap=0,maxArtworkGap=0,maxFrameAngle=0;var previousRot=joints.Select(j=>j.localRotation).ToArray();float previousTime=Time.time;
        Action validate=()=>{
            float dt=Time.time-previousTime;
            for(int i=0;i<joints.Length;i++){
                var j=joints[i];Check(Finite(j.position)&&Finite(j.rotation)&&Finite(j.localScale),"NaN/Infinity in "+j.name);
                Check(j.parent==parents[j],"Detached parent: "+j.name);
                float gap=Vector3.Distance(j.position,j.parent.TransformPoint(offsets[j]));maxJointGap=Mathf.Max(maxJointGap,gap);Check(gap<.0005f,"Joint endpoint separation: "+j.name);
                float angle=Quaternion.Angle(previousRot[i],j.localRotation);maxFrameAngle=Mathf.Max(maxFrameAngle,angle);
                if(dt>0&&dt<.1f)Check(angle<=180*(1-Mathf.Exp(-10*dt))+2,"Unsmoothed rotation: "+j.name);
                previousRot[i]=j.localRotation;
            }
            foreach(var seam in coverage){float gap=seam.Gap();maxArtworkGap=Mathf.Max(maxArtworkGap,gap);Check(gap<.015f,"Artwork leaves joint: "+seam.joint.name+" / "+seam.surface.name+" gap="+gap);}
            float clearance=bodySurfaces.Min(r=>Depth(a.visual,r,true))-armSurfaces.Max(r=>Depth(a.visual,r,false));
            minimumArmClearance=Mathf.Min(minimumArmClearance,clearance);
            Check(clearance>.035f,"Whole arms must stay at least 35 mm ahead of every body layer: "+clearance);
            var toViewer=Vector3.ProjectOnPlane(a.viewer.position-a.transform.position,Vector3.up).normalized;
            Check(Vector3.Dot(-a.transform.forward,toViewer)>.999f,"Paper front (-Z) must face the viewer");
            Check(Finite(a.visual.position)&&Finite(a.body.position),"Invalid rig pose");previousTime=Time.time;samples++;
        };
        Func<int,Task> sample=async milliseconds=>{float end=Time.realtimeSinceStartup+milliseconds/1000f;while(Time.realtimeSinceStartup<end){await Task.Delay(25);validate();}};
        Action<string,float> capture=(name,angle)=>{
            View(camera,a.transform,angle);Capture(camera,name);
        };
        try{
            foreach(var b in controls.Keys)b.enabled=false;
            foreach(var bubble in bubbleStates.Keys)bubble.SetActive(false);
            a.StopWalking();a.viewer=viewerGo.transform;a.pointTarget=targetGo.transform;a.turnSpeed=0;
            viewerGo.transform.position=a.transform.position+Vector3.back*3+Vector3.up*1.65f;targetGo.transform.position=a.transform.TransformPoint(new Vector3(-2,1.6f,-.1f));
            // Every enum is invoked through the unchanged public API, including explicit ShortWalk pose.
            foreach(NpcGesture g in Enum.GetValues(typeof(NpcGesture))){
                a.SetGesture(g);await sample(600);CheckVisibility(camera,a,surfaces,g,visibility,"settled");var before=joints.Select(j=>j.localRotation).ToArray();var mouth=a.mouth.localScale;var breathing=a.body.localPosition;float mouthDelta=0;
                float[] changes=new float[joints.Length];float end=Time.realtimeSinceStartup+1.1f;
                while(Time.realtimeSinceStartup<end){await sample(30);for(int i=0;i<joints.Length;i++)changes[i]=Mathf.Max(changes[i],Quaternion.Angle(before[i],joints[i].localRotation));mouthDelta=Mathf.Max(mouthDelta,Vector3.Distance(mouth,a.mouth.localScale));}
                if(g!=NpcGesture.Worried)Check(changes[2]>.1f,"Head must animate: "+g);Check(changes[4]>.2f&&changes[5]>.2f,"Both wings animate: "+g);
                if(g==NpcGesture.Idle)Check(Vector3.Distance(breathing,a.body.localPosition)>.0001f,"Idle breathing");
                if(g==NpcGesture.Speak)Check(mouthDelta>.08f,"Mouth opens/closes");
                if(g==NpcGesture.Wave||g==NpcGesture.Farewell)Check(changes[1]>2&&changes[9]>2&&changes[11]>2,"Three right-arm joints wave");
                if(g==NpcGesture.ShortWalk){Check(changes[6]>10&&changes[7]>10&&changes[0]>5&&changes[1]>5,"Alternating legs/arms");Check(Mathf.Abs(Mathf.DeltaAngle(0,a.leftLeg.localEulerAngles.z)+Mathf.DeltaAngle(0,a.rightLeg.localEulerAngles.z))<1,"Opposing leg stride");}
                if(g==NpcGesture.Point){var dir=Vector3.ProjectOnPlane(a.rightHand.position-a.rightArm.position,a.transform.forward);var aim=Vector3.ProjectOnPlane(a.pointTarget.position-a.rightArm.position,a.transform.forward);Check(Vector3.Angle(dir,aim)<5,"Full chain points to target");}
                if(g==NpcGesture.Celebrate)Check(a.rightHand.position.y>a.rightArm.position.y&&a.leftHand.position.y>a.leftArm.position.y&&changes[4]>10,"Both arms raised and wings flap");
                if(g==NpcGesture.Worried)Check(Quaternion.Angle(a.head.localRotation,Quaternion.identity)>10,"Worried head lowers");
                capture("Gesture_"+g,0);
                capture("Gesture_"+g+"_Left30",-30);capture("Gesture_"+g+"_Right30",30);
                if(g==NpcGesture.Wave||g==NpcGesture.Celebrate){
                    View(camera,a.transform,0,1f);Capture(camera,"Player_"+g+"_1m");
                    View(camera,a.transform,0,2f);Capture(camera,"Player_"+g+"_2m");
                }
                CheckVisibility(camera,a,surfaces,g,visibility);
                if(g==NpcGesture.Point){
                    // Point across the torso as well as out to the side. Occlusion is easy to miss with an outward target.
                    var originalTarget=targetGo.transform.position;
                    targetGo.transform.position=a.transform.TransformPoint(new Vector3(1.3f,1.8f,.4f));
                    await sample(650);
                    CheckVisibility(camera,a,surfaces,g,visibility,"across torso");
                    capture("Gesture_Point_AcrossTorso",0);
                    targetGo.transform.position=originalTarget;
                }
                results.Add(new{gesture=g.ToString(),maxAngles=changes,mouthDelta});
            }
            a.SetGesture(NpcGesture.Idle);await sample(700);capture("Front_InVillage",0);
            // Inspection views isolate the actor so village railings cannot hide the rear or paper edge.
            foreach(var r in surfaces)r.gameObject.layer=31;camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.16f,.18f,.20f);
            capture("Front",0);
            // Exercise real authored walking through the existing route and collision branch.
            typeof(NpcGuideController).GetField("waypoint",Private).SetValue(a,0);a.transform.position=startPos;viewerGo.transform.position=startPos+Vector3.back*4+Vector3.up*1.65f;
            a.WalkToPool();await sample(1500);Check(a.Walking&&Vector3.Distance(a.transform.position,startPos)>.5f,"Actual authored route advances");capture("Walking",0);capture("Walking_Left30",-30);capture("Walking_Right30",30);
            CheckVisibility(camera,a,surfaces,NpcGesture.ShortWalk,visibility,"actual route walking");
            var blocked=a.transform.position;viewerGo.transform.position=blocked+Vector3.forward*.55f+Vector3.up*1.65f;await sample(500);Check(Vector3.Distance(blocked,a.transform.position)<.06f,"Player still blocks walking");
            a.StopWalking();
            foreach(var obsolete in new[]{"Back.png","Side.png","Side_85.png"})File.Delete(Out+obsolete);
            var report=new{passed=true,mode="Editor Play Mode, temporary viewer/point target; no Quest device",gestures=results,visibility,samples,maxJointGap,maxArtworkGap,maxFrameAngle,realWalking=true,blockedPath=true,frontDirection="actor local -Z",eyeHeight=1.6f,distances=new[]{1f,2f},aimHeights=new[]{1.2f,.8f},wholeArmOffset=new[]{.06f,.07f},minimumArmClearance,screenshots=Directory.GetFiles(Out,"*.png").Select(Path.GetFileName).ToArray()};
            File.WriteAllText(Out+"Verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
        }
        finally{
            a.StopWalking();a.transform.SetPositionAndRotation(startPos,startRot);a.viewer=viewer;a.pointTarget=point;a.turnSpeed=turn;a.walkSpeed=speed;a.SetGesture(gesture);typeof(NpcGuideController).GetField("waypoint",Private).SetValue(a,waypoint);typeof(NpcGuideController).GetField("<Walking>k__BackingField",Private).SetValue(a,walking);
            a.body.localPosition=bodyPos;a.visual.localPosition=visualPos;a.visual.localRotation=visualRot;
            for(int i=0;i<joints.Length;i++){joints[i].localRotation=rotations[i];joints[i].localScale=scales[i];}
            foreach(var bubble in bubbleStates)if(bubble.Key!=null)bubble.Key.SetActive(bubble.Value);
            foreach(var b in controls)if(b.Key!=null)b.Key.enabled=b.Value;
            foreach(var l in layers)if(l.Key!=null)l.Key.layer=l.Value;
            Object.DestroyImmediate(cameraGo);Object.DestroyImmediate(viewerGo);Object.DestroyImmediate(targetGo);
        }
    }
}

// READ-ONLY in Edit Mode. Play Mode injects tracking-space poses and restores inputs in finally.
// Run Main once in Edit Mode, then in a fresh Play Mode (timeout 240). Writes BodyJump evidence only.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BabelBlockout;
using BabelBlockout.LavaBody;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using Object=UnityEngine.Object;

public static class VerifyLavaBodyJump
{
    const string Output="Design/Babel_Blockout/LavaTrial/BodyJump/";
    static LavaBodyJump jump; static LavaTrialFlight flight; static XROrigin rig;
    static Vector3 head; static Quaternion rotation; static float handL, handR; static bool testedFlapCap;
    static List<object> checks = new List<object>();
    static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    static void Record(string name,object data){checks.Add(new{name,data});Write("Progress.json",new{checks});}
    static void Write(string name,object data){Directory.CreateDirectory(Output);File.WriteAllText(Output+name,Newtonsoft.Json.JsonConvert.SerializeObject(data,Newtonsoft.Json.Formatting.Indented));}
    public static async Task<object> Main()
    {
        checks.Clear();testedFlapCap=false;handL=handR=0;
        Require(SceneManager.GetActiveScene().name=="03_LavaPillar_Blockout","03 must be active");
        jump=Object.FindAnyObjectByType<LavaBodyJump>();flight=Object.FindAnyObjectByType<LavaTrialFlight>();
        Require(jump && flight,"Body/flight components missing");rig=jump.origin;
        Require(rig.GetComponent<CharacterController>().minMoveDistance==0,"Submillimetre carry must be retained");
        Require(jump.landingSurfaces.Length==11 && jump.landingSurfaces.All(s=>s),"11 landing surfaces");
        Require(jump.aimRing && jump.edgeRing && jump.vignette && jump.targetLabel,"Cues missing");
        Require(rig.GetComponent<LavaBodyLocomotionLock>(),"Scene-local locomotion lock missing");
        Require(rig.GetComponentsInChildren<LocomotionProvider>(true).All(p=>p is SnapTurnProvider || p is ContinuousTurnProvider || !p.enabled),"Translation provider enabled");
        Require(rig.GetComponentsInChildren<SnapTurnProvider>(true).Any(p=>p.enabled),"Snap turn must remain enabled");
        Require(!rig.GetComponent<EditorSimulatorWalking>().enabled,"Editor walking disabled only on A1 rig");
        Require(Object.FindObjectsByType<LavaMovingPlatform>().Length==4,"Four moving pillars preserved");
        var goal=Object.FindAnyObjectByType<LavaTrialGoal>();
        Require(goal && goal.flight==flight && goal.goalPlatform && goal.returnPortal && goal.shardAnchor,"Progression references preserved");
        var plaque=Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include).FirstOrDefault(c=>c.name=="Body hop | paper instructions"&&!c.gameObject.activeSelf&&c.transform.parent==jump.aimRing.transform.parent);
        Require(plaque && plaque.GetComponentsInChildren<TMPro.TMP_Text>(true).Any(t=>t.text.Contains("Make sure your play area is clear")),"English paper instructions missing");
        Record("Scene configuration",new{surfaces=11,moving=4,translationDisabled=true,snapTurn=true});
        if(!Application.isPlaying){var result=new{passed=true,mode="Edit Mode configuration",checks};Write("Configuration.json",result);return result;}
        Require(!TrialProgress.HasA1Fragment,"Fresh Play Mode required");
        // Isolate A1: reproduce the prerequisite earned in the pool, never grant the A1 reward.
        if(!TrialProgress.HasPoolFragment)
            typeof(TrialProgress).GetMethod("TryCollectFragment",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)
                .Invoke(null,new object[]{TrialProgress.PoolFragment});
        Require(TrialProgress.HasPoolFragment,"A1 mainline prerequisite");
        Record("Fixture: prior pool fragment",new{TrialProgress.HasPoolFragment,a1RewardPreGranted=false});
        var disabled=new List<Behaviour>();
        foreach(var b in rig.GetComponentsInChildren<Behaviour>(true))
            if(b.enabled && b.GetType().Name.Contains("TrackedPoseDriver")){disabled.Add(b);b.enabled=false;}
        head=rig.transform.InverseTransformPoint(rig.Camera.transform.position);head.y=1.65f;
        rotation=Quaternion.Inverse(rig.transform.rotation)*rig.Camera.transform.rotation;handL=handR=0;Pose();
        var move=rig.GetComponentInChildren<ContinuousMoveProvider>(true);
        var originalLeft=move.leftHandMoveInput;var originalRight=move.rightHandMoveInput;
        var keyboard=Keyboard.current;bool added=keyboard==null;if(added)keyboard=InputSystem.AddDevice<Keyboard>();
        try
        {
            await Wait(()=>!PortalSceneTransition.IsActive && flight.IsGrounded,10,"Initial grounded");
            await Frames(.6f);
            Require(!goal.returnPortal.IsLit && !TrialProgress.HasA1Fragment,"Reward locked before route");
            int count=flight.JumpCount;
            // Slow crouch, fast return stops at standing height; pitch rotation changes no height.
            await HeightRamp(1.15f,.5f);await HeightRamp(1.65f,.14f);await Frames(.3f);
            Require(flight.JumpCount==count,"Crouch-to-standing false positive");
            var savedRotation=rotation;
            for(int i=0;i<18;i++){rotation=savedRotation*Quaternion.Euler(i%2==0?45:-45,0,0);Pose();await Frame();}
            rotation=savedRotation;Pose();await Frames(.3f);
            Require(flight.JumpCount==count,"Nodding false positive");
            Record("(b) crouch and nod rejected",new{jumps=flight.JumpCount,baseline=jump.BaselineHeight});
            // Flap gesture rules on the ground: grounded flaps add no reach and never launch.
            int g=jump.FlapGestures;
            await Flap(2.2f,false);handL=handR=0;Pose();await Frames(.3f);
            Require(jump.FlapGestures==g,"Single-hand swing counted as flap");
            await Flap(.6f);handL=handR=0;Pose();await Frames(.3f);
            Require(jump.FlapGestures==g,"Slow swing counted as flap");
            await Flap(2.2f);handL=handR=0;Pose();await Frames(.3f);
            Require(jump.FlapGestures==g+1&&flight.JumpCount==count&&jump.FlapsUsed==0,"Two-hand swing not recognised, or launched/added reach on ground");
            Record("(c) single-hand and slow swings rejected; two-hand swing recognised",new{gestures=jump.FlapGestures-g});
            move.leftHandMoveInput=new XRInputValueReader<Vector2>("verification stick"){inputSourceMode=XRInputValueReader.InputSourceMode.ManualValue,manualValue=Vector2.one};
            move.rightHandMoveInput=new XRInputValueReader<Vector2>("verification stick"){inputSourceMode=XRInputValueReader.InputSourceMode.ManualValue,manualValue=Vector2.one};
            Vector3 before=rig.transform.position;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space,Key.W));
            flight.RequestJump();flight.SetGlide(true);await Frames(.7f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            Require(flight.JumpCount==count && Vector3.Distance(before,rig.transform.position)<.03f,"Joystick or legacy jump moved the rig");
            move.leftHandMoveInput=originalLeft;move.rightHandMoveInput=originalRight;
            Record("(f) stick, WASD, Space and legacy leap API blocked",new{drift=Vector3.Distance(before,rig.transform.position),jumps=flight.JumpCount});
            // No aim: an actual detected hop must remain local and land on the same slab.
            var p1=Cap("P01");Face(-Vector3.forward);await Frames(.2f);
            Require(!jump.PreviewTarget,"No target behind entry");before=rig.transform.position;
            await Hop(null,0);
            Require(Vector3.ProjectOnPlane(rig.transform.position-before,Vector3.up).magnitude<.03f,"No-target hop translated");
            Record("No target = local hop",new{jumps=flight.JumpCount});
            Face(p1.bounds.center-rig.Camera.transform.position);await Frames(.2f);await Capture();
            // Room-scale movement within entry, with no rig teleport or joystick walking.
            await RoomWalk(new Vector3(0,0,2.6f),1.5f);
            Face(p1.bounds.center-rig.Camera.transform.position);await Frames(.5f);
            Require(jump.PreviewTarget==p1,"P01 should be previewed");
            int resets=flight.ResetCount;int flapsBefore=jump.TotalFlaps;
            Require(jump.PreviewFlapsNeeded>=1&&jump.PreviewFlapsNeeded<=jump.maxFlaps,"Entry gap should need 1.."+jump.maxFlaps+" flaps, got "+jump.PreviewFlapsNeeded);
            await Hop(p1,0,true);
            await Wait(()=>flight.ResetCount>resets,7,"Unassisted far leap misses and resets");
            await Wait(()=>!flight.IsResetting && flight.IsGrounded,6,"Fall fade recovers at entry");
            Require(jump.TotalFlaps==flapsBefore,"No arm swing must not flap");
            Record("(b) far target without flapping falls and fades to entry",new{resets=flight.ResetCount});
            // Matched assisted attempt from the same physical starting point.
            await RoomWalk(new Vector3(0,0,2.6f),1.5f);
            await Hop(p1,-1);
            Require(jump.TotalFlaps>flapsBefore,"Flaps did not register");
            Record("(d) same far target reached by hop + flaps",new{surface=flight.GroundCollider.name,jumps=flight.JumpCount,flaps=jump.TotalFlaps-flapsBefore});
            await CenterOn(p1);
            await RoomWalk(p1.bounds.center+Vector3.right*.96f,2);
            await Frames(.12f);Require(jump.EdgeWarning&&jump.edgeRing.enabled,"Room-scale edge warning missing");
            int edgeResets=flight.ResetCount;
            await RoomWalk(p1.bounds.center+Vector3.right*1.45f,1);
            await Wait(()=>flight.ResetCount>edgeResets,7,"Walking off cap triggers fade reset");
            await Wait(()=>!flight.IsResetting&&flight.IsGrounded,5,"Edge fall returns to entrance");
            Record("Room-scale edge warning and walk-off reset",new{warning=true,resets=flight.ResetCount});
            await RoomWalk(new Vector3(0,0,2.6f),2);await Hop(p1,-1);
            int courseResets=flight.ResetCount;
            // Center the tracked head once by room-scale steps on each cap; never teleport origin.
            await CenterOn(p1);
            var needs=new List<string>();
            for(int i=2;i<=9;i++)
            {
                var cap=Cap("P"+i.ToString("00"));
                if(i==3&&!testedFlapCap)
                {
                    // Extra flaps beyond the cap must be ignored; the leap still lands.
                    Face(jump.SafePoint(cap,Vector3.zero)-rig.Camera.transform.position);await Frames(.2f);
                    int used=await Hop(cap,jump.maxFlaps+2);Require(used==jump.maxFlaps,"Flap cap: used "+used);
                    testedFlapCap=true;Record("(e) flap cap holds",new{max=jump.maxFlaps,attempted=jump.maxFlaps+2});
                }
                else
                {
                    Face(jump.SafePoint(cap,Vector3.zero)-rig.Camera.transform.position);await Frames(.2f);
                    needs.Add(cap.transform.parent.name.Split('|')[0].Trim()+":"+jump.PreviewFlapsNeeded);
                    if(i==2)Require(jump.PreviewFlapsNeeded==2,"Typical centre-to-centre gap should need 2 flaps, got "+jump.PreviewFlapsNeeded);
                    await Hop(cap,-1);
                }
                await CenterOn(cap);
                var moving=cap.GetComponentInParent<LavaMovingPlatform>();
                if(moving)
                {
                    var local=moving.transform.InverseTransformPoint(rig.Camera.transform.position);var platform=moving.transform.position;
                    await Frames(.9f);float drift=Vector3.Distance(local,moving.transform.InverseTransformPoint(rig.Camera.transform.position));
                    Require(flight.StandingPlatform==moving && drift<.16f,"Moving cap carry failed "+cap.transform.parent.name+" drift="+drift);
                    Record("(d) moving pillar landing and ride",new{pillar=cap.transform.parent.name,drift,travelled=Vector3.Distance(platform,moving.transform.position)});
                }
            }
            Record("Flaps needed per gap from cap centre",new{needs});
            await Hop(goal.goalPlatform,-1);
            await RoomWalk(goal.shardAnchor.position,2.8f);
            await Wait(()=>TrialProgress.HasA1Fragment,4,"Grounded shard pickup");
            Require(TrialProgress.IsA1Complete && !goal.shardVisual.activeSelf && flight.ResetCount==courseResets,"Nine pillar route/reward");
            Record("(f) P01–P09 and shard",new{courseResets=flight.ResetCount-courseResets,fragment=TrialProgress.HasA1Fragment});
            await Wait(()=>goal.returnPortal.IsLit && !goal.returnPortal.IsOpening,5,"Return door ready");
            var front=goal.returnPortal.transform.TransformPoint(new Vector3(0,0,-.65f));
            await RoomWalk(front,3);
            var back=goal.returnPortal.transform.TransformPoint(new Vector3(0,0,.45f));
            await RoomWalk(back,2,true);
            await Wait(()=>PortalSceneTransition.IsActive,3,"Room-scale gate crossing");
            jump.ClearPoseInjection();
            await Wait(()=>SceneManager.GetActiveScene().name=="02_Village_Blockout",20,"Return to courtyard");
            await Wait(()=>!PortalSceneTransition.IsActive,10,"Return fade complete");
            var sequence=Object.FindAnyObjectByType<TrialPortalSequence>();
            await Wait(()=>sequence&&sequence.portals[1].IsLit&&!sequence.portals[1].IsOpening,5,"A2 awakening completes");
            Require(sequence && sequence.PassedCount==1 && sequence.portals[0].IsPassed && sequence.portals[1].IsLit && !sequence.portals[1].sealBlocker.enabled,"A1 passed and A2 unlocked");
            Require(sequence.portals.Skip(2).All(p=>!p.IsLit && p.sealBlocker.enabled),"Later doors stay sealed");
            Require(!Object.FindAnyObjectByType<LavaBodyLocomotionLock>(),"A1 body controls leaked into village");
            Record("(f) returned to village, A2 unlocked",new{sequence.PassedCount,fragment=TrialProgress.HasA1Fragment});
            var result=new{passed=true,mode="Editor Play Mode injected tracked poses; no course origin teleports",checks,questHardwareTested=false};Write("PlayMode.json",result);return result;
        }
        catch(Exception e)
        {
            Write("PlayMode.json",new{passed=false,error=e.Message,checks,scene=SceneManager.GetActiveScene().path,
                eye=rig?rig.Camera.transform.position.ToString("F3"):"destroyed",ground=flight&&flight.GroundCollider?flight.GroundCollider.name:"none",target=jump&&jump.FlightTarget?jump.FlightTarget.transform.parent.name:"none"});throw;
        }
        finally
        {
            if(jump)jump.ClearPoseInjection();foreach(var b in disabled)if(b)b.enabled=true;
            if(move){move.leftHandMoveInput=originalLeft;move.rightHandMoveInput=originalRight;}
            if(keyboard!=null)InputSystem.QueueStateEvent(keyboard,new KeyboardState());if(added&&keyboard!=null)InputSystem.RemoveDevice(keyboard);
        }
    }
    static BoxCollider Cap(string prefix)=>jump.landingSurfaces.Single(s=>s.name.StartsWith("Landing cap")&&s.transform.parent.name.StartsWith(prefix));
    static void Face(Vector3 worldDirection){worldDirection.y=0;rotation=Quaternion.LookRotation(rig.transform.InverseTransformDirection(worldDirection));Pose();}
    static void Pose()
    {
        if(!jump)return;var shoulder=head-Vector3.up*.28f;
        var right=rotation*Vector3.right;
        jump.InjectPose(head,rotation,shoulder-right*.45f+Vector3.up*handL,shoulder+right*.45f+Vector3.up*handR);
    }
    // One down-swing from above the shoulder: speed in m/s, optional single hand.
    static async Task Flap(float speed,bool both=true)
    {
        float top=.25f,bottom=-.25f;
        for(float y=handL;y<top;){y=Mathf.Min(top,y+1.6f*Time.deltaTime);handL=y;if(both)handR=y;Pose();await Frame();}
        for(float y=top;y>bottom;){y=Mathf.Max(bottom,y-speed*Mathf.Max(Time.deltaTime,.008f));handL=y;if(both)handR=y;Pose();await Frame();}
        handL=bottom;if(both)handR=bottom;Pose();await Frame();
    }
    static async Task Frame(){int f=Time.frameCount;while(Time.frameCount==f)await Task.Delay(5);}
    static async Task Frames(float seconds){float end=Time.time+seconds;while(Time.time<end){Pose();await Frame();}}
    static async Task Wait(Func<bool> condition,float seconds,string message)
    {float end=Time.realtimeSinceStartup+seconds;while(!condition()&&Time.realtimeSinceStartup<end){Pose();await Frame();}Require(condition(),message);}
    static async Task HeightRamp(float value,float seconds)
    {float initial=head.y,start=Time.time;while(Time.time-start<seconds){head.y=Mathf.Lerp(initial,value,(Time.time-start)/seconds);Pose();await Frame();}head.y=value;Pose();await Frame();}
    // flaps: -1 = as many as the preview label asks for.
    static async Task<int> Hop(BoxCollider target,int flaps,bool allowMiss=false)
    {
        handL=handR=0;head.y=1.65f;Pose();await Wait(()=>flight.IsGrounded&&!flight.IsResetting,5,"Grounded before hop");await Frames(.55f);
        if(target){Face(jump.SafePoint(target,Vector3.zero)-rig.Camera.transform.position);await Frames(.15f);Require(jump.PreviewTarget==target,"Aim selected "+(jump.PreviewTarget?jump.PreviewTarget.transform.parent.name:"none")+" instead of "+target.transform.parent.name);}
        int need=jump.PreviewFlapsNeeded;if(flaps<0)flaps=need;
        int before=flight.JumpCount;float t=Time.time;
        while(flight.JumpCount==before && Time.time-t<.25f){head.y=1.65f+Mathf.Min(.16f,(Time.time-t)*1.6f);Pose();await Frame();}
        Require(flight.JumpCount==before+1,"Physical hop not detected; rise="+(head.y-jump.BaselineHeight)+" speed="+jump.HeadVerticalSpeed);
        await HeightRamp(1.65f,.18f);
        for(int i=0;i<flaps&&!flight.IsGrounded&&!flight.IsResetting;i++)await Flap(2.2f);
        int used=jump.FlapsUsed;
        await Wait(()=>flight.IsGrounded||flight.IsResetting,6,"Hop settles");handL=handR=0;Pose();
        if(!allowMiss&&target){Require(jump.SurfaceFor(flight.GroundCollider)==target,"Landed wrong surface for "+target.transform.parent.name+": "+(flight.GroundCollider?flight.GroundCollider.name:"none")+" need="+need+" used="+used);Require(!flight.IsResetting,"Unexpected fall");}
        Record("Hop",new{target=target?target.transform.parent.name:"none",need,flapsUsed=used,landed=flight.GroundCollider?flight.GroundCollider.name:"none"});
        return used;
    }
    static async Task CenterOn(BoxCollider cap){await RoomWalk(cap.bounds.center,2);await Frames(.5f);}
    static async Task RoomWalk(Vector3 world,float timeout,bool stopAtTransition=false)
    {
        float end=Time.realtimeSinceStartup+timeout+Vector3.ProjectOnPlane(world-rig.Camera.transform.position,Vector3.up).magnitude/.8f;
        float last=Time.time;
        while(Time.realtimeSinceStartup<end)
        {
            if(stopAtTransition&&PortalSceneTransition.IsActive)return;
            var delta=Vector3.ProjectOnPlane(world-rig.Camera.transform.position,Vector3.up);
            if(delta.magnitude<.05f)return;
            float dt=Mathf.Max(Time.deltaTime,Time.time-last);last=Time.time;
            head+=rig.transform.InverseTransformVector(Vector3.ClampMagnitude(delta,.8f*dt));Pose();await Frame();
        }
        Require(Vector3.ProjectOnPlane(world-rig.Camera.transform.position,Vector3.up).magnitude<.1f,"Room walk timed out");
    }
    static async Task Capture()
    {
        var save=rotation;rotation*=Quaternion.Euler(10,0,0);Pose();await Frames(.1f);
        var camera=rig.Camera;var rt=RenderTexture.GetTemporary(1440,1000,24);var tex=new Texture2D(1440,1000,TextureFormat.RGB24,false);
        var old=RenderTexture.active;var target=camera.targetTexture;var stereo=camera.stereoTargetEye;float aspect=camera.aspect;
        try{camera.stereoTargetEye=StereoTargetEyeMask.None;camera.aspect=1.44f;camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1440,1000),0,0);tex.Apply();Directory.CreateDirectory(Output);File.WriteAllBytes(Output+"BodyJump_Preview.png",tex.EncodeToPNG());}
        finally{camera.targetTexture=target;camera.stereoTargetEye=stereo;camera.aspect=aspect;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);rotation=save;Pose();}
    }
}

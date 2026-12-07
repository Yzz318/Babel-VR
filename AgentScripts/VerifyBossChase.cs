// READS Boss scene; in PLAY MODE simulates a separate head proxy, then restores runtime state.
// Writes report + screenshot only to Design/Babel_Blockout/BossChase/. No scene saves.
// unity cmd script run --file AgentScripts/VerifyBossChase.cs --entry VerifyBossChase.Main --timeout 120
// Run once in Edit Mode for structure; then in a fresh Boss Play session for all behavior checks.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using BabelBlockout.Boss;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class VerifyBossChase
{
    const string Out="Design/Babel_Blockout/BossChase/";
    static readonly List<string> results=new List<string>();
    static void Check(bool ok,string description){if(!ok)throw new Exception(description);results.Add("PASS "+description);}
    static void Capture(BossChaseController c)
    {
        var go=new GameObject("Boss verification camera");var camera=go.AddComponent<Camera>();camera.enabled=false;
        camera.GetUniversalAdditionalCameraData().allowXRRendering=false;camera.fieldOfView=52;camera.nearClipPlane=.03f;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.055f,.075f,.09f);
        var center=c.actor.position+Vector3.up*1.35f;
        camera.transform.position=center-c.actor.forward*3.7f+Vector3.up*.25f;camera.transform.LookAt(center);
        var rt=RenderTexture.GetTemporary(1200,1200,24);var active=RenderTexture.active;
        var image=new Texture2D(1200,1200,TextureFormat.RGB24,false);
        var rigRenderers=c.origin.GetComponentsInChildren<Renderer>(true).ToDictionary(r=>r,r=>r.forceRenderingOff);
        foreach(var r in rigRenderers.Keys)r.forceRenderingOff=true;
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1200,1200),0,0);image.Apply();File.WriteAllBytes(Out+"BossFront.png",image.EncodeToPNG());}
        finally{foreach(var r in rigRenderers)r.Key.forceRenderingOff=r.Value;RenderTexture.active=active;camera.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(image);Object.DestroyImmediate(go);}
    }
    public static async Task<object> Main()
    {
        results.Clear();Directory.CreateDirectory(Out);
        Check(SceneManager.GetActiveScene().path=="Assets/Scenes/Boss.unity","Boss scene active");
        var c=Object.FindAnyObjectByType<BossChaseController>();Check(c!=null,"Battle controller exists");
        Check(SceneManager.GetActiveScene().GetRootGameObjects().Count(g=>g.name=="Boss Chase | room-scale")==1,"Single Boss installation after repeat runs");
        Check(c.origin&&c.head&&c.entry&&c.actor&&c.paper&&c.boundary&&c.startRing&&c.dashLine&&c.prompt&&c.audioSource,"All scene references assigned");
        Check(c.head==c.origin.Camera.transform,"Uses existing XR camera");
        Check(c.arenaSize==new Vector2(2.5f,2.5f),"Default battle area 2.5 x 2.5m");
        var surfaces=c.paper.surfaces;
        Check(surfaces.Length==8&&surfaces.All(r=>r&&r.sharedMaterial&&r.sharedMaterial.GetTexture("_BaseMap")&&r.GetComponent<MeshFilter>().sharedMesh.subMeshCount==2),"Eight textured double-sided paper parts and rims");
        Check(surfaces.All(r=>r.sharedMaterial.shader.isSupported),"Paper shader supported");
        Check(c.paper.leftSafeOffsets.Length>1&&c.paper.rightSafeOffsets.Length>1,"Pupils have alpha-constrained tracking offsets");
        var names=c.translationControls.Select(b=>b.GetType().Name).ToArray();
        Check(names.Contains("DynamicMoveProvider")&&names.Contains("TeleportationProvider")&&names.Contains("GrabMoveProvider")&&names.Contains("TwoHandedGrabMoveProvider")&&names.Contains("EditorSimulatorWalking"),"Translation, teleport, grab and simulator walking covered");
        Check(!names.Any(n=>n.Contains("Turn")),"Turning retained");
        if(!Application.isPlaying)return new{passed=true,mode="Edit",checks=results.ToArray()};
        c.EndBattle();
        var originalHead=c.head;var originalViewer=c.paper.viewer;var originalEvent=c.onBossDefeated;
        var controls=c.translationControls.ToDictionary(b=>b,b=>b.enabled);
        var originPosition=c.origin.transform.position;var headPosition=originalHead.position;
        var parentPosition=originalHead.parent.position;
        float survival=c.survivalSeconds,chase=c.chaseSeconds;int goal=c.dodgesToWin;
        var proxy=new GameObject("Simulated room-scale head | verification");int eventCount=0,samples=0;
        float minimumSpawn=float.MaxValue,maxExcursion=0;int stillCatches=0,dodges=0;
        Action step=()=>{
            c.Tick(.02f);samples++;
            if(c.BattleActive){float d=Vector3.Distance(c.actor.position,c.ClampToArena(c.actor.position));maxExcursion=Mathf.Max(maxExcursion,d);if(d>.003f)throw new Exception("Boss left arena");}
        };
        Action<int> ticks=count=>{for(int i=0;i<count;i++)step();};
        Action start=()=>{
            c.EndBattle();proxy.transform.position=c.entry.position+Vector3.up*1.65f;c.head=proxy.transform;
            if(!c.BeginBattle())throw new Exception("Could not begin test battle");
            minimumSpawn=Mathf.Min(minimumSpawn,Vector3.Distance(c.actor.position,c.Floor(proxy.transform.position)));
        };
        try
        {
            c.manualSimulation=true;c.head=proxy.transform;c.paper.viewer=proxy.transform;c.onBossDefeated=new UnityEvent();c.onBossDefeated.AddListener(()=>eventCount++);
            c.survivalSeconds=0;c.dodgesToWin=999;
            proxy.transform.position=c.entry.position+Vector3.up*1.65f;proxy.transform.rotation=c.entry.rotation;
            c.EndBattle();ticks(25);Check(!c.BattleActive,"Entry countdown prevents immediate attack");
            ticks(160);Check(c.BattleActive,"Standing in entry starts battle after countdown");
            await Task.Delay(350);
            Check(controls.All(p=>!p.Key.enabled),"All translation controls disabled during battle");
            int before=c.Catches;for(int i=0;i<1000&&c.Catches==before;i++)step();
            Check(c.Catches==before+1&&c.RemainingChances==c.chances-1,"Stationary player caught and loses exactly one chance");stillCatches++;
            Check(Vector3.Distance(c.actor.position,c.Floor(proxy.transform.position))>=c.minimumSpawnDistance,"Catch repels Boss beyond minimum distance");
            ticks(70);Check(c.Catches==before+1,"Invincibility prevents repeated damage");
            for(int i=0;i<3000&&c.BattleActive;i++)step();
            Check(!c.BattleActive&&c.RemainingChances==0,"Exhausted chances reset battle without teleport");
            Check(controls.All(p=>p.Key.enabled==p.Value),"Controls restored after loss (including initially disabled)");
            start();
            var pos=c.actor.position;int caught=c.Catches;
            proxy.transform.position=c.Center+Vector3.right*4+Vector3.up*1.65f;ticks(100);
            Check(c.Outside&&c.actor.position==pos&&c.Catches==caught,"Leaving arena pauses pursuit and damage");
            // One default dash: lock at center, then move the simulated head sideways 1.05m.
            start();
            for(int i=0;i<300&&c.Phase!=BossPhase.Dash;i++)step();
            Check(c.Phase==BossPhase.Dash,"Chase -> one-second warning -> locked dash");
            var locked=c.LockedTarget;var direction=(locked-c.actor.position).normalized;var lateral=new Vector3(-direction.z,0,direction.x);
            var sidestep=c.Center+lateral*1.05f;
            Check(c.Contains(sidestep),"1.05m side-step fits default room");
            caught=c.Catches;proxy.transform.position=sidestep+Vector3.up*1.65f;
            for(int i=0;i<150&&c.Phase==BossPhase.Dash;i++)step();
            Check(c.Catches==caught&&c.Dodges==1&&c.LockedTarget==locked,"Side-step >=1m avoids locked dash and counts once");dodges=c.Dodges;
            Check(c.Phase==BossPhase.Recovery,"Dash enters recovery");
            // Continue the real loop. Move only the head proxy to make room during recovery,
            // then choose a legal side-step clear of the locked dash line.
            c.dodgesToWin=goal;
            for(int attempt=1;attempt<goal;attempt++)
            {
                var roomPoints=new List<Vector3>();
                for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)roomPoints.Add(c.Center+c.entry.rotation*new Vector3(x*1.15f,0,z*1.15f));
                var resetPoint=roomPoints.OrderByDescending(p=>(p-c.actor.position).sqrMagnitude).First();
                resetPoint=c.actor.position+Vector3.ClampMagnitude(resetPoint-c.actor.position,2.4f);
                proxy.transform.position=resetPoint+Vector3.up*1.65f;
                for(int i=0;i<350&&c.Phase!=BossPhase.Dash&&c.Phase!=BossPhase.Defeated;i++)step();
                if(c.Phase==BossPhase.Defeated)break;
                if(c.Phase!=BossPhase.Dash)throw new Exception("Next dash missing");
                direction=(c.LockedTarget-c.actor.position).normalized;lateral=new Vector3(-direction.z,0,direction.x);
                var destination=roomPoints.Where(p=>Vector3.Distance(p,c.LockedTarget)>=1f)
                    .OrderByDescending(p=>Vector3.Cross(p-c.actor.position,direction).magnitude).First();
                proxy.transform.position=destination+Vector3.up*1.65f;
                for(int i=0;i<150&&c.Phase==BossPhase.Dash;i++)step();
                dodges=c.Dodges;
            }
            Check(c.Phase==BossPhase.Defeated&&c.Dodges>=goal&&eventCount==1,"Six dodges defeat Boss and invoke UnityEvent once (actual="+c.Dodges+", phase="+c.Phase+", events="+eventCount+")");
            ticks(100);Check(eventCount==1&&c.paper.retreat>=.99f,"Defeat effect completes without duplicate event");
            Check(controls.All(p=>p.Key.enabled==p.Value),"Controls restored after victory");
            start();c.survivalSeconds=.5f;ticks(30);
            Check(c.Phase==BossPhase.Defeated&&eventCount==2,"Survival timer alternative invokes victory");
            Check(maxExcursion<=.003f&&samples>500,"Boss remains inside arena across all simulated steps");
            Check(minimumSpawn>=c.minimumSpawnDistance,"Spawn separation >=1.5m");
            Check(c.origin.transform.position==originPosition&&originalHead.position==headPosition&&originalHead.parent.position==parentPosition,"Production XR origin and camera never moved by battle/tests");
            start();step();c.paper.SendMessage("LateUpdate");
            var walker=c.GetComponent<BossEditorHeadWalking>();var tracking=walker.trackingSpace;
            var keyboard=Keyboard.current;Keyboard testKeyboard=null;
            var proxyPosition=proxy.transform.position;
            try
            {
                testKeyboard=InputSystem.AddDevice<Keyboard>();testKeyboard.MakeCurrent();
                InputSystem.QueueStateEvent(testKeyboard,new KeyboardState(Key.RightArrow));InputSystem.Update();
                walker.trackingSpace=proxy.transform;c.manualSimulation=false;walker.SendMessage("LateUpdate");c.manualSimulation=true;
                Check(proxy.transform.position.x>proxyPosition.x,"Editor arrow key translates simulated head space with locomotion disabled");
            }
            finally
            {
                c.manualSimulation=true;walker.trackingSpace=tracking;proxy.transform.position=proxyPosition;
                // Clear only this test's accumulated offset without moving production tracking space.
                typeof(BossEditorHeadWalking).GetField("applied",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(walker,Vector3.zero);
                if(testKeyboard!=null)InputSystem.RemoveDevice(testKeyboard);if(keyboard!=null)keyboard.MakeCurrent();
            }
            Capture(c);
            Check(File.Exists(Out+"BossFront.png"),"Front screenshot saved");
            File.WriteAllLines(Out+"Verification.txt",results.Concat(new[]{"Editor deterministic Play Mode; samples="+samples+", max boundary excursion="+maxExcursion,"Guardian hardware + Quest haptics/performance: NOT TESTED"}));
            return new{passed=true,mode="Play",checks=results.ToArray(),samples,maxExcursion,minimumSpawn,defaultDodges=goal,eventCount};
        }
        catch(Exception e){File.WriteAllLines(Out+"Verification.txt",results.Concat(new[]{"FAIL "+e.Message}));throw;}
        finally
        {
            c.EndBattle();c.head=originalHead;c.paper.viewer=originalViewer;c.onBossDefeated=originalEvent;c.survivalSeconds=survival;c.chaseSeconds=chase;c.dodgesToWin=goal;c.manualSimulation=false;
            foreach(var pair in controls)if(pair.Key)pair.Key.enabled=pair.Value;Object.DestroyImmediate(proxy);
        }
    }
}

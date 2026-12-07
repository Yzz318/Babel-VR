// WRITES only the existing 03 scene and LavaBody-owned materials. Does not rebuild geometry.
// Edit Mode, 03 active, ALL loaded scenes clean. Idempotent. Saves 03 on success.
// unity cmd script run --file AgentScripts/InstallLavaBodyJump.cs --entry InstallLavaBodyJump.Main
using System;
using System.Linq;
using BabelBlockout;
using BabelBlockout.LavaBody;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using Object = UnityEngine.Object;

public static class InstallLavaBodyJump
{
    const string Path = "Assets/Scenes/03_LavaPillar_Blockout.unity";
    const string AssetsPath = "Assets/BabelBlockout/Scripts/LavaBody/";
    static Transform Child(Transform root,string name)
    { var t=root.Find(name);if(!t){t=new GameObject(name).transform;t.SetParent(root,false);}return t; }
    static Material Material(string name, string shader, Color color)
    {
        string path=AssetsPath+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(m,path);}
        m.shader=Shader.Find(shader);m.SetColor("_BaseColor",color);EditorUtility.SetDirty(m);return m;
    }
    static LineRenderer Line(Transform root,string name,Material material,float width)
    {
        var t=Child(root,name);var line=t.GetComponent<LineRenderer>();if(!line)line=t.gameObject.AddComponent<LineRenderer>();
        line.sharedMaterial=material;line.loop=true;line.useWorldSpace=true;line.widthMultiplier=width;
        line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;return line;
    }
    public static object Main()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Edit Mode required");
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("Unsaved scene preserved: "+SceneManager.GetSceneAt(i).path);
        var scene=SceneManager.GetActiveScene();if(scene.path!=Path)throw new Exception("03 must be active");
        var roots=scene.GetRootGameObjects();var rig=roots.SelectMany(g=>g.GetComponentsInChildren<XROrigin>(true)).Single();
        var flight=rig.GetComponent<LavaTrialFlight>();if(!flight)throw new Exception("Existing A1 flight required");
        var goal=roots.SelectMany(g=>g.GetComponentsInChildren<LavaTrialGoal>(true)).Single();
        var jump=rig.GetComponent<LavaBodyJump>();if(!jump)jump=Undo.AddComponent<LavaBodyJump>(rig.gameObject);
        jump.origin=rig;
        // Goal platform hands the thumbstick back for the walk to the return door.
        var goalWalk=rig.GetComponent<LavaBodyGoalWalk>();if(!goalWalk)goalWalk=Undo.AddComponent<LavaBodyGoalWalk>(rig.gameObject);goalWalk.goal=goal;EditorUtility.SetDirty(goalWalk);
        var controller=rig.GetComponent<CharacterController>();Undo.RecordObject(controller,"Preserve submillimetre platform carry");
        controller.minMoveDistance=0;EditorUtility.SetDirty(controller);
        jump.leftHand=rig.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Left Controller");
        jump.rightHand=rig.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Right Controller");
        jump.landingSurfaces=roots.SelectMany(g=>g.GetComponentsInChildren<BoxCollider>(true))
            .Where(c=>c.name.StartsWith("Landing cap |")||c.name=="Entry platform"||c.name=="Goal platform").OrderBy(c=>c.transform.parent.name).ToArray();
        if(jump.landingSurfaces.Length!=11)throw new Exception("Expected nine caps, entry and goal");
        foreach(var p in rig.GetComponentsInChildren<LocomotionProvider>(true))
            if(p is not SnapTurnProvider && p is not ContinuousTurnProvider){Undo.RecordObject(p,"A1 body locomotion");p.enabled=false;EditorUtility.SetDirty(p);}
        var walking=rig.GetComponent<EditorSimulatorWalking>();if(walking){walking.enabled=false;EditorUtility.SetDirty(walking);}
        if(!rig.GetComponent<LavaBodyLocomotionLock>())Undo.AddComponent<LavaBodyLocomotionLock>(rig.gameObject);
        var practice=roots.SelectMany(g=>g.GetComponentsInChildren<BabelBlockout.Narrative.LavaPractice>(true)).SingleOrDefault();
        if(practice){Undo.RecordObject(practice.gameObject,"Replace A/Space practice panel");practice.gameObject.SetActive(false);EditorUtility.SetDirty(practice.gameObject);}
        if(!rig.GetComponent<LavaBodyPractice>())Undo.AddComponent<LavaBodyPractice>(rig.gameObject);
        var root=roots.FirstOrDefault(g=>g.name=="A1 Body Jump | cues")??new GameObject("A1 Body Jump | cues");
        var ink=Material("A1 body ink","BabelBlockout/Lava Body Cue",Color.white);
        jump.aimRing=Line(root.transform,"Head aim | landing ring",ink,.045f);
        jump.edgeRing=Line(root.transform,"Room scale | edge warning",ink,.045f);
        jump.edgeRing.startColor=jump.edgeRing.endColor=new Color(1,.22f,.04f);jump.edgeRing.enabled=false;
        jump.aimArrow=Child(root.transform,"Landing diamond");
        var diamond=jump.aimArrow.GetComponent<LineRenderer>();if(!diamond)diamond=jump.aimArrow.gameObject.AddComponent<LineRenderer>();
        diamond.sharedMaterial=ink;diamond.loop=true;diamond.useWorldSpace=false;diamond.widthMultiplier=.035f;diamond.positionCount=4;
        diamond.SetPositions(new[]{new Vector3(0,0,.16f),new Vector3(.12f,0,0),new Vector3(0,0,-.16f),new Vector3(-.12f,0,0)});
        var label=Child(root.transform,"Aim label");var text=label.GetComponent<TextMeshPro>();if(!text)text=label.gameObject.AddComponent<TextMeshPro>();
        text.font=goal.pickupPrompt.GetComponentInChildren<TMP_Text>().font;text.fontSize=1.4f;text.alignment=TextAlignmentOptions.Center;
        text.color=new Color(1,.86f,.52f);text.rectTransform.sizeDelta=new Vector2(2.7f,.35f);jump.targetLabel=text;
        // Reuse the existing Canvas, replacing all cloned black-prompt children on every run.
        var plaque=VRControlsUIBuilder.PrepareBoard(root.transform,"Body hop | paper instructions",
            new Vector3(-1.2f,1.85f,3.8f),Quaternion.identity,2.65f,new Vector2(1200,480));
        // Shown only in the Y help (InstallNarrativeInput copies it); hidden in the world.
        plaque.gameObject.SetActive(false);
        VRControlsUIBuilder.Line(plaque,new Vector2(48,54),new Vector2(1152,51),
            new Vector2(1149,428),new Vector2(51,431),new Vector2(48,54));
        VRControlsUIBuilder.Text(plaque,"Heading",new Rect(90,82,1020,76),"LEAP WITH YOUR BODY",52,true);
        VRControlsUIBuilder.Text(plaque,"Instructions",new Rect(315,185,795,205),
            "Hop in place to leap\nSwing both arms down to flap\nMake sure your play area is clear",38);
        VRControlsUIBuilder.Line(plaque,new Vector2(177,190),new Vector2(192,196),
            new Vector2(198,211),new Vector2(192,226),new Vector2(177,232),
            new Vector2(162,226),new Vector2(156,211),new Vector2(162,196),new Vector2(177,190));
        VRControlsUIBuilder.Line(plaque,new Vector2(177,232),new Vector2(177,298));
        VRControlsUIBuilder.Line(plaque,new Vector2(105,245),new Vector2(177,251),new Vector2(249,245));
        VRControlsUIBuilder.Line(plaque,new Vector2(140,351),new Vector2(177,298),new Vector2(214,351));
        VRControlsUIBuilder.Line(plaque,new Vector2(269,340),new Vector2(269,207));
        VRControlsUIBuilder.Line(plaque,new Vector2(255,225),new Vector2(269,207),new Vector2(283,225));
        var shell=rig.Camera.transform.Find("A1 body | comfort vignette");
        if(!shell)
        {
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);shell=quad.transform;shell.SetParent(rig.Camera.transform,false);
            shell.name="A1 body | comfort vignette";Object.DestroyImmediate(quad.GetComponent<Collider>());
        }
        shell.localPosition=new Vector3(0,0,.25f);shell.localRotation=Quaternion.identity;shell.localScale=new Vector3(1.2f,1.2f,1);
        jump.vignette=shell.GetComponent<Renderer>();jump.vignette.sharedMaterial=Material("A1 body vignette","BabelBlockout/Lava Body Vignette",new Color(0,0,0,.2f));
        jump.vignette.shadowCastingMode=ShadowCastingMode.Off;shell.gameObject.SetActive(false);
        EditorUtility.SetDirty(jump);EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        return new {saved=scene.path,surfaces=jump.landingSurfaces.Length,bodyHop=true};
    }
}

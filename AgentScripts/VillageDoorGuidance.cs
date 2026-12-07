using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

public static class VillageDoorGuidance
{
    const string F="Assets/BabelBlockout/Village/LushPalace/";
    public static object Build()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play mode first.");
        var door=Object.FindObjectsByType<Transform>().First(t=>t.name=="Next interior warm doorway");
        if(door.parent.Find("Next doorway | warm guiding light")!=null)return "Door guidance already built";
        var rig=new GameObject("Next doorway | warm guiding light").transform;rig.SetParent(door.parent,false);
        var shader=Shader.Find("Babel/Guiding Amber Glow");if(shader==null)throw new Exception("Guiding shader missing.");
        var panel=new Material(shader){name="Warm interior doorway glow"};panel.SetColor("_Color",new Color(1.8f,.55f,.17f));panel.SetFloat("_Pulse",.045f);AssetDatabase.CreateAsset(panel,F+"Materials/Warm_Doorway_Glow.mat");
        var rim=new Material(shader){name="Amber doorway frame glow"};rim.SetColor("_Color",new Color(4.1f,2.0f,.40f));rim.SetFloat("_Pulse",.06f);AssetDatabase.CreateAsset(rim,F+"Materials/Amber_Doorframe_Glow.mat");
        door.GetComponent<Renderer>().sharedMaterial=panel;
        void Strip(Vector3 p,Vector3 s)
        {var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name="Thin amber frame light";g.transform.SetParent(rig,false);g.transform.position=p;g.transform.localScale=s;g.GetComponent<Renderer>().sharedMaterial=rim;Object.DestroyImmediate(g.GetComponent<Collider>());}
        for(int side=-1;side<=1;side+=2)Strip(new Vector3(side*1.86f,10.25f,24.14f),new Vector3(.09f,5.4f,.1f));
        Strip(new Vector3(0,12.96f,24.14f),new Vector3(3.8f,.1f,.1f));
        var point=new GameObject("Doorway warm bounce").AddComponent<Light>();point.transform.SetParent(rig,false);point.transform.position=new Vector3(0,10.4f,22.5f);point.type=LightType.Point;point.color=new Color(1,.63f,.24f);point.intensity=24;point.range=10;
        var spill=new GameObject("Door light spilling onto stair landing").AddComponent<Light>();spill.transform.SetParent(rig,false);spill.transform.position=new Vector3(0,11.8f,23.1f);spill.transform.LookAt(new Vector3(0,7.5f,15.8f));spill.type=LightType.Spot;spill.spotAngle=64;spill.innerSpotAngle=38;spill.intensity=38;spill.range=17;spill.color=new Color(1,.70f,.32f);spill.shadows=LightShadows.Soft;
        var frame=new GameObject("Royal arch warm wash").AddComponent<Light>();frame.transform.SetParent(rig,false);frame.transform.position=new Vector3(0,10.2f,18.8f);frame.type=LightType.Point;frame.color=new Color(1,.71f,.38f);frame.intensity=5;frame.range=6;
        // Tiny golden dust is visible close to the light without obscuring the doorway.
        var dustGo=new GameObject("Doorway golden dust");dustGo.transform.SetParent(rig,false);dustGo.transform.position=new Vector3(0,10.35f,23.7f);
        var ps=dustGo.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.startLifetime=4;main.startSpeed=.07f;main.startSize=new ParticleSystem.MinMaxCurve(.018f,.045f);main.startColor=new Color(1,.73f,.34f,.45f);main.maxParticles=60;main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emission=ps.emission;emission.rateOverTime=7;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(3.5f,4.5f,.5f);
        var texture=new Texture2D(32,32,TextureFormat.RGBA32,false);var pixels=new Color[1024];
        for(int y=0;y<32;y++)for(int x=0;x<32;x++){float r=Vector2.Distance(new Vector2(x+.5f,y+.5f),Vector2.one*16)/16;pixels[y*32+x]=new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-r),2));}
        texture.SetPixels(pixels);texture.Apply();string path=F+"Materials/Soft_Golden_Dust.png";File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);
        var mat=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")){name="Soft golden dust"};mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));mat.SetColor("_BaseColor",new Color(1,.72f,.3f,.5f));mat.SetFloat("_Surface",1);mat.SetFloat("_Blend",1);mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);mat.SetFloat("_DstBlend",(float)BlendMode.One);mat.SetFloat("_ZWrite",0);mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.renderQueue=3000;AssetDatabase.CreateAsset(mat,F+"Materials/Soft_Golden_Dust.mat");ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;
        foreach(var volume in Object.FindObjectsByType<Volume>())if(volume.sharedProfile.TryGet<Bloom>(out var bloom)){bloom.intensity.Override(.36f);bloom.threshold.Override(1.1f);EditorUtility.SetDirty(volume.sharedProfile);}
        AssetDatabase.SaveAssets();var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return new{door=door.name,effects="Breathing amber surface, lit frame, landing spotlight, gold dust",saved=true};
    }
}

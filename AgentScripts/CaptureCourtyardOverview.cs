using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;
public static class CaptureCourtyardOverview
{
    public static object Main()
    {
        var g=new GameObject("Temporary courtyard review");var cam=g.AddComponent<Camera>();cam.CopyFrom(Camera.main);cam.enabled=false;cam.tag="Untagged";cam.fieldOfView=65;
        cam.transform.position=new Vector3(-4.6f,3.7f,-.9f);cam.transform.LookAt(new Vector3(.7f,1.85f,7.4f));cam.GetUniversalAdditionalCameraData().renderPostProcessing=false;
        var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1600,1000,24);var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);
        try{cam.targetTexture=rt;cam.Render();cam.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();File.WriteAllBytes("Design/Babel_Blockout/ArcheryTrial/Courtyard_Overview.png",image.EncodeToPNG());return "Design/Babel_Blockout/ArcheryTrial/Courtyard_Overview.png";}
        finally{cam.targetTexture=null;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(image);Object.DestroyImmediate(g);}
    }
}

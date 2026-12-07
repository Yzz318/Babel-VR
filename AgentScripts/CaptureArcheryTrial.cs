using System.IO;
using UnityEngine;
public static class CaptureArcheryTrial
{
    public static object Main(string name="Gameplay")
    {
        var camera=Camera.main;
        var previous=camera.targetTexture;
        var active=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);
        var texture=new Texture2D(1440,900,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture=rt;camera.Render();camera.Render();RenderTexture.active=rt;
            texture.ReadPixels(new Rect(0,0,1440,900),0,0);texture.Apply();
            var path="Design/Babel_Blockout/ArcheryTrial/"+name+".png";
            File.WriteAllBytes(path,texture.EncodeToPNG());return new{path,frame=Time.frameCount};
        }
        finally{camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(texture);}
    }
}

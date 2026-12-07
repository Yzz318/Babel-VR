using System;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

public static class VillageWaterVisualCheck
{
    public static object Snapshot()
    {
        var g=new GameObject("Temporary waterfall verification camera");var c=g.AddComponent<Camera>();
        c.transform.position=new Vector3(14.9f,11.5f,16.5f);c.transform.LookAt(new Vector3(14.9f,11.5f,19.35f));c.fieldOfView=38;c.nearClipPlane=.1f;c.farClipPlane=50;
        c.GetUniversalAdditionalCameraData().renderPostProcessing=false;
        var rt=RenderTexture.GetTemporary(256,256,24,RenderTextureFormat.ARGB32);var old=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;
        var texture=new Texture2D(256,256,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,256,256),0,0);texture.Apply();
        string hash;using(var md5=MD5.Create())hash=BitConverter.ToString(md5.ComputeHash(texture.GetRawTextureData<byte>().ToArray()));
        string prior=SessionState.GetString("VillageWaterVisualCheck","");SessionState.SetString("VillageWaterVisualCheck",hash);
        Object.DestroyImmediate(texture);c.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(g);
        return new{frame=Time.frameCount,time=Time.time,hasPrevious=prior!="",pixelsChanged=prior!=""&&prior!=hash,hash};
    }
}

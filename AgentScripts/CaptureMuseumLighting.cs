var root=GameObject.Find("01 MUSEUM | BABEL BLOCKOUT");
if(root==null)throw new Exception("Open the museum blockout first.");
var cameras=root.GetComponentsInChildren<Camera>(true);
string output="Design/Babel_Blockout/";
void Capture(Camera c,string name)
{
    var rt=new RenderTexture(1400,900,24,RenderTextureFormat.ARGB32);
    var old=c.targetTexture;var active=RenderTexture.active;var texture=new Texture2D(1400,900,TextureFormat.RGB24,false);
    try{c.targetTexture=rt;c.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1400,900),0,0);texture.Apply();System.IO.File.WriteAllBytes(output+name,texture.EncodeToPNG());}
    finally{c.targetTexture=old;RenderTexture.active=active;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(texture);}
}
bool revised=root.GetComponentsInChildren<Light>().Any(l=>l.cookie!=null);
Capture(cameras.First(c=>c.name.StartsWith("02 Gallery")),revised?"Museum_Blocking_Lighting_After.png":"Museum_Blocking_Lighting_Before.png");
if(revised)Capture(Camera.main,"Museum_Blocking_Lighting_Entrance.png");
return revised?"Captured updated gallery and entrance":"Captured original gallery lighting";

var root=GameObject.Find("01 MUSEUM | THE BABEL COLLECTION");
if(root==null)throw new Exception("Open the final museum first.");
string output="Design/Babel_Blockout/";
System.IO.Directory.CreateDirectory(output);
var all=root.GetComponentsInChildren<Camera>(true);
void Capture(Camera c,string name)
{
    var rt=new RenderTexture(1600,1000,24,RenderTextureFormat.ARGBHalf);
    var previous=c.targetTexture;var previousActive=RenderTexture.active;
    var tex=new Texture2D(1600,1000,TextureFormat.RGB24,false);
    try
    {
        c.targetTexture=rt;c.Render();RenderTexture.active=rt;
        tex.ReadPixels(new Rect(0,0,1600,1000),0,0);tex.Apply();
        System.IO.File.WriteAllBytes(output+name,tex.EncodeToPNG());
    }
    finally
    {
        c.targetTexture=previous;RenderTexture.active=previousActive;
        rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
    }
}
Capture(all.First(c=>c.name.StartsWith("02 Hero")),"Museum_Final_Hero.png");
Capture(all.First(c=>c.name.StartsWith("03 Entrance")),"Museum_Final_Entrance.png");
Capture(all.First(c=>c.name.StartsWith("04 Detail")),"Museum_Final_Detail.png");
Capture(Camera.main,"Museum_Final_Game.png");
return new {hero=output+"Museum_Final_Hero.png",entrance=output+"Museum_Final_Entrance.png",detail=output+"Museum_Final_Detail.png",game=output+"Museum_Final_Game.png"};

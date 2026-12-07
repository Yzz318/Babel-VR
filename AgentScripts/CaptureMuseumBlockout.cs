var root=GameObject.Find("01 MUSEUM | BABEL BLOCKOUT");
if(root==null) throw new System.Exception("Museum scene is not open.");
var roof=root.transform.Find("02_Ceiling [hide for cutaway]").gameObject;
var east=root.transform.Find("01_Architecture/East wall [hide for cutaway]").gameObject;
var frontLeft=root.transform.Find("01_Architecture/Front wall left").gameObject;
var frontRight=root.transform.Find("01_Architecture/Front wall right").gameObject;
string output="Design/Babel_Blockout/";
void Capture(Camera c,string name)
{
    var rt=new RenderTexture(1280,800,24,RenderTextureFormat.ARGB32);
    var oldRT=c.targetTexture;
    var oldActive=RenderTexture.active;
    var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);
    try
    {
        c.targetTexture=rt; c.Render(); RenderTexture.active=rt;
        tex.ReadPixels(new Rect(0,0,1280,800),0,0); tex.Apply();
        System.IO.File.WriteAllBytes(output+name,tex.EncodeToPNG());
    }
    finally
    {
        c.targetTexture=oldRT; RenderTexture.active=oldActive;
        rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
    }
}
var cameras=root.GetComponentsInChildren<Camera>(true);
Capture(cameras.First(c=>c.name.StartsWith("02 Gallery")),"Museum_GalleryReveal.png");
Light inspectionLight=null;
try
{
    roof.SetActive(false); east.SetActive(false); frontLeft.SetActive(false); frontRight.SetActive(false);
    // Diagram-only fill; it is removed before the playable scene is saved.
    inspectionLight=new GameObject("Temporary cutaway inspection light").AddComponent<Light>();
    inspectionLight.type=LightType.Directional; inspectionLight.intensity=1.1f;
    inspectionLight.transform.rotation=Quaternion.Euler(45,-35,0);
    inspectionLight.shadows=LightShadows.None;
    var overview=cameras.First(c=>c.name.StartsWith("03 Cutaway"));
    overview.fieldOfView=36f;
    Capture(overview,"Museum_Cutaway.png");
}
finally
{
    if(inspectionLight!=null) UnityEngine.Object.DestroyImmediate(inspectionLight.gameObject);
    roof.SetActive(true); east.SetActive(true); frontLeft.SetActive(true); frontRight.SetActive(true);
}
if(!UnityEditor.EditorApplication.isPlaying)
    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(root.scene);
return new {reveal=output+"Museum_GalleryReveal.png",overview=output+"Museum_Cutaway.png"};

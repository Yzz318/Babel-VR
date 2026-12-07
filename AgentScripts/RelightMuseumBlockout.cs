if(UnityEditor.EditorApplication.isPlaying)throw new Exception("Stop Play mode before relighting.");
var root=GameObject.Find("01 MUSEUM | BABEL BLOCKOUT");
if(root==null||root.scene.path!="Assets/Scenes/01_Museum_Blockout.unity")throw new Exception("Open the original museum blockout first.");
string folder="Assets/BabelBlockout/Lighting";
System.IO.Directory.CreateDirectory(folder);
System.IO.Directory.CreateDirectory("Assets/BabelBlockout/Backup");
string backup=UnityEditor.AssetDatabase.GenerateUniqueAssetPath("Assets/BabelBlockout/Backup/01_Museum_Blockout_BeforeGalleryLighting.unity");
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(root.scene,backup,true);
var group=root.transform.Find("05_Lighting | warm focus + cool ambient");
var pipeline=(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
var pipelineSettings=new UnityEditor.SerializedObject(pipeline);
pipelineSettings.FindProperty("m_SupportsLightLayers").boolValue=true;
pipelineSettings.ApplyModifiedPropertiesWithoutUndo();
foreach(var renderer in root.transform.Find("03_Focal Painting | future portal").GetComponentsInChildren<Renderer>())
{
    UnityEditor.Undo.RecordObject(renderer,"Painting lighting layer");
    renderer.renderingLayerMask|=2u;
}
string GeometrySignature()
{
    var parts=root.GetComponentsInChildren<Transform>(true).Where(t=>!t.IsChildOf(group)).Select(t=>t.name+"|"+t.position.ToString("F5")+"|"+t.rotation.ToString("F5")+"|"+t.localScale.ToString("F5"));
    return string.Join("\n",parts);
}
string initialGeometry=GeometrySignature();
var lights=group.GetComponentsInChildren<Light>().Where(l=>l.type==LightType.Spot).OrderBy(l=>l.transform.position.x).ToArray();
var housings=group.GetComponentsInChildren<Transform>().Where(t=>t.name=="Main spotlight housing").OrderBy(t=>t.position.x).ToArray();
if(lights.Length!=2)throw new Exception("Expected the two original painting spotlights.");

// Project an asymmetric wallwasher distribution from the actual fixture position.
// The distance/cosine compensation prevents a bright top and a dark lower edge.
// Both beams blend across the center, avoiding the two-circle spotlight pattern.
Texture2D Cookie(Light lamp,bool left)
{
    const int n=512;float cone=Mathf.Tan(lamp.spotAngle*.5f*Mathf.Deg2Rad);
    var tex=new Texture2D(n,n,TextureFormat.RGBA32,false,true);
    var pixels=new Color[n*n];Vector3 origin=lamp.transform.position;
    for(int y=0;y<n;y++)for(int x=0;x<n;x++)
    {
        Vector3 dir=lamp.transform.rotation*new Vector3(((x+.5f)/n*2-1)*cone,((y+.5f)/n*2-1)*cone,1).normalized;
        float value=0;
        if(dir.z>.001f)
        {
            float distance=(7.65f-origin.z)/dir.z;
            Vector3 p=origin+dir*distance;
            float mx=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.27f,2.56f,Mathf.Abs(p.x)));
            float my=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.48f,1.73f,Mathf.Abs(p.y-2.55f)));
            float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.55f,.55f,p.x));
            float weight=left?1-blend:blend;
            float rangeFactor=Mathf.Pow(Mathf.Clamp01(1-Mathf.Pow(distance/lamp.range,4)),2);
            value=Mathf.Clamp01(mx*my*weight*distance*distance/(Mathf.Max(.02f,dir.z)*Mathf.Max(.02f,rangeFactor)*64f));
        }
        pixels[y*n+x]=new Color(value,value,value,value);
    }
    tex.SetPixels(pixels);tex.Apply();
    string path=folder+(left?"/Painting_Wallwash_Left.png":"/Painting_Wallwash_Right.png");
    System.IO.File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
    UnityEditor.AssetDatabase.ImportAsset(path);
    var importer=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
    importer.textureType=UnityEditor.TextureImporterType.Default;importer.sRGBTexture=false;
    importer.alphaSource=UnityEditor.TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=false;
    importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.mipmapEnabled=false;
    importer.textureCompression=UnityEditor.TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
    return UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
}

for(int i=0;i<lights.Length;i++)
{
    var l=lights[i];UnityEditor.Undo.RecordObject(l,"Museum painting lighting");UnityEditor.Undo.RecordObject(l.transform,"Aim museum spotlight");
    float x=i==0?-1.13f:1.13f;
    var target=new Vector3(x,2.55f,7.65f);
    float height=4.28f;
    float offset=(height-target.y)*Mathf.Tan(30*Mathf.Deg2Rad);
    l.transform.position=new Vector3(x,height,target.z-offset);l.transform.LookAt(target);
    l.name=i==0?"Painting wallwash | left | 30deg":"Painting wallwash | right | 30deg";
    l.spotAngle=140;l.innerSpotAngle=138;l.range=8;
    l.intensity=60;l.color=Color.white;l.useColorTemperature=true;l.colorTemperature=4000;
    l.shadows=LightShadows.Soft;l.shadowStrength=.7f;l.shadowBias=.025f;l.shadowNormalBias=.05f;
    l.cookie=Cookie(l,i==0);
    var data=l.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
    if(data==null)data=l.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
    data.renderingLayers=(UnityEngine.RenderingLayerMask)2;
    UnityEditor.EditorUtility.SetDirty(data);
    if(i<housings.Length)
    {
        UnityEditor.Undo.RecordObject(housings[i],"Place museum light housing");
        housings[i].position=l.transform.position+Vector3.up*.07f;
        housings[i].rotation=l.transform.rotation;
    }
    UnityEditor.EditorUtility.SetDirty(l);
}
var room=group.GetComponentsInChildren<Light>().First(l=>l.name=="Soft gallery bounce");
UnityEditor.Undo.RecordObject(room,"Gallery ambient fill");room.intensity=2.1f;room.color=new Color(.94f,.96f,1);room.shadows=LightShadows.None;
var entry=group.GetComponentsInChildren<Light>().First(l=>l.name=="Entry low fill");
UnityEditor.Undo.RecordObject(entry,"Entry ambient fill");entry.intensity=1.5f;entry.color=new Color(.88f,.93f,1);entry.shadows=LightShadows.None;
RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
RenderSettings.ambientLight=new Color(.25f,.26f,.28f);
if(initialGeometry!=GeometrySignature())throw new Exception("Non-lighting geometry changed unexpectedly.");
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(root.scene);UnityEditor.AssetDatabase.SaveAssets();
return new{scene=root.scene.path,backup,geometryUnchanged=true,lights=lights.Length,angleFromVertical=30,temperature=4000};

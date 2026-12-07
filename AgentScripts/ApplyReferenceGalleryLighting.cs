if(UnityEditor.EditorApplication.isPlaying)throw new Exception("Stop Play mode before relighting.");
var root=GameObject.Find("01 MUSEUM | BABEL BLOCKOUT");
if(root==null||root.scene.path!="Assets/Scenes/01_Museum_Blockout.unity")throw new Exception("Open the original Museum blocking scene.");
string backup=UnityEditor.AssetDatabase.GenerateUniqueAssetPath("Assets/BabelBlockout/Backup/01_Museum_Blockout_BeforeDarkGalleryLighting.unity");
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(root.scene,backup,true);
var group=root.transform.Find("05_Lighting | warm focus + cool ambient");
foreach(var l in group.GetComponentsInChildren<Light>().Where(l=>l.cookie!=null))
{
    UnityEditor.Undo.RecordObject(l,"Warm painting focus");
    l.intensity=85;l.color=Color.white;l.useColorTemperature=true;l.colorTemperature=3700;
    UnityEditor.EditorUtility.SetDirty(l);
}
var gallery=group.GetComponentsInChildren<Light>().First(l=>l.name=="Soft gallery bounce");
UnityEditor.Undo.RecordObject(gallery,"Dim gallery ambient");gallery.intensity=.65f;gallery.color=new Color(.90f,.94f,1);
var entry=group.GetComponentsInChildren<Light>().First(l=>l.name=="Entry low fill");
UnityEditor.Undo.RecordObject(entry,"Dim entrance ambient");entry.intensity=.45f;entry.color=new Color(.86f,.91f,1);
RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.11f,.12f,.14f);

// The reference has a broad soft pool on the display wall, plus a little light
// on the floor below the picture. Separate lighting layers keep the rest dark.
var wall=root.transform.Find("01_Architecture/Focal back wall").GetComponent<Renderer>();
UnityEditor.Undo.RecordObject(wall,"Display-wall light layer");wall.renderingLayerMask|=4u;
var floor=root.transform.Find("01_Architecture/Gallery floor | 12 x 8").GetComponent<Renderer>();
UnityEditor.Undo.RecordObject(floor,"Display-floor light layer");floor.renderingLayerMask|=8u;

Light LightAt(string name,Vector3 position,Vector3 target,float intensity,float angle,float inner,int layer,float kelvin)
{
    var t=group.Find(name);var l=t==null?new GameObject(name).AddComponent<Light>():t.GetComponent<Light>();
    if(t==null)UnityEditor.Undo.RegisterCreatedObjectUndo(l.gameObject,"Add gallery reference lighting");
    else UnityEditor.Undo.RecordObject(l,"Tune gallery reference lighting");
    l.transform.SetParent(group,true);l.transform.position=position;l.transform.LookAt(target);
    l.type=LightType.Spot;l.intensity=intensity;l.range=8;l.spotAngle=angle;l.innerSpotAngle=inner;
    l.color=Color.white;l.useColorTemperature=true;l.colorTemperature=kelvin;l.shadows=LightShadows.None;
    var data=l.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
    if(data==null)data=l.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
    data.renderingLayers=(UnityEngine.RenderingLayerMask)layer;
    UnityEditor.EditorUtility.SetDirty(l);UnityEditor.EditorUtility.SetDirty(data);return l;
}
LightAt("Reference | soft warm wall halo",new Vector3(0,4.25f,5.9f),new Vector3(0,3.3f,8),8,120,85,4,3200);
LightAt("Reference | subtle floor pool",new Vector3(0,4.22f,6.1f),new Vector3(0,.02f,6.8f),6,70,28,8,3400);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(root.scene);UnityEditor.AssetDatabase.SaveAssets();
return new{scene=root.scene.path,backup,lights=group.GetComponentsInChildren<Light>().Length,paintingTemperature=3700,galleryFill=.65f,entryFill=.45f};

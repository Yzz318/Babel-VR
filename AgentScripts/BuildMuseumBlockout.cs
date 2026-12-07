// Run through the connected Editor's script.eval_file command.
// This is a statement snippet with local helpers, not a project runtime script.
if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Stop Play mode before creating the museum.");
for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
    if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
        throw new System.Exception("An open scene has unsaved changes; preserve it before creating the museum.");

string folder = "Assets/BabelBlockout/Materials";
System.IO.Directory.CreateDirectory(folder);
UnityEditor.AssetDatabase.Refresh();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
    UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
    UnityEditor.SceneManagement.NewSceneMode.Single);
var root = new GameObject("01 MUSEUM | BABEL BLOCKOUT");
UnityEditor.Undo.RegisterCreatedObjectUndo(root, "Create Museum Blockout");

Transform Group(string name)
{
    var g = new GameObject(name).transform;
    g.SetParent(root.transform, false);
    return g;
}
var architecture = Group("01_Architecture");
var ceiling = Group("02_Ceiling [hide for cutaway]");
var exhibit = Group("03_Focal Painting | future portal");
var secondary = Group("04_Secondary Exhibit Blocks");
var lightRoot = Group("05_Lighting | warm focus + cool ambient");
var cameras = Group("06_Cameras and Player");
var guides = Group("07_Layout Markers");

Material Mat(string name, Color color, Color emission)
{
    string path = folder + "/" + name + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
    if (m == null)
    {
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name = name;
        UnityEditor.AssetDatabase.CreateAsset(m, path);
    }
    m.SetColor("_BaseColor", color);
    m.SetFloat("_Smoothness", 0.12f);
    if (emission.maxColorComponent > 0f)
    {
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", emission);
    }
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
}
var wall = Mat("Museum_Gray_Plaster", new Color(.55f,.57f,.59f), Color.black);
var floor = Mat("Museum_Gray_Floor", new Color(.32f,.35f,.38f), Color.black);
var dark = Mat("Museum_Charcoal", new Color(.075f,.095f,.12f), Color.black);
var pale = Mat("Museum_Exhibit_Gray", new Color(.64f,.66f,.67f), Color.black);
var frame = Mat("Museum_Focal_Warm", new Color(.56f,.36f,.15f), Color.black);
var relief = Mat("Museum_Tower_Blockout", new Color(.62f,.52f,.36f), Color.black);
var warm = Mat("Museum_Warm_Light_Marker", new Color(1f,.7f,.3f), new Color(1f,.5f,.13f)*1.4f);
var cyan = Mat("Museum_Portal_Hint", new Color(.18f,.57f,.62f), new Color(.04f,.35f,.4f)*.7f);

GameObject Shape(string name, Vector3 pos, Vector3 size, Material mat, Transform parent, PrimitiveType type = PrimitiveType.Cube)
{
    var g = GameObject.CreatePrimitive(type);
    g.name = name;
    g.transform.SetParent(parent, false);
    g.transform.position = pos;
    g.transform.localScale = size;
    g.GetComponent<Renderer>().sharedMaterial = mat;
    return g;
}
GameObject Box(string name, float x, float y, float z, float w, float h, float d, Material m, Transform parent)
    => Shape(name, new Vector3(x,y,z), new Vector3(w,h,d), m, parent);

// Gallery: x=-6..6, z=0..8. Corridor: width 3.2, z=-5..0.
Box("Gallery floor | 12 x 8",0,-.15f,4,12,.3f,8,floor,architecture);
Box("Entry corridor floor | 3.2 x 5",0,-.15f,-2.5f,3.2f,.3f,5,floor,architecture);
Box("West wall",-6.12f,2.25f,4,.24f,4.5f,8.5f,wall,architecture);
Box("East wall [hide for cutaway]",6.12f,2.25f,4,.24f,4.5f,8.5f,wall,architecture);
Box("Focal back wall",0,2.25f,8.12f,12.5f,4.5f,.24f,wall,architecture);
Box("Front wall left",-3.85f,2.25f,-.12f,4.5f,4.5f,.24f,wall,architecture);
Box("Front wall right",3.85f,2.25f,-.12f,4.5f,4.5f,.24f,wall,architecture);
Box("Entrance header | 3m clear",0,3.75f,-.12f,3.2f,1.5f,.3f,wall,architecture);
Box("Corridor west",-1.72f,1.6f,-2.5f,.24f,3.2f,5,wall,architecture);
Box("Corridor east",1.72f,1.6f,-2.5f,.24f,3.2f,5,wall,architecture);
Box("Corridor rear left",-1.3f,1.6f,-5.12f,.85f,3.2f,.24f,wall,architecture);
Box("Corridor rear right",1.3f,1.6f,-5.12f,.85f,3.2f,.24f,wall,architecture);
Box("Corridor rear lintel",0,2.95f,-5.12f,1.75f,.5f,.24f,wall,architecture);
// End cap is behind the spawn and closes the prototype's non-playable entrance.
Box("Prototype entrance end cap",0,1.35f,-5.18f,1.75f,2.7f,.12f,dark,architecture);
Box("Gallery ceiling",0,4.62f,4,12.5f,.24f,8.5f,wall,ceiling);
Box("Corridor ceiling",0,3.32f,-2.5f,3.7f,.24f,5.2f,wall,ceiling);
foreach (float x in new float[]{-1.56f,1.56f})
    Box("Dark entrance jamb",x,1.5f,-.3f,.12f,3,.16f,dark,architecture);
Box("Dark entrance lintel",0,3.02f,-.3f,3.24f,.12f,.16f,dark,architecture);

// The painting is a primitive relief placeholder: no detailed textures required.
Box("Painting recess",0,2.55f,7.91f,4.6f,3.3f,.14f,dark,exhibit);
Box("Painting backing",0,2.55f,7.79f,4.16f,2.86f,.1f,dark,exhibit);
foreach (float x in new float[]{-2.2f,2.2f})
    Box("Painting vertical frame",x,2.55f,7.7f,.18f,3.22f,.22f,frame,exhibit);
foreach (float y in new float[]{1.03f,4.07f})
    Box("Painting horizontal frame",0,y,7.7f,4.58f,.18f,.22f,frame,exhibit);
for (int i=0;i<5;i++)
{
    float width=2.85f-i*.48f;
    Box("Babel relief tier "+(i+1),0,1.65f+i*.40f,7.58f,width,.36f,.24f,relief,exhibit);
    Box("Tower opening "+(i+1),0,1.65f+i*.40f,7.445f,.16f,.2f,.025f,dark,exhibit);
}
Box("Distant ground inside painting",0,1.35f,7.59f,3.8f,.14f,.24f,relief,exhibit);
Box("Portal seam | quiet cyan hint",0,3.68f,7.51f,.04f,.22f,.025f,cyan,exhibit);
Box("Painting caption block",0,.67f,7.82f,1.9f,.24f,.06f,pale,exhibit);
// Two posts and a low rail make the approach readable without obstructing sight.
foreach(float x in new float[]{-2.35f,2.35f})
{
    Shape("Viewing boundary post",new Vector3(x,.46f,6.12f),new Vector3(.065f,.46f,.065f),dark,exhibit,PrimitiveType.Cylinder);
    Shape("Post base",new Vector3(x,.035f,6.12f),new Vector3(.28f,.035f,.28f),dark,exhibit,PrimitiveType.Cylinder);
}
Box("Viewing boundary rail",0,.85f,6.12f,4.7f,.035f,.035f,dark,exhibit);

foreach(float x in new float[]{-4f,4f})
{
    Box("Secondary plinth",x,.45f,3.7f,1.2f,.9f,1.2f,pale,secondary);
    var block=Box("Secondary exhibit placeholder",x,1.25f,3.7f,.65f,.7f,.65f,pale,secondary);
    block.transform.rotation=Quaternion.Euler(0,25,0);
    Box("Unlit secondary wall panel",x>0?5.96f:-5.96f,2.4f,5.4f,.035f,1.5f,1.9f,dark,secondary);
}
// Floor seams and the doorway frame support direction without HUD arrows.
foreach(float z in new float[]{-3.5f,-1.5f})
    Box("Warm entry floor seam",0,.012f,z,1.2f,.02f,.035f,warm,architecture);

Light Lamp(string name, Vector3 pos, Color color, float intensity, float range, LightType type, Vector3 target, float angle)
{
    var l=new GameObject(name).AddComponent<Light>();
    l.transform.SetParent(lightRoot,false);
    l.transform.position=pos;
    l.type=type; l.color=color; l.intensity=intensity; l.range=range;
    l.shadows=LightShadows.Soft;
    if(type==LightType.Spot)
    {
        l.transform.LookAt(target); l.spotAngle=angle; l.innerSpotAngle=angle*.65f;
    }
    return l;
}
foreach(float x in new float[]{-1.7f,1.7f})
{
    Box("Main spotlight housing",x,4.12f,6.1f,.28f,.22f,.35f,dark,lightRoot);
    Lamp("Warm painting key",new Vector3(x,4.02f,6.15f),new Color(1f,.76f,.46f),18f,7f,LightType.Spot,new Vector3(x*.4f,2.4f,7.75f),65f);
}
Lamp("Soft gallery bounce",new Vector3(0,3.6f,3.2f),new Color(.63f,.72f,.84f),1.8f,7.5f,LightType.Point,Vector3.zero,0f);
Lamp("Entry low fill",new Vector3(0,2.6f,-2.4f),new Color(.55f,.65f,.8f),1.1f,4.5f,LightType.Point,Vector3.zero,0f);
UnityEngine.RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
UnityEngine.RenderSettings.ambientLight=new Color(.20f,.23f,.28f);
UnityEngine.RenderSettings.reflectionIntensity=.15f;
UnityEngine.RenderSettings.skybox=null;
UnityEngine.RenderSettings.fog=false;

Camera CameraAt(string name,Vector3 pos,Vector3 target,bool enabled,float fov)
{
    var c=new GameObject(name).AddComponent<Camera>();
    c.transform.SetParent(cameras,false);
    c.transform.position=pos; c.transform.LookAt(target);
    c.fieldOfView=fov; c.nearClipPlane=.08f; c.farClipPlane=80f;
    c.clearFlags=CameraClearFlags.SolidColor; c.backgroundColor=new Color(.035f,.047f,.065f);
    c.enabled=enabled; c.allowHDR=true;
    return c;
}
var player=new GameObject("Player | WASD + RMB look + Q E fly + R reset");
player.transform.SetParent(cameras,false);
player.transform.position=new Vector3(0,1.65f,-4.2f);
var body=player.AddComponent<CharacterController>();
body.height=.7f; body.radius=.22f; body.center=Vector3.zero; body.stepOffset=.1f; body.skinWidth=.025f;
var main=CameraAt("Main Camera | 01 First sight",player.transform.position,new Vector3(0,1.65f,8),true,60f);
main.tag="MainCamera"; main.transform.SetParent(player.transform,true);
main.gameObject.AddComponent<AudioListener>();
var fly=player.AddComponent<BabelBlockout.MuseumFlythrough>();
fly.viewCamera=main; fly.spawnPosition=player.transform.position;
CameraAt("02 Gallery reveal [preview camera]",new Vector3(3.9f,1.7f,1.1f),new Vector3(0,2.25f,7.7f),false,62f);
CameraAt("03 Cutaway overview [hide ceiling + east wall]",new Vector3(15,16,-16),new Vector3(0,1.1f,1.7f),false,46f);
var spawn=new GameObject("Spawn | eye height 1.65u"); spawn.transform.SetParent(guides,false); spawn.transform.position=player.transform.position;
var destination=new GameObject("Future portal trigger placeholder [no transition yet]");
destination.transform.SetParent(guides,false); destination.transform.position=new Vector3(0,1.65f,5.5f);
var trigger=destination.AddComponent<BoxCollider>(); trigger.isTrigger=true; trigger.size=new Vector3(3.5f,2.6f,.8f);

// Keep local lighting scoped to this scene; the project's VR profile stays intact.
System.IO.Directory.CreateDirectory("Assets/BabelBlockout/Settings");
string pipelinePath="Assets/BabelBlockout/Settings/Museum_URP.asset";
var pipeline=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(pipelinePath);
if(pipeline==null)
{
    pipeline=UnityEngine.Object.Instantiate((UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline);
    pipeline.name="Museum URP | local lights enabled";
    UnityEditor.AssetDatabase.CreateAsset(pipeline,pipelinePath);
}
var settings=new UnityEditor.SerializedObject(pipeline);
settings.FindProperty("m_AdditionalLightsRenderingMode").intValue=1;
settings.FindProperty("m_AdditionalLightsPerObjectLimit").intValue=8;
settings.FindProperty("m_AdditionalLightShadowsSupported").boolValue=true;
settings.ApplyModifiedPropertiesWithoutUndo();
pipeline.renderScale=1f;
var lightingScope=root.AddComponent<BabelBlockout.MuseumSceneLighting>();
lightingScope.enabled=false;lightingScope.museumPipeline=pipeline;lightingScope.enabled=true;
UnityEditor.EditorUtility.SetDirty(lightingScope);

UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
string scenePath=UnityEditor.AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/01_Museum_Blockout.unity");
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,scenePath);
UnityEditor.AssetDatabase.SaveAssets();
UnityEditor.Selection.activeGameObject=root;
var sv=UnityEditor.SceneView.lastActiveSceneView;
if(sv!=null) {sv.in2DMode=false;sv.LookAt(new Vector3(0,1.7f,3.4f),Quaternion.Euler(22,-32,0),13f);sv.Repaint();}
return new {scene=scenePath,objects=root.GetComponentsInChildren<Transform>(true).Length,lights=root.GetComponentsInChildren<Light>(true).Length,cameras=root.GetComponentsInChildren<Camera>(true).Length,mainCamera=main.name};

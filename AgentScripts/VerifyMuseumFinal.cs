if(!UnityEditor.EditorApplication.isPlaying)throw new Exception("Run collision verification in Play mode.");
var player=UnityEngine.Object.FindFirstObjectByType<BabelBlockout.MuseumFlythrough>();
var body=player.GetComponent<CharacterController>();var tr=player.transform;
var saved=tr.position;var savedRotation=tr.rotation;
void Place(Vector3 pos){body.enabled=false;tr.position=pos;body.enabled=true;Physics.SyncTransforms();}
float forward=0,side=0,top=0;
try
{
    Place(new Vector3(0,1.75f,-4));
    for(int i=0;i<130;i++)body.Move(Vector3.forward*.1f);
    forward=tr.position.z;
    Place(new Vector3(0,1.75f,-3));
    for(int i=0;i<40;i++)body.Move(Vector3.right*.1f);
    side=tr.position.x;
    Place(new Vector3(0,1.75f,3));
    for(int i=0;i<80;i++)body.Move(Vector3.up*.1f);
    top=tr.position.y;
}
finally
{
    Place(saved);tr.rotation=savedRotation;
}
bool routeClear=forward>7.0f&&forward<7.8f;
bool corridorBlocks=side>1.1f&&side<1.5f;
bool ceilingBlocks=top>4.5f&&top<5f;
var root=GameObject.Find("01 MUSEUM | THE BABEL COLLECTION");
int missing=root.GetComponentsInChildren<Transform>(true).Sum(t=>UnityEditor.GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
int invalidMaterials=root.GetComponentsInChildren<Renderer>(true).Count(r=>r.sharedMaterials.Any(m=>m==null||m.shader==null||!m.shader.isSupported));
var cameras=root.GetComponentsInChildren<Camera>(true);
bool postProcessing=cameras.All(c=>c.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing);
bool baked=LightmapSettings.lightmaps.Length>0&&UnityEditor.Lightmapping.lightingDataAsset!=null;
if(!routeClear||!corridorBlocks||!ceilingBlocks||missing>0||invalidMaterials>0||!postProcessing||!baked)throw new Exception("Final museum verification failed.");
return new {routeClear,corridorBlocks,ceilingBlocks,forwardZ=forward,corridorX=side,ceilingY=top,missingScripts=missing,invalidMaterials,postProcessing,baked,frame=Time.frameCount};

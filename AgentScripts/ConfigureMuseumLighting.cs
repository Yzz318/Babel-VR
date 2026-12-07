var root=GameObject.Find("01 MUSEUM | BABEL BLOCKOUT");
if(root==null || UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Open the museum in Edit mode first.");
string folder="Assets/BabelBlockout/Settings";
System.IO.Directory.CreateDirectory(folder);
UnityEditor.AssetDatabase.Refresh();
string path=folder+"/Museum_URP.asset";
var pipeline=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(path);
if(pipeline==null)
{
    pipeline=UnityEngine.Object.Instantiate((UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline);
    pipeline.name="Museum URP | local lights enabled";
    UnityEditor.AssetDatabase.CreateAsset(pipeline,path);
}
var so=new UnityEditor.SerializedObject(pipeline);
so.FindProperty("m_AdditionalLightsRenderingMode").intValue=1;
so.FindProperty("m_AdditionalLightsPerObjectLimit").intValue=8;
so.FindProperty("m_AdditionalLightShadowsSupported").boolValue=true;
so.ApplyModifiedPropertiesWithoutUndo();
pipeline.renderScale=1f;
var scope=root.GetComponent<BabelBlockout.MuseumSceneLighting>();
if(scope==null) scope=root.AddComponent<BabelBlockout.MuseumSceneLighting>();
scope.enabled=false;
scope.museumPipeline=pipeline;
scope.enabled=true;
UnityEditor.EditorUtility.SetDirty(scope);
UnityEditor.EditorUtility.SetDirty(pipeline);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(root.scene);
UnityEditor.AssetDatabase.SaveAssets();
return new {pipeline=path,mode=pipeline.additionalLightsRenderingMode,limit=pipeline.maxAdditionalLightsCount};

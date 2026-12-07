using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.XR.CoreUtils;
using LightGarden;

public static class AddStudentQuestPreview
{
    public static object Main()
    {
        var pavilion = GameObject.Find("Light Garden Pavilion");
        if (pavilion == null || EditorApplication.isPlaying) throw new System.Exception("Open SampleScene outside Play mode first.");
        var root=pavilion.transform;
        var preview = pavilion.GetComponent<QuestPreviewMode>();
        if(preview==null) preview=pavilion.AddComponent<QuestPreviewMode>();
        preview.xrOrigin=Object.FindFirstObjectByType<XROrigin>();
        preview.visitor=Object.FindFirstObjectByType<ZoneVisitor>();
        preview.simulatorPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Samples/XR Interaction Toolkit/3.6.1/XR Interaction Simulator/XR Interaction Simulator.prefab");
        preview.previewInEditor=true;
        EditorUtility.SetDirty(preview);
        var subtitle=root.Find("Gallery subtitle").GetComponent<TextMesh>();
        subtitle.text="25204726  |  ZHUANG RONGZHAO";
        subtitle.characterSize=.028f;
        subtitle.color=new Color(.95f,.88f,.68f);
        subtitle.transform.position=new Vector3(0,2.72f,18.22f);
        EditorUtility.SetDirty(subtitle);
        var instructions=root.Find("Instructions").GetComponent<TextMesh>();
        instructions.text="WASD  Move  /  RMB  Look\nTAB  Head + Controller modes\n[ / ]  Select controller  /  R  Reset";
        instructions.characterSize=.012f;
        EditorUtility.SetDirty(instructions);
        if(root.Find("Student identity plaque")==null)
        {
            var board=GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name="Student identity plaque";board.transform.SetParent(root);
            board.transform.position=new Vector3(-2.8f,1.35f,11.7f);
            board.transform.localScale=new Vector3(3f,.92f,.10f);
            board.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/LightGarden/Materials/Midnight blue.mat");
            Undo.RegisterCreatedObjectUndo(board,"Add student identity");
            var line=new GameObject("25204726 ZHUANG RONGZHAO");line.transform.SetParent(root);
            line.transform.position=new Vector3(-2.8f,1.35f,11.63f);
            var text=line.AddComponent<TextMesh>();text.text="25204726\nZHUANG RONGZHAO";
            text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.fontSize=80;text.characterSize=.028f;
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.color=new Color(1,.82f,.45f);
            line.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;
            Undo.RegisterCreatedObjectUndo(line,"Add student name and number");
        }
        EditorSceneManager.MarkSceneDirty(pavilion.scene);
        EditorSceneManager.SaveScene(pavilion.scene);
        Selection.activeGameObject=pavilion;
        return new {student=subtitle.text,preview.previewInEditor,prefab=preview.simulatorPrefab!=null,scene=pavilion.scene.path};
    }
}


if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Stop Play mode before setup.");
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (scene.path != "Assets/Scenes/01_Museum_Blockout.unity")
    throw new System.Exception("Open the museum scene before setup.");
var portal = UnityEngine.Object.FindAnyObjectByType<BabelBlockout.PaintingScenePortal>();
if (portal == null) throw new System.Exception("Museum painting portal not found.");
var effects = portal.GetComponent<BabelBlockout.PaintingPortalEffects>();
if (effects == null) effects = UnityEditor.Undo.AddComponent<BabelBlockout.PaintingPortalEffects>(portal.gameObject);
UnityEditor.Undo.RecordObject(effects, "Configure painting portal effects");
effects.glowShader = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Shader>("Assets/BabelBlockout/PortalFX/PortalGlow.shader");
effects.fadeShader = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Shader>("Assets/BabelBlockout/PortalFX/PortalFade.shader");
if (effects.glowShader == null || effects.fadeShader == null) throw new System.Exception("Portal shaders missing.");
UnityEditor.EditorUtility.SetDirty(effects);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return new { scene = scene.path, portal = portal.name, effects = effects.GetType().Name,
    glowSupported = effects.glowShader.isSupported, fadeSupported = effects.fadeShader.isSupported };

using System;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using Object = UnityEngine.Object;

namespace BabelBlockout.PaperHands
{
    public static class PaperHandsPrototypeSetup
    {
        const string ScenePath = "Assets/Scenes/01_Museum_Paper_VR_Test.unity";
        const string VisualPath = "Assets/BabelBlockout/PaperHands/Visuals/";
        const string MaterialPath = "Assets/PaperStage/MuseumVR/Materials/";

        [MenuItem("Babel/Paper Hands/Install in Paper Museum Test")]
        public static void Install()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || !scene.isLoaded || scene.isDirty)
                throw new InvalidOperationException("Open the saved Paper Museum VR test scene in Edit Mode first.");

            GameObject[] roots = scene.GetRootGameObjects();
            XROrigin rig = roots.SelectMany(root => root.GetComponentsInChildren<XROrigin>(true)).Single();
            if (!rig.Camera)
                throw new InvalidOperationException("The Paper Museum XR rig needs a player camera.");

            XRInteractionManager manager = roots.SelectMany(root => root.GetComponentsInChildren<XRInteractionManager>(true)).Single();
            Transform[] tracked = rig.GetComponentsInChildren<Transform>(true);
            HandSetup left = new HandSetup(tracked.Single(item => item.name == "Left Controller"), "Left");
            HandSetup right = new HandSetup(tracked.Single(item => item.name == "Right Controller"), "Right");
            GameObject station = roots.SingleOrDefault(root => root.name == "Paper Hands Test");

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Install paper hands prototype");
            try
            {
                left.Apply();
                right.Apply();

                if (!station)
                    station = CreateTestStation(scene, rig.transform, manager);

                ConfigureJar(station.GetComponentInChildren<PaperHandsTestProp>());

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save the Paper Museum VR test scene.");

                Undo.CollapseUndoOperations(undoGroup);
            }
            catch
            {
                Undo.RevertAllDownToGroup(undoGroup);
                throw;
            }
        }

        public static void InstallBatch()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("InstallBatch is available in Unity batch mode.");

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Install();
        }

        sealed class HandSetup
        {
            readonly Transform controller;
            readonly GameObject prefab;
            readonly GameObject[] legacy;
            readonly GameObject controllerVisual;
            readonly NearFarInteractor nearFar;
            readonly SphereInteractionCaster nearCaster;
            readonly InteractionAttachController attach;
            readonly XRPokeInteractor poke;
            readonly XRRayInteractor teleport;
            readonly InputActionReference aim;

            public HandSetup(Transform controller, string side)
            {
                this.controller = controller;
                prefab = Load<GameObject>($"{VisualPath}Unity Official Hand {side}.prefab");
                string[] legacyPaths = { $"{VisualPath}Paper Hand {side}.prefab", $"{VisualPath}Folded Paper Hand {side}.prefab" };
                legacy = controller.GetComponentsInChildren<Transform>(true)
                    .Where(child => child.parent == controller &&
                        legacyPaths.Contains(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child.gameObject)))
                    .Select(child => child.gameObject)
                    .ToArray();
                foreach (string child in new[] { "Palm", "Jar Grip" })
                    if (!prefab.transform.Find(child))
                        throw new InvalidOperationException($"The {side} paper hand prefab is missing {child}.");

                PaperHandPose.FindJoint(prefab.transform, "IndexTip");

                controllerVisual = controller.Find(side + " Controller Visual").gameObject;
                nearFar = controller.GetComponentInChildren<NearFarInteractor>(true);
                nearCaster = (SphereInteractionCaster)nearFar.nearInteractionCaster;
                attach = (InteractionAttachController)nearFar.interactionAttachController;
                poke = controller.GetComponentInChildren<XRPokeInteractor>(true);
                teleport = controller.Find("Teleport Interactor").GetComponent<XRRayInteractor>();
                aim = teleport.selectInput.inputActionReferenceValue;
                if (!aim || aim.action == null || nearFar.selectInput.inputActionReferenceValue?.action == null)
                    throw new InvalidOperationException($"The {side} hand is missing a teleport aim or analog grip action.");
            }

            public void Apply()
            {
                Transform hand = controller.Find(prefab.name);
                if (!hand)
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, controller);
                    Undo.RegisterCreatedObjectUndo(instance, "Add paper hand");
                    hand = instance.transform;
                    // Use the official model's wrist calibration, independent of the former billboard pose.
                    hand.localPosition = prefab.transform.localPosition;
                    hand.localRotation = prefab.transform.localRotation;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(hand);
                }

                Undo.RecordObject(controllerVisual, "Hide original controller model");
                controllerVisual.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(controllerVisual);

                Transform jarGrip = hand.Find("Jar Grip");
                Undo.RecordObject(jarGrip, "Calibrate official hand jar grip");
                float thumbSide = Mathf.Sign(PaperHandPose.FindJoint(hand, "ThumbMetacarpal").localPosition.x);
                jarGrip.localPosition = new Vector3(.014f * thumbSide, -.085f, .125f);
                jarGrip.localRotation = Quaternion.LookRotation(Vector3.forward, thumbSide * Vector3.right);
                PrefabUtility.RecordPrefabInstancePropertyModifications(jarGrip);

                Transform palm = hand.Find("Palm");
                Transform fingertip = PaperHandPose.FindJoint(hand, "IndexTip");
                Transform oldPokePoint = poke.attachTransform;
                if (oldPokePoint && oldPokePoint != fingertip && oldPokePoint.IsChildOf(poke.transform))
                {
                    foreach (Renderer renderer in oldPokePoint.GetComponentsInChildren<Renderer>(true))
                    {
                        Undo.RecordObject(renderer, "Hide sample fingertip visual");
                        renderer.enabled = false;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    }
                }

                Undo.RecordObjects(new Object[] { nearCaster, attach, poke }, "Align paper hand interactions");
                nearCaster.castOrigin = palm;
                nearCaster.castRadius = PaperHandPose.GrabRadius;
                attach.transformToFollow = palm;
                poke.attachTransform = fingertip;
                PrefabUtility.RecordPrefabInstancePropertyModifications(nearCaster);
                PrefabUtility.RecordPrefabInstancePropertyModifications(attach);
                PrefabUtility.RecordPrefabInstancePropertyModifications(poke);

                PaperHandPose pose = controller.GetComponent<PaperHandPose>();
                if (!pose)
                    pose = Undo.AddComponent<PaperHandPose>(controller.gameObject);
                Undo.RecordObject(pose, "Assign paper hand poses");
                pose.Configure(hand, nearFar, poke, teleport, aim);
                EditorUtility.SetDirty(pose);

                if (nearFar.TryGetComponent(out PaperHandPose legacyPose))
                    Undo.DestroyObjectImmediate(legacyPose);

                foreach (GameObject previous in legacy)
                    Undo.DestroyObjectImmediate(previous);
            }
        }

        static void ConfigureJar(PaperHandsTestProp jar)
        {
            if (!jar)
                throw new InvalidOperationException("The test station is missing its paper jar.");

            if (!jar.TryGetComponent(out PaperJarGrabTransformer transformer))
                transformer = Undo.AddComponent<PaperJarGrabTransformer>(jar.gameObject);

            Undo.RecordObject(jar, "Configure the paper jar grip");
            if (!jar.startingSingleGrabTransformers.Contains(transformer))
                jar.startingSingleGrabTransformers.Add(transformer);
            jar.useDynamicAttach = false;
            jar.attachEaseInTime = 0.12f;
            // Keep the jar aligned to the late-tracked hand even between physics updates.
            jar.movementType = XRBaseInteractable.MovementType.Instantaneous;
            EditorUtility.SetDirty(jar);
        }

        static GameObject CreateTestStation(Scene scene, Transform rig, XRInteractionManager manager)
        {
            Material cardboard = Load<Material>(MaterialPath + "Cardboard edge.mat");
            Material paper = Load<Material>(MaterialPath + "Warm ivory.mat");
            Material ochre = Load<Material>(MaterialPath + "Ochre paper.mat");
            Material teal = Load<Material>(MaterialPath + "Teal paper.mat");
            Material glow = Load<Material>(MaterialPath + "Paper VR Museum_Warm_Light_Marker.mat");

            var station = new GameObject("Paper Hands Test");
            SceneManager.MoveGameObjectToScene(station, scene);
            Undo.RegisterCreatedObjectUndo(station, "Add paper hands test station");
            Vector3 entry = rig.position + rig.right * 0.65f + rig.forward * 0.62f;
            station.transform.SetPositionAndRotation(new Vector3(entry.x, 0f, entry.z), rig.rotation);
            Transform parent = station.transform;

            MakeShape(parent, "Folded pedestal", PrimitiveType.Cube, new Vector3(0f, 0.47f, 0.04f),
                new Vector3(0.28f, 0.94f, 0.22f), cardboard);
            MakeShape(parent, "Paper tabletop", PrimitiveType.Cube, new Vector3(0f, 0.97f, 0f),
                new Vector3(0.46f, 0.06f, 0.34f), paper, true);

            GameObject prop = new GameObject("Paper Hands Test Prop");
            SceneManager.MoveGameObjectToScene(prop, scene);
            prop.transform.SetParent(parent, false);
            prop.transform.localPosition = new Vector3(-0.105f, 1.06f, -0.025f);
            var grabCollider = prop.AddComponent<BoxCollider>();
            grabCollider.size = new Vector3(0.105f, 0.12f, 0.10f);
            var body = prop.AddComponent<Rigidbody>();
            body.mass = 0.18f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            MakeShape(prop.transform, "Ochre vessel", PrimitiveType.Cylinder, new Vector3(0f, -0.013f, 0f),
                new Vector3(0.102f, 0.047f, 0.098f), ochre);
            MakeShape(prop.transform, "Rolled paper lip", PrimitiveType.Cylinder, new Vector3(0f, 0.044f, 0f),
                new Vector3(0.081f, 0.016f, 0.081f), cardboard);
            MakeShape(prop.transform, "Teal paper band", PrimitiveType.Cylinder, new Vector3(0f, -0.012f, 0f),
                new Vector3(0.104f, 0.006f, 0.100f), teal);
            var grab = prop.AddComponent<PaperHandsTestProp>();
            grab.interactionManager = manager;
            grab.colliders.Add(grabCollider);
            grab.movementType = XRBaseInteractable.MovementType.Kinematic;
            grab.throwOnDetach = false;

            MakeShape(parent, "Button housing", PrimitiveType.Cube, new Vector3(0.125f, 1.06f, 0.04f),
                new Vector3(0.15f, 0.12f, 0.14f), cardboard);
            GameObject buttonObject = MakeShape(parent, "Paper Hands Test Button", PrimitiveType.Cube,
                new Vector3(0.125f, 1.065f, -0.046f), new Vector3(0.093f, 0.073f, 0.026f), teal, true);
            GameObject indicator = MakeShape(parent, "Paper Hands Test Indicator", PrimitiveType.Sphere,
                new Vector3(0.125f, 1.125f, 0.025f), new Vector3(0.044f, 0.025f, 0.044f), glow);
            Renderer indicatorRenderer = indicator.GetComponent<Renderer>();
            indicatorRenderer.enabled = false;

            var button = buttonObject.AddComponent<PaperHandsTestButton>();
            button.interactionManager = manager;
            var buttonCollider = buttonObject.GetComponent<BoxCollider>();
            button.colliders.Add(buttonCollider);
            button.Configure(indicatorRenderer);
            var filter = buttonObject.AddComponent<XRPokeFilter>();
            filter.pokeInteractable = button;
            filter.pokeCollider = buttonCollider;
            filter.pokeConfiguration = new PokeThresholdDatumProperty(new PokeThresholdData { pokeDirection = PokeAxis.Z });
            return station;
        }

        static GameObject MakeShape(Transform parent, string name, PrimitiveType type, Vector3 position,
            Vector3 scale, Material material, bool useCollider = false)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            SceneManager.MoveGameObjectToScene(shape, parent.gameObject.scene);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.GetComponent<Renderer>().sharedMaterial = material;
            if (!useCollider)
                Object.DestroyImmediate(shape.GetComponent<Collider>());

            return shape;
        }

        static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset)
                throw new InvalidOperationException($"Paper hands setup could not find {path}.");
            return asset;
        }
    }
}

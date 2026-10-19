using System;
using System.IO;
using System.Linq;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Shooter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Animations;
using UnityEngine.Animations.Rigging;
using UnityEngine.Playables;

namespace Nikke.Editor
{
    public sealed class WeaponFittingWindow : EditorWindow
    {
        public const string ScenePath = "Assets/Nikke/TestScenes/WeaponFitting.unity";
        const string PreviewName = "__WeaponFittingPreview";
        [SerializeField] GameObject character;
        [SerializeField] GameObject weaponPrefab;
        [SerializeField] bool hand = true;
        [SerializeField] AnimationClip pose;
        [SerializeField] float poseTime;
        GameObject preview;
        AttachmentNode socket;
        Transform grip;
        [SerializeField] Transform handTarget;
        const string GripName = "__FittingRightGrip";
        [SerializeField] bool weaponLed = true;
        bool StockMode => weaponLed && hand && character != null &&
            character.GetComponent<WeaponDrivenHands>() != null && weaponPrefab != null &&
            weaponPrefab.GetComponentInChildren<WeaponGripAnchors>(true) != null;

        [MenuItem("Nikke/Weapon Fitting/Open Tool")]
        public static void Open() => GetWindow<WeaponFittingWindow>("Weapon Fitting");

        void OnEnable()
        {
            SceneView.duringSceneGui += DrawGuides;
            if (weaponPrefab == null) weaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nikke/Weapons/Rapi/Weapon_Rapi.prefab");
            if (pose == null) pose = AssetDatabase.LoadAllAssetsAtPath("Assets/Shooter/Art/Animations/Armature_Shoot_AssaultRifle.fbx")
                .OfType<AnimationClip>().FirstOrDefault(clip => !clip.name.StartsWith("__preview"));
            if (character == null) character = FindCharacter();
            ResolvePreview();
        }

        void OnDisable()
        {
            SceneView.duringSceneGui -= DrawGuides;
            if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
        }

        static GameObject FindCharacter() => SceneManager.GetActiveScene().GetRootGameObjects()
            .FirstOrDefault(go => go.GetComponent<WeaponController>() != null && go.name.Contains("Rapi"));

        void OnGUI()
        {
            EditorGUILayout.HelpBox("Use in Edit mode. Adjust a character socket for grip/back placement. Adjust the weapon model or muzzle separately for changes shared by all characters.", MessageType.Info);
            if (EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("Exit Play mode before fitting or saving offsets.", MessageType.Warning);
                return;
            }
            if (GUILayout.Button("Open fitting scene"))
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(ScenePath);
                    character = FindCharacter();
                    ResolvePreview();
                }
            }
            EditorGUI.BeginChangeCheck();
            character = (GameObject)EditorGUILayout.ObjectField("Character instance", character, typeof(GameObject), true);
            weaponPrefab = (GameObject)EditorGUILayout.ObjectField("Weapon prefab", weaponPrefab, typeof(GameObject), false);
            hand = GUILayout.Toolbar(hand ? 0 : 1, new[] { "Hand", "Back / idle" }) == 0;
            weaponLed = EditorGUILayout.Toggle("Stock + two-hand IK", weaponLed);
            if (EditorGUI.EndChangeCheck()) ShowWeapon();
            if (GUILayout.Button("Show selected weapon")) ShowWeapon();
            if (socket == null)
            {
                EditorGUILayout.HelpBox("Choose a scene character and weapon, then show the weapon.", MessageType.Info);
                return;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Socket: " + socket.name, EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            var position = EditorGUILayout.Vector3Field("Local position", socket.transform.localPosition);
            var rotation = EditorGUILayout.Vector3Field("Local rotation", socket.transform.localEulerAngles);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(socket.transform, "Adjust weapon socket");
                socket.transform.localPosition = position;
                socket.transform.localEulerAngles = rotation;
                PrefabUtility.RecordPrefabInstancePropertyModifications(socket.transform);
                EditorSceneManager.MarkSceneDirty(character.scene);
            }
            EditorGUILayout.LabelField("World scale", socket.transform.lossyScale.ToString("F3"));
            if (GUILayout.Button(StockMode ? "Select shoulder stock anchor — move/rotate" : "Select socket — move/rotate in Scene view"))
            {
                Selection.activeGameObject = socket.gameObject;
                SceneView.lastActiveSceneView?.Frame(new Bounds(socket.transform.position, Vector3.one), false);
            }
            if (GUILayout.Button(StockMode ? "Save stock position to character prefab" : "Save socket to character prefab"))
                SaveTransform(socket.transform, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(character));

            if (StockMode && preview != null)
            {
                EditorGUILayout.HelpBox("Move the stock anchor near the shoulder. The stock's +Z axis points forward. Place both grip markers on the handle/fore-end, then refresh the IK preview. Save the anchor to the character and each grip/contact transform to the weapon.", MessageType.Info);
                if (GUILayout.Button(new GUIContent("Face weapon forward", "Preserve the current fitted up/roll while changing the forward direction.")))
                {
                    Undo.RecordObject(socket.transform, "Face stock forward");
                    socket.transform.rotation = WeaponGripAnchors.FaceForwardPreservingRoll(
                        socket.transform.rotation, character.transform.forward);
                    FinishAlignment();
                }
                var anchors = preview.GetComponentInChildren<WeaponGripAnchors>(true);
                if (GUILayout.Button("Select gunstock contact")) Selection.activeTransform = anchors.stockContact;
                if (GUILayout.Button("Select right-hand grip")) Selection.activeTransform = anchors.rightHandGrip;
                if (GUILayout.Button("Select left-hand grip")) Selection.activeTransform = anchors.leftHandGrip;
                if (GUILayout.Button("Preview both hands IK")) PreviewBothHands();
            }

            if (!StockMode)
            {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Grip alignment", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Place the grip marker where the palm should hold the gun. Snap that point to the hand, then point the barrel forward. Rotation keeps the grip fixed. These controls adjust this character's socket.", MessageType.Info);
            if (GUILayout.Button("Create / select right-hand grip marker")) SelectGrip();
            handTarget = (Transform)EditorGUILayout.ObjectField("Hand / palm target", handTarget, typeof(Transform), true);
            using (new EditorGUI.DisabledScope(!hand || grip == null || AnimationMode.InAnimationMode()))
            {
                if (GUILayout.Button("Snap grip to right hand")) SnapGrip();
                if (GUILayout.Button("Point muzzle forward — keep grip fixed")) PointForward();
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Roll −90°")) RollGrip(-90);
                if (GUILayout.Button("Roll +90°")) RollGrip(90);
                EditorGUILayout.EndHorizontal();
            }
            }

            EditorGUILayout.Space();
            pose = (AnimationClip)EditorGUILayout.ObjectField("Animation pose", pose, typeof(AnimationClip), false);
            poseTime = EditorGUILayout.Slider("Pose time", poseTime, 0, pose != null ? pose.length : 1);
            if (GUILayout.Button("Preview pose")) SamplePose();
            if (GUILayout.Button("Freeze preview pose for fitting")) FreezePose();
            if (GUILayout.Button("Stop animation preview") && AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
            EditorGUILayout.HelpBox("Freeze the preview pose before fitting/saving offsets. Frozen bone poses are scene-only; Save socket applies only the socket transform. Undo restores the previous scene pose.", MessageType.None);
            if (preview != null)
            {
                if (GUILayout.Button("Select weapon model"))
                    Selection.activeGameObject = preview.GetComponentInChildren<Renderer>(true)?.gameObject;
                if (GUILayout.Button("Select muzzle"))
                    Selection.activeGameObject = preview.GetComponentInChildren<ModularWeapon>(true)?.Muzzle?.gameObject;
                if (GUILayout.Button("Save selected weapon transform to weapon prefab"))
                {
                    var selected = Selection.activeTransform;
                    if (selected != null && selected.IsChildOf(preview.transform))
                        SaveTransform(selected, AssetDatabase.GetAssetPath(weaponPrefab));
                    else Debug.LogWarning("Select a model or muzzle transform inside the fitting weapon first.");
                }
            }
        }

        void ResolvePreview()
        {
            if (character == null) return;
            preview = character.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == PreviewName)?.gameObject;
            socket = preview != null ? preview.GetComponentInParent<AttachmentNode>() : null;
            grip = preview != null ? preview.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == GripName) : null;
            handTarget = null;
        }

        void ShowWeapon()
        {
            if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
            if (character == null || weaponPrefab == null) return;
            var data = weaponPrefab.GetComponentInChildren<ModularWeapon>(true)?.GetWeaponData();
            if (data == null) throw new InvalidOperationException("Weapon needs WeaponData.");
            var name = hand ? data.handAttachmentNodeName : data.idleAttachmentNodeName;
            socket = StockMode ? character.GetComponent<WeaponDrivenHands>().stockAnchor :
                character.GetComponentsInChildren<AttachmentNode>(true).FirstOrDefault(n => n.name == name);
            if (socket == null) throw new InvalidOperationException("Missing socket: " + name);
            foreach (var old in character.GetComponentsInChildren<Transform>(true).Where(t => t.name == PreviewName).ToArray())
                Undo.DestroyObjectImmediate(old.gameObject);
            // Keep the actual prefab instance intact so individual model/muzzle overrides can be saved.
            preview = (GameObject)PrefabUtility.InstantiatePrefab(weaponPrefab, character.scene);
            Undo.RegisterCreatedObjectUndo(preview, "Preview fitting weapon");
            preview.name = PreviewName;
            preview.tag = "EditorOnly";
            preview.transform.SetParent(socket.transform, false);
            grip = null;
            handTarget = null;
            // Gameplay spawns the Attachable child, bypassing the prefab's outer
            // authoring container. The preview keeps that container for prefab
            // saves, but it must contribute no placement offset.
            preview.transform.localPosition = Vector3.zero;
            preview.transform.localRotation = Quaternion.identity;
            preview.transform.localScale = Vector3.one;
            var attachable = preview.GetComponentInChildren<Attachable>(true);
            attachable.transform.localPosition = Vector3.zero;
            attachable.transform.localRotation = Quaternion.identity;
            PrefabUtility.RecordPrefabInstancePropertyModifications(preview.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(attachable.transform);
            if (StockMode)
            {
                var anchors = preview.GetComponentInChildren<WeaponGripAnchors>(true);
                anchors.AlignStock();
                PrefabUtility.RecordPrefabInstancePropertyModifications(anchors.transform);
                character.GetComponent<WeaponDrivenHands>().UpdateGripTargets(anchors);
            }
            DisableGameplay(preview);
            foreach (var renderer in preview.GetComponentsInChildren<Renderer>(true)) renderer.enabled = true;
            EditorSceneManager.MarkSceneDirty(character.scene);
            SceneView.RepaintAll();
        }

        static void SaveTransform(Transform transform, string path)
        {
            if (AnimationMode.InAnimationMode())
            {
                Debug.LogWarning("Restore the resting pose before saving offsets.");
                return;
            }
            if (string.IsNullOrEmpty(path)) throw new InvalidOperationException("Target must be a prefab instance.");
            PrefabUtility.RecordPrefabInstancePropertyModifications(transform);
            var serialized = new SerializedObject(transform);
            foreach (var property in new[] { "m_LocalPosition", "m_LocalRotation", "m_LocalScale" })
                PrefabUtility.ApplyPropertyOverride(serialized.FindProperty(property), path, InteractionMode.UserAction);
            AssetDatabase.SaveAssets();
            Debug.Log("Saved " + transform.name + " offsets to " + path);
        }

        void SamplePose()
        {
            if (pose == null || character == null) return;
            var animator = character.GetComponentInChildren<Animator>(true);
            if (!AnimationMode.InAnimationMode()) AnimationMode.StartAnimationMode();
            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(animator.gameObject, pose, poseTime);
            AnimationMode.EndSampling();
            SceneView.RepaintAll();
        }

        void SelectGrip()
        {
            if (preview == null) return;
            if (grip == null)
            {
                var marker = new GameObject(GripName);
                Undo.RegisterCreatedObjectUndo(marker, "Create fitting grip marker");
                marker.tag = "EditorOnly";
                grip = marker.transform;
                grip.SetParent(preview.GetComponentInChildren<Attachable>(true).transform, false);
            }
            Selection.activeTransform = grip;
            Tools.current = Tool.Move;
        }

        void RecordSocket(string action)
        {
            Undo.RecordObject(socket.transform, action);
        }

        void FinishAlignment()
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(socket.transform);
            EditorSceneManager.MarkSceneDirty(character.scene);
            SceneView.RepaintAll();
        }

        void SnapGrip()
        {
            var target = handTarget != null ? handTarget : character.GetComponentInChildren<Animator>(true)
                .GetBoneTransform(HumanBodyBones.RightHand);
            if (target == null) return;
            RecordSocket("Snap weapon grip to hand");
            socket.transform.position += target.position - grip.position;
            FinishAlignment();
        }

        void RotateAboutGrip(Quaternion rotation)
        {
            var fixedPoint = grip.position;
            RecordSocket("Rotate weapon about grip");
            socket.transform.rotation = rotation * socket.transform.rotation;
            socket.transform.position += fixedPoint - grip.position;
            FinishAlignment();
        }

        void PointForward()
        {
            var muzzle = preview.GetComponentInChildren<ModularWeapon>(true)?.Muzzle;
            if (muzzle == null || (muzzle.position - grip.position).sqrMagnitude < 0.000001f)
            {
                Debug.LogWarning("Place the grip behind the muzzle before aligning the barrel.");
                return;
            }
            RotateAboutGrip(Quaternion.FromToRotation(muzzle.position - grip.position, character.transform.forward));
        }

        void RollGrip(float degrees) => RotateAboutGrip(Quaternion.AngleAxis(degrees, character.transform.forward));

        void FreezePose()
        {
            if (character == null || !AnimationMode.InAnimationMode()) return;
            var animator = character.GetComponentInChildren<Animator>(true);
            var bones = animator.GetComponentsInChildren<Transform>(true)
                .Where(t => t != animator.transform && t.GetComponentInParent<AttachmentNode>() == null).ToArray();
            var positions = bones.Select(t => t.localPosition).ToArray();
            var rotations = bones.Select(t => t.localRotation).ToArray();
            var scales = bones.Select(t => t.localScale).ToArray();
            AnimationMode.StopAnimationMode();
            Undo.RecordObjects(bones, "Freeze fitting pose");
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].localPosition = positions[i];
                bones[i].localRotation = rotations[i];
                bones[i].localScale = scales[i];
                PrefabUtility.RecordPrefabInstancePropertyModifications(bones[i]);
            }
            EditorSceneManager.MarkSceneDirty(character.scene);
            SceneView.RepaintAll();
        }

        void DrawGuides(SceneView view)
        {
            if (socket == null) return;
            Handles.Label(socket.transform.position, socket.name);
            if (StockMode && preview != null)
            {
                var anchors = preview.GetComponentInChildren<WeaponGripAnchors>(true);
                foreach (var point in new[] { anchors.stockContact, anchors.rightHandGrip, anchors.leftHandGrip })
                {
                    Handles.color = point == anchors.stockContact ? Color.cyan : Color.green;
                    Handles.SphereHandleCap(0, point.position, point.rotation, 0.025f, EventType.Repaint);
                    Handles.Label(point.position, point.name);
                }
                Handles.color = Color.cyan;
                Handles.DrawLine(socket.transform.position, socket.transform.position + socket.transform.forward * 0.6f);
            }
            if (grip != null)
            {
                Handles.color = Color.green;
                Handles.SphereHandleCap(0, grip.position, Quaternion.identity, 0.035f, EventType.Repaint);
                Handles.Label(grip.position, "Right-hand grip");
            }
            var muzzle = preview != null ? preview.GetComponentInChildren<ModularWeapon>(true)?.Muzzle : null;
            if (muzzle != null)
            {
                Handles.color = Color.yellow;
                Handles.DrawLine(muzzle.position, muzzle.position + muzzle.forward * 0.4f);
                Handles.Label(muzzle.position, "Muzzle (+Z)");
                if (grip != null) Handles.DrawLine(grip.position, muzzle.position);
            }
        }

        void PreviewBothHands()
        {
            if (!StockMode || preview == null || pose == null) return;
            if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
            var animator = character.GetComponentInChildren<Animator>(true);
            var hands = character.GetComponent<WeaponDrivenHands>();
            var anchors = preview.GetComponentInChildren<WeaponGripAnchors>(true);
            var builder = animator.GetComponent<RigBuilder>();
            var controller = animator.runtimeAnimatorController;
            bool wasEnabled = animator.enabled;
            var culling = animator.cullingMode;
            var rigs = character.GetComponentsInChildren<Rig>(true);
            var weights = rigs.Select(r => r.weight).ToArray();
            float rightWeight = hands.rightArm.weight, leftWeight = hands.leftArm.weight;
            var bones = animator.GetComponentsInChildren<Transform>(true)
                .Where(t => t != animator.transform && t.GetComponentInParent<AttachmentNode>() == null).ToArray();
            Undo.RecordObjects(bones, "Preview weapon-driven hands");
            var graph = PlayableGraph.Create("Weapon-driven fitting pose");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            try
            {
                animator.enabled = true;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.runtimeAnimatorController = null;
                var clip = AnimationClipPlayable.Create(graph, pose);
                clip.SetTime(poseTime);
                var output = AnimationPlayableOutput.Create(graph, "Pose", animator);
                output.SetSourcePlayable(clip);
                graph.Play();
                graph.Evaluate(0);
                anchors.AlignStock();
                hands.UpdateGripTargets(anchors);
                foreach (var rig in rigs) rig.weight = rig.name == "WeaponHandsRig" ? 1 : 0;
                hands.rightArm.weight = hands.leftArm.weight = 1;
                builder.Build(graph);
                builder.SyncLayers();
                graph.Evaluate(0);
                float rightError = Vector3.Distance(hands.rightArm.data.tip.position, anchors.rightHandGrip.position);
                float leftError = Vector3.Distance(hands.leftArm.data.tip.position, anchors.leftHandGrip.position);
                if (rightError > 0.015f || leftError > 0.015f)
                    Debug.LogWarning($"Grip is outside comfortable arm reach: right error {rightError * 100:F1} cm, left error {leftError * 100:F1} cm. Move the stock or grips closer to the body.");
                var positions = bones.Select(t => t.localPosition).ToArray();
                var rotations = bones.Select(t => t.localRotation).ToArray();
                var scales = bones.Select(t => t.localScale).ToArray();
                graph.Destroy();
                builder.Clear();
                animator.runtimeAnimatorController = controller;
                animator.enabled = wasEnabled;
                for (int i = 0; i < bones.Length; i++)
                {
                    bones[i].localPosition = positions[i];
                    bones[i].localRotation = rotations[i];
                    bones[i].localScale = scales[i];
                    PrefabUtility.RecordPrefabInstancePropertyModifications(bones[i]);
                }
                PrefabUtility.RecordPrefabInstancePropertyModifications(anchors.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(hands.rightTarget);
                PrefabUtility.RecordPrefabInstancePropertyModifications(hands.leftTarget);
                Debug.Log($"WEAPON_HANDS_PREVIEW right={rightError:F6}m left={leftError:F6}m stock={Vector3.Distance(anchors.stockContact.position, socket.transform.position):F6}m");
            }
            finally
            {
                if (graph.IsValid()) graph.Destroy();
                builder.Clear();
                for (int i = 0; i < rigs.Length; i++) rigs[i].weight = weights[i];
                hands.rightArm.weight = rightWeight;
                hands.leftArm.weight = leftWeight;
                animator.runtimeAnimatorController = controller;
                animator.enabled = wasEnabled;
                animator.cullingMode = culling;
            }
            if (character.scene.path == ScenePath) DisableGameplay(character);
            EditorSceneManager.MarkSceneDirty(character.scene);
            SceneView.RepaintAll();
        }

        [MenuItem("Nikke/Weapon Fitting/Refresh Stock Preview")]
        public static void RefreshStockPreview()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var tool = CreateInstance<WeaponFittingWindow>();
            tool.character = FindCharacter();
            tool.weaponLed = true;
            tool.ShowWeapon();
            tool.PreviewBothHands();
            DestroyImmediate(tool);
            EditorSceneManager.SaveScene(scene);
        }

        internal static void DisableGameplay(GameObject root)
        {
            foreach (var behaviour in root.GetComponentsInChildren<Behaviour>(true))
            {
                behaviour.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(behaviour);
            }
            foreach (var collider in root.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
            }
        }

        [MenuItem("Nikke/Weapon Fitting/Create Scene")]
        public static void CreateScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor (1 metre grid)";
            floor.transform.position = new Vector3(0, -0.05f, 0);
            floor.transform.localScale = new Vector3(8, 0.1f, 8);
            var floorMaterial = GetMaterial("FittingFloor", new Color(0.10f, 0.13f, 0.17f));
            var gridMaterial = GetMaterial("FittingGrid", new Color(0.32f, 0.40f, 0.48f));
            floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;
            for (int i = -4; i <= 4; i++)
                foreach (bool alongX in new[] { true, false })
                {
                    var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    line.name = "Grid " + i;
                    line.transform.position = alongX ? new Vector3(0, 0.005f, i) : new Vector3(i, 0.005f, 0);
                    line.transform.localScale = alongX ? new Vector3(8, 0.005f, 0.015f) : new Vector3(0.015f, 0.005f, 8);
                    line.GetComponent<Renderer>().sharedMaterial = gridMaterial;
                    UnityEngine.Object.DestroyImmediate(line.GetComponent<Collider>());
                }
            var camera = new GameObject("Fitting Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(3, 2.4f, -4);
            camera.transform.LookAt(new Vector3(0, 1, 0));
            camera.gameObject.AddComponent<AudioListener>();
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.5f;
            light.transform.rotation = Quaternion.Euler(45, -30, 0);
            RenderSettings.ambientLight = new Color(0.65f, 0.65f, 0.65f);
            GameObject rapi = null;
            foreach (var entry in new[] {
                ("Rapi — tune sockets", "Assets/Nikke/Characters/Rapi/Player_Rapi.prefab", -1.25f),
                ("Sample — compare sockets", "Assets/Shooter/Prefabs/[BB] ShooterPlayer.prefab", 1.25f) })
            {
                var character = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(entry.Item2), scene);
                character.name = entry.Item1;
                character.transform.position = new Vector3(entry.Item3, 0, 0);
                DisableGameplay(character);
                if (rapi == null) rapi = character;
                var marker = new GameObject(entry.Item1 + " label").AddComponent<TextMesh>();
                marker.text = entry.Item1;
                marker.characterSize = 0.055f;
                marker.fontSize = 40;
                marker.anchor = TextAnchor.MiddleCenter;
                marker.transform.position = new Vector3(entry.Item3, 2, 0);
                marker.transform.rotation = Quaternion.Euler(0, 180, 0);
            }
            // Build previews through the same tool path used when editing.
            var tool = CreateInstance<WeaponFittingWindow>();
            foreach (var root in scene.GetRootGameObjects().Where(go => go.GetComponent<WeaponController>() != null))
            {
                tool.character = root;
                tool.weaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(root.name.Contains("Rapi")
                    ? "Assets/Nikke/Weapons/Rapi/Weapon_Rapi.prefab"
                    : "Assets/Shooter/Prefabs/Weapons/Weapon_AssaultRifle.prefab");
                tool.ShowWeapon();
            }
            DestroyImmediate(tool);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("Created weapon fitting scene: " + ScenePath);
            if (!Application.isBatchMode) { Open(); Selection.activeGameObject = rapi; }
        }

        static Material GetMaterial(string name, Color color)
        {
            var path = "Assets/Nikke/TestScenes/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
        }

        [MenuItem("Nikke/Weapon Fitting/Repair Preview Placement")]
        public static void RepairPreviewPlacement()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var tool = CreateInstance<WeaponFittingWindow>();
            foreach (var root in scene.GetRootGameObjects().Where(go => go.GetComponent<WeaponController>() != null))
            {
                tool.character = root;
                tool.weaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(root.name.Contains("Rapi")
                    ? "Assets/Nikke/Weapons/Rapi/Weapon_Rapi.prefab"
                    : "Assets/Shooter/Prefabs/Weapons/Weapon_AssaultRifle.prefab");
                tool.ShowWeapon();
            }
            DestroyImmediate(tool);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Repaired fitting preview placement without changing character sockets.");
        }
    }
}

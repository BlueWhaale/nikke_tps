using Blocks.Gameplay.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Blocks.Gameplay.Shooter.Editor
{
    [CustomEditor(typeof(RaptureHitProcessor))]
    internal sealed class RaptureHitProcessorEditor : UnityEditor.Editor
    {
        private const string AddCoreMenu = "Nikke/Add Enemy Core";
        private const string UndoName = "Add Enemy Core";
        private const string DamageFontGuid = "459af166dfdbc504e840314a45220007";

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Add Core"))
                {
                    AddCoreToSelection(((RaptureHitProcessor)target).gameObject);
                }
            }
        }

        [MenuItem(AddCoreMenu, true)]
        private static bool CanAddCore()
        {
            return Selection.activeGameObject != null && !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        [MenuItem(AddCoreMenu)]
        private static void AddCoreFromMenu()
        {
            AddCoreToSelection(Selection.activeGameObject);
        }

        private static void AddCoreToSelection(GameObject selected)
        {
            if (EditorUtility.IsPersistent(selected))
            {
                if (PrefabUtility.IsPartOfImmutablePrefab(selected))
                {
                    EditorUtility.DisplayDialog(UndoName, "Create and select an editable prefab or prefab variant to add a core to this model.", "OK");
                    return;
                }

                PrefabStage stage = PrefabStageUtility.OpenPrefab(AssetDatabase.GetAssetPath(selected));
                if (stage == null)
                {
                    return;
                }
                selected = stage.prefabContentsRoot;
            }

            IHittable hitReceiver = selected.GetComponentInParent<IHittable>(true);
            RaptureHitProcessor processor = hitReceiver as RaptureHitProcessor;
            if (hitReceiver != null && processor == null)
            {
                EditorUtility.DisplayDialog(UndoName, "This object uses a different hit processor. Select an enemy with a Rapture Hit Processor or an enemy with no hit processor.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);

            bool addedProcessor = processor == null;
            if (addedProcessor)
            {
                processor = Undo.AddComponent<RaptureHitProcessor>(selected);
            }

            GameObject enemy = processor.gameObject;
            Collider body = enemy.GetComponent<Collider>();
            var core = new GameObject(GameObjectUtility.GetUniqueNameForSibling(enemy.transform, "Core"));
            GameObjectUtility.SetParentAndAlign(core, enemy);
            core.layer = body != null ? body.gameObject.layer : selected.layer;
            if (body is BoxCollider bodyBox)
            {
                core.transform.localPosition = bodyBox.center;
            }
            Undo.RegisterCreatedObjectUndo(core, UndoName);

            SphereCollider collider = Undo.AddComponent<SphereCollider>(core);
            Undo.RecordObject(collider, UndoName);
            if (body is BoxCollider box)
            {
                collider.radius = Mathf.Min(box.size.x, box.size.y, box.size.z) * 0.1f;
            }
            else
            {
                collider.radius = 0.25f;
            }

            var properties = new SerializedObject(processor);
            SerializedProperty firstCore = properties.FindProperty("coreCollider");
            if (firstCore.objectReferenceValue == null)
            {
                firstCore.objectReferenceValue = collider;
            }
            else
            {
                SerializedProperty otherCores = properties.FindProperty("additionalCoreColliders");
                int index = otherCores.arraySize;
                otherCores.arraySize++;
                otherCores.GetArrayElementAtIndex(index).objectReferenceValue = collider;
            }

            SerializedProperty font = properties.FindProperty("damageFont");
            if (addedProcessor && font.objectReferenceValue == null)
            {
                font.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(DamageFontGuid));
            }
            properties.ApplyModifiedProperties();

            Undo.CollapseUndoOperations(undoGroup);
            Selection.activeGameObject = core;
        }
    }
}

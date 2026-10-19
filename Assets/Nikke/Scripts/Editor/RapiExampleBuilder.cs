using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Shooter;

namespace Nikke.Editor
{
    public static class RapiExampleBuilder
    {
        const string Folder = "Assets/Nikke/Characters/Rapi";

        [MenuItem("Nikke/Create Rapi Example")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var weapon = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nikke/Weapons/Rapi/Weapon_Rapi.prefab");
            if (weapon == null || weapon.GetComponentInChildren<ModularWeapon>(true) == null)
                throw new InvalidOperationException("Rapi weapon prefab is missing its assault rifle components.");
            var loadout = GetOrCreate<WeaponLoadout>(Folder + "/Loadout_Rapi.asset");
            loadout.weaponPrefabs = new List<GameObject> { weapon };
            var sampleLoadout = AssetDatabase.LoadAssetAtPath<WeaponLoadout>("Assets/Shooter/Data/WeaponLoadout.asset");
            if (sampleLoadout != null) loadout.weaponPrefabs.AddRange(sampleLoadout.weaponPrefabs);
            loadout.defaultWeaponIndex = 0;
            EditorUtility.SetDirty(loadout);

            var root = PrefabUtility.LoadPrefabContents("Assets/Shooter/Prefabs/[BB] ShooterPlayer.prefab");
            try
            {
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                    if (child != null && PrefabUtility.IsAnyPrefabInstanceRoot(child.gameObject))
                        PrefabUtility.UnpackPrefabInstance(child.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                root.name = "Player_Rapi";
                var animator = root.GetComponentInChildren<Animator>();
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nikke/Models/rapi.fbx"));
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                model.transform.SetParent(animator.transform, false);
                var importedAnimator = model.GetComponent<Animator>();
                if (importedAnimator == null || importedAnimator.avatar == null || !importedAnimator.avatar.isValid || !importedAnimator.avatar.isHuman)
                    throw new InvalidOperationException("Rapi must have a valid Humanoid avatar.");

                var replacements = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
                importedAnimator.runtimeAnimatorController = animator.runtimeAnimatorController;
                importedAnimator.applyRootMotion = false;
                importedAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                replacements[animator] = importedAnimator;
                // The avatar must run on its imported hierarchy root. Preserve animation
                // event receivers and the rig builder on that same GameObject.
                foreach (var sourceComponent in animator.GetComponents<Component>())
                {
                    if (sourceComponent is Transform || sourceComponent is Animator) continue;
                    UnityEditorInternal.ComponentUtility.CopyComponent(sourceComponent);
                    UnityEditorInternal.ComponentUtility.PasteComponentAsNew(model);
                    var copies = model.GetComponents(sourceComponent.GetType());
                    replacements[sourceComponent] = copies[copies.Length - 1];
                }
                for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
                {
                    var source = animator.GetBoneTransform((HumanBodyBones)i);
                    var target = importedAnimator.GetBoneTransform((HumanBodyBones)i);
                    if (source == null || target == null) continue;
                    replacements[source] = target;
                    replacements[source.gameObject] = target.gameObject;
                }
                var oldHips = animator.GetBoneTransform(HumanBodyBones.Hips);
                // Keep named gameplay sockets and their offsets, but attach them to the new bones.
                foreach (var node in root.GetComponentsInChildren<AttachmentNode>(true))
                {
                    if (replacements.TryGetValue(node.transform.parent, out var parent))
                    {
                        var offset = node.transform.parent.TransformVector(node.transform.localPosition);
                        var scale = node.transform.lossyScale;
                        var target = (Transform)parent;
                        node.transform.SetParent(target, false);
                        node.transform.localPosition = target.InverseTransformVector(offset);
                        var parentScale = target.lossyScale;
                        node.transform.localScale = new Vector3(scale.x / parentScale.x,
                            scale.y / parentScale.y, scale.z / parentScale.z);
                    }
                }
                var newRenderer = model.GetComponentInChildren<SkinnedMeshRenderer>();
                foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (!renderer.transform.IsChildOf(model.transform))
                    {
                        replacements[renderer] = newRenderer;
                        replacements[renderer.gameObject] = model;
                        replacements[renderer.transform] = model.transform;
                    }

                foreach (var component in root.GetComponentsInChildren<Component>(true))
                {
                    if (component == null || component is Transform) continue;
                    var serialized = new SerializedObject(component);
                    var property = serialized.GetIterator();
                    while (property.NextVisible(true))
                        if (property.name != "m_GameObject" && property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue != null &&
                            replacements.TryGetValue(property.objectReferenceValue, out var replacement))
                            property.objectReferenceValue = replacement;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                var visuals = root.GetComponent<VisualsAddon>();
                if (visuals != null)
                {
                    var settings = new SerializedObject(visuals);
                    settings.FindProperty("materialSets").ClearArray();
                    settings.FindProperty("useRagdollOnElimination").boolValue = false;
                    settings.FindProperty("ragdollRoot").objectReferenceValue = null;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
                foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (!renderer.transform.IsChildOf(model.transform)) UnityEngine.Object.DestroyImmediate(renderer.gameObject);
                if (oldHips != null) UnityEngine.Object.DestroyImmediate(oldHips.gameObject);
                // Transfer the rig/targets after removing the old visual skeleton.
                foreach (var child in new List<Transform>(GetChildren(animator.transform)))
                    if (child != model.transform) child.SetParent(model.transform, false);
                model.transform.SetParent(animator.transform.parent, false);
                model.transform.localPosition = animator.transform.localPosition;
                model.transform.localRotation = animator.transform.localRotation;
                model.transform.localScale = animator.transform.localScale;
                UnityEngine.Object.DestroyImmediate(animator.gameObject);
                var controller = new SerializedObject(root.GetComponent<WeaponController>());
                controller.FindProperty("weaponLoadout").objectReferenceValue = loadout;
                controller.ApplyModifiedPropertiesWithoutUndo();
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Player_Rapi.prefab");
                var character = GetOrCreate<PlayableCharacter>(Folder + "/Character_Rapi.asset");
                character.displayName = "Rapi";
                character.playerPrefab = prefab;
                character.startingLoadout = loadout;
                EditorUtility.SetDirty(character);
                AssetDatabase.SaveAssets();
                Debug.Log("Rapi example created: " + Folder);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            WeaponDrivenHandsBuilder.Configure();
        }

        static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static IEnumerable<Transform> GetChildren(Transform parent)
        {
            foreach (Transform child in parent) yield return child;
        }
    }
}

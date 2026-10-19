using System;
using System.Linq;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Shooter;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace Nikke.Editor
{
    public static class WeaponDrivenHandsBuilder
    {
        [MenuItem("Nikke/Weapon Fitting/Configure Stock and Both Hands")]
        public static void Configure()
        {
            ConfigureWeapon("Assets/Nikke/Weapons/Rapi/Weapon_Rapi.prefab");
            ConfigureWeapon("Assets/Shooter/Prefabs/Weapons/Weapon_AssaultRifle.prefab");
            ConfigureCharacter("Assets/Nikke/Characters/Rapi/Player_Rapi.prefab");
            Debug.Log("Weapon-driven hands configured for Rapi. Adjust ShoulderStockAnchor and the weapon's StockContact, RightHandGrip and LeftHandGrip markers.");
        }

        static Transform Marker(Transform parent, string name, Vector3 position, Quaternion rotation)
        {
            var marker = parent.Find(name);
            if (marker != null) return marker;
            marker = new GameObject(name).transform;
            marker.SetParent(parent, false);
            marker.localPosition = position;
            marker.localRotation = rotation;
            return marker;
        }

        static void ConfigureWeapon(string path)
        {
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var weapon = prefab.GetComponentInChildren<ModularWeapon>(true);
                var origin = weapon.transform;
                var direction = origin.InverseTransformPoint(weapon.Muzzle.position).normalized;
                var rotation = Quaternion.LookRotation(direction, Vector3.up);
                var grips = weapon.GetComponent<WeaponGripAnchors>() ?? weapon.gameObject.AddComponent<WeaponGripAnchors>();
                grips.stockContact = Marker(origin, "StockContact", -direction * 0.20f, rotation);
                grips.rightHandGrip = Marker(origin, "RightHandGrip", Vector3.zero, rotation);
                grips.leftHandGrip = Marker(origin, "LeftHandGrip", direction * 0.15f, rotation);
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }

        static void ConfigureCharacter(string path)
        {
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var animator = prefab.GetComponentInChildren<Animator>(true);
                var chest = animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.Spine);
                var builder = animator.GetComponent<RigBuilder>();
                var clip = AssetDatabase.LoadAllAssetsAtPath("Assets/Shooter/Art/Animations/Armature_Shoot_AssaultRifle.fbx")
                    .OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
                AnimationMode.StartAnimationMode();
                AnimationMode.BeginSampling();
                AnimationMode.SampleAnimationClip(animator.gameObject, clip, 0);
                AnimationMode.EndSampling();
                var shoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                var worldStock = shoulder.position + prefab.transform.TransformVector(new Vector3(0.015f, -0.045f, -0.06f));
                var worldRotation = Quaternion.LookRotation(prefab.transform.forward, prefab.transform.up);
                var stockPosition = chest.InverseTransformPoint(worldStock);
                var stockRotation = Quaternion.Inverse(chest.rotation) * worldRotation;
                var rightWrist = Quaternion.Inverse(worldRotation) * animator.GetBoneTransform(HumanBodyBones.RightHand).rotation;
                var leftWrist = Quaternion.Inverse(worldRotation) * animator.GetBoneTransform(HumanBodyBones.LeftHand).rotation;
                var rightHint = chest.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.RightLowerArm).position + prefab.transform.TransformVector(new Vector3(0.08f, -0.05f, 0)));
                var leftHint = chest.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.LeftLowerArm).position + prefab.transform.TransformVector(new Vector3(-0.08f, -0.05f, 0)));
                AnimationMode.StopAnimationMode();

                // Retire the earlier hand-led correction so only one solver drives each arm.
                builder.Clear();
                foreach (var old in prefab.GetComponents<MonoBehaviour>().Where(b => b != null && b.GetType().Name == "RightArmAimCorrection").ToArray())
                    UnityEngine.Object.DestroyImmediate(old);
                if (animator.transform.Find("RightArmAimRig") != null &&
                    GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(prefab) == 1)
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(prefab);
                var oldRig = animator.transform.Find("RightArmAimRig");
                if (oldRig != null)
                {
                    var old = oldRig.GetComponent<Rig>();
                    builder.layers.RemoveAll(layer => layer.rig == old);
                    UnityEngine.Object.DestroyImmediate(oldRig.gameObject);
                }
                foreach (string name in new[] { "RightHandAimTarget", "RightElbowAimHint" })
                {
                    var old = chest.Find(name);
                    if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
                }
                bool fresh = prefab.GetComponent<WeaponDrivenHands>() == null;
                var hands = prefab.GetComponent<WeaponDrivenHands>() ?? prefab.AddComponent<WeaponDrivenHands>();
                var anchor = Marker(chest, "ShoulderStockAnchor", stockPosition, stockRotation);
                if (anchor.GetComponent<RigTransform>() == null) anchor.gameObject.AddComponent<RigTransform>();
                anchor.localScale = new Vector3(1 / chest.lossyScale.x, 1 / chest.lossyScale.y, 1 / chest.lossyScale.z);
                hands.stockAnchor = anchor.GetComponent<AttachmentNode>() ?? anchor.gameObject.AddComponent<AttachmentNode>();
                hands.rightTarget = Marker(anchor, "RightGripTarget", Vector3.zero, Quaternion.identity);
                hands.leftTarget = Marker(anchor, "LeftGripTarget", Vector3.zero, Quaternion.identity);
                if (fresh)
                {
                    hands.rightWristRotationOffset = rightWrist.eulerAngles;
                    hands.leftWristRotationOffset = leftWrist.eulerAngles;
                }
                var rigRoot = Marker(animator.transform, "WeaponHandsRig", Vector3.zero, Quaternion.identity);
                var rig = rigRoot.GetComponent<Rig>() ?? rigRoot.gameObject.AddComponent<Rig>();
                rig.weight = 1;
                if (!builder.layers.Any(layer => layer.rig == rig)) builder.layers.Add(new RigLayer(rig));
                hands.rightArm = MakeArm(rigRoot, "RightArm", animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm,
                    HumanBodyBones.RightHand, hands.rightTarget, Marker(chest, "WeaponRightElbowHint", rightHint, Quaternion.identity));
                hands.leftArm = MakeArm(rigRoot, "LeftArm", animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm,
                    HumanBodyBones.LeftHand, hands.leftTarget, Marker(chest, "WeaponLeftElbowHint", leftHint, Quaternion.identity));
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally
            {
                if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        static TwoBoneIKConstraint MakeArm(Transform parent, string name, Animator animator, HumanBodyBones upper,
            HumanBodyBones lower, HumanBodyBones hand, Transform target, Transform hint)
        {
            var node = Marker(parent, name, Vector3.zero, Quaternion.identity);
            var constraint = node.GetComponent<TwoBoneIKConstraint>() ?? node.gameObject.AddComponent<TwoBoneIKConstraint>();
            var data = constraint.data;
            data.root = animator.GetBoneTransform(upper);
            data.mid = animator.GetBoneTransform(lower);
            data.tip = animator.GetBoneTransform(hand);
            data.target = target;
            data.hint = hint;
            data.targetPositionWeight = data.targetRotationWeight = data.hintWeight = 1;
            data.maintainTargetPositionOffset = data.maintainTargetRotationOffset = false;
            constraint.data = data;
            constraint.weight = 0;
            return constraint;
        }
    }
}

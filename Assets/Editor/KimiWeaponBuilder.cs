#if UNITY_EDITOR
using System;
using LostInFolds.Player;
using LostInFolds.Tutorial;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LostInFolds.Editor
{
    /// <summary>
    /// Builds the placeholder stapler and ruler and fits them to Kimi's hands and back.
    /// Real models later: put them inside "StaplePistol_Placeholder" and "Ruler_Placeholder" in place of the blocks.
    /// The grips and the place on the back can be moved by hand; fitting the weapons again resets them.
    /// </summary>
    public static class KimiWeaponBuilder
    {
        private const string PrefabPath = "Assets/Prefabs/KimiVisual.prefab";
        private const string PistolName = "StaplePistol_Placeholder";
        private const string RulerName = "Ruler_Placeholder";
        private const string PistolGripName = "PistolGrip";
        private const string RulerGripName = "RulerGrip";
        private const string RulerBackName = "RulerBack";
        /// <summary>Everything this builder makes, and the name an older version used.</summary>
        private static readonly string[] OwnNames =
        {
            PistolName, RulerName, PistolGripName, RulerGripName, RulerBackName, "Stapler_Placeholder"
        };

        /// <summary>From the grip to the end of the blade.</summary>
        public const float RulerReach = 1.22f;
        /// <summary>From the wrist to the middle of the closed hand.</summary>
        private const float PalmDistance = 0.075f;
        // The ruler's grip in the T-pose, behind the left shoulder, and the direction of its blade.
        // The more the blade crosses the back, the more it wags while the shoulders sway in a run.
        private static readonly Vector3 BackPlace = new Vector3(-0.27f, 1.7f, -0.2f);
        private static readonly Vector3 BackBlade = new Vector3(0.2f, -1f, 0f);

        [MenuItem("Lost in Folds/Fit Weapons To Kimi (Prefab And Open Scene)")]
        public static void FitPrefabAndScene()
        {
            using (var prefab = new PrefabUtility.EditPrefabContentsScope(PrefabPath))
            {
                Fit(prefab.prefabContentsRoot.GetComponent<KimiCombatView>());
            }

            var view = Object.FindFirstObjectByType<KimiCombatView>(FindObjectsInactive.Include);
            if (view == null || PrefabUtility.IsPartOfPrefabInstance(view)) return;

            GameObject[] weapons = Fit(view);
            var tutorial = Object.FindFirstObjectByType<TutorialController>(FindObjectsInactive.Include);
            if (tutorial != null) GiveToTutorial(tutorial, weapons);
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        }

        /// <summary>Kimi starts the tutorial with empty hands and picks the weapons up later.</summary>
        public static void GiveToTutorial(TutorialController tutorial, GameObject[] weapons)
        {
            TutorialSceneBuilder.Set(tutorial, "pistolInHand", weapons[0]);
            TutorialSceneBuilder.Set(tutorial, "rulerInHand", weapons[1]);
            foreach (GameObject weapon in weapons) weapon.SetActive(false);
        }

        /// <summary>Replaces Kimi's weapons. Returns the stapler in the right hand and the ruler on the back.</summary>
        public static GameObject[] Fit(KimiCombatView view)
        {
            foreach (Transform part in view.GetComponentsInChildren<Transform>(true))
            {
                if (part != null && Array.IndexOf(OwnNames, part.name) >= 0) Object.DestroyImmediate(part.gameObject);
            }

            var animator = view.GetComponent<Animator>();
            Transform pistolGrip = AddGrip(animator, PistolGripName, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            Transform rulerGrip = AddGrip(animator, RulerGripName, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            // The head's parent carries the mesh of the torso.
            Transform rulerBack = AddMount(
                animator, RulerBackName, animator.GetBoneTransform(HumanBodyBones.Head).parent,
                BackPlace, Quaternion.LookRotation(Vector3.back, BackBlade));

            var pistol = new GameObject(PistolName);
            pistol.transform.SetParent(pistolGrip, false);
            BuildPistol(pistol.transform, LoadHeldMaterial);
            var ruler = new GameObject(RulerName);
            ruler.transform.SetParent(rulerBack, false);
            BuildRuler(ruler.transform, LoadHeldMaterial);

            TutorialSceneBuilder.Set(view, "_pistolGrip", pistolGrip);
            TutorialSceneBuilder.Set(view, "_rulerGrip", rulerGrip);
            TutorialSceneBuilder.Set(view, "_rulerBack", rulerBack);
            TutorialSceneBuilder.Set(view, "_ruler", ruler.transform);
            return new[] { pistol, ruler };
        }

        /// <summary>A stapler with a handle, held at the origin. The barrel is +Z.</summary>
        public static void BuildPistol(Transform parent, Func<string, Material> material)
        {
            AddBlock(parent, "Handle", new Vector3(0f, -0.07f, -0.015f), new Vector3(0.07f, 0.2f, 0.085f), material("Ink"), 14f);
            AddBlock(parent, "Base", new Vector3(0f, 0.055f, 0.13f), new Vector3(0.1f, 0.04f, 0.46f), material("Slate"));
            AddBlock(parent, "Lid", new Vector3(0f, 0.135f, 0.1f), new Vector3(0.115f, 0.075f, 0.42f), material("Red"), -7f);
            AddBlock(parent, "Head", new Vector3(0f, 0.1f, 0.335f), new Vector3(0.105f, 0.06f, 0.05f), material("Ink"));
        }

        /// <summary>A wooden school ruler, held at the origin. The blade is +Y and its flat side +Z.</summary>
        public static void BuildRuler(Transform parent, Func<string, Material> material)
        {
            const float Length = 1.2f;
            AddBlock(parent, "Blade", new Vector3(0f, RulerReach - Length * 0.5f, 0f), new Vector3(0.16f, Length, 0.035f), material("Tan"));
            for (int i = 0; i < 9; i++)
            {
                float length = i % 2 == 0 ? 0.085f : 0.05f;
                AddBlock(parent, "Tick", new Vector3(0.08f - length * 0.5f, 0.14f + i * 0.125f, 0f), new Vector3(length, 0.018f, 0.045f), material("Ink"));
            }

            AddBlock(parent, "Grip", new Vector3(0f, -0.02f, 0f), new Vector3(0.1f, 0.24f, 0.06f), material("Red"));
        }

        private static void AddBlock(Transform parent, string name, Vector3 position, Vector3 size, Material material, float pitch = 0f)
        {
            TutorialSceneBuilder.AddPart(parent, name, PrimitiveType.Cube, position, size, material, new Vector3(pitch, 0f, 0f));
        }

        /// <summary>
        /// Kimi's own shader for things Kimi holds. Its stencil keeps the white paper backing from covering a weapon
        /// on the far side of the body.
        /// </summary>
        private static Material LoadHeldMaterial(string color) => TutorialSceneBuilder.LoadMaterial("Mat_KimiPaper_" + color);

        private static Transform AddGrip(Animator animator, string name, HumanBodyBones forearm, HumanBodyBones hand)
        {
            Transform bone = animator.GetBoneTransform(hand);
            Vector3 wrist = GetTPose(animator, bone).GetColumn(3);
            Vector3 elbow = GetTPose(animator, animator.GetBoneTransform(forearm)).GetColumn(3);
            // In the T-pose the thumbs point forward.
            Vector3 fingers = (wrist - elbow).normalized;
            return AddMount(animator, name, bone, wrist + fingers * PalmDistance, Quaternion.LookRotation(fingers, Vector3.forward));
        }

        /// <summary>Adds an empty child to a bone at a place that is given for the T-pose.</summary>
        private static Transform AddMount(Animator animator, string name, Transform bone, Vector3 place, Quaternion rotation)
        {
            Matrix4x4 pose = GetTPose(animator, bone);
            var mount = new GameObject(name).transform;
            mount.SetParent(bone, false);
            mount.localPosition = pose.inverse.MultiplyPoint3x4(place);
            mount.localRotation = Quaternion.Inverse(pose.rotation) * rotation;
            return mount;
        }

        /// <summary>A bone in the T-pose of the avatar, whatever pose the model has right now.</summary>
        private static Matrix4x4 GetTPose(Animator animator, Transform bone)
        {
            SkeletonBone[] skeleton = animator.avatar.humanDescription.skeleton;
            Matrix4x4 pose = Matrix4x4.identity;
            for (Transform t = bone; t != animator.transform; t = t.parent)
            {
                int i = Array.FindIndex(skeleton, b => b.name == t.name);
                pose = (i >= 0
                    ? Matrix4x4.TRS(skeleton[i].position, skeleton[i].rotation, skeleton[i].scale)
                    : Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale)) * pose;
            }

            return pose;
        }
    }
}
#endif

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using LostInFolds.Dungeon;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using Object = UnityEngine.Object;

namespace LostInFolds.Editor
{
    /// <summary>
    /// Several scenes play the same intro Timeline, but it is rebuilt inside PrototypeScene. The new tracks and cameras are
    /// unknown to the other scenes, so their cutscene stops working. This copies the cameras and all links to the open scene.
    /// </summary>
    public static class IntroCutsceneCopier
    {
        private const string SourceScenePath = "Assets/Scenes/PrototypeScene.unity";
        private const string CameraRigName = "StrandedTrainVirtualCameras";
        /// <summary>What Kimi says after the cutscene belongs to each scene.</summary>
        private static readonly HashSet<string> KeptIntroFields = new HashSet<string> { "m_Script", "overheadText", "linesAfterIntro" };

        [MenuItem("Lost in Folds/Copy Intro Cutscene To Open Scene")]
        public static void CopyToOpenScene()
        {
            Scene target = SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || target.path == SourceScenePath)
            {
                Debug.LogError("Stop Play Mode and open the scene that should receive the cutscene of PrototypeScene.");
                return;
            }

            var targetIntro = FindIn<StrandedTrainIntroController>(target);
            if (targetIntro == null)
            {
                Debug.LogError($"{target.path} has no StrandedTrainIntroController.");
                return;
            }

            Scene source = EditorSceneManager.OpenScene(SourceScenePath, OpenSceneMode.Additive);
            try
            {
                var sourceIntro = FindIn<StrandedTrainIntroController>(source);
                CopyCameraRig(source, target);

                var director = targetIntro.GetComponent<PlayableDirector>();
                EditorUtility.CopySerialized(sourceIntro.GetComponent<PlayableDirector>(), director);
                Relink(director, source, target);
                var receiver = targetIntro.GetComponent<SignalReceiver>();
                EditorUtility.CopySerialized(sourceIntro.GetComponent<SignalReceiver>(), receiver);
                Relink(receiver, source, target);
                CopyIntroFields(sourceIntro, targetIntro);
                Relink(targetIntro, source, target);

                if (!IsComplete(director, target)) return;
                EditorSceneManager.MarkSceneDirty(target);
                EditorSceneManager.SaveScene(target);
                Debug.Log($"Intro cutscene copied to {target.path}");
            }
            finally
            {
                EditorSceneManager.CloseScene(source, true);
            }
        }

        private static void CopyCameraRig(Scene source, Scene target)
        {
            GameObject old = Array.Find(target.GetRootGameObjects(), root => root.name == CameraRigName);
            if (old != null) Object.DestroyImmediate(old);
            GameObject original = Array.Find(source.GetRootGameObjects(), root => root.name == CameraRigName);
            GameObject copy = Object.Instantiate(original);
            copy.name = CameraRigName;
            SceneManager.MoveGameObjectToScene(copy, target);
        }

        private static void CopyIntroFields(StrandedTrainIntroController from, StrandedTrainIntroController to)
        {
            var target = new SerializedObject(to);
            SerializedProperty field = new SerializedObject(from).GetIterator();
            for (bool enter = true; field.NextVisible(enter); enter = false)
            {
                if (!KeptIntroFields.Contains(field.name)) target.CopyFromSerializedProperty(field);
            }

            target.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Points every reference into the source scene at the same object of the target scene.</summary>
        private static void Relink(Component component, Scene source, Scene target)
        {
            var so = new SerializedObject(component);
            SerializedProperty property = so.GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.name == "m_GameObject") continue;
                Object value = property.objectReferenceValue;
                Transform place = value is GameObject go ? go.transform : value is Component part ? part.transform : null;
                if (place == null || place.gameObject.scene != source) continue;

                Transform match = FindSame(place, target);
                if (match == null)
                {
                    property.objectReferenceValue = null;
                    Debug.LogError($"{target.path} has no '{place.name}' for {component.GetType().Name}.{property.propertyPath}.");
                }
                else if (value is GameObject)
                {
                    property.objectReferenceValue = match.gameObject;
                }
                else
                {
                    Type type = value.GetType();
                    int index = Array.IndexOf(place.GetComponents(type), (Component)value);
                    Component[] candidates = match.GetComponents(type);
                    property.objectReferenceValue = index < candidates.Length ? candidates[index] : null;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The object with the same path; siblings with equal names are told apart by their order.</summary>
        private static Transform FindSame(Transform original, Scene target)
        {
            if (original.parent == null)
            {
                GameObject root = Array.Find(target.GetRootGameObjects(), candidate => candidate.name == original.name);
                return root != null ? root.transform : null;
            }

            Transform parent = FindSame(original.parent, target);
            if (parent == null) return null;

            int skip = 0;
            foreach (Transform sibling in original.parent)
            {
                if (sibling == original) break;
                if (sibling.name == original.name) skip++;
            }

            foreach (Transform child in parent)
            {
                if (child.name == original.name && skip-- == 0) return child;
            }

            return null;
        }

        /// <summary>Every track and every camera shot must point at something in this scene, or the cutscene would hang.</summary>
        private static bool IsComplete(PlayableDirector director, Scene target)
        {
            bool isComplete = true;
            foreach (PlayableBinding output in director.playableAsset.outputs)
            {
                var bound = director.GetGenericBinding(output.sourceObject) as Component;
                if (bound == null || bound.gameObject.scene != target)
                {
                    isComplete = false;
                    Debug.LogError($"Track '{output.streamName}' is not linked in {target.path}.");
                }

                if (!(output.sourceObject is CinemachineTrack shots)) continue;
                foreach (TimelineClip clip in shots.GetClips())
                {
                    CinemachineVirtualCameraBase shotCamera = ((CinemachineShot)clip.asset).VirtualCamera.Resolve(director);
                    if (shotCamera != null && shotCamera.gameObject.scene == target) continue;
                    isComplete = false;
                    Debug.LogError($"Shot '{clip.displayName}' has no camera in {target.path}.");
                }
            }

            return isComplete;
        }

        private static T FindIn<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }

            return null;
        }
    }
}
#endif

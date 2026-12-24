using System;
using System.Collections.Generic;
using LostInFolds.Tutorial;
using UnityEngine;

namespace LostInFolds.Data
{
    /// <summary>Texts, order and numbers of the tutorial. Remove a step from the list to leave it out.</summary>
    [CreateAssetMenu(fileName = "TutorialConfig", menuName = "Lost in Folds/Tutorial Config")]
    public sealed class TutorialConfig : ScriptableObject
    {
        [Serializable]
        public struct Step
        {
            public TutorialStep step;
            [Tooltip("How often it has to be done.")]
            [Min(1)] public int count;
            [Tooltip("Shown as a key cap, for example E or Klik Kanan.")]
            public string key;
            public string instruction;
            [Tooltip("Typed above Kimi's head when the step begins.")]
            [TextArea] public string[] kimiLines;
        }

        [SerializeField] private Step[] steps = Array.Empty<Step>();
        [SerializeField, TextArea] private string[] finishedLines = Array.Empty<string>();
        [SerializeField, TextArea] private string[] retryLines = Array.Empty<string>();

        [Header("Distances")]
        [SerializeField, Min(0.5f)] private float findDistance = 3f;
        [SerializeField, Min(0.5f)] private float pickupReach = 2f;

        [Header("Timing")]
        [Tooltip("Pause after a finished step before the next one appears.")]
        [SerializeField, Min(0f)] private float stepPauseSeconds = 0.9f;
        [SerializeField, Min(0.1f)] private float skipHoldSeconds = 1f;
        [SerializeField, Min(0.1f)] private float retryFoldSeconds = 0.45f;

        public IReadOnlyList<Step> Steps => steps;
        public string[] FinishedLines => finishedLines;
        public string[] RetryLines => retryLines;
        public float FindDistance => findDistance;
        public float PickupReach => pickupReach;
        public float StepPauseSeconds => stepPauseSeconds;
        public float SkipHoldSeconds => skipHoldSeconds;
        public float RetryFoldSeconds => retryFoldSeconds;
    }
}

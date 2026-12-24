using System;
using System.Collections.Generic;

namespace LostInFolds.Tutorial
{
    /// <summary>What the player learns, one thing at a time.</summary>
    public enum TutorialStep
    {
        FindRuler,
        PullRuler,
        SlashTargets,
        Dodge,
        DefeatBlob,
        TakePistol,
        ShootSeals,
        TurnPage
    }

    /// <summary>Pure order and counting of the tutorial steps. Only the current step can make progress.</summary>
    public sealed class TutorialProgress
    {
        private readonly List<KeyValuePair<TutorialStep, int>> _steps = new List<KeyValuePair<TutorialStep, int>>();

        /// <param name="steps">Steps in playing order with how often each has to be done.</param>
        public TutorialProgress(IEnumerable<KeyValuePair<TutorialStep, int>> steps)
        {
            if (steps == null) throw new ArgumentNullException(nameof(steps));
            foreach (KeyValuePair<TutorialStep, int> step in steps)
            {
                _steps.Add(new KeyValuePair<TutorialStep, int>(step.Key, Math.Max(1, step.Value)));
            }
        }

        public int Index { get; private set; }
        public int Done { get; private set; }
        public bool IsFinished => Index >= _steps.Count;
        public int Needed => IsFinished ? 0 : _steps[Index].Value;
        public bool IsStepDone => !IsFinished && Done >= Needed;

        public bool IsCurrent(TutorialStep step) => !IsFinished && _steps[Index].Key == step;

        /// <summary>Counts one success. Returns false when it is not what the player should do now.</summary>
        public bool Report(TutorialStep step)
        {
            if (!IsCurrent(step) || IsStepDone) return false;
            Done++;
            return true;
        }

        /// <summary>Goes to the next step once the current one is done.</summary>
        public bool Advance()
        {
            if (!IsStepDone) return false;
            Index++;
            Done = 0;
            return true;
        }

        public void SkipAll()
        {
            Index = _steps.Count;
            Done = 0;
        }
    }
}

using System;

namespace LostInFolds.Player
{
    /// <summary>
    /// Turns the root travel of an animation that is only evaluated a few times per second into a speed that can be
    /// applied every frame. The poses stay choppy, the character still glides evenly through the world.
    /// </summary>
    public sealed class RootMotionSpeed
    {
        private const float MaxCorrection = 3f;
        /// <summary>Lets the push-off of each step through, but not the jolt of switching between clips.</summary>
        private const float MaxRhythm = 1.15f;

        private readonly float[] _clipSpeeds;

        /// <param name="clipSpeeds">Measured root speeds of the blend tree at evenly spaced blend values from 0 to 1.</param>
        public RootMotionSpeed(float[] clipSpeeds)
        {
            if (clipSpeeds == null || clipSpeeds.Length < 2)
            {
                throw new ArgumentException("At least two measured speeds are needed.", nameof(clipSpeeds));
            }

            _clipSpeeds = clipSpeeds;
        }

        /// <summary>Current speed in units per second.</summary>
        public float Value { get; private set; }

        /// <summary>Takes the distance the root travelled during one pose step.</summary>
        /// <param name="blend">Blend value the step was played with.</param>
        /// <param name="tunedSpeed">Speed the game balance asks for; small clip differences are scaled towards it.</param>
        public void AddStep(float distance, float seconds, float blend, float tunedSpeed)
        {
            if (seconds <= 0f)
            {
                return;
            }

            float clipSpeed = GetClipSpeed(blend);
            float correction = clipSpeed > 0.01f ? Math.Min(MaxCorrection, tunedSpeed / clipSpeed) : 0f;
            Value = Math.Min(Math.Abs(distance) / seconds * correction, tunedSpeed * MaxRhythm);
        }

        public void Reset()
        {
            Value = 0f;
        }

        private float GetClipSpeed(float blend)
        {
            float position = Math.Max(0f, Math.Min(1f, blend)) * (_clipSpeeds.Length - 1);
            int index = Math.Min((int)position, _clipSpeeds.Length - 2);
            return _clipSpeeds[index] + (_clipSpeeds[index + 1] - _clipSpeeds[index]) * (position - index);
        }
    }
}

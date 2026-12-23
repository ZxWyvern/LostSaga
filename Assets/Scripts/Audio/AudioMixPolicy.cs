using System;
using System.Collections.Generic;

namespace LostInFolds.Audio
{
    /// <summary>
    /// Logical sound cue identifiers for throttling, mix hierarchy, and fallback lookup.
    /// </summary>
    public enum AudioCueId
    {
        Shot = 0,
        Dodge = 1,
        Reflect = 2,
        EnemyDamaged = 3,
        EnemyDamagedCritical = 4,
        EnemyKilled = 5,
        PlayerDamaged = 6,
        PlayerDied = 7,
        EraserWarning = 8,
        EraserStalled = 9,
        RoomErased = 10,
        CaughtByEraser = 11,
        PaperCollected = 12,
        RoomEntered = 13,
        ComponentPickedUp = 14,
        VillagerRestored = 15,
        UpgradeApplied = 16,
        RunExtracted = 17,
        RunFailed = 18,
        PauseToggle = 19,
        Heartbeat = 20
    }

    /// <summary>
    /// Pure C# audio mix, throttling, pitch/volume variation, and adaptive escalation policy.
    /// Free of MonoBehaviour dependencies so it can be unit-tested in EditMode.
    /// </summary>
    public sealed class AudioMixPolicy
    {
        private readonly Dictionary<AudioCueId, float> _lastPlayedTime = new Dictionary<AudioCueId, float>();
        private readonly Random _rng;

        private int _streakCount;
        private float _lastStreakTime = float.NegativeInfinity;

        private readonly float _streakWindowSeconds;
        private readonly int _maxStreakSteps;
        private readonly float _pitchStepPerStreak;

        public int CurrentStreak => _streakCount;

        public AudioMixPolicy(
            int seed = 1337,
            float streakWindowSeconds = 4.5f,
            int maxStreakSteps = 8,
            float pitchStepPerStreak = 0.025f)
        {
            _rng = new Random(seed);
            _streakWindowSeconds = streakWindowSeconds > 0f ? streakWindowSeconds : 4.5f;
            _maxStreakSteps = maxStreakSteps > 0 ? maxStreakSteps : 8;
            _pitchStepPerStreak = pitchStepPerStreak >= 0f ? pitchStepPerStreak : 0.025f;
        }

        /// <summary>
        /// Prevents rapid-fire clipping by enforcing a minimum interval between identical cues.
        /// </summary>
        public bool TryAcquireCue(AudioCueId cue, float nowSeconds, float minIntervalSeconds)
        {
            if (minIntervalSeconds > 0f && _lastPlayedTime.TryGetValue(cue, out float lastTime))
            {
                if (nowSeconds - lastTime < minIntervalSeconds)
                {
                    return false;
                }
            }

            _lastPlayedTime[cue] = nowSeconds;
            return true;
        }

        /// <summary>
        /// Computes a micro-varied pitch centered around basePitch.
        /// </summary>
        public float SamplePitch(float basePitch, float jitterRange)
        {
            if (jitterRange <= 0f)
            {
                return ClampPitch(basePitch);
            }

            double unit = (_rng.NextDouble() * 2.0) - 1.0;
            return ClampPitch(basePitch + (float)unit * jitterRange);
        }

        /// <summary>
        /// Computes a micro-varied volume clamped to [0, 1].
        /// </summary>
        public float SampleVolume(float baseVolume, float jitterRange)
        {
            if (jitterRange <= 0f)
            {
                return Clamp01(baseVolume);
            }

            double unit = (_rng.NextDouble() * 2.0) - 1.0;
            return Clamp01(baseVolume + (float)unit * jitterRange);
        }

        /// <summary>
        /// Advances the kill/stall combo streak and returns the resulting pitch offset.
        /// </summary>
        public float RegisterKillOrStall(float nowSeconds)
        {
            if (nowSeconds - _lastStreakTime <= _streakWindowSeconds)
            {
                if (_streakCount < _maxStreakSteps)
                {
                    _streakCount++;
                }
            }
            else
            {
                _streakCount = 1;
            }

            _lastStreakTime = nowSeconds;
            return GetStreakPitchOffset(nowSeconds);
        }

        /// <summary>
        /// Returns the current streak pitch bonus, or 0 if the streak window has expired.
        /// </summary>
        public float GetStreakPitchOffset(float nowSeconds)
        {
            if (_streakCount <= 0 || nowSeconds - _lastStreakTime > _streakWindowSeconds)
            {
                return 0f;
            }

            return (_streakCount - 1) * _pitchStepPerStreak;
        }

        public void ResetStreak()
        {
            _streakCount = 0;
            _lastStreakTime = float.NegativeInfinity;
        }

        /// <summary>
        /// Computes adaptive heartbeat interval and volume for diegetic HP stages:
        /// Stage 0-1 (Full/Worn): inactive. Stage 2 (Pale): slow subtle pulse. Stage 3 (Critical): fast urgent pulse.
        /// </summary>
        public static void ComputeHeartbeatParams(
            int stageIndex,
            float normalizedHealth,
            out bool shouldBeat,
            out float intervalSeconds,
            out float volumeMultiplier)
        {
            if (stageIndex < 2)
            {
                shouldBeat = false;
                intervalSeconds = 1.5f;
                volumeMultiplier = 0f;
                return;
            }

            shouldBeat = true;
            float clampedHp = Clamp01(normalizedHealth);
            if (stageIndex == 2)
            {
                // 50% -> 26%: gentle, steady pulse
                float t = 1f - Clamp01((clampedHp - 0.25f) / 0.25f);
                intervalSeconds = Lerp(1.15f, 0.85f, t);
                volumeMultiplier = Lerp(0.35f, 0.55f, t);
            }
            else
            {
                // 25% -> 0%: urgent, louder pulse
                float t = 1f - Clamp01(clampedHp / 0.25f);
                intervalSeconds = Lerp(0.75f, 0.45f, t);
                volumeMultiplier = Lerp(0.65f, 0.95f, t);
            }
        }

        /// <summary>
        /// Computes rubber-scrape loop volume and pitch based on Eraser warning countdown.
        /// </summary>
        public static void ComputeEraserScrapeParams(
            bool isWarning,
            float remainingSeconds,
            float warningWindowSeconds,
            out float volumeMultiplier,
            out float pitch)
        {
            if (!isWarning)
            {
                volumeMultiplier = 0f;
                pitch = 1f;
                return;
            }

            float window = warningWindowSeconds > 0.01f ? warningWindowSeconds : 2.0f;
            float urgency = 1f - Clamp01(remainingSeconds / window);
            volumeMultiplier = Lerp(0.30f, 0.85f, urgency);
            pitch = Lerp(0.92f, 1.22f, urgency);
        }

        private static float ClampPitch(float pitch)
        {
            if (pitch < 0.5f) return 0.5f;
            if (pitch > 2.0f) return 2.0f;
            return pitch;
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * Clamp01(t);
        }
    }
}

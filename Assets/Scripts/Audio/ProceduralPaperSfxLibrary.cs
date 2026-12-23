using System;
using System.Collections.Generic;
using UnityEngine;

namespace LostInFolds.Audio
{
    /// <summary>
    /// WebGL-safe procedural AudioClip synthesizer for Lost in Folds.
    /// Generates tactile paper-craft, stapler, metallic ruler, ink-pop, and rubber eraser sounds
    /// using AudioClip.Create + SetData (no OnAudioFilterRead or threading).
    /// </summary>
    public sealed class ProceduralPaperSfxLibrary : IDisposable
    {
        private const int SampleRate = 22050;

        private readonly Dictionary<AudioCueId, AudioClip> _clips = new Dictionary<AudioCueId, AudioClip>();
        private AudioClip _eraserScrapeLoopClip;
        private bool _disposed;

        public AudioClip GetClip(AudioCueId cue)
        {
            if (_disposed)
            {
                return null;
            }

            if (_clips.TryGetValue(cue, out AudioClip cached))
            {
                return cached;
            }

            AudioClip created = BuildClip(cue);
            if (created != null)
            {
                _clips[cue] = created;
            }

            return created;
        }

        public AudioClip GetEraserScrapeLoopClip()
        {
            if (_disposed)
            {
                return null;
            }

            if (_eraserScrapeLoopClip == null)
            {
                _eraserScrapeLoopClip = CreateEraserScrapeLoop();
            }

            return _eraserScrapeLoopClip;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            foreach (KeyValuePair<AudioCueId, AudioClip> pair in _clips)
            {
                if (pair.Value != null)
                {
                    UnityEngine.Object.Destroy(pair.Value);
                }
            }

            _clips.Clear();

            if (_eraserScrapeLoopClip != null)
            {
                UnityEngine.Object.Destroy(_eraserScrapeLoopClip);
                _eraserScrapeLoopClip = null;
            }
        }

        private static AudioClip BuildClip(AudioCueId cue)
        {
            switch (cue)
            {
                case AudioCueId.Shot:
                    return CreateStaplerShot();
                case AudioCueId.Dodge:
                    return CreatePaperDodge();
                case AudioCueId.Reflect:
                    return CreateRulerTwang();
                case AudioCueId.EnemyDamaged:
                    return CreateInkHit(critical: false);
                case AudioCueId.EnemyDamagedCritical:
                    return CreateInkHit(critical: true);
                case AudioCueId.EnemyKilled:
                    return CreatePaperCrumplePop();
                case AudioCueId.PlayerDamaged:
                    return CreatePlayerPaperRip();
                case AudioCueId.PlayerDied:
                    return CreatePlayerDefeatTear();
                case AudioCueId.EraserWarning:
                    return CreateEraserWarningSwipe();
                case AudioCueId.EraserStalled:
                    return CreateEraserStallChime();
                case AudioCueId.RoomErased:
                    return CreateRoomErasedWipe();
                case AudioCueId.CaughtByEraser:
                    return CreateCaughtByEraser();
                case AudioCueId.PaperCollected:
                    return CreatePaperCollect();
                case AudioCueId.RoomEntered:
                    return CreatePageFlip();
                case AudioCueId.ComponentPickedUp:
                    return CreateComponentPickup();
                case AudioCueId.VillagerRestored:
                    return CreateVillagerRestored();
                case AudioCueId.UpgradeApplied:
                    return CreateUpgradeStamp();
                case AudioCueId.RunExtracted:
                    return CreateRunExtracted();
                case AudioCueId.RunFailed:
                    return CreateRunFailed();
                case AudioCueId.PauseToggle:
                    return CreateTypewriterClick();
                case AudioCueId.Heartbeat:
                    return CreateHeartbeat();
                default:
                    return null;
            }
        }

        private static AudioClip CreateStaplerShot()
        {
            // Crisp mechanical stapler: metallic latch snap + spring punch + short paper thwack
            float duration = 0.13f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            uint seed = 101u;

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = NextWhite(ref seed);

                // Mechanical click transient (0..18ms)
                float clickEnv = Mathf.Exp(-t * 220f);
                float clickTone = Mathf.Sin(2f * Mathf.PI * 1950f * t) * 0.45f + n * 0.55f;

                // Spring body punch (140Hz -> 65Hz)
                float bodyFreq = Mathf.Lerp(210f, 70f, Mathf.Clamp01(t / 0.06f));
                float bodyEnv = Mathf.Exp(-t * 48f);
                float body = Mathf.Sin(2f * Mathf.PI * bodyFreq * t) * bodyEnv * 0.55f;

                // Paper snap tail
                lp = lp + 0.35f * (n - lp);
                float tailEnv = Mathf.Exp(-t * 36f) * (t > 0.008f ? 1f : 0f);

                data[i] = Mathf.Clamp(clickTone * clickEnv * 0.75f + body + lp * tailEnv * 0.30f, -0.95f, 0.95f);
            }

            return MakeClip("Proc_StaplerShot", data);
        }

        private static AudioClip CreatePaperDodge()
        {
            // Snappy paper-flick + air whoosh
            float duration = 0.18f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            uint seed = 202u;
            float lp = 0f;
            float prevLp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = NextWhite(ref seed);

                // Bandpass-like swoosh sweeping up then down
                float alpha = Mathf.Lerp(0.15f, 0.52f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / duration)));
                lp += alpha * (n - lp);
                float bp = lp - prevLp;
                prevLp = lp;

                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / duration)) * Mathf.Exp(-t * 8f);
                float flick = Mathf.Sin(2f * Mathf.PI * 520f * t) * Mathf.Exp(-t * 95f) * 0.25f;

                data[i] = Mathf.Clamp(bp * env * 1.4f + flick, -0.9f, 0.9f);
            }

            return MakeClip("Proc_PaperDodge", data);
        }

        private static AudioClip CreateRulerTwang()
        {
            // Iconic metallic/plastic ruler twang on deflect: spring oscillation + bright metallic harmonic
            float duration = 0.36f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            uint seed = 303u;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = NextWhite(ref seed);

                // Sharp slap transient
                float slap = (n * 0.5f + Mathf.Sin(2f * Mathf.PI * 1600f * t) * 0.5f) * Mathf.Exp(-t * 140f);

                // Vibrating ruler fundamental with slight upward pitch-bend settling
                float pitchWobble = 1f + 0.08f * Mathf.Sin(2f * Mathf.PI * 24f * t) * Mathf.Exp(-t * 7f);
                float f0 = 330f * pitchWobble;
                float fundamental = Mathf.Sin(2f * Mathf.PI * f0 * t) * 0.55f;
                float harmonic2 = Mathf.Sin(2f * Mathf.PI * (f0 * 2.76f) * t) * 0.25f * Mathf.Exp(-t * 14f);
                float harmonic3 = Mathf.Sin(2f * Mathf.PI * (f0 * 5.4f) * t) * 0.14f * Mathf.Exp(-t * 22f);

                float env = Mathf.Exp(-t * 7.5f);
                data[i] = Mathf.Clamp(slap * 0.65f + (fundamental + harmonic2 + harmonic3) * env, -0.95f, 0.95f);
            }

            return MakeClip("Proc_RulerTwang", data);
        }

        private static AudioClip CreateInkHit(bool critical)
        {
            // Wet ink pop + cardboard thud (critical adds metallic ping)
            float duration = critical ? 0.18f : 0.12f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            uint seed = critical ? 405u : 404u;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = NextWhite(ref seed);

                // Wet pop: fast upward pitch chirp
                float popFreq = Mathf.Lerp(260f, 780f, Mathf.Clamp01(t / 0.025f));
                float pop = Mathf.Sin(2f * Mathf.PI * popFreq * t) * Mathf.Exp(-t * 65f) * 0.55f;

                // Cardboard thud
                lp += 0.22f * (n - lp);
                float thud = lp * Mathf.Exp(-t * 42f) * 0.55f;

                float critPing = critical
                    ? Mathf.Sin(2f * Mathf.PI * 1320f * t) * Mathf.Exp(-t * 18f) * 0.40f
                    : 0f;

                data[i] = Mathf.Clamp(pop + thud + critPing, -0.95f, 0.95f);
            }

            return MakeClip(critical ? "Proc_InkHitCrit" : "Proc_InkHit", data);
        }

        private static AudioClip CreatePaperCrumplePop()
        {
            // Multi-crinkle paper crumple + ink burst
            float duration = 0.26f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            uint seed = 505u;
            float prev = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = NextWhite(ref seed);
                float hp = n - prev * 0.82f;
                prev = n;

                // 3 rapid crinkle bursts
                float crinkle = Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 19f * t));
                float env = Mathf.Exp(-t * 11f) * (0.4f + 0.6f * crinkle);
                float pop = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(420f, 120f, Mathf.Clamp01(t / 0.09f)) * t)
                            * Mathf.Exp(-t * 28f) * 0.45f;

                data[i] = Mathf.Clamp(hp * env * 0.55f + pop, -0.95f, 0.95f);
            }

            return MakeClip("Proc_PaperCrumplePop", data);
        }

        private static AudioClip CreatePlayerPaperRip()
        {
            // Sharp paper-tear + heavy low thud
            float duration = 0.24f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            uint seed = 606u;
            float prev = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = NextWhite(ref seed);
                float hp = n - prev * 0.75f;
                prev = n;

                float ripMod = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 55f * t);
                float rip = hp * ripMod * Mathf.Exp(-t * 13f) * 0.65f;
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(150f, 55f, Mathf.Clamp01(t / 0.12f)) * t)
                             * Mathf.Exp(-t * 20f) * 0.6f;

                data[i] = Mathf.Clamp(rip + thud, -0.95f, 0.95f);
            }

            return MakeClip("Proc_PlayerPaperRip", data);
        }

        private static AudioClip CreatePlayerDefeatTear()
        {
            // Dramatic long paper tear + descending low tone
            float duration = 0.55f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            uint seed = 707u;
            float prev = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = NextWhite(ref seed);
                float hp = n - prev * 0.78f;
                prev = n;

                float rip = hp * Mathf.Exp(-t * 5.5f) * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 34f * t)) * 0.55f;
                float down = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(220f, 62f, t / duration) * t)
                             * Mathf.Exp(-t * 4.5f) * 0.5f;

                data[i] = Mathf.Clamp(rip + down, -0.95f, 0.95f);
            }

            return MakeClip("Proc_PlayerDefeatTear", data);
        }

        private static AudioClip CreateEraserWarningSwipe()
        {
            // Gritty rubber friction squeak-scrape cue
            float duration = 0.28f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            uint seed = 808u;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = NextWhite(ref seed);
                lp += 0.28f * (n - lp);

                float rub = Mathf.Sin(2f * Mathf.PI * 165f * t + lp * 2.5f) * 0.45f;
                float grit = lp * 0.45f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / duration));

                data[i] = Mathf.Clamp((rub + grit) * env, -0.9f, 0.9f);
            }

            return MakeClip("Proc_EraserWarning", data);
        }

        private static AudioClip CreateEraserScrapeLoop()
        {
            // Seamless 0.6s gritty rubber eraser friction loop
            float duration = 0.60f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            uint seed = 809u;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = NextWhite(ref seed);
                lp += 0.22f * (n - lp);

                // Periodic back-and-forth erase motion (3.33 Hz = 2 cycles in 0.6s for seamless loop)
                float stroke = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(2f * Mathf.PI * (1f / 0.30f) * t));
                float rubberSqueak = Mathf.Sin(2f * Mathf.PI * 190f * t + lp * 1.8f) * 0.30f;
                float sample = (lp * 0.65f + rubberSqueak) * stroke;

                // Short crossfade at loop boundaries
                float edge = Mathf.Min(t / 0.02f, (duration - t) / 0.02f, 1f);
                data[i] = Mathf.Clamp(sample * edge, -0.85f, 0.85f);
            }

            return MakeClip("Proc_EraserScrapeLoop", data);
        }

        private static AudioClip CreateEraserStallChime()
        {
            // Snappy rubber halt + bright upward +2s bonus chime
            float duration = 0.25f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float note1 = Mathf.Sin(2f * Mathf.PI * 587.33f * t) * Mathf.Exp(-t * 18f) * 0.45f; // D5
                float note2 = t > 0.055f
                    ? Mathf.Sin(2f * Mathf.PI * 880f * (t - 0.055f)) * Mathf.Exp(-(t - 0.055f) * 12f) * 0.50f // A5
                    : 0f;

                data[i] = Mathf.Clamp(note1 + note2, -0.9f, 0.9f);
            }

            return MakeClip("Proc_EraserStallChime", data);
        }

        private static AudioClip CreateRoomErasedWipe()
        {
            // Heavy rubber wipe + paper vanish
            float duration = 0.42f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            uint seed = 909u;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = NextWhite(ref seed);
                lp += 0.18f * (n - lp);

                float sweep = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 55f, t / duration) * t) * 0.50f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / duration)) * Mathf.Exp(-t * 2.5f);
                data[i] = Mathf.Clamp((lp * 0.7f + sweep) * env, -0.95f, 0.95f);
            }

            return MakeClip("Proc_RoomErasedWipe", data);
        }

        private static AudioClip CreateCaughtByEraser()
        {
            // Massive abrasive eraser impact
            float duration = 0.55f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            uint seed = 910u;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = NextWhite(ref seed);
                lp += 0.15f * (n - lp);

                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 42f, t / duration) * t) * 0.65f;
                float env = Mathf.Exp(-t * 4.2f);
                data[i] = Mathf.Clamp((lp * 0.65f + sub) * env, -0.95f, 0.95f);
            }

            return MakeClip("Proc_CaughtByEraser", data);
        }

        private static AudioClip CreatePaperCollect()
        {
            // Crisp paper flick + light warm chime
            float duration = 0.18f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            uint seed = 1010u;
            float prev = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = NextWhite(ref seed);
                float hp = n - prev * 0.85f;
                prev = n;

                float flick = hp * Mathf.Exp(-t * 45f) * 0.35f;
                float chime = Mathf.Sin(2f * Mathf.PI * 1046.5f * t) * Mathf.Exp(-t * 16f) * 0.45f; // C6
                data[i] = Mathf.Clamp(flick + chime, -0.9f, 0.9f);
            }

            return MakeClip("Proc_PaperCollect", data);
        }

        private static AudioClip CreatePageFlip()
        {
            // Tactile sketchbook page turn
            float duration = 0.22f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            uint seed = 1111u;
            float lp = 0f;
            float prevLp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = NextWhite(ref seed);
                float alpha = Mathf.Lerp(0.18f, 0.48f, t / duration);
                lp += alpha * (n - lp);
                float bp = lp - prevLp;
                prevLp = lp;

                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / duration));
                float settle = t > 0.14f ? Mathf.Sin(2f * Mathf.PI * 240f * (t - 0.14f)) * Mathf.Exp(-(t - 0.14f) * 40f) * 0.2f : 0f;

                data[i] = Mathf.Clamp(bp * env * 1.35f + settle, -0.9f, 0.9f);
            }

            return MakeClip("Proc_PageFlip", data);
        }

        private static AudioClip CreateComponentPickup()
        {
            // Mechanical latch + rising 3-note cue signaling Eraser activation
            float duration = 0.42f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];

            float[] freqs = { 440f, 554.37f, 659.25f }; // A4, C#5, E5
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float sum = 0f;
                for (int nIdx = 0; nIdx < freqs.Length; nIdx++)
                {
                    float start = nIdx * 0.07f;
                    if (t >= start)
                    {
                        float dt = t - start;
                        sum += Mathf.Sin(2f * Mathf.PI * freqs[nIdx] * dt) * Mathf.Exp(-dt * 10f) * 0.35f;
                    }
                }

                data[i] = Mathf.Clamp(sum, -0.9f, 0.9f);
            }

            return MakeClip("Proc_ComponentPickup", data);
        }

        private static AudioClip CreateVillagerRestored()
        {
            // Warm acoustic arpeggio
            float duration = 0.50f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];

            float[] freqs = { 523.25f, 659.25f, 783.99f, 1046.50f }; // C5, E5, G5, C6
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float sum = 0f;
                for (int nIdx = 0; nIdx < freqs.Length; nIdx++)
                {
                    float start = nIdx * 0.065f;
                    if (t >= start)
                    {
                        float dt = t - start;
                        sum += Mathf.Sin(2f * Mathf.PI * freqs[nIdx] * dt) * Mathf.Exp(-dt * 7.5f) * 0.28f;
                    }
                }

                data[i] = Mathf.Clamp(sum, -0.9f, 0.9f);
            }

            return MakeClip("Proc_VillagerRestored", data);
        }

        private static AudioClip CreateUpgradeStamp()
        {
            // Ink stamp thump + crisp 2-note chime
            float duration = 0.28f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float thump = Mathf.Sin(2f * Mathf.PI * 130f * t) * Mathf.Exp(-t * 35f) * 0.5f;
                float c1 = Mathf.Sin(2f * Mathf.PI * 659.25f * t) * Mathf.Exp(-t * 14f) * 0.35f;
                float c2 = t > 0.06f
                    ? Mathf.Sin(2f * Mathf.PI * 987.77f * (t - 0.06f)) * Mathf.Exp(-(t - 0.06f) * 11f) * 0.4f
                    : 0f;

                data[i] = Mathf.Clamp(thump + c1 + c2, -0.9f, 0.9f);
            }

            return MakeClip("Proc_UpgradeStamp", data);
        }

        private static AudioClip CreateRunExtracted()
        {
            // Triumphant major fanfare chord
            float duration = 0.55f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];

            float[] freqs = { 523.25f, 659.25f, 783.99f }; // C5 major
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float sum = 0f;
                for (int nIdx = 0; nIdx < freqs.Length; nIdx++)
                {
                    float start = nIdx * 0.05f;
                    if (t >= start)
                    {
                        float dt = t - start;
                        sum += Mathf.Sin(2f * Mathf.PI * freqs[nIdx] * dt) * Mathf.Exp(-dt * 5.5f) * 0.3f;
                    }
                }

                data[i] = Mathf.Clamp(sum, -0.9f, 0.9f);
            }

            return MakeClip("Proc_RunExtracted", data);
        }

        private static AudioClip CreateRunFailed()
        {
            // Somber descending two-note sigh
            float duration = 0.48f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n1 = Mathf.Sin(2f * Mathf.PI * 329.63f * t) * Mathf.Exp(-t * 9f) * 0.38f;
                float n2 = t > 0.14f
                    ? Mathf.Sin(2f * Mathf.PI * 246.94f * (t - 0.14f)) * Mathf.Exp(-(t - 0.14f) * 6.5f) * 0.42f
                    : 0f;

                data[i] = Mathf.Clamp(n1 + n2, -0.9f, 0.9f);
            }

            return MakeClip("Proc_RunFailed", data);
        }

        private static AudioClip CreateTypewriterClick()
        {
            // Mechanical typewriter key clack
            float duration = 0.06f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            uint seed = 1515u;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = NextWhite(ref seed);
                float click = (Mathf.Sin(2f * Mathf.PI * 1450f * t) * 0.5f + n * 0.5f) * Mathf.Exp(-t * 130f);
                data[i] = Mathf.Clamp(click * 0.7f, -0.9f, 0.9f);
            }

            return MakeClip("Proc_TypewriterClick", data);
        }

        private static AudioClip CreateHeartbeat()
        {
            // Soft low-frequency lub-dub heartbeat
            float duration = 0.34f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float lub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(78f, 44f, Mathf.Clamp01(t / 0.09f)) * t)
                            * Mathf.Exp(-t * 24f) * 0.75f;

                float dub = 0f;
                if (t > 0.13f)
                {
                    float dt = t - 0.13f;
                    dub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(68f, 40f, Mathf.Clamp01(dt / 0.08f)) * dt)
                          * Mathf.Exp(-dt * 26f) * 0.55f;
                }

                data[i] = Mathf.Clamp(lub + dub, -0.9f, 0.9f);
            }

            return MakeClip("Proc_Heartbeat", data);
        }

        private static AudioClip MakeClip(string clipName, float[] samples)
        {
            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float NextWhite(ref uint state)
        {
            state = state * 1664525u + 1013904223u;
            return ((state >> 8) / 8388608f) - 1f;
        }
    }
}

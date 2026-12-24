using UnityEngine;

namespace LostInFolds.UI
{
    /// <summary>Pure rules of the text above a character's head: typing speed, fading, and where it sits on screen.</summary>
    public static class OverheadTextModel
    {
        /// <summary>How many characters are readable after <paramref name="elapsed"/> seconds.</summary>
        public static int VisibleCharacters(float elapsed, float charactersPerSecond, int length)
        {
            if (charactersPerSecond <= 0f) return length;
            return Mathf.Clamp(Mathf.FloorToInt(elapsed * charactersPerSecond), 0, length);
        }

        /// <summary>Seconds a line stays: typing it, time to read it, and fading out.</summary>
        public static float LineSeconds(int length, float charactersPerSecond, float readSeconds, float fadeSeconds)
        {
            float typing = charactersPerSecond <= 0f ? 0f : length / charactersPerSecond;
            return typing + readSeconds + fadeSeconds;
        }

        /// <summary>Opacity of a line: full until the last <paramref name="fadeSeconds"/>, then down to zero.</summary>
        public static float Alpha(float elapsed, float lineSeconds, float fadeSeconds)
        {
            return fadeSeconds <= 0f ? (elapsed < lineSeconds ? 1f : 0f) : Mathf.Clamp01((lineSeconds - elapsed) / fadeSeconds);
        }

        /// <summary>Bottom centre of a text above <paramref name="anchor"/> that stays inside <paramref name="safeArea"/>.</summary>
        public static Vector2 PlaceAbove(Vector2 anchor, Vector2 size, Rect safeArea)
        {
            float halfWidth = size.x * 0.5f;
            return new Vector2(
                ClampOrCentre(anchor.x, safeArea.xMin + halfWidth, safeArea.xMax - halfWidth),
                ClampOrCentre(anchor.y, safeArea.yMin, safeArea.yMax - size.y));
        }

        private static float ClampOrCentre(float value, float min, float max)
        {
            return min > max ? (min + max) * 0.5f : Mathf.Clamp(value, min, max);
        }
    }
}

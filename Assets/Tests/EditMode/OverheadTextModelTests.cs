using LostInFolds.UI;
using NUnit.Framework;
using UnityEngine;

namespace LostInFolds.Tests.EditMode
{
    public sealed class OverheadTextModelTests
    {
        private static readonly Rect Screen = new Rect(-900f, -400f, 1800f, 800f);
        private static readonly Vector2 Size = new Vector2(400f, 120f);

        [Test]
        public void Text_AppearsLetterByLetter_AndStopsAtTheEnd()
        {
            Assert.AreEqual(0, OverheadTextModel.VisibleCharacters(0f, 10f, 12));
            Assert.AreEqual(5, OverheadTextModel.VisibleCharacters(0.55f, 10f, 12));
            Assert.AreEqual(12, OverheadTextModel.VisibleCharacters(9f, 10f, 12));
            Assert.AreEqual(12, OverheadTextModel.VisibleCharacters(0f, 0f, 12));
        }

        [Test]
        public void Line_IsFullyTypedAndReadable_BeforeItFades()
        {
            float seconds = OverheadTextModel.LineSeconds(20, 10f, 1.5f, 0.5f);
            Assert.AreEqual(4f, seconds, 0.001f);
            Assert.AreEqual(1f, OverheadTextModel.Alpha(3.5f, seconds, 0.5f), 0.001f);
            Assert.AreEqual(0.5f, OverheadTextModel.Alpha(3.75f, seconds, 0.5f), 0.001f);
            Assert.AreEqual(0f, OverheadTextModel.Alpha(4f, seconds, 0.5f), 0.001f);
        }

        [Test]
        public void Text_SitsOnTheAnchor_WhenThereIsRoom()
        {
            var anchor = new Vector2(100f, -50f);
            Assert.AreEqual(anchor, OverheadTextModel.PlaceAbove(anchor, Size, Screen));
        }

        [TestCase(5000f, 5000f)]
        [TestCase(-5000f, -5000f)]
        public void Text_StaysOnScreen(float x, float y)
        {
            Vector2 bottom = OverheadTextModel.PlaceAbove(new Vector2(x, y), Size, Screen);
            Assert.GreaterOrEqual(bottom.x - Size.x * 0.5f, Screen.xMin);
            Assert.LessOrEqual(bottom.x + Size.x * 0.5f, Screen.xMax);
            Assert.GreaterOrEqual(bottom.y, Screen.yMin);
            Assert.LessOrEqual(bottom.y + Size.y, Screen.yMax);
        }
    }
}

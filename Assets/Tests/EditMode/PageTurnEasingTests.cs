#if UNITY_EDITOR
using LostInFolds.Dungeon;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class PageTurnEasingTests
    {
        [Test]
        public void PopUp_StartsFlatOvershootsAndSettlesAtFullHeight()
        {
            Assert.AreEqual(0f, PageTurnEasing.PopUp(0f, 1.7f), 0.0001f);
            Assert.AreEqual(1f, PageTurnEasing.PopUp(1f, 1.7f), 0.0001f);

            float peak = 0f;
            for (int i = 0; i <= 100; i++)
            {
                peak = System.Math.Max(peak, PageTurnEasing.PopUp(i / 100f, 1.7f));
            }

            Assert.Greater(peak, 1.05f);
            Assert.Less(peak, 1.2f);
        }

        [Test]
        public void Slice_ClampsOutsideItsWindow()
        {
            Assert.AreEqual(0f, PageTurnEasing.Slice(0.2f, 0.4f, 0.8f), 0.0001f);
            Assert.AreEqual(0.5f, PageTurnEasing.Slice(0.6f, 0.4f, 0.8f), 0.0001f);
            Assert.AreEqual(1f, PageTurnEasing.Slice(0.9f, 0.4f, 0.8f), 0.0001f);
        }
    }
}
#endif

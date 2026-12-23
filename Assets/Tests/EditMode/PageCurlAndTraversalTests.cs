using LostInFolds.Dungeon;
using LostInFolds.Player;
using NUnit.Framework;
using UnityEngine;

namespace LostInFolds.Tests.EditMode
{
    public sealed class PageCurlAndTraversalTests
    {
        [TestCase(TraversalKind.ClimbUp)]
        [TestCase(TraversalKind.HopDown)]
        public void Traversal_EndsExactlyOnTheTarget(TraversalKind kind)
        {
            TraversalPath end = TraversalPath.Evaluate(kind, 1f);
            Assert.AreEqual(1f, end.Along, 0.001f);
            Assert.AreEqual(1f, end.Rise, 0.001f);
            Assert.AreEqual(0f, end.ExtraHeight, 0.001f);
        }

        [Test]
        public void Climb_GoesUpBeforeItGoesForward()
        {
            TraversalPath half = TraversalPath.Evaluate(TraversalKind.ClimbUp, 0.6f);
            Assert.LessOrEqual(half.Along, 0.5f);
            Assert.Greater(half.Rise, 0.9f);
        }

        [Test]
        public void Curl_LiesFlatAtBothEnds()
        {
            var curl = new PageCurl(0.145f, 0.09f, 0.014f);
            for (float along = 0f; along <= 1f; along += 0.25f)
            {
                Assert.AreEqual(0f, curl.GetShare(0f, along, 1f), 0.0001f);
                Assert.AreEqual(1f, curl.GetShare(1f, along, 0f), 0.0001f);
            }
        }

        [Test]
        public void Curl_FreeEdgeLiftsFirst_AndLandsLast()
        {
            var curl = new PageCurl(0.145f, 0.09f, 0.014f);
            Assert.Greater(curl.GetShare(0.2f, 1f, 0.5f), curl.GetShare(0.2f, 0f, 0.5f));
            Assert.Less(curl.GetShare(0.8f, 1f, 0.5f), curl.GetShare(0.8f, 0f, 0.5f));
        }

        [Test]
        public void PageTurn_LiftsGently_AndDoesNotHoverBeforeLanding()
        {
            Assert.AreEqual(0f, PageTurnEasing.LiftAndFall(0f), 0.0001f);
            Assert.AreEqual(1f, PageTurnEasing.LiftAndFall(1f), 0.0001f);
            Assert.Less(PageTurnEasing.LiftAndFall(0.1f), 0.03f);
            Assert.Less(PageTurnEasing.LiftAndFall(0.9f), 0.92f);
        }

        [Test]
        public void SheetCeiling_IsOpenSkyWhereThePageIsNotOverhead()
        {
            var sheet = new[] { new Vector4(0f, 1f, 0f, 0f), new Vector4(-2f, 3f, 0f, 0f), new Vector4(-1f, 6f, 0f, 0f) };
            Assert.AreEqual(2f, PageTurnShaderState.GetLowest(sheet, -1f), 0.001f);
            Assert.Greater(PageTurnShaderState.GetLowest(sheet, -5f), 100f);
        }
    }
}

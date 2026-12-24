using LostInFolds.Cutscene;
using NUnit.Framework;
using UnityEngine;

namespace LostInFolds.Tests.EditMode
{
    public sealed class WalkRouteTests
    {
        private const float Seconds = 3f;
        private const float Ease = 0.5f;
        private static readonly Vector3 Start = new Vector3(0f, 1f, 0f);
        private static readonly Vector3 End = new Vector3(1.4f, 1f, 2.1f);

        private static WalkRoute CreateRoute()
        {
            return new WalkRoute(Start, Vector3.forward, End, Vector3.right, Seconds, Ease);
        }

        [Test]
        public void Route_ConnectsBothPlaces_InTheGivenDirections()
        {
            WalkRoute route = CreateRoute();
            Assert.Less(Vector3.Distance(Start, route.PositionAt(0f)), 0.001f);
            Assert.Less(Vector3.Distance(End, route.PositionAt(Seconds)), 0.001f);
            Assert.Less(Vector3.Angle(Vector3.forward, route.DirectionAt(0f)), 0.5f);
            Assert.Less(Vector3.Angle(Vector3.right, route.DirectionAt(Seconds)), 0.5f);
        }

        [Test]
        public void Speed_IsSteady_BetweenASoftStartAndStop()
        {
            const float Step = 0.05f;
            WalkRoute route = CreateRoute();
            Assert.AreEqual(0f, route.SpeedAt(0f), 0.001f);
            Assert.AreEqual(0f, route.SpeedAt(Seconds), 0.001f);
            for (float time = 0f; time < Seconds - Step; time += Step)
            {
                float speed = Vector3.Distance(route.PositionAt(time), route.PositionAt(time + Step)) / Step;
                Assert.Less(speed, route.Speed * 1.02f);
                bool isSteady = time > Ease && time + Step < Seconds - Ease;
                if (isSteady) Assert.Greater(speed, route.Speed * 0.98f);
            }
        }

        [Test]
        public void Direction_FollowsTheMovement()
        {
            const float Step = 0.02f;
            WalkRoute route = CreateRoute();
            for (float time = Step; time < Seconds - Step; time += 0.1f)
            {
                Vector3 moved = route.PositionAt(time + Step) - route.PositionAt(time - Step);
                Assert.Less(Vector3.Angle(moved, route.DirectionAt(time)), 3f);
            }
        }
    }
}

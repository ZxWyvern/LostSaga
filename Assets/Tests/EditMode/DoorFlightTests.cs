using LostInFolds.Cutscene;
using NUnit.Framework;
using UnityEngine;

namespace LostInFolds.Tests.EditMode
{
    public sealed class DoorFlightTests
    {
        private static readonly Pose Closed = new Pose(new Vector3(0f, 2f, 0f), Quaternion.Euler(10f, 20f, 0f));
        private static readonly Pose Rest = new Pose(new Vector3(6f, 0f, -2f), Quaternion.Euler(0f, 30f, 90f));

        [Test]
        public void Flight_StartsInTheFrame_AndEndsAtRest()
        {
            var flight = new DoorFlight(Closed, Rest, 2f, 1);
            AssertPose(Closed, flight.Evaluate(0f));
            AssertPose(Rest, flight.Evaluate(1f));
        }

        [Test]
        public void Flight_HasNoJumpAtTheImpact_AndNeverSinksBelowTheGround()
        {
            var flight = new DoorFlight(Closed, Rest, 2f, 1);
            Pose before = flight.Evaluate(DoorFlight.ImpactAt - 0.0001f);
            Pose after = flight.Evaluate(DoorFlight.ImpactAt + 0.0001f);
            Assert.Less(Vector3.Distance(before.position, after.position), 0.02f);
            Assert.Less(Quaternion.Angle(before.rotation, after.rotation), 1f);
            for (int i = 0; i <= 100; i++)
            {
                Assert.GreaterOrEqual(flight.Evaluate(i / 100f).position.y, -0.001f);
            }
        }

        private static void AssertPose(Pose expected, Pose actual)
        {
            Assert.Less(Vector3.Distance(expected.position, actual.position), 0.001f);
            Assert.Less(Quaternion.Angle(expected.rotation, actual.rotation), 0.1f);
        }
    }
}

using LostInFolds.Player;
using NUnit.Framework;
using UnityEngine;

namespace LostInFolds.Tests.EditMode
{
    public sealed class WeaponPoseTests
    {
        private const float Tolerance = 0.001f;
        private static readonly TorsoFrame Torso = new TorsoFrame(
            new Vector3(-0.11f, 1.5f, 0f), new Vector3(0.11f, 1.5f, 0f), Vector3.forward, Vector3.up);

        private GameObject _root;

        [TearDown]
        public void RemoveArm()
        {
            if (_root != null) Object.DestroyImmediate(_root);
        }

        [TestCase(0f)]
        [TestCase(60f)]
        [TestCase(110f)]
        [TestCase(-60f)]
        [TestCase(-90f)]
        public void Stapler_PointsLevelAtTheTarget_AndStaysOutOfTheChest(float aimYaw)
        {
            Vector3 aim = Quaternion.Euler(0f, aimYaw, 0f) * Vector3.forward;
            WeaponPose pose = new PistolAimPose().Evaluate(Torso, aim);
            Assert.AreEqual(0f, Vector3.Angle(aim, pose.Rotation * Vector3.forward), 0.01f);
            Assert.AreEqual(0f, Vector3.Angle(Vector3.up, pose.Rotation * Vector3.up), 0.01f);
            var fromSpine = new Vector2(pose.Position.x, pose.Position.z);
            Assert.Greater(fromSpine.magnitude, 0.2f);
        }

        [Test]
        public void Stapler_KeepsItsHeight_WhenTheBodyLeans()
        {
            Vector3 up = Quaternion.Euler(12f, 0f, 0f) * Vector3.up;
            Vector3 aim = Quaternion.Euler(12f, 0f, 0f) * Vector3.forward;
            var pose = new PistolAimPose();
            var leaning = new TorsoFrame(Torso.LeftShoulder, Torso.RightShoulder, aim, up);
            Assert.AreEqual(
                Vector3.Dot(pose.Evaluate(Torso, Vector3.forward).Position, Vector3.up),
                Vector3.Dot(pose.Evaluate(leaning, aim).Position, up), Tolerance);
        }

        [Test]
        public void Ruler_SweepsFromLeftToRight_ThroughTheTarget()
        {
            var swing = new RulerSwingPose();
            float last = float.NegativeInfinity;
            bool passedTarget = false;
            for (int i = 0; i <= 20; i++)
            {
                WeaponPose pose = swing.Evaluate(Torso, Vector3.forward, i / 20f);
                Vector3 blade = pose.Rotation * Vector3.up;
                float yaw = Mathf.Atan2(blade.x, blade.z) * Mathf.Rad2Deg;
                Assert.Greater(yaw, last);
                passedTarget |= Mathf.Abs(yaw) < 10f;
                last = yaw;
            }

            Assert.IsTrue(passedTarget);
        }

        [Test]
        public void Arm_BringsTheGripToThePlace()
        {
            Transform grip = CreateArm(out ProceduralArm arm);
            var place = new Vector3(0.3f, 1.3f, 0.2f);
            Quaternion rotation = Quaternion.Euler(10f, 40f, 0f);
            Hold(arm, place, rotation, 1f);
            Assert.AreEqual(0f, Vector3.Distance(place, grip.position), Tolerance);
            Assert.AreEqual(0f, Quaternion.Angle(rotation, grip.rotation), 0.1f);
        }

        [Test]
        public void Arm_WithoutWeight_KeepsThePose()
        {
            Transform grip = CreateArm(out ProceduralArm arm);
            Vector3 before = grip.position;
            Hold(arm, new Vector3(0.3f, 1.3f, 0.2f), Quaternion.identity, 0f);
            Assert.AreEqual(0f, Vector3.Distance(before, grip.position), Tolerance);
        }

        [Test]
        public void Arm_StretchesTowardsAPlaceThatIsTooFar()
        {
            Transform grip = CreateArm(out ProceduralArm arm);
            Hold(arm, new Vector3(0.1f, 1.5f, 5f), Quaternion.identity, 1f);
            Assert.Greater(grip.position.z, 0.45f);
            Assert.Less(grip.position.z, 0.5f);
        }

        [Test]
        public void ClampToReach_KeepsANearPlace_AndPullsAFarOneIn()
        {
            Transform grip = CreateArm(out ProceduralArm arm);
            var near = new Vector3(0.3f, 1.3f, 0.2f);
            Assert.AreEqual(0f, Vector3.Distance(near, arm.ClampToReach(near, Quaternion.identity)), Tolerance);

            Vector3 reachable = arm.ClampToReach(new Vector3(0.1f, 1.5f, 5f), Quaternion.identity);
            Assert.Less(reachable.z, 0.5f);
            Hold(arm, reachable, Quaternion.identity, 1f);
            Assert.AreEqual(0f, Vector3.Distance(reachable, grip.position), Tolerance);
        }

        [Test]
        public void Arm_HoldsTheSamePose_WhileTheBodyIsFoldedAndTurned()
        {
            Transform grip = CreateArm(out ProceduralArm arm);
            var place = new Vector3(0.3f, 1.3f, 0.2f);
            _root.transform.localScale = new Vector3(1f, 0.01f, 1f);
            _root.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            Hold(arm, place, Quaternion.identity, 1f);
            Assert.AreEqual(0f, Vector3.Distance(place, _root.transform.InverseTransformPoint(grip.position)), 0.005f);
        }

        [Test]
        public void Arm_DoesNotDrift_WhenAppliedEveryFrame()
        {
            Transform grip = CreateArm(out ProceduralArm arm);
            for (int i = 0; i < 50; i++) Hold(arm, new Vector3(0.3f, 1.3f, 0.2f), Quaternion.identity, 0.5f);
            Vector3 after50 = grip.position;
            Hold(arm, new Vector3(0.3f, 1.3f, 0.2f), Quaternion.identity, 0.5f);
            Assert.AreEqual(0f, Vector3.Distance(after50, grip.position), 0.0001f);
        }

        private static void Hold(ProceduralArm arm, Vector3 place, Quaternion rotation, float weight)
        {
            arm.RestorePose();
            arm.Reach(place, rotation, Vector3.down, weight);
            arm.Commit();
        }

        /// <summary>A right arm that hangs down, slightly bent: 0.22 + 0.21 long, with the grip 0.07 below the wrist.</summary>
        private Transform CreateArm(out ProceduralArm arm)
        {
            _root = new GameObject("Root");
            Transform upper = AddBone(_root.transform, new Vector3(0.11f, 1.5f, 0f), Quaternion.Euler(10f, 0f, 0f));
            Transform fore = AddBone(upper, new Vector3(0f, -0.22f, 0f), Quaternion.Euler(-30f, 0f, 0f));
            Transform hand = AddBone(fore, new Vector3(0f, -0.21f, 0f), Quaternion.identity);
            Transform grip = AddBone(hand, new Vector3(0f, -0.07f, 0f), Quaternion.Euler(90f, 0f, 0f));
            arm = new ProceduralArm(_root.transform, upper, fore, hand, grip);
            return grip;
        }

        private static Transform AddBone(Transform parent, Vector3 position, Quaternion rotation)
        {
            var bone = new GameObject("Bone").transform;
            bone.SetParent(parent, false);
            bone.localPosition = position;
            bone.localRotation = rotation;
            return bone;
        }
    }
}

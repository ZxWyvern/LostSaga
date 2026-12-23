#if UNITY_EDITOR
using System.Collections.Generic;
using LostInFolds.Eraser;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class EraserTimerTests
    {
        [Test]
        public void Activate_InitializesAtStartRoomWithFullDuration()
        {
            var timer = new EraserTimer(secondsPerRoom: 8f, killStallSeconds: 2f, maxStallPerRoom: 6f, warningSeconds: 2f);

            timer.Activate(startRoomIndex: 4, totalRooms: 5);

            Assert.IsTrue(timer.IsActive);
            Assert.AreEqual(4, timer.CurrentRoomIndex);
            Assert.AreEqual(8f, timer.RemainingRoomSeconds, 0.0001f);
            Assert.AreEqual(0f, timer.NormalizedRoomProgress, 0.0001f);
            Assert.IsFalse(timer.IsWarning);
        }

        [Test]
        public void Tick_ErasesRoomEveryEightSeconds()
        {
            var timer = new EraserTimer(secondsPerRoom: 8f, killStallSeconds: 2f, maxStallPerRoom: 6f, warningSeconds: 2f);
            var erasedRooms = new List<int>();
            timer.OnRoomErased += room => erasedRooms.Add(room);

            timer.Activate(startRoomIndex: 4, totalRooms: 5);
            timer.Tick(deltaTime: 8f, isPaused: false);

            Assert.AreEqual(new[] { 4 }, erasedRooms.ToArray());
            Assert.AreEqual(3, timer.CurrentRoomIndex);
            Assert.AreEqual(8f, timer.RemainingRoomSeconds, 0.0001f);
            Assert.IsTrue(timer.IsActive);
        }

        [Test]
        public void NotifyEnemyKilled_StallsByTwoSecondsUpToRoomCap()
        {
            var timer = new EraserTimer(secondsPerRoom: 8f, killStallSeconds: 2f, maxStallPerRoom: 6f, warningSeconds: 2f);
            timer.Activate(startRoomIndex: 4, totalRooms: 5);

            Assert.AreEqual(2f, timer.NotifyEnemyKilled(), 0.0001f);
            Assert.AreEqual(2f, timer.NotifyEnemyKilled(), 0.0001f);
            Assert.AreEqual(2f, timer.NotifyEnemyKilled(), 0.0001f);
            Assert.AreEqual(0f, timer.NotifyEnemyKilled(), 0.0001f);

            Assert.AreEqual(6f, timer.CurrentRoomBonusStallSeconds, 0.0001f);
            Assert.AreEqual(14f, timer.RemainingRoomSeconds, 0.0001f);
        }

        [Test]
        public void AddRoomBonus_ResetsCapAfterRoomIsErased()
        {
            var timer = new EraserTimer(secondsPerRoom: 8f, killStallSeconds: 2f, maxStallPerRoom: 6f, warningSeconds: 2f);
            timer.Activate(startRoomIndex: 4, totalRooms: 5);

            timer.AddRoomBonus(6f);
            Assert.AreEqual(6f, timer.CurrentRoomBonusStallSeconds, 0.0001f);

            timer.Tick(deltaTime: 14f, isPaused: false);
            Assert.AreEqual(3, timer.CurrentRoomIndex);
            Assert.AreEqual(0f, timer.CurrentRoomBonusStallSeconds, 0.0001f);
            Assert.AreEqual(2f, timer.NotifyEnemyKilled(), 0.0001f);
        }

        [Test]
        public void Tick_WhenPaused_DoesNotAdvanceTimer()
        {
            var timer = new EraserTimer(secondsPerRoom: 8f, killStallSeconds: 2f, maxStallPerRoom: 6f, warningSeconds: 2f);
            timer.Activate(startRoomIndex: 4, totalRooms: 5);

            timer.Tick(deltaTime: 5f, isPaused: true);

            Assert.AreEqual(8f, timer.RemainingRoomSeconds, 0.0001f);
            Assert.AreEqual(4, timer.CurrentRoomIndex);
            Assert.IsFalse(timer.IsWarning);
        }

        [Test]
        public void IsWarning_ActivatesWithinWarningWindow()
        {
            var timer = new EraserTimer(secondsPerRoom: 8f, killStallSeconds: 2f, maxStallPerRoom: 6f, warningSeconds: 2f);
            timer.Activate(startRoomIndex: 4, totalRooms: 5);

            timer.Tick(deltaTime: 5.5f, isPaused: false);
            Assert.IsFalse(timer.IsWarning);

            timer.Tick(deltaTime: 0.5f, isPaused: false);
            Assert.IsTrue(timer.IsWarning);
            Assert.AreEqual(2f, timer.RemainingRoomSeconds, 0.0001f);
        }

        [Test]
        public void PlayerCaught_FiresWhenPlayerRemainsInErasedRoom()
        {
            var timer = new EraserTimer(secondsPerRoom: 8f, killStallSeconds: 2f, maxStallPerRoom: 6f, warningSeconds: 2f);
            int caughtCount = 0;
            timer.OnPlayerCaught += () => caughtCount++;

            timer.Activate(startRoomIndex: 4, totalRooms: 5);
            timer.Tick(deltaTime: 8f, isPaused: false);

            Assert.IsTrue(timer.IsPlayerCaught(playerRoomIndex: 4));
            Assert.IsFalse(timer.IsPlayerCaught(playerRoomIndex: 3));
            Assert.IsTrue(timer.CheckPlayerCaught(playerRoomIndex: 4));
            Assert.IsTrue(timer.CheckPlayerCaught(playerRoomIndex: 4));
            Assert.AreEqual(1, caughtCount);
        }
    }
}
#endif

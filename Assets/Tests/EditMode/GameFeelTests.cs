#if UNITY_EDITOR
using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Eraser;
using NUnit.Framework;
using UnityEngine;

namespace LostInFolds.Tests.EditMode
{
    public sealed class GameFeelTests
    {
        [Test]
        public void InputBuffer_BufferAndConsumeOnce()
        {
            var buffer = new InputBuffer(bufferDuration: 0.12f);
            Assert.IsFalse(buffer.IsBuffered);

            buffer.Buffer();
            Assert.IsTrue(buffer.IsBuffered);
            Assert.AreEqual(0.12f, buffer.RemainingSeconds, 0.0001f);

            Assert.IsTrue(buffer.Consume());
            Assert.IsFalse(buffer.IsBuffered);
            Assert.IsFalse(buffer.Consume());
        }

        [Test]
        public void InputBuffer_ExpiresAfterDurationAndRespectsManualTick()
        {
            var buffer = new InputBuffer(bufferDuration: 0.12f);
            buffer.Buffer();

            // Zero delta tick simulates pause: buffer remains intact.
            buffer.Tick(0f);
            Assert.IsTrue(buffer.IsBuffered);
            Assert.AreEqual(0.12f, buffer.RemainingSeconds, 0.0001f);

            buffer.Tick(0.08f);
            Assert.IsTrue(buffer.IsBuffered);
            Assert.AreEqual(0.04f, buffer.RemainingSeconds, 0.0001f);

            buffer.Tick(0.05f);
            Assert.IsFalse(buffer.IsBuffered);
            Assert.AreEqual(0f, buffer.RemainingSeconds, 0.0001f);
        }

        [Test]
        public void InputBuffer_RebufferRefreshesRemainingDuration()
        {
            var buffer = new InputBuffer(bufferDuration: 0.12f);
            buffer.Buffer();
            buffer.Tick(0.10f);
            Assert.AreEqual(0.02f, buffer.RemainingSeconds, 0.0001f);

            buffer.Buffer();
            Assert.AreEqual(0.12f, buffer.RemainingSeconds, 0.0001f);
            Assert.IsTrue(buffer.IsBuffered);
        }

        [Test]
        public void EraserStalledEvent_PublishesOnlyWhenActiveAndUnderRoomCap()
        {
            var bus = new GameEventBus();
            var timer = new EraserTimer(secondsPerRoom: 8f, killStallSeconds: 2f, maxStallPerRoom: 4f, warningSeconds: 2f);
            var stalledEvents = new List<EraserStalledEvent>();
            bus.Subscribe<EraserStalledEvent>(e => stalledEvents.Add(e));

            float PublishKillStall(Vector3 pos)
            {
                float applied = timer.NotifyEnemyKilled();
                if (applied > 0f)
                {
                    bus.Publish(new EraserStalledEvent(applied, pos));
                }
                return applied;
            }

            // Inactive: must not stall or publish.
            Assert.AreEqual(0f, PublishKillStall(Vector3.zero), 0.0001f);
            Assert.AreEqual(0, stalledEvents.Count);

            // Active: first two kills add +2s each up to cap of 4s; third kill is clamped to 0s.
            timer.Activate(startRoomIndex: 4, totalRooms: 5);
            Assert.AreEqual(2f, PublishKillStall(new Vector3(1f, 0f, 2f)), 0.0001f);
            Assert.AreEqual(2f, PublishKillStall(new Vector3(3f, 0f, 4f)), 0.0001f);
            Assert.AreEqual(0f, PublishKillStall(new Vector3(5f, 0f, 6f)), 0.0001f);

            Assert.AreEqual(2, stalledEvents.Count);
            Assert.AreEqual(2f, stalledEvents[0].BonusSeconds, 0.0001f);
            Assert.AreEqual(new Vector3(1f, 0f, 2f), stalledEvents[0].WorldPosition);
            Assert.AreEqual(2f, stalledEvents[1].BonusSeconds, 0.0001f);
            Assert.AreEqual(new Vector3(3f, 0f, 4f), stalledEvents[1].WorldPosition);
        }
    }
}
#endif

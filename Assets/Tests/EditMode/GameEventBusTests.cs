#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using NUnit.Framework;

namespace LostInFolds.Tests.EditMode
{
    public sealed class GameEventBusTests
    {
        [Test]
        public void Publish_DeliversEventToAllSubscribers()
        {
            var bus = new GameEventBus();
            var received = new List<int>();

            bus.Subscribe<PaperChangedEvent>(e => received.Add(e.Carried));
            bus.Subscribe<PaperChangedEvent>(e => received.Add(e.Banked));

            bus.Publish(new PaperChangedEvent(carried: 7, banked: 12));

            Assert.AreEqual(new[] { 7, 12 }, received.ToArray());
        }

        [Test]
        public void DisposeSubscription_UnsubscribesSafelyAndIsIdempotent()
        {
            var bus = new GameEventBus();
            int count = 0;

            IDisposable token = bus.Subscribe<PauseChangedEvent>(_ => count++);
            bus.Publish(new PauseChangedEvent(true));
            token.Dispose();
            token.Dispose();
            bus.Publish(new PauseChangedEvent(false));

            Assert.AreEqual(1, count);
        }

        [Test]
        public void UnsubscribeDuringPublish_DoesNotThrowOrSkipRemainingHandlers()
        {
            var bus = new GameEventBus();
            var calls = new List<string>();
            Action<RunPhaseChangedEvent> selfRemoving = null;

            selfRemoving = _ =>
            {
                calls.Add("first");
                bus.Unsubscribe(selfRemoving);
            };

            bus.Subscribe(selfRemoving);
            bus.Subscribe<RunPhaseChangedEvent>(_ => calls.Add("second"));

            Assert.DoesNotThrow(() => bus.Publish(new RunPhaseChangedEvent(RunPhase.Menu, RunPhase.OpeningStory)));
            Assert.AreEqual(new[] { "first", "second" }, calls.ToArray());

            calls.Clear();
            bus.Publish(new RunPhaseChangedEvent(RunPhase.OpeningStory, RunPhase.Village));
            Assert.AreEqual(new[] { "second" }, calls.ToArray());
        }

        [Test]
        public void Clear_RemovesAllHandlersAcrossEventTypes()
        {
            var bus = new GameEventBus();
            int count = 0;

            bus.Subscribe<PlayerDiedEvent>(_ => count++);
            bus.Subscribe<PlayerCaughtByEraserEvent>(_ => count++);
            bus.Clear();

            bus.Publish(new PlayerDiedEvent());
            bus.Publish(new PlayerCaughtByEraserEvent());

            Assert.AreEqual(0, count);
        }
    }
}
#endif

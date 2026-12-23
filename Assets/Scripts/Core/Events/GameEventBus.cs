using System;
using System.Collections.Generic;

namespace LostInFolds.Core.Events
{
    /// <summary>
    /// Pure C# typed event bus using copy-on-write handler arrays per event type.
    /// Guarantees zero boxing, zero allocations during Publish, and full re-entrancy safety
    /// (handlers may subscribe/unsubscribe/publish safely during dispatch).
    /// </summary>
    public sealed class GameEventBus : IEventBus
    {
        private interface IChannel
        {
            void Clear();
        }

        private sealed class Channel<T> : IChannel where T : struct, IGameEvent
        {
            private Action<T>[] _handlers = Array.Empty<Action<T>>();

            public void Add(Action<T> handler)
            {
                if (handler == null)
                {
                    return;
                }

                Action<T>[] current = _handlers;
                var next = new Action<T>[current.Length + 1];
                Array.Copy(current, next, current.Length);
                next[current.Length] = handler;
                _handlers = next;
            }

            public void Remove(Action<T> handler)
            {
                if (handler == null)
                {
                    return;
                }

                Action<T>[] current = _handlers;
                int index = Array.IndexOf(current, handler);
                if (index < 0)
                {
                    return;
                }

                if (current.Length == 1)
                {
                    _handlers = Array.Empty<Action<T>>();
                    return;
                }

                var next = new Action<T>[current.Length - 1];
                if (index > 0)
                {
                    Array.Copy(current, 0, next, 0, index);
                }

                int remaining = current.Length - index - 1;
                if (remaining > 0)
                {
                    Array.Copy(current, index + 1, next, index, remaining);
                }

                _handlers = next;
            }

            public void Publish(T evt)
            {
                Action<T>[] snapshot = _handlers;
                for (int i = 0; i < snapshot.Length; i++)
                {
                    snapshot[i]?.Invoke(evt);
                }
            }

            public void Clear()
            {
                _handlers = Array.Empty<Action<T>>();
            }
        }

        private sealed class Subscription<T> : IDisposable where T : struct, IGameEvent
        {
            private GameEventBus _bus;
            private Action<T> _handler;

            public Subscription(GameEventBus bus, Action<T> handler)
            {
                _bus = bus;
                _handler = handler;
            }

            public void Dispose()
            {
                if (_bus == null || _handler == null)
                {
                    return;
                }

                GameEventBus bus = _bus;
                Action<T> handler = _handler;
                _bus = null;
                _handler = null;
                bus.Unsubscribe(handler);
            }
        }

        private readonly Dictionary<Type, IChannel> _channels = new Dictionary<Type, IChannel>();

        public IDisposable Subscribe<T>(Action<T> handler) where T : struct, IGameEvent
        {
            if (handler == null)
            {
                return EmptyDisposable.Instance;
            }

            GetOrCreateChannel<T>().Add(handler);
            return new Subscription<T>(this, handler);
        }

        public void Unsubscribe<T>(Action<T> handler) where T : struct, IGameEvent
        {
            if (handler == null)
            {
                return;
            }

            if (_channels.TryGetValue(typeof(T), out IChannel channel))
            {
                ((Channel<T>)channel).Remove(handler);
            }
        }

        public void Publish<T>(T evt) where T : struct, IGameEvent
        {
            if (_channels.TryGetValue(typeof(T), out IChannel channel))
            {
                ((Channel<T>)channel).Publish(evt);
            }
        }

        public void Clear()
        {
            foreach (IChannel channel in _channels.Values)
            {
                channel.Clear();
            }

            _channels.Clear();
        }

        private Channel<T> GetOrCreateChannel<T>() where T : struct, IGameEvent
        {
            Type type = typeof(T);
            if (!_channels.TryGetValue(type, out IChannel existing))
            {
                var created = new Channel<T>();
                _channels[type] = created;
                return created;
            }

            return (Channel<T>)existing;
        }

        private sealed class EmptyDisposable : IDisposable
        {
            public static readonly EmptyDisposable Instance = new EmptyDisposable();
            public void Dispose() { }
        }
    }
}

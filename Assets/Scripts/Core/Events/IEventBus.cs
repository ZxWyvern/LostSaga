using System;

namespace LostInFolds.Core.Events
{
    /// <summary>
    /// Lightweight, WebGL-safe publish/subscribe contract for decoupled gameplay communication.
    /// </summary>
    public interface IEventBus
    {
        IDisposable Subscribe<T>(Action<T> handler) where T : struct, IGameEvent;
        void Unsubscribe<T>(Action<T> handler) where T : struct, IGameEvent;
        void Publish<T>(T evt) where T : struct, IGameEvent;
        void Clear();
    }
}

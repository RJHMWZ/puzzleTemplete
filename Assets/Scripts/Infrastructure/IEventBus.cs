using System;

namespace BlockPuzzle.Infrastructure
{
    /// <summary>
    /// Event bus interface for publish-subscribe pattern
    /// Allows decoupled communication between system components
    /// </summary>
    public interface IEventBus
    {
        /// <summary>
        /// Subscribe to events of type T
        /// </summary>
        void Subscribe<T>(Action<T> handler) where T : IEvent;
        
        /// <summary>
        /// Unsubscribe from events of type T
        /// </summary>
        void Unsubscribe<T>(Action<T> handler) where T : IEvent;
        
        /// <summary>
        /// Publish an event to all subscribers
        /// </summary>
        void Publish<T>(T eventData) where T : IEvent;
    }
}

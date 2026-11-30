using System;
using System.Collections.Generic;

namespace BlockPuzzle.Infrastructure
{
    /// <summary>
    /// Implementation of event bus using publish-subscribe pattern
    /// Thread-safe for Playworks compatibility (no actual threading, but safe structure)
    /// </summary>
    public class EventBus : IEventBus
    {
        // Dictionary to store event type -> list of handlers
        private readonly Dictionary<Type, List<Delegate>> subscribers = new Dictionary<Type, List<Delegate>>();
        
        // 使用栈来支持嵌套事件发布，避免共享列表被覆盖
        private readonly Stack<List<Delegate>> handlerListPool = new Stack<List<Delegate>>();
        private readonly Stack<List<Delegate>> activeHandlerLists = new Stack<List<Delegate>>();
        
        private List<Delegate> GetHandlerList()
        {
            return handlerListPool.Count > 0 ? handlerListPool.Pop() : new List<Delegate>(16);
        }
        
        private void ReturnHandlerList(List<Delegate> list)
        {
            list.Clear();
            handlerListPool.Push(list);
        }
        
        /// <summary>
        /// Subscribe to events of type T
        /// </summary>
        public void Subscribe<T>(Action<T> handler) where T : IEvent
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }
            
            Type eventType = typeof(T);
            
            if (!subscribers.ContainsKey(eventType))
            {
                subscribers[eventType] = new List<Delegate>();
            }
            
            // Avoid duplicate subscriptions
            if (!subscribers[eventType].Contains(handler))
            {
                subscribers[eventType].Add(handler);
            }
        }
        
        /// <summary>
        /// Unsubscribe from events of type T
        /// </summary>
        public void Unsubscribe<T>(Action<T> handler) where T : IEvent
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }
            
            Type eventType = typeof(T);
            
            if (subscribers.ContainsKey(eventType))
            {
                subscribers[eventType].Remove(handler);
                
                // Clean up empty lists
                if (subscribers[eventType].Count == 0)
                {
                    subscribers.Remove(eventType);
                }
            }
        }
        
        /// <summary>
        /// Publish an event to all subscribers
        /// 支持嵌套事件发布，每次发布使用独立的处理器列表
        /// </summary>
        public void Publish<T>(T eventData) where T : IEvent
        {
            if (eventData == null)
            {
                throw new ArgumentNullException(nameof(eventData));
            }
            
            Type eventType = typeof(T);
            
            if (subscribers.ContainsKey(eventType))
            {
                // 从池中获取一个独立的列表，支持嵌套事件发布
                var handlerList = GetHandlerList();
                handlerList.AddRange(subscribers[eventType]);
                activeHandlerLists.Push(handlerList);
                
                try
                {
                    foreach (Delegate handler in handlerList)
                    {
                        try
                        {
                            // Invoke the handler
                            (handler as Action<T>)?.Invoke(eventData);
                        }
                        catch (Exception ex)
                        {
                            // Log error but continue processing other handlers
                            UnityEngine.Debug.LogError($"Error invoking event handler for {eventType.Name}: {ex.Message}");
                        }
                    }
                }
                finally
                {
                    // 归还列表到池中
                    activeHandlerLists.Pop();
                    ReturnHandlerList(handlerList);
                }
            }
        }
        
        /// <summary>
        /// Clear all subscriptions (useful for cleanup)
        /// </summary>
        public void Clear()
        {
            subscribers.Clear();
            handlerListPool.Clear();
            activeHandlerLists.Clear();
        }
        
        /// <summary>
        /// Get the number of subscribers for a specific event type
        /// </summary>
        public int GetSubscriberCount<T>() where T : IEvent
        {
            Type eventType = typeof(T);
            return subscribers.ContainsKey(eventType) ? subscribers[eventType].Count : 0;
        }
    }
}

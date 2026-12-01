using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Infrastructure
{
	public class EventBus : IEventBus
	{
		private readonly Dictionary<Type, List<Delegate>> subscribers = new Dictionary<Type, List<Delegate>>();

		private readonly Stack<List<Delegate>> handlerListPool = new Stack<List<Delegate>>();

		private readonly Stack<List<Delegate>> activeHandlerLists = new Stack<List<Delegate>>();

		private List<Delegate> GetHandlerList()
		{
			return (handlerListPool.Count > 0) ? handlerListPool.Pop() : new List<Delegate>(16);
		}

		private void ReturnHandlerList(List<Delegate> list)
		{
			list.Clear();
			handlerListPool.Push(list);
		}

		public void Subscribe<T>(Action<T> handler) where T : IEvent
		{
			if (handler == null)
			{
				throw new ArgumentNullException("handler");
			}
			Type eventType = typeof(T);
			if (!subscribers.ContainsKey(eventType))
			{
				subscribers[eventType] = new List<Delegate>();
			}
			if (!subscribers[eventType].Contains(handler))
			{
				subscribers[eventType].Add(handler);
			}
		}

		public void Unsubscribe<T>(Action<T> handler) where T : IEvent
		{
			if (handler == null)
			{
				throw new ArgumentNullException("handler");
			}
			Type eventType = typeof(T);
			if (subscribers.ContainsKey(eventType))
			{
				subscribers[eventType].Remove(handler);
				if (subscribers[eventType].Count == 0)
				{
					subscribers.Remove(eventType);
				}
			}
		}

		public void Publish<T>(T eventData) where T : IEvent
		{
			if (eventData == null)
			{
				throw new ArgumentNullException("eventData");
			}
			Type eventType = typeof(T);
			if (!subscribers.ContainsKey(eventType))
			{
				return;
			}
			List<Delegate> handlerList = GetHandlerList();
			handlerList.AddRange(subscribers[eventType]);
			activeHandlerLists.Push(handlerList);
			try
			{
				foreach (Delegate handler in handlerList)
				{
					try
					{
						(handler as Action<T>)?.Invoke(eventData);
					}
					catch (Exception ex)
					{
						Debug.LogError("Error invoking event handler for " + eventType.Name + ": " + ex.Message);
					}
				}
			}
			finally
			{
				activeHandlerLists.Pop();
				ReturnHandlerList(handlerList);
			}
		}

		public void Clear()
		{
			subscribers.Clear();
			handlerListPool.Clear();
			activeHandlerLists.Clear();
		}

		public int GetSubscriberCount<T>() where T : IEvent
		{
			Type eventType = typeof(T);
			return subscribers.ContainsKey(eventType) ? subscribers[eventType].Count : 0;
		}
	}
}

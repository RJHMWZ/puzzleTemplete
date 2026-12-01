using System;
using Spine;

namespace MechanicPuzzle.Preview
{
	internal static class MechanicSpineEventRelay
	{
		public static void SubscribeOnce(TrackEntry entry, string eventName, Action onEvent)
		{
			if (entry == null || string.IsNullOrEmpty(eventName) || onEvent == null)
			{
				return;
			}
			bool invoked = false;
			entry.Event += delegate(TrackEntry _, Event spineEvent)
			{
				if (!invoked && spineEvent?.Data != null && !(spineEvent.Data.Name != eventName))
				{
					invoked = true;
					onEvent();
				}
			};
		}

		public static void Subscribe(TrackEntry entry, Action<string> onEvent)
		{
			if (entry == null || onEvent == null)
			{
				return;
			}
			entry.Event += delegate(TrackEntry _, Event spineEvent)
			{
				if (spineEvent?.Data != null)
				{
					onEvent(spineEvent.Data.Name);
				}
			};
		}
	}
}

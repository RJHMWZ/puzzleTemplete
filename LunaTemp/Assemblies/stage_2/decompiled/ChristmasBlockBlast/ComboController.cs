using System;

namespace ChristmasBlockBlast
{
	public sealed class ComboController
	{
		public const double Duration = 10.0;

		public int Count { get; private set; }

		public double ExpiresAt { get; private set; }

		public int Level => Math.Max(0, Count - 2);

		public void Tick(double now)
		{
			if (Count > 0 && now >= ExpiresAt)
			{
				Reset();
			}
		}

		public int Clear(double now)
		{
			Tick(now);
			Count++;
			ExpiresAt = now + 10.0;
			return Level * 100;
		}

		public void Reset()
		{
			Count = 0;
			ExpiresAt = 0.0;
		}
	}
}

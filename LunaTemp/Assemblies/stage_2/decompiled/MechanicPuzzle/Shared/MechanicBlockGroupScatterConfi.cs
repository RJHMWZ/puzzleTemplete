using System;
using System.Collections.Generic;

namespace MechanicPuzzle.Shared
{
	[Serializable]
	public class MechanicBlockGroupScatterConfig
	{
		public int x;

		public int y;

		public List<int> variants = new List<int> { 0, 0, 0, 0 };
	}
}

using System;
using System.Collections.Generic;

namespace MechanicPuzzle.Shared
{
	[Serializable]
	public class MechanicTargetConfig
	{
		public string mode = "collect";

		public List<int> values = new List<int>();
	}
}

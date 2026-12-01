using System;
using System.Collections.Generic;

namespace BlockPuzzle.Systems
{
	[Serializable]
	public class ExternalGroup
	{
		public int rows = 5;

		public int cols = 5;

		public bool isCheckDie = true;

		public List<ExternalBlock> blocks = new List<ExternalBlock>();
	}
}

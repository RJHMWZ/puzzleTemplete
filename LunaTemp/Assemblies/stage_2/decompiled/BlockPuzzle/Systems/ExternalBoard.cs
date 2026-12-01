using System;
using System.Collections.Generic;

namespace BlockPuzzle.Systems
{
	[Serializable]
	public class ExternalBoard
	{
		public int rows;

		public int cols;

		public List<ExternalBlock> blocks = new List<ExternalBlock>();
	}
}

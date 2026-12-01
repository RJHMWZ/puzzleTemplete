using System;
using System.Collections.Generic;

namespace BlockPuzzle.Systems
{
	[Serializable]
	public class ExternalRound
	{
		public List<ExternalGroup> groups = new List<ExternalGroup>();
	}
}

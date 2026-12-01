using System;
using System.Collections.Generic;

namespace BlockPuzzle.Systems
{
	[Serializable]
	public class ExternalRoundsEnvelope
	{
		public int version;

		public List<ExternalRound> rounds = new List<ExternalRound>();
	}
}

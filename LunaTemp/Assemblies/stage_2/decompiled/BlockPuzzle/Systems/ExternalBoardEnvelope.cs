using System;

namespace BlockPuzzle.Systems
{
	[Serializable]
	public class ExternalBoardEnvelope
	{
		public int version;

		public ExternalBoard board;
	}
}

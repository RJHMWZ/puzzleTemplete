using System;

namespace BlockPuzzle.Systems
{
	[Serializable]
	public class ExternalBlock
	{
		public int row;

		public int col;

		public string kind = "Normal";

		public int colorIndex;

		public string resourceId;

		public string clearEffectId;

		public string clearEffectColor;

		public string blockTipsColor;
	}
}

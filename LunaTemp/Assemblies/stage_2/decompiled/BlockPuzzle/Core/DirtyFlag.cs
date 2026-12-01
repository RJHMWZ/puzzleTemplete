using System;

namespace BlockPuzzle.Core
{
	[Flags]
	public enum DirtyFlag
	{
		None = 0,
		BlockChanged = 1,
		StateChanged = 2,
		Highlight = 4
	}
}

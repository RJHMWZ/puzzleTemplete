using System;
using Spine.Unity;

namespace BlockPuzzle.Feedback
{
	[Serializable]
	public class BlockSkinMapping
	{
		public string BlockTypeId;

		[SpineSkin("", "skeletonDataAsset", true, true, false)]
		public string SkinName;
	}
}

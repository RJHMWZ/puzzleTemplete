using UnityEngine;

namespace ChristmasBlockBlast
{
	[CreateAssetMenu(menuName = "Christmas Block Blast/Config")]
	public sealed class ChristmasBlockBlastConfig : ScriptableObject
	{
		[Min(1f)]
		public int FirstTargetRequiredCount = 15;

		[Min(1f)]
		public int SecondTargetRequiredCount = 15;

		public bool RandomTargetItems = true;

		[Range(0f, 7f)]
		public int FirstTargetItem;

		[Range(0f, 7f)]
		public int SecondTargetItem = 1;

		[Tooltip("Assign the project's own brand. Never falls back to the reference brand on success.")]
		public Sprite SuccessLogo;

		public int RequiredCount(int slot)
		{
			return Mathf.Max(1, (slot == 0) ? FirstTargetRequiredCount : SecondTargetRequiredCount);
		}

		private void OnValidate()
		{
			FirstTargetRequiredCount = RequiredCount(0);
			SecondTargetRequiredCount = RequiredCount(1);
			FirstTargetItem = Mathf.Clamp(FirstTargetItem, 0, 7);
			SecondTargetItem = Mathf.Clamp(SecondTargetItem, 0, 7);
			if (FirstTargetItem == SecondTargetItem)
			{
				SecondTargetItem = (FirstTargetItem + 1) % 8;
			}
		}
	}
}

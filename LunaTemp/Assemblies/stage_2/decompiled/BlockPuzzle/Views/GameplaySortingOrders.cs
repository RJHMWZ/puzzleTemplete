using UnityEngine;

namespace BlockPuzzle.Views
{
	public static class GameplaySortingOrders
	{
		public const int CellBackground = 0;

		public const int BoardBackground = 5;

		public const int CandidateShadow = 10;

		public const int BlockBackground = 20;

		public const int BoardBlock = 30;

		public const int PreviewBackground = 40;

		public const int PlacementPreview = 50;

		public const int Highlight = 60;

		public const int MechanicBase = 100;

		public const int MechanicContent = 200;

		public const int MechanicOverlay = 300;

		public const int LineClearPreview = 340;

		public const int DraggingShadow = 350;

		public const int DraggingBlock = 360;

		public const int StateEffect = 400;

		public const int StateHitEffect = 410;

		public const int DestroyEffect = 500;

		public const int CoveredContentDestroyEffect = 520;

		public const int BoardEffect = 600;

		public const int Movement = 700;

		public const int Fly = 800;

		public const int WorldUi = 1000;

		public const int TutorialShape = 1100;

		public const int TutorialOutline = 1105;

		public const int TutorialHand = 1110;

		public const int GameplayUi = 1200;

		public const int LineClearArt = 1300;

		public const int EndCard = 2000;

		public static void ApplyToHierarchy(GameObject root, int sortingOrder)
		{
			if (root == null)
			{
				return;
			}
			Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
			for (int j = 0; j < renderers.Length; j++)
			{
				renderers[j].sortingOrder = sortingOrder;
			}
			Canvas[] canvases = root.GetComponentsInChildren<Canvas>(true);
			for (int i = 0; i < canvases.Length; i++)
			{
				if (canvases[i].renderMode != 0)
				{
					canvases[i].overrideSorting = true;
					canvases[i].sortingOrder = sortingOrder;
				}
			}
		}
	}
}

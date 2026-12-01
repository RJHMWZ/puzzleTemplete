using System.Collections;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Views;
using UnityEngine;
using UnityEngine.UI;

namespace BlockPuzzle.Systems
{
	public class ThemeManager : MonoBehaviour
	{
		[Header("视图引用")]
		[Tooltip("需要改变颜色的主背景 Image (可选)")]
		public Image MainBackgroundImage;

		[Tooltip("需要改变颜色的主背景 SpriteRenderer (可选，兼容旧版)")]
		public SpriteRenderer MainBackgroundRenderer;

		private ThemeConfig themeConfig;

		private int currentThemeIndex = 0;

		private IEventBus eventBus;

		private GameSession gameSession;

		private List<GridView> gridViews;

		private BlockTypeCollection blockTypeCollection;

		private ShapeView[] cachedShapeViews;

		private Coroutine bgTransitionCoroutine;

		public ThemeConfigEntry CurrentTheme => (themeConfig != null && themeConfig.Themes.Count > 0) ? themeConfig.Themes[currentThemeIndex] : null;

		public void Initialize(ThemeConfig config, BlockTypeCollection blockCollection, GameSession session, IEventBus eventBus, List<GridView> gridViews)
		{
			themeConfig = config;
			blockTypeCollection = blockCollection;
			gameSession = session;
			this.eventBus = eventBus;
			this.gridViews = gridViews;
			cachedShapeViews = Object.FindObjectsOfType<ShapeView>();
			if (themeConfig != null && themeConfig.Themes.Count > 0)
			{
				ApplyTheme(0);
				if (themeConfig.EnableAutoThemeSwitch && this.eventBus != null)
				{
					this.eventBus.Subscribe<MatchClearedEvent>(OnMatchCleared);
				}
				if (this.eventBus != null)
				{
					this.eventBus.Subscribe<LayoutChangedEvent>(OnLayoutChanged);
				}
			}
		}

		private void OnMatchCleared(MatchClearedEvent evt)
		{
			StartCoroutine(DelayedSwitchTheme());
		}

		private IEnumerator DelayedSwitchTheme()
		{
			yield return null;
			SwitchToNextTheme();
		}

		private void OnLayoutChanged(LayoutChangedEvent evt)
		{
			ApplyTheme(currentThemeIndex);
		}

		public void SwitchToNextTheme()
		{
			if (!(themeConfig == null) && themeConfig.Themes.Count != 0)
			{
				currentThemeIndex = (currentThemeIndex + 1) % themeConfig.Themes.Count;
				ApplyTheme(currentThemeIndex);
			}
		}

		public void ApplyTheme(int index)
		{
			if (themeConfig == null || index < 0 || index >= themeConfig.Themes.Count)
			{
				return;
			}
			ThemeConfigEntry theme = themeConfig.Themes[index];
			currentThemeIndex = index;
			Debug.Log($"[ThemeManager] 应用主题: {theme.ThemeName} (Index: {index})");
			if (themeConfig.UseBackgroundImage)
			{
				if (bgTransitionCoroutine != null)
				{
					StopCoroutine(bgTransitionCoroutine);
					bgTransitionCoroutine = null;
				}
				if (MainBackgroundImage != null)
				{
					MainBackgroundImage.sprite = theme.BackgroundImage;
					MainBackgroundImage.color = Color.white;
				}
				else if (MainBackgroundRenderer != null)
				{
					MainBackgroundRenderer.sprite = theme.BackgroundImage;
					MainBackgroundRenderer.color = Color.white;
				}
			}
			else if (MainBackgroundImage != null)
			{
				if (bgTransitionCoroutine != null)
				{
					StopCoroutine(bgTransitionCoroutine);
				}
				bgTransitionCoroutine = StartCoroutine(TransitionBackgroundColor(MainBackgroundImage, theme.BackgroundColor, 0.5f));
			}
			else if (MainBackgroundRenderer != null)
			{
				if (bgTransitionCoroutine != null)
				{
					StopCoroutine(bgTransitionCoroutine);
				}
				bgTransitionCoroutine = StartCoroutine(TransitionBackgroundColor(MainBackgroundRenderer, theme.BackgroundColor, 0.5f));
			}
			else if (Camera.main != null)
			{
				if (bgTransitionCoroutine != null)
				{
					StopCoroutine(bgTransitionCoroutine);
				}
				bgTransitionCoroutine = StartCoroutine(TransitionBackgroundColor(Camera.main, theme.BackgroundColor, 0.5f));
			}
			if (themeConfig.UseBoardImage)
			{
				if (gridViews != null)
				{
					foreach (GridView view in gridViews)
					{
						if (view != null && view.Chessboard != null && view.Chessboard.Config != null && !view.Chessboard.Config.AllowRemoveShape)
						{
							view.SetBackgroundSprite(theme.BoardImage, theme.BoardImageScale);
						}
					}
				}
			}
			else if (gridViews != null)
			{
				foreach (GridView view2 in gridViews)
				{
					if (!(view2 != null) || view2.Chessboard == null || !(view2.Chessboard.Config != null) || view2.Chessboard.Config.AllowRemoveShape)
					{
						continue;
					}
					Sprite fallbackSprite = null;
					Vector2 fallbackScale = Vector2.one;
					if (gameSession != null && gameSession.LevelConfig != null && gameSession.LevelConfig.GridConfigs != null)
					{
						GridConfigEntry[] gridConfigs = gameSession.LevelConfig.GridConfigs;
						foreach (GridConfigEntry gridConfig in gridConfigs)
						{
							if (gridConfig != null && gridConfig.Config == view2.Chessboard.Config)
							{
								fallbackSprite = gridConfig.BackgroundSprite;
								fallbackScale = gridConfig.BoardImageScale;
								break;
							}
						}
					}
					view2.SetBackgroundSprite(fallbackSprite, fallbackScale);
				}
			}
			if (!(blockTypeCollection != null) || string.IsNullOrEmpty(theme.BlockTypeId))
			{
				return;
			}
			BlockTypeData targetBlockType = blockTypeCollection.GetType(theme.BlockTypeId);
			if (targetBlockType == null || gameSession == null || gameSession.Chessboards == null)
			{
				return;
			}
			foreach (Chessboard board in gameSession.Chessboards)
			{
				if (board == null || board.Config == null)
				{
					continue;
				}
				bool boardDirty = false;
				for (int x = 0; x < board.Config.Width; x++)
				{
					for (int y = 0; y < board.Config.Height; y++)
					{
						Cell cell = board.Cells[x, y];
						if (cell != null && cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid)
						{
							Block block = cell.CurrentBlock.Value;
							block.Type = targetBlockType;
							cell.CurrentBlock = block;
							board.MarkDirty(new Vector2Int(x, y));
							boardDirty = true;
						}
					}
				}
				if (!boardDirty)
				{
					continue;
				}
				GridView view3 = gridViews.Find((GridView v) => v != null && v.Chessboard == board);
				if (!(view3 != null))
				{
					continue;
				}
				view3.UpdateDirtyCells();
				if (!(board.Config != null) || !board.Config.AllowRemoveShape || cachedShapeViews == null)
				{
					continue;
				}
				ShapeView[] array = cachedShapeViews;
				foreach (ShapeView shapeView in array)
				{
					if (shapeView != null && shapeView.gameObject.activeInHierarchy && shapeView.Shape != null && shapeView.Shape.Blocks != null)
					{
						for (int i = 0; i < shapeView.Shape.Blocks.Length; i++)
						{
							shapeView.Shape.Blocks[i].Type = targetBlockType;
						}
						shapeView.UpdateView();
					}
				}
			}
		}

		private IEnumerator TransitionBackgroundColor(Camera cam, Color targetColor, float duration)
		{
			if (!(cam == null))
			{
				Color startColor = cam.backgroundColor;
				float elapsed = 0f;
				while (elapsed < duration)
				{
					elapsed += Time.deltaTime;
					cam.backgroundColor = Color.Lerp(startColor, targetColor, elapsed / duration);
					yield return null;
				}
				cam.backgroundColor = targetColor;
			}
		}

		private IEnumerator TransitionBackgroundColor(SpriteRenderer renderer, Color targetColor, float duration)
		{
			if (!(renderer == null))
			{
				Color startColor = renderer.color;
				float elapsed = 0f;
				while (elapsed < duration)
				{
					elapsed += Time.deltaTime;
					renderer.color = Color.Lerp(startColor, targetColor, elapsed / duration);
					yield return null;
				}
				renderer.color = targetColor;
			}
		}

		private IEnumerator TransitionBackgroundColor(Image image, Color targetColor, float duration)
		{
			if (!(image == null))
			{
				Color startColor = image.color;
				float elapsed = 0f;
				while (elapsed < duration)
				{
					elapsed += Time.deltaTime;
					image.color = Color.Lerp(startColor, targetColor, elapsed / duration);
					yield return null;
				}
				image.color = targetColor;
			}
		}

		private void OnDestroy()
		{
			if (bgTransitionCoroutine != null)
			{
				StopCoroutine(bgTransitionCoroutine);
			}
			if (eventBus != null)
			{
				eventBus.Unsubscribe<MatchClearedEvent>(OnMatchCleared);
				eventBus.Unsubscribe<LayoutChangedEvent>(OnLayoutChanged);
			}
		}
	}
}

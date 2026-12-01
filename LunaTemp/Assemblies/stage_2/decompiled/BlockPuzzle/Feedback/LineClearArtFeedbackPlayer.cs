using System.Collections.Generic;
using BlockPuzzle.Core;
using BlockPuzzle.Views;
using DG.Tweening;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class LineClearArtFeedbackPlayer : FeedbackPlayer
	{
		[Header("单行消除")]
		[Tooltip("单行消除时显示的艺术字")]
		[SerializeField]
		private LineClearArtEntry singleLineArt;

		[Header("多行消除")]
		[Tooltip("多行消除配置列表（按消除行数范围匹配）")]
		[SerializeField]
		private List<MultiLineClearArtConfig> multiLineConfigs = new List<MultiLineClearArtConfig>();

		[Header("客户端多行艺术字")]
		[SerializeField]
		private LineClearArtEntry coolArt;

		[SerializeField]
		private LineClearArtEntry sweetArt;

		[SerializeField]
		private LineClearArtEntry brilliantArt;

		[SerializeField]
		private LineClearArtEntry wonderfulArt;

		[Header("客户端颜色选择")]
		[Tooltip("顺序必须与每个艺术字的 ColorPrefabs 数组一致")]
		[SerializeField]
		private Color[] colorPalette = new Color[7]
		{
			new Color(0.1f, 0.45f, 1f, 1f),
			new Color(0.55f, 0.2f, 0.95f, 1f),
			new Color(1f, 0.15f, 0.15f, 1f),
			new Color(1f, 0.5f, 0.05f, 1f),
			new Color(0f, 0.8f, 0.95f, 1f),
			new Color(0.2f, 0.8f, 0.25f, 1f),
			new Color(1f, 0.85f, 0.05f, 1f)
		};

		[Tooltip("客户端多行艺术字的世界坐标偏移")]
		[SerializeField]
		private Vector3 multiClearWorldOffset = new Vector3(1f, 0f, 0f);

		[Header("动画设置")]
		[Tooltip("初始缩放")]
		[SerializeField]
		private float scaleIn = 0.5f;

		[Tooltip("最大缩放")]
		[SerializeField]
		private float scaleMax = 1.2f;

		[Tooltip("最终缩放")]
		[SerializeField]
		private float scaleFinal = 1f;

		private AudioSource audioSource;

		private List<GameObject> activeInstances = new List<GameObject>();

		private List<Tween> activeTweens = new List<Tween>();

		private bool HasClientArtConfiguration => coolArt != null || sweetArt != null || brilliantArt != null || wonderfulArt != null;

		private void Awake()
		{
		}

		public override void Play(FeedbackContext context)
		{
			if (context == null)
			{
				return;
			}
			int lineCount = (context.ClearedRows?.Count ?? 0) + (context.ClearedColumns?.Count ?? 0);
			if (lineCount <= 0)
			{
				return;
			}
			if (HasClientArtConfiguration)
			{
				if (lineCount < 2)
				{
					return;
				}
				LineClearArtEntry clientEntry = GetClientMultiLineArt(lineCount);
				if (clientEntry != null)
				{
					GameObject clientPrefab = clientEntry.GetPrefab(GetNearestColorIndex(context.DraggingBlockColor));
					if (!(clientPrefab == null))
					{
						ShowArt(clientEntry, clientPrefab, CalculateClearCenter(context) + multiClearWorldOffset);
					}
				}
				return;
			}
			LineClearArtEntry entry = ((lineCount != 1) ? GetMultiLineArt(lineCount) : singleLineArt);
			if (entry != null)
			{
				GameObject prefab = entry.GetPrefab();
				if (prefab != null)
				{
					Vector3 centerPos = CalculateClearCenter(context);
					ShowArt(entry, prefab, centerPos);
				}
			}
		}

		private LineClearArtEntry GetClientMultiLineArt(int lineCount)
		{
			switch (lineCount)
			{
			case 2:
				return coolArt;
			case 3:
				return sweetArt;
			case 4:
				return brilliantArt;
			default:
				return wonderfulArt;
			}
		}

		private int GetNearestColorIndex(Color source)
		{
			if (source.a <= 0f || colorPalette == null || colorPalette.Length == 0)
			{
				return -1;
			}
			int bestIndex = -1;
			float bestDistance = float.MaxValue;
			for (int i = 0; i < colorPalette.Length; i++)
			{
				Color target = colorPalette[i];
				float distance = Mathf.Pow(source.r - target.r, 2f) + Mathf.Pow(source.g - target.g, 2f) + Mathf.Pow(source.b - target.b, 2f);
				if (distance < bestDistance)
				{
					bestDistance = distance;
					bestIndex = i;
				}
			}
			return bestIndex;
		}

		private LineClearArtEntry GetMultiLineArt(int lineCount)
		{
			if (multiLineConfigs == null || multiLineConfigs.Count == 0)
			{
				return null;
			}
			foreach (MultiLineClearArtConfig config in multiLineConfigs)
			{
				if (lineCount >= config.MinLines && lineCount <= config.MaxLines)
				{
					return config.ArtEntry;
				}
			}
			MultiLineClearArtConfig bestMatch = null;
			int maxLineConfig = -1;
			foreach (MultiLineClearArtConfig config2 in multiLineConfigs)
			{
				if (config2.MaxLines > maxLineConfig)
				{
					maxLineConfig = config2.MaxLines;
					bestMatch = config2;
				}
			}
			return bestMatch?.ArtEntry;
		}

		private Vector3 CalculateClearCenter(FeedbackContext context)
		{
			GridView gridView = context.GridView;
			Chessboard chessboard = context.Chessboard;
			if (gridView == null || chessboard == null)
			{
				return Vector3.zero;
			}
			int width = chessboard.Config.Width;
			int height = chessboard.Config.Height;
			float sumX = 0f;
			float sumY = 0f;
			int count = 0;
			if (context.ClearedRows != null)
			{
				foreach (int row2 in context.ClearedRows)
				{
					for (int x = 0; x < width; x++)
					{
						Vector2Int coord2 = new Vector2Int(x, row2);
						Vector3 worldPos2 = gridView.transform.TransformPoint(gridView.GetCellWorldPosition(coord2));
						sumX += worldPos2.x;
						sumY += worldPos2.y;
						count++;
					}
				}
			}
			if (context.ClearedColumns != null)
			{
				foreach (int col in context.ClearedColumns)
				{
					for (int y = 0; y < height; y++)
					{
						bool alreadyCounted = false;
						if (context.ClearedRows != null)
						{
							foreach (int row in context.ClearedRows)
							{
								if (row == y)
								{
									alreadyCounted = true;
									break;
								}
							}
						}
						if (!alreadyCounted)
						{
							Vector2Int coord = new Vector2Int(col, y);
							Vector3 worldPos = gridView.transform.TransformPoint(gridView.GetCellWorldPosition(coord));
							sumX += worldPos.x;
							sumY += worldPos.y;
							count++;
						}
					}
				}
			}
			if (count == 0)
			{
				return gridView.transform.position;
			}
			Vector3 exactCenter = new Vector3(sumX / (float)count, sumY / (float)count, 0f);
			if (Camera.main != null)
			{
				Vector3 screenCenterWorld = Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, 0f));
				screenCenterWorld.z = 0f;
				exactCenter = Vector3.Lerp(exactCenter, screenCenterWorld, 0.3f);
			}
			return exactCenter;
		}

		private Vector3 ClampToViewportSafeZone(Vector3 worldPosition)
		{
			if (Camera.main == null)
			{
				return worldPosition;
			}
			Vector3 viewportPos = Camera.main.WorldToViewportPoint(worldPosition);
			float safeMinX = 0.3f;
			float safeMaxX = 0.7f;
			float safeMinY = 0.15f;
			float safeMaxY = 0.85f;
			bool clamped = false;
			if (viewportPos.x < safeMinX)
			{
				viewportPos.x = safeMinX;
				clamped = true;
			}
			if (viewportPos.x > safeMaxX)
			{
				viewportPos.x = safeMaxX;
				clamped = true;
			}
			if (viewportPos.y < safeMinY)
			{
				viewportPos.y = safeMinY;
				clamped = true;
			}
			if (viewportPos.y > safeMaxY)
			{
				viewportPos.y = safeMaxY;
				clamped = true;
			}
			if (clamped)
			{
				Vector3 clampedWorldPos = Camera.main.ViewportToWorldPoint(viewportPos);
				return new Vector3(clampedWorldPos.x, clampedWorldPos.y, worldPosition.z);
			}
			return worldPosition;
		}

		private void ShowArt(LineClearArtEntry entry, GameObject prefab, Vector3 position)
		{
			Vector3 safePosition = ClampToViewportSafeZone(position);
			GameObject instance = Object.Instantiate(prefab);
			GameplaySortingOrders.ApplyToHierarchy(instance, 1300);
			instance.transform.position = safePosition;
			activeInstances.Add(instance);
			PlayAudio(entry);
			PlayAnimation(instance, entry.Duration, entry.ScaleMultiplier);
		}

		private void PlayAudio(LineClearArtEntry entry)
		{
			if (!(entry.AudioClip == null))
			{
				SoundFeedbackPlayer.PlayOneShotThroughSharedWebPath(entry.AudioClip, entry.Volume);
			}
		}

		private void PlayAnimation(GameObject instance, float duration, float scaleMultiplier)
		{
			if (instance == null)
			{
				return;
			}
			Transform target = instance.transform;
			Vector3 originalScale = target.localScale;
			float multiplier = Mathf.Max(0.01f, scaleMultiplier);
			target.localScale = originalScale * (scaleIn * multiplier);
			CanvasGroup canvasGroup = instance.GetComponent<CanvasGroup>();
			SpriteRenderer[] spriteRenderers = instance.GetComponentsInChildren<SpriteRenderer>();
			float scaleUpDuration = duration * 0.25f;
			float scaleBounceBackDuration = duration * 0.15f;
			float holdDuration = duration * 0.3f;
			float fadeOutDuration = duration * 0.3f;
			Sequence seq = DOTween.Sequence();
			seq.Append(target.DOScale(originalScale * (scaleMax * multiplier), scaleUpDuration).SetEase(Ease.OutBack));
			seq.Append(target.DOScale(originalScale * (scaleFinal * multiplier), scaleBounceBackDuration).SetEase(Ease.InOutQuad));
			seq.AppendInterval(holdDuration);
			if (canvasGroup != null)
			{
				seq.Append(canvasGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.InQuad));
			}
			else if (spriteRenderers.Length != 0)
			{
				SpriteRenderer[] array = spriteRenderers;
				foreach (SpriteRenderer sr in array)
				{
					seq.Join(sr.DOFade(0f, fadeOutDuration).SetEase(Ease.InQuad));
				}
			}
			else
			{
				seq.Append(target.DOScale(Vector3.zero, fadeOutDuration).SetEase(Ease.InBack));
			}
			seq.OnComplete(delegate
			{
				activeInstances.Remove(instance);
				if (instance != null)
				{
					Object.Destroy(instance);
				}
			});
			activeTweens.Add(seq);
		}

		public void StopAll()
		{
			foreach (Tween tween in activeTweens)
			{
				if (tween != null && tween.IsActive())
				{
					tween.Kill();
				}
			}
			activeTweens.Clear();
			foreach (GameObject instance in activeInstances)
			{
				if (instance != null)
				{
					Object.Destroy(instance);
				}
			}
			activeInstances.Clear();
		}

		private void OnDestroy()
		{
			StopAll();
		}
	}
}

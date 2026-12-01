using System.Collections.Generic;
using BlockPuzzle.Core;
using BlockPuzzle.Views;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlockPuzzle.Feedback
{
	public class LineClearScoreFeedbackPlayer : FeedbackPlayer
	{
		[Header("Canvas 设置")]
		[Tooltip("目标 Canvas（留空则自动创建）")]
		[SerializeField]
		private Canvas targetCanvas;

		[Header("TMP 设置")]
		[Tooltip("预先创建的 TMP 字体资源（Luna/WebGL需要提前创建）")]
		[SerializeField]
		private TMP_FontAsset fontAsset;

		[Header("显示设置")]
		[Tooltip("分数格式，{0} 为分数值")]
		[SerializeField]
		private string scoreFormat = "+{0}";

		[Tooltip("文本颜色")]
		[SerializeField]
		private Color textColor = Color.yellow;

		[Tooltip("文本大小")]
		[SerializeField]
		private int fontSize = 48;

		[Tooltip("显示持续时间")]
		[SerializeField]
		private float duration = 1.2f;

		[Tooltip("Y轴偏移（相对于消除中心，世界单位）")]
		[SerializeField]
		private float yOffset = 0.3f;

		[Header("动画设置")]
		[Tooltip("初始缩放")]
		[SerializeField]
		private float scaleIn = 0.5f;

		[Tooltip("最大缩放")]
		[SerializeField]
		private float scaleMax = 1.3f;

		[Tooltip("最终缩放")]
		[SerializeField]
		private float scaleFinal = 1f;

		[Tooltip("上浮距离（屏幕像素）")]
		[SerializeField]
		private float floatDistance = 80f;

		[Header("最小分数阈值")]
		[Tooltip("低于此分数不显示（0=始终显示）")]
		[SerializeField]
		private int minScoreToShow = 0;

		private Canvas runtimeCanvas;

		private Queue<GameObject> scoreTextPool = new Queue<GameObject>();

		private const int POOL_SIZE = 5;

		private Camera mainCamera;

		public override void Play(FeedbackContext context)
		{
			if (context != null)
			{
				int score = context.ClearScore;
				if (score > minScoreToShow)
				{
					Vector3 worldPos = CalculateClearCenter(context);
					worldPos.y += yOffset;
					ShowScoreText(score, worldPos);
				}
			}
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
				Vector2Int centerCoord = new Vector2Int(width / 2, height / 2);
				return gridView.transform.TransformPoint(gridView.GetCellWorldPosition(centerCoord));
			}
			return new Vector3(sumX / (float)count, sumY / (float)count, 0f);
		}

		private void ShowScoreText(int score, Vector3 worldPosition)
		{
			EnsureCanvasExists();
			Canvas canvas = ((targetCanvas != null) ? targetCanvas : runtimeCanvas);
			if (canvas == null)
			{
				return;
			}
			GameObject obj = GetFromPool();
			if (!(obj == null))
			{
				if (mainCamera == null)
				{
					mainCamera = Camera.main;
				}
				Vector2 screenPos = ((mainCamera != null) ? mainCamera.WorldToScreenPoint(worldPosition) : worldPosition);
				RectTransform rectTransform = obj.GetComponent<RectTransform>();
				if (rectTransform != null)
				{
					RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas.GetComponent<RectTransform>(), screenPos, (canvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : mainCamera, out var localPoint);
					rectTransform.anchoredPosition = localPoint;
					rectTransform.localPosition = new Vector3(rectTransform.localPosition.x, rectTransform.localPosition.y, 0f);
				}
				TextMeshProUGUI text = obj.GetComponentInChildren<TextMeshProUGUI>();
				if (text != null)
				{
					text.text = string.Format(scoreFormat, score);
					text.color = textColor;
					text.fontSize = fontSize;
				}
				CanvasGroup canvasGroup = obj.GetComponent<CanvasGroup>();
				if (canvasGroup != null)
				{
					canvasGroup.alpha = 1f;
				}
				obj.SetActive(true);
				PlayAnimation(obj, rectTransform);
			}
		}

		private void PlayAnimation(GameObject instance, RectTransform rectTransform)
		{
			if (!(instance == null))
			{
				Transform target = instance.transform;
				Vector3 originalScale = Vector3.one;
				Vector2 startPos = ((rectTransform != null) ? rectTransform.anchoredPosition : Vector2.zero);
				target.localScale = originalScale * scaleIn;
				CanvasGroup canvasGroup = instance.GetComponent<CanvasGroup>();
				float scaleUpDuration = duration * 0.2f;
				float scaleBounceBackDuration = duration * 0.1f;
				float floatDuration = duration * 0.5f;
				float fadeOutDuration = duration * 0.2f;
				Sequence seq = DOTween.Sequence();
				seq.Append(target.DOScale(originalScale * scaleMax, scaleUpDuration).SetEase(Ease.OutBack));
				seq.Append(target.DOScale(originalScale * scaleFinal, scaleBounceBackDuration).SetEase(Ease.InOutQuad));
				if (rectTransform != null)
				{
					seq.Append(rectTransform.DOAnchorPosY(startPos.y + floatDistance, floatDuration).SetEase(Ease.OutQuad));
				}
				if (canvasGroup != null)
				{
					seq.Join(canvasGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.InQuad));
				}
				seq.OnComplete(delegate
				{
					ReturnToPool(instance);
				});
			}
		}

		private void EnsureCanvasExists()
		{
			if (!(targetCanvas != null) && !(runtimeCanvas != null))
			{
				GameObject canvasObj = new GameObject("LineClearScoreCanvas");
				canvasObj.transform.SetParent(base.transform);
				runtimeCanvas = canvasObj.AddComponent<Canvas>();
				runtimeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
				runtimeCanvas.sortingOrder = 999;
				CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
				scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
				scaler.referenceResolution = new Vector2(1920f, 1080f);
				scaler.matchWidthOrHeight = 0.5f;
				canvasObj.AddComponent<GraphicRaycaster>();
			}
		}

		private GameObject GetFromPool()
		{
			if (scoreTextPool.Count > 0)
			{
				GameObject obj = scoreTextPool.Dequeue();
				if (obj != null)
				{
					RectTransform rect = obj.GetComponent<RectTransform>();
					if (rect != null)
					{
						rect.localPosition = new Vector3(rect.localPosition.x, rect.localPosition.y, 0f);
					}
					return obj;
				}
			}
			return CreateScoreTextInstance();
		}

		private void ReturnToPool(GameObject obj)
		{
			if (!(obj == null))
			{
				obj.SetActive(false);
				if (scoreTextPool.Count < 5)
				{
					scoreTextPool.Enqueue(obj);
				}
				else
				{
					Object.Destroy(obj);
				}
			}
		}

		private GameObject CreateScoreTextInstance()
		{
			Canvas canvas = ((targetCanvas != null) ? targetCanvas : runtimeCanvas);
			if (canvas == null)
			{
				return null;
			}
			GameObject obj = new GameObject("ScoreText");
			obj.transform.SetParent(canvas.transform, false);
			RectTransform rect = obj.AddComponent<RectTransform>();
			rect.sizeDelta = new Vector2(300f, 80f);
			Vector2 vector2 = (rect.pivot = new Vector2(0.5f, 0.5f));
			Vector2 vector5 = (rect.anchorMin = (rect.anchorMax = vector2));
			rect.localScale = Vector3.one;
			rect.localPosition = Vector3.zero;
			obj.AddComponent<CanvasGroup>();
			TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
			text.alignment = TextAlignmentOptions.Center;
			text.overflowMode = TextOverflowModes.Overflow;
			text.raycastTarget = false;
			text.fontSize = fontSize;
			text.fontStyle = FontStyles.Bold;
			text.color = textColor;
			if (fontAsset != null)
			{
				text.font = fontAsset;
			}
			return obj;
		}

		public void ClearPool()
		{
			while (scoreTextPool.Count > 0)
			{
				GameObject obj = scoreTextPool.Dequeue();
				if (obj != null)
				{
					Object.Destroy(obj);
				}
			}
			if (runtimeCanvas != null)
			{
				Object.Destroy(runtimeCanvas.gameObject);
				runtimeCanvas = null;
			}
		}

		private void OnDestroy()
		{
			ClearPool();
		}
	}
}

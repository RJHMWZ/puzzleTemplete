using System;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Views;
using DG.Tweening;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class BlockClearFeedbackPlayer : FeedbackPlayer
	{
		[Header("动画设置")]
		[Tooltip("动画持续时间")]
		[SerializeField]
		private float duration = 0.3f;

		[Tooltip("旋转角度（正值为顺时针）")]
		[SerializeField]
		private float rotationAngle = 90f;

		[Tooltip("最终缩放（0=完全消失）")]
		[SerializeField]
		private float endScale = 0f;

		[Tooltip("旋转缓动类型")]
		[SerializeField]
		private Ease rotationEase = Ease.InQuad;

		[Tooltip("缩放缓动类型")]
		[SerializeField]
		private Ease scaleEase = Ease.InQuad;

		[Header("特效设置")]
		[Tooltip("副本的排序层级偏移")]
		[SerializeField]
		private int sortingOrderOffset = 10;

		private List<Tween> activeTweens = new List<Tween>();

		private List<GameObject> activeEffects = new List<GameObject>();

		private Sprite cachedSquareSprite;

		public override void Play(FeedbackContext context)
		{
			if (context != null)
			{
				GridView gridView = context.GridView;
				if (!(gridView == null))
				{
					BlockTypeData blockType = context.BlockType;
					Vector3 worldPos = gridView.transform.TransformPoint(gridView.GetCellWorldPosition(context.GridPosition));
					float cellSize = gridView.CellSize;
					CreateAndPlayEffect(worldPos, cellSize, blockType);
				}
			}
		}

		private void CreateAndPlayEffect(Vector3 position, float cellSize, BlockTypeData blockType)
		{
			GameObject effectObj = new GameObject("BlockClearEffect");
			effectObj.transform.SetParent(base.transform);
			effectObj.transform.position = position;
			float scale = cellSize * 0.9f;
			effectObj.transform.localScale = new Vector3(scale, scale, 1f);
			SpriteRenderer renderer = effectObj.AddComponent<SpriteRenderer>();
			if (blockType != null)
			{
				if (blockType.Sprite != null)
				{
					renderer.sprite = blockType.Sprite;
					renderer.color = Color.white;
				}
				else
				{
					renderer.sprite = GetSquareSprite();
					renderer.color = blockType.Color;
				}
			}
			else
			{
				renderer.sprite = GetSquareSprite();
				renderer.color = Color.white;
			}
			renderer.sortingOrder = Mathf.Max(500, sortingOrderOffset);
			activeEffects.Add(effectObj);
			PlayAnimation(effectObj.transform, renderer, delegate
			{
				activeEffects.Remove(effectObj);
				if (effectObj != null)
				{
					UnityEngine.Object.Destroy(effectObj);
				}
			});
		}

		private Sprite GetSquareSprite()
		{
			if (cachedSquareSprite == null)
			{
				cachedSquareSprite = SpriteUtils.GetSquareSprite();
			}
			return cachedSquareSprite;
		}

		private void PlayAnimation(Transform target, SpriteRenderer renderer, Action onComplete)
		{
			if (!(target == null))
			{
				Vector3 originalScale = target.localScale;
				Sequence seq = DOTween.Sequence();
				seq.Join(target.DORotate(new Vector3(0f, 0f, 0f - rotationAngle), duration, RotateMode.LocalAxisAdd).SetEase(rotationEase));
				seq.Join(target.DOScale(originalScale * endScale, duration).SetEase(scaleEase));
				if (renderer != null)
				{
					seq.Join(renderer.DOFade(0f, duration).SetEase(scaleEase));
				}
				seq.OnComplete(delegate
				{
					activeTweens.Remove(seq);
					onComplete?.Invoke();
				});
				activeTweens.Add(seq);
			}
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
			foreach (GameObject effect in activeEffects)
			{
				if (effect != null)
				{
					UnityEngine.Object.Destroy(effect);
				}
			}
			activeEffects.Clear();
		}

		private void OnDestroy()
		{
			StopAll();
		}
	}
}

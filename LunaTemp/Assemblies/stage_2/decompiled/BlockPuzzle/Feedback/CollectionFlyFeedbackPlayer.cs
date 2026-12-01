using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Views;
using DG.Tweening;
using MechanicPuzzle.Preview;
using UnityEngine;
using UnityEngine.UI;

namespace BlockPuzzle.Feedback
{
	public class CollectionFlyFeedbackPlayer : FeedbackPlayer
	{
		[Header("飞行图标设置")]
		[Tooltip("飞行图标的父容器")]
		[SerializeField]
		private Transform flyIconContainer;

		[Tooltip("飞行图标预制体（需要有 Image 或 SpriteRenderer）")]
		[SerializeField]
		private GameObject flyIconPrefab;

		[Tooltip("飞行图标大小（世界单位，默认图标使用）")]
		[SerializeField]
		private float iconSize = 0.5f;

		[Header("动画设置")]
		[Tooltip("飞行时间")]
		[SerializeField]
		private float flyDuration = 0.6f;

		[Tooltip("起始延迟（等待消除动画）")]
		[SerializeField]
		private float startDelay = 0.1f;

		[Tooltip("飞行曲线")]
		[SerializeField]
		private Ease flyEase = Ease.InOutQuad;

		[Tooltip("起始缩放")]
		[SerializeField]
		private float startScale = 0.5f;

		[Tooltip("结束缩放")]
		[SerializeField]
		private float endScale = 0.5f;

		[Header("原地缩放动画")]
		[Tooltip("原地缩放目标值")]
		[SerializeField]
		private float popScale = 1.4f;

		[Tooltip("原地缩放时间")]
		[SerializeField]
		private float popDuration = 0.2f;

		[Tooltip("原地缩放曲线")]
		[SerializeField]
		private Ease popEase = Ease.OutBack;

		[Header("序列动画")]
		[Tooltip("同一行/列内每个方块之间的延迟间隔")]
		[SerializeField]
		private float sequenceInterval = 0.05f;

		[Tooltip("不同行之间的延迟间隔")]
		[SerializeField]
		private float rowInterval = 0.15f;

		[Header("弧线设置")]
		[Tooltip("弧线偏移量（垂直于飞行方向的最大偏移）")]
		[SerializeField]
		private float arcOffset = 1.5f;

		[Tooltip("弧线偏移随机范围")]
		[SerializeField]
		private float arcOffsetRandomRange = 0.5f;

		[Header("音效")]
		[Tooltip("飞行音效")]
		[SerializeField]
		private AudioClip flySound;

		[Tooltip("到达音效")]
		[SerializeField]
		private AudioClip arriveSound;

		[Tooltip("音量")]
		[Range(0f, 1f)]
		[SerializeField]
		private float volume = 1f;

		private List<GameObject> activeInstances = new List<GameObject>();

		private List<Tween> activeTweens = new List<Tween>();

		private AudioSource audioSource;

		private void Awake()
		{
		}

		public override bool CanPlay(FeedbackContext context)
		{
			if (!base.CanPlay(context))
			{
				return false;
			}
			if (context.CollectionTargetPosition == Vector3.zero)
			{
				return false;
			}
			return true;
		}

		public override void Play(FeedbackContext context)
		{
			if (context != null)
			{
				Vector3 startPos = context.WorldPosition;
				Vector3 endPos = context.CollectionTargetPosition;
				string blockTypeId = context.BlockTypeId;
				float sequenceDelay = 0f;
				_ = context.GridPosition;
				if (true)
				{
					int x = context.GridPosition.x;
					int y = context.GridPosition.y;
					sequenceDelay = (float)x * sequenceInterval + (float)(-y) * rowInterval;
				}
				if (context.CollectionFlySpinePrefab != null)
				{
					CreateSpineFlyIcon(startPos, endPos, blockTypeId, sequenceDelay, context.CollectionFlySpinePrefab, context.CollectionFlyAnimation, context.CollectionLandAnimation, context.CollectionFlyStartBoneName, context.CollectionFlyWorldScale, context.CollectionFlyStartAnchorPosition);
				}
				else
				{
					CreateFlyIcon(startPos, endPos, context.BlockType, context.CollectionFlySprite, blockTypeId, sequenceDelay);
				}
			}
		}

		private void CreateSpineFlyIcon(Vector3 startPos, Vector3 endPos, string blockTypeId, float sequenceDelay, GameObject spinePrefab, string flyAnimation, string landAnimation, string flyStartBoneName, Vector3? flyWorldScale, Vector3? startAnchorPosition)
		{
			GameObject flyIcon = Object.Instantiate(spinePrefab);
			flyIcon.name = "SpineFlyIcon_" + blockTypeId;
			if (flyIconContainer != null)
			{
				flyIcon.transform.SetParent(flyIconContainer, true);
			}
			flyIcon.transform.position = startPos;
			flyIcon.transform.localScale = flyWorldScale ?? (Vector3.one * startScale);
			MechanicSpinePlayer player = flyIcon.GetComponent<MechanicSpinePlayer>();
			if (player == null)
			{
				player = flyIcon.AddComponent<MechanicSpinePlayer>();
			}
			player.SetSortingOrder(800);
			player.Play(flyAnimation, true);
			Vector3 anchorOffset = ResolveSpineFlyAnchorOffset(player, flyStartBoneName, flyAnimation);
			if (startAnchorPosition.HasValue)
			{
				startPos = startAnchorPosition.Value - anchorOffset;
				flyIcon.transform.position = startPos;
			}
			activeInstances.Add(flyIcon);
			PlaySound(flySound);
			Sequence seq = DOTween.Sequence();
			float totalDelay = startDelay + sequenceDelay;
			if (totalDelay > 0f)
			{
				seq.AppendInterval(totalDelay);
			}
			Vector3 anchorStartPos = startPos + anchorOffset;
			Vector3 direction = (endPos - anchorStartPos).normalized;
			Vector3 perpendicular = new Vector3(0f - direction.y, direction.x, 0f).normalized;
			float randomDirection = ((Random.value > 0.5f) ? 1f : (-1f));
			float randomOffset = arcOffset + Random.Range(0f - arcOffsetRandomRange, arcOffsetRandomRange);
			Vector3 midPoint = (anchorStartPos + endPos) * 0.5f;
			Vector3 controlPoint = midPoint + perpendicular * randomOffset * randomDirection;
			Vector3[] path = new Vector3[2]
			{
				controlPoint - anchorOffset,
				endPos - anchorOffset
			};
			seq.Append(flyIcon.transform.DOPath(path, flyDuration, PathType.CatmullRom).SetEase(flyEase));
			seq.OnComplete(delegate
			{
				if (!string.IsNullOrEmpty(landAnimation))
				{
					player.PlayOnce(landAnimation, delegate
					{
						OnFlyComplete(flyIcon, blockTypeId);
					});
				}
				else
				{
					OnFlyComplete(flyIcon, blockTypeId);
				}
			});
			activeTweens.Add(seq);
		}

		private Vector3 ResolveSpineFlyAnchorOffset(MechanicSpinePlayer player, string flyStartBoneName, string flyAnimation)
		{
			if (player == null)
			{
				return Vector3.zero;
			}
			if (player.TryGetBoneWorldPosition(flyStartBoneName, out var anchorWorldPosition))
			{
				return anchorWorldPosition - player.transform.position;
			}
			string[] fallbackBones = new string[6] { flyAnimation, "fly", "show_fly", "mianbao_tanchu", "ring", "jiezhi2" };
			return player.TryGetFirstExistingBoneWorldPosition(fallbackBones, out anchorWorldPosition) ? (anchorWorldPosition - player.transform.position) : Vector3.zero;
		}

		private void CreateFlyIcon(Vector3 startPos, Vector3 endPos, BlockTypeData blockType, Sprite flySprite, string blockTypeId, float sequenceDelay)
		{
			GameObject flyIcon;
			if (flyIconPrefab != null)
			{
				flyIcon = Object.Instantiate(flyIconPrefab);
			}
			else
			{
				flyIcon = CreateDefaultFlyIcon();
			}
			if (flyIconContainer != null)
			{
				flyIcon.transform.SetParent(flyIconContainer, true);
			}
			flyIcon.transform.position = startPos;
			flyIcon.transform.localScale = Vector3.one * startScale;
			SetupIconAppearance(flyIcon, blockType, flySprite);
			activeInstances.Add(flyIcon);
			PlaySound(flySound);
			Sequence seq = DOTween.Sequence();
			float totalDelay = startDelay + sequenceDelay;
			if (totalDelay > 0f)
			{
				seq.AppendInterval(totalDelay);
			}
			seq.Append(flyIcon.transform.DOScale(Vector3.one * popScale, popDuration).SetEase(popEase));
			Vector3 direction = (endPos - startPos).normalized;
			Vector3 perpendicular = new Vector3(0f - direction.y, direction.x, 0f).normalized;
			float randomDirection = ((Random.value > 0.5f) ? 1f : (-1f));
			float randomOffset = arcOffset + Random.Range(0f - arcOffsetRandomRange, arcOffsetRandomRange);
			Vector3 midPoint = (startPos + endPos) * 0.5f;
			Vector3 controlPoint = midPoint + perpendicular * randomOffset * randomDirection;
			Vector3[] path = new Vector3[2] { controlPoint, endPos };
			seq.Append(flyIcon.transform.DOPath(path, flyDuration, PathType.CatmullRom).SetEase(flyEase));
			seq.Join(flyIcon.transform.DOScale(Vector3.one * endScale, flyDuration).SetEase(flyEase));
			seq.OnComplete(delegate
			{
				OnFlyComplete(flyIcon, blockTypeId);
			});
			activeTweens.Add(seq);
		}

		private GameObject CreateDefaultFlyIcon()
		{
			GameObject iconObj = new GameObject("FlyIcon");
			SpriteRenderer sr = iconObj.AddComponent<SpriteRenderer>();
			sr.sortingOrder = 800;
			float scale = iconSize / 100f;
			iconObj.transform.localScale = new Vector3(scale, scale, 1f);
			return iconObj;
		}

		private void SetupIconAppearance(GameObject flyIcon, BlockTypeData blockType, Sprite flySprite)
		{
			Sprite sprite = ((flySprite != null) ? flySprite : blockType?.Sprite);
			if (sprite == null)
			{
				return;
			}
			Image image = flyIcon.GetComponentInChildren<Image>();
			if (image != null)
			{
				image.sprite = sprite;
				return;
			}
			SpriteRenderer sr = flyIcon.GetComponentInChildren<SpriteRenderer>();
			if (sr != null)
			{
				sr.sprite = sprite;
			}
		}

		private void OnFlyComplete(GameObject flyIcon, string blockTypeId)
		{
			PlaySound(arriveSound);
			CollectionGoalDisplay display = CollectionGoalDisplay.Instance;
			if (display != null)
			{
				display.PlayArriveAnimation(blockTypeId);
				if (display.DelayedUpdateMode && !string.IsNullOrEmpty(blockTypeId))
				{
					display.UpdateGoalProgress(blockTypeId);
				}
			}
			activeInstances.Remove(flyIcon);
			if (flyIcon != null)
			{
				Object.Destroy(flyIcon);
			}
		}

		private void TriggerTargetBounce()
		{
		}

		private void PlaySound(AudioClip clip)
		{
			if (!(clip == null))
			{
				SoundFeedbackPlayer.PlayOneShotThroughSharedWebPath(clip, volume);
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

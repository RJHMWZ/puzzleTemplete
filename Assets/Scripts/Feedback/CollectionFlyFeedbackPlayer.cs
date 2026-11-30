using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using BlockPuzzle.Views;
using MechanicPuzzle.Preview;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 收集飞行动画播放器
    /// 当收集目标方块被消除时，生成一个飞行图标飞向收集目标UI
    /// </summary>
    public class CollectionFlyFeedbackPlayer : FeedbackPlayer
    {
        [Header("飞行图标设置")]
        [Tooltip("飞行图标的父容器")]
        [SerializeField] private Transform flyIconContainer;
        
        [Tooltip("飞行图标预制体（需要有 Image 或 SpriteRenderer）")]
        [SerializeField] private GameObject flyIconPrefab;

        [Tooltip("飞行图标大小（世界单位，默认图标使用）")]
        [SerializeField] private float iconSize = 0.5f;
        
        [Header("动画设置")]
        [Tooltip("飞行时间")]
        [SerializeField] private float flyDuration = 0.6f;
        
        [Tooltip("起始延迟（等待消除动画）")]
        [SerializeField] private float startDelay = 0.1f;
        
        [Tooltip("飞行曲线")]
        [SerializeField] private Ease flyEase = Ease.InOutQuad;
        
        [Tooltip("起始缩放")]
        [SerializeField] private float startScale = 0.5f;
        
        [Tooltip("结束缩放")]
        [SerializeField] private float endScale = 0.5f;
        
        [Header("原地缩放动画")]
        [Tooltip("原地缩放目标值")]
        [SerializeField] private float popScale = 1.4f;
        
        [Tooltip("原地缩放时间")]
        [SerializeField] private float popDuration = 0.2f;
        
        [Tooltip("原地缩放曲线")]
        [SerializeField] private Ease popEase = Ease.OutBack;
        
        [Header("序列动画")]
        [Tooltip("同一行/列内每个方块之间的延迟间隔")]
        [SerializeField] private float sequenceInterval = 0.05f;
        
        [Tooltip("不同行之间的延迟间隔")]
        [SerializeField] private float rowInterval = 0.15f;
        
        [Header("弧线设置")]
        [Tooltip("弧线偏移量（垂直于飞行方向的最大偏移）")]
        [SerializeField] private float arcOffset = 1.5f;
        
        [Tooltip("弧线偏移随机范围")]
        [SerializeField] private float arcOffsetRandomRange = 0.5f;
        
        [Header("音效")]
        [Tooltip("飞行音效")]
        [SerializeField] private AudioClip flySound;
        
        [Tooltip("到达音效")]
        [SerializeField] private AudioClip arriveSound;
        
        [Tooltip("音量")]
        [Range(0f, 1f)]
        [SerializeField] private float volume = 1f;
        
        // 活动的飞行实例
        private List<GameObject> activeInstances = new List<GameObject>();
        private List<Tween> activeTweens = new List<Tween>();
        private AudioSource audioSource;
        
        private void Awake()
        {
#if !UNITY_LUNA
            // 创建音频源
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
#endif
        }
        
        public override bool CanPlay(FeedbackContext context)
        {
            if (!base.CanPlay(context)) return false;
            
            // 必须有目标位置
            if (context.CollectionTargetPosition == Vector3.zero) return false;
            
            return true;
        }
        
        public override void Play(FeedbackContext context)
        {
            if (context == null) return;
            
            Vector3 startPos = context.WorldPosition;
            Vector3 endPos = context.CollectionTargetPosition;
            string blockTypeId = context.BlockTypeId;
            
            // 根据网格位置计算序列延迟（从左到右，从上到下）
            float sequenceDelay = 0f;
            if (context.GridPosition != null)
            {
                int x = context.GridPosition.x;
                int y = context.GridPosition.y;
                // x 控制同行内的顺序，y 控制行间延迟
                // y 取反是因为 Unity 中 y 向上为正，我们要从上到下
                sequenceDelay = x * sequenceInterval + (-y) * rowInterval;
            }
            
            // 创建飞行图标
            if (context.CollectionFlySpinePrefab != null)
            {
                CreateSpineFlyIcon(
                    startPos,
                    endPos,
                    blockTypeId,
                    sequenceDelay,
                    context.CollectionFlySpinePrefab,
                    context.CollectionFlyAnimation,
                    context.CollectionLandAnimation,
                    context.CollectionFlyStartBoneName,
                    context.CollectionFlyWorldScale,
                    context.CollectionFlyStartAnchorPosition);
                return;
            }

            CreateFlyIcon(startPos, endPos, context.BlockType, context.CollectionFlySprite, blockTypeId, sequenceDelay);
        }

        private void CreateSpineFlyIcon(
            Vector3 startPos,
            Vector3 endPos,
            string blockTypeId,
            float sequenceDelay,
            GameObject spinePrefab,
            string flyAnimation,
            string landAnimation,
            string flyStartBoneName,
            Vector3? flyWorldScale,
            Vector3? startAnchorPosition)
        {
            GameObject flyIcon = Instantiate(spinePrefab);
            flyIcon.name = $"SpineFlyIcon_{blockTypeId}";
            if (flyIconContainer != null)
            {
                flyIcon.transform.SetParent(flyIconContainer, true);
            }

            flyIcon.transform.position = startPos;
            flyIcon.transform.localScale = flyWorldScale ?? Vector3.one * startScale;

            var player = flyIcon.GetComponent<MechanicSpinePlayer>();
            if (player == null)
            {
                player = flyIcon.AddComponent<MechanicSpinePlayer>();
            }

            player.SetSortingOrder(GameplaySortingOrders.Fly);
            player.Play(flyAnimation, true);
            Vector3 anchorOffset = ResolveSpineFlyAnchorOffset(player, flyStartBoneName, flyAnimation);
            if (startAnchorPosition.HasValue)
            {
                startPos = startAnchorPosition.Value - anchorOffset;
                flyIcon.transform.position = startPos;
            }

            activeInstances.Add(flyIcon);
            PlaySound(flySound);

            var seq = DOTween.Sequence();
            float totalDelay = startDelay + sequenceDelay;
            if (totalDelay > 0)
            {
                seq.AppendInterval(totalDelay);
            }

            Vector3 anchorStartPos = startPos + anchorOffset;
            Vector3 direction = (endPos - anchorStartPos).normalized;
            Vector3 perpendicular = new Vector3(-direction.y, direction.x, 0).normalized;
            float randomDirection = Random.value > 0.5f ? 1f : -1f;
            float randomOffset = arcOffset + Random.Range(-arcOffsetRandomRange, arcOffsetRandomRange);
            Vector3 midPoint = (anchorStartPos + endPos) * 0.5f;
            Vector3 controlPoint = midPoint + perpendicular * randomOffset * randomDirection;
            Vector3[] path = new Vector3[] { controlPoint - anchorOffset, endPos - anchorOffset };

            seq.Append(flyIcon.transform.DOPath(path, flyDuration, PathType.CatmullRom).SetEase(flyEase));
            seq.OnComplete(() =>
            {
                if (!string.IsNullOrEmpty(landAnimation))
                {
                    player.PlayOnce(landAnimation, () => OnFlyComplete(flyIcon, blockTypeId));
                    return;
                }

                OnFlyComplete(flyIcon, blockTypeId);
            });

            activeTweens.Add(seq);
        }

        private Vector3 ResolveSpineFlyAnchorOffset(MechanicSpinePlayer player, string flyStartBoneName, string flyAnimation)
        {
            if (player == null)
            {
                return Vector3.zero;
            }

            if (player.TryGetBoneWorldPosition(flyStartBoneName, out Vector3 anchorWorldPosition))
            {
                return anchorWorldPosition - player.transform.position;
            }

            string[] fallbackBones =
            {
                flyAnimation,
                "fly",
                "show_fly",
                "mianbao_tanchu",
                "ring",
                "jiezhi2"
            };

            return player.TryGetFirstExistingBoneWorldPosition(fallbackBones, out anchorWorldPosition)
                ? anchorWorldPosition - player.transform.position
                : Vector3.zero;
        }
        
        private void CreateFlyIcon(Vector3 startPos, Vector3 endPos, Configs.BlockTypeData blockType, Sprite flySprite, string blockTypeId, float sequenceDelay)
        {
            GameObject flyIcon;
            
            if (flyIconPrefab != null)
            {
                flyIcon = Instantiate(flyIconPrefab);
            }
            else
            {
                // 创建默认的飞行图标
                flyIcon = CreateDefaultFlyIcon();
            }
            
            // 设置父容器
            if (flyIconContainer != null)
            {
                flyIcon.transform.SetParent(flyIconContainer, true);
            }
            
            flyIcon.transform.position = startPos;
            flyIcon.transform.localScale = Vector3.one * startScale;
            
            // 设置图标外观
            SetupIconAppearance(flyIcon, blockType, flySprite);
            
            activeInstances.Add(flyIcon);
            
            // 播放飞行音效
            PlaySound(flySound);
            
            // 创建动画序列
            var seq = DOTween.Sequence();
            
            // 序列延迟（基于网格位置）
            float totalDelay = startDelay + sequenceDelay;
            if (totalDelay > 0)
            {
                seq.AppendInterval(totalDelay);
            }
            
            // 阶段1：原地缩放（先放大再准备飞行）
            seq.Append(flyIcon.transform.DOScale(Vector3.one * popScale, popDuration).SetEase(popEase));
            
            // 阶段2：弧线飞向目标
            Vector3 direction = (endPos - startPos).normalized;
            
            // 计算垂直于飞行方向的偏移向量
            Vector3 perpendicular = new Vector3(-direction.y, direction.x, 0).normalized;
            
            // 随机选择左或右方向
            float randomDirection = Random.value > 0.5f ? 1f : -1f;
            float randomOffset = arcOffset + Random.Range(-arcOffsetRandomRange, arcOffsetRandomRange);
            
            // 计算控制点（弧线中点偏移）
            Vector3 midPoint = (startPos + endPos) * 0.5f;
            Vector3 controlPoint = midPoint + perpendicular * randomOffset * randomDirection;
            
            // 使用 DOPath 创建贝塞尔曲线路径
            Vector3[] path = new Vector3[] { controlPoint, endPos };
            seq.Append(flyIcon.transform.DOPath(path, flyDuration, PathType.CatmullRom).SetEase(flyEase));
            seq.Join(flyIcon.transform.DOScale(Vector3.one * endScale, flyDuration).SetEase(flyEase));
            
            // 到达效果
            seq.OnComplete(() => OnFlyComplete(flyIcon, blockTypeId));
            
            activeTweens.Add(seq);
        }
        
        private GameObject CreateDefaultFlyIcon()
        {
            // 创建一个简单的 SpriteRenderer 作为飞行图标
            GameObject iconObj = new GameObject("FlyIcon");
            
            SpriteRenderer sr = iconObj.AddComponent<SpriteRenderer>();
            sr.sortingOrder = GameplaySortingOrders.Fly;
            
            // 设置大小（通过缩放控制）
            float scale = iconSize / 100f;  // 转换为世界单位
            iconObj.transform.localScale = new Vector3(scale, scale, 1f);
            
            return iconObj;
        }
        
        private void SetupIconAppearance(GameObject flyIcon, Configs.BlockTypeData blockType, Sprite flySprite)
        {
            Sprite sprite = flySprite != null ? flySprite : blockType?.Sprite;
            if (sprite == null) return;
            
            // 尝试设置 Image
            Image image = flyIcon.GetComponentInChildren<Image>();
            if (image != null)
            {
                image.sprite = sprite;
                // 不修改颜色，保持原始颜色
                return;
            }
            
            // 尝试设置 SpriteRenderer
            SpriteRenderer sr = flyIcon.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                sr.sprite = sprite;
                // 不修改颜色，保持原始颜色
            }
        }
        
        private void OnFlyComplete(GameObject flyIcon, string blockTypeId)
        {
            // 播放到达音效
            PlaySound(arriveSound);
            
            // 播放目标图标的到达动画
            var display = CollectionGoalDisplay.Instance;
            if (display != null)
            {
                display.PlayArriveAnimation(blockTypeId);
                
                // 延迟更新模式下更新数字
                if (display.DelayedUpdateMode && !string.IsNullOrEmpty(blockTypeId))
                {
                    display.UpdateGoalProgress(blockTypeId);
                }
            }
            
            // 销毁飞行图标
            activeInstances.Remove(flyIcon);
            if (flyIcon != null)
            {
                Destroy(flyIcon);
            }
        }
        
        private void TriggerTargetBounce()
        {
            // 已移至 OnFlyComplete 中直接调用 PlayArriveAnimation
        }
        
        private void PlaySound(AudioClip clip)
        {
            if (clip == null) return;
#if UNITY_LUNA
            SoundFeedbackPlayer.PlayOneShotThroughSharedWebPath(clip, volume);
#else
            if (audioSource == null) return;
            audioSource.PlayOneShot(clip, volume);
#endif
        }
        
        public void StopAll()
        {
            foreach (var tween in activeTweens)
            {
                if (tween?.IsActive() == true) tween.Kill();
            }
            activeTweens.Clear();
            
            foreach (var instance in activeInstances)
            {
                if (instance != null) Destroy(instance);
            }
            activeInstances.Clear();
        }
        
        private void OnDestroy()
        {
            StopAll();
        }
    }
}

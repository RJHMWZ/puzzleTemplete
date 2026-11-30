using UnityEngine;
using System.Collections.Generic;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// Combo连击反馈播放器
    /// 负责根据连击数动态生成并显示对应的Sprite图案、数字及特效
    /// </summary>
    public class ComboFeedbackPlayer : FeedbackPlayer
    {
        [Header("配置")]
        [SerializeField] private Configs.ComboConfig comboConfig;
        
        [Header("对象池配置")]
        [SerializeField] private int initialPoolSize = 3;

        private class ComboInstance
        {
            public GameObject Root;
            public SpriteRenderer BaseRenderer;
            public List<SpriteRenderer> NumberRenderers; // 改为支持多位数的列表
            public GameObject CurrentLight;
            public float Timer;
            public bool IsActive;
        }

        private List<ComboInstance> pool = new List<ComboInstance>();

        // 全局常驻的光效状态
        private GameObject persistentIdleEffect;
        private GameObject currentTriggerEffect;
        private float triggerTimer;
        private Configs.ComboLightEffect currentLightConfig;

        // 缓存 EventBus 引用，避免在 OnDestroy 时因 SceneInitializer 被提前销毁而导致无法取消订阅
        private IEventBus cachedEventBus;

        private void Start()
        {
            if (comboConfig != null)
            {
                for (int i = 0; i < initialPoolSize; i++)
                {
                    pool.Add(CreateNewInstance());
                }
            }
            
            // 注册 Combo 变更事件以监听连击重置或状态改变
            cachedEventBus = BlockPuzzle.Systems.SceneInitializer.Instance?.EventBus;
            if (cachedEventBus != null)
            {
                cachedEventBus.Subscribe<ComboChangedEvent>(OnComboChanged);
            }
        }

        private ComboInstance CreateNewInstance()
        {
            GameObject root = new GameObject("ComboEffect");
            root.transform.SetParent(transform);
            root.SetActive(false);

            SpriteRenderer baseRenderer = null;
            if (comboConfig.BaseComboPrefab != null)
            {
                GameObject baseObj = Instantiate(comboConfig.BaseComboPrefab, root.transform);
                baseRenderer = baseObj.GetComponent<SpriteRenderer>();
                baseObj.transform.localPosition = comboConfig.BaseComboElement.Offset;
                baseObj.transform.localScale = comboConfig.BaseComboElement.Scale;
            }

            List<SpriteRenderer> numRenderers = new List<SpriteRenderer>();
            // 默认创建2个数字渲染器（支持到99），初始时隐藏
            if (comboConfig.NumberPrefab != null)
            {
                for (int i = 0; i < 2; i++)
                {
                    GameObject numObj = Instantiate(comboConfig.NumberPrefab, root.transform);
                    var sr = numObj.GetComponent<SpriteRenderer>();
                    sr.enabled = false; // 初始隐藏
                    numRenderers.Add(sr);
                }
            }

            return new ComboInstance
            {
                Root = root,
                BaseRenderer = baseRenderer,
                NumberRenderers = numRenderers,
                CurrentLight = null, // 已废弃，留空即可，后续可清理
                IsActive = false
            };
        }

        private ComboInstance GetInstance()
        {
            foreach (var inst in pool)
            {
                if (!inst.IsActive) return inst;
            }
            var newInst = CreateNewInstance();
            pool.Add(newInst);
            return newInst;
        }

        public override bool CanPlay(FeedbackContext context)
        {
            return context.EventType == GameEventType.Combo && comboConfig != null;
        }
        
        public override void Play(FeedbackContext context)
        {
            Debug.Log($"[ComboSystem] ComboFeedbackPlayer.Play() 触发视觉效果! 连击数: {context.ComboCount}, 世界坐标: {context.WorldPosition}");

            var inst = GetInstance();
            inst.IsActive = true;
            inst.Timer = comboConfig.DisplayDuration; // 使用配置的显示持续时间
            
            // 设置位置
            inst.Root.transform.position = context.WorldPosition;
            inst.Root.SetActive(true);

            // 设置数字
            if (inst.NumberRenderers != null && inst.NumberRenderers.Count > 0)
            {
                // 将连击数转换为字符串，处理多位数
                string comboStr = context.ComboCount.ToString();
                
                // 如果位数超过了池子里缓存的渲染器数量，动态增加
                while (inst.NumberRenderers.Count < comboStr.Length)
                {
                    if (comboConfig.NumberPrefab == null)
                    {
                        Debug.LogWarning("[ComboSystem] NumberPrefab is null, cannot create more number renderers.");
                        break;
                    }
                    GameObject numObj = Instantiate(comboConfig.NumberPrefab, inst.Root.transform);
                    var sr = numObj.GetComponent<SpriteRenderer>();
                    inst.NumberRenderers.Add(sr);
                }
                
                // 隐藏所有不需要的渲染器
                for (int i = comboStr.Length; i < inst.NumberRenderers.Count; i++)
                {
                    inst.NumberRenderers[i].enabled = false;
                }
                
                // 多位数字的排版参数：字间距，可根据实际美术资源调整
                float digitSpacing = 0.9f; 
                // 计算总宽度，以便居中对齐
                float totalWidth = (comboStr.Length - 1) * digitSpacing;
                float startX = -totalWidth / 2f;
                
                for (int i = 0; i < comboStr.Length; i++)
                {
                    int digit = int.Parse(comboStr[i].ToString());
                    Sprite numSprite = comboConfig.GetNumberSprite(digit);
                    
                    var renderer = inst.NumberRenderers[i];
                    if (numSprite != null)
                    {
                        renderer.sprite = numSprite;
                        renderer.enabled = true;
                        
                        // 设置位置（基础 Offset + 偏移）和缩放
                        Vector2 baseOffset = comboConfig.NumberElement.Offset;
                        Vector3 baseScale = comboConfig.NumberElement.Scale;
                        
                        // 强制缩放兜底
                        if (baseScale == Vector3.zero) baseScale = Vector3.one;
                        
                        renderer.transform.localPosition = new Vector3(baseOffset.x + startX + (i * digitSpacing), baseOffset.y, 0f);
                        renderer.transform.localScale = baseScale;
                    }
                    else
                    {
                        renderer.enabled = false;
                    }
                }
            }

            // 更新常驻光效状态
            UpdatePersistentLightEffect(context.ComboCount);

            // 触发 Trigger 特效
            var targetLightConfig = comboConfig.GetLightEffectForCombo(context.ComboCount);
            if (targetLightConfig != null && targetLightConfig.TriggerPrefab != null)
            {
                if (currentTriggerEffect != null)
                {
                    Destroy(currentTriggerEffect);
                }

                currentTriggerEffect = Instantiate(targetLightConfig.TriggerPrefab, this.transform);
                
                Vector3 topCenterWorldPos = Vector3.zero;
                if (Camera.main != null)
                {
                    topCenterWorldPos = Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 0.85f, 0f));
                    topCenterWorldPos.z = -5f; 
                }
                
                currentTriggerEffect.transform.position = topCenterWorldPos + (Vector3)targetLightConfig.Offset;
                Vector3 finalScale = targetLightConfig.Scale == Vector3.zero ? Vector3.one : targetLightConfig.Scale;
                currentTriggerEffect.transform.localScale = finalScale;
                
                SpriteRenderer[] renderers = currentTriggerEffect.GetComponentsInChildren<SpriteRenderer>(true);
                foreach (var renderer in renderers)
                {
                    renderer.sortingLayerName = "UI";
                    renderer.sortingOrder = 0;
                }

                var animPlayer = currentTriggerEffect.GetComponent<BlockPuzzle.Views.AnimatorEffectPlayer>();
                if (animPlayer != null)
                {
                    animPlayer.Play();
                }

                triggerTimer = comboConfig.DisplayDuration;

                if (persistentIdleEffect != null)
                {
                    persistentIdleEffect.SetActive(false);
                }
            }
        }

        public void OnComboChanged(ComboChangedEvent evt)
        {
            // 当触发 ResetCombo() 时，ComboCount 会被置为 0
            UpdatePersistentLightEffect(evt.ComboCount);
        }

        private void ClearLightEffects()
        {
            if (persistentIdleEffect != null)
            {
                Destroy(persistentIdleEffect);
                persistentIdleEffect = null;
            }
            if (currentTriggerEffect != null)
            {
                Destroy(currentTriggerEffect);
                currentTriggerEffect = null;
            }
            triggerTimer = 0;
        }

        private void UpdatePersistentLightEffect(int comboCount)
        {
            if (comboConfig == null) return;

            if (comboCount == 0)
            {
                ClearLightEffects();
                currentLightConfig = null;
                return;
            }

            // 获取当前连击数应该对应的光效配置
            var targetLightConfig = comboConfig.GetLightEffectForCombo(comboCount);

            // 如果配置相同（包括同为 null），则不进行任何操作，让光效继续常驻播放
            if (targetLightConfig == currentLightConfig) return;

            // 如果配置发生变化，清理旧的光效
            ClearLightEffects();

            currentLightConfig = targetLightConfig;

            // 如果有新的光效配置，则实例化新的常驻光效
            if (currentLightConfig != null && currentLightConfig.IdlePrefab != null)
            {
                persistentIdleEffect = Instantiate(currentLightConfig.IdlePrefab, this.transform);
                
                // 计算屏幕正上方的世界坐标
                Vector3 topCenterWorldPos = Vector3.zero;
                if (Camera.main != null)
                {
                    // Viewport: X=0.5(中心), Y=0.85(上方偏下一点点，避免被刘海屏挡住)
                    topCenterWorldPos = Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 0.85f, 0f));
                    // 确保 Z 轴在摄像机前面！通常设置为 0 即可（如果相机在 Z=-10）
                    // 但为了保证绝对渲染在所有方块之上，也可以将其 Z 设为更靠近相机的值，比如 -5
                    topCenterWorldPos.z = -5f; 
                }
                
                persistentIdleEffect.transform.position = topCenterWorldPos + (Vector3)currentLightConfig.Offset;
                // 如果配置中的Scale为0（可能是没有在Inspector里配），强制给个1
                Vector3 finalScale = currentLightConfig.Scale == Vector3.zero ? Vector3.one : currentLightConfig.Scale;
                persistentIdleEffect.transform.localScale = finalScale;
                
                // 强制调整渲染层级，确保显示在最前
                SpriteRenderer[] renderers = persistentIdleEffect.GetComponentsInChildren<SpriteRenderer>(true);
                foreach (var renderer in renderers)
                {
                    renderer.sortingLayerName = "UI"; // 假设项目有UI层，或者设置为一个很高的 Order
                    renderer.sortingOrder = 0;
                }

                // 如果预制体上挂载了 AnimatorEffectPlayer，手动触发它的播放
                var animPlayer = persistentIdleEffect.GetComponent<BlockPuzzle.Views.AnimatorEffectPlayer>();
                if (animPlayer != null)
                {
                    // 这里不传回调，因为我们要它常驻，如果动画本身是循环的它就会一直播放
                    animPlayer.Play();
                }

                if (triggerTimer > 0)
                {
                    persistentIdleEffect.SetActive(false);
                }
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            foreach (var inst in pool)
            {
                if (inst.IsActive)
                {
                    inst.Timer -= dt;
                    if (inst.Timer <= 0)
                    {
                        inst.IsActive = false;
                        inst.Root.SetActive(false);
                    }
                }
            }
            
            // 更新 Trigger 特效的计时器
            if (triggerTimer > 0)
            {
                triggerTimer -= dt;
                if (triggerTimer <= 0)
                {
                    if (currentTriggerEffect != null)
                    {
                        Destroy(currentTriggerEffect);
                        currentTriggerEffect = null;
                    }
                    if (persistentIdleEffect != null)
                    {
                        persistentIdleEffect.SetActive(true);
                    }
                }
            }
        }
        
        public void ClearPool()
        {
            foreach (var inst in pool)
            {
                if (inst.Root != null)
                {
                    Destroy(inst.Root);
                }
            }
            pool.Clear();
            
            ClearLightEffects();
            currentLightConfig = null;
        }
        
        private void OnDestroy()
        {
            ClearPool();
            
            if (cachedEventBus != null)
            {
                cachedEventBus.Unsubscribe<ComboChangedEvent>(OnComboChanged);
                cachedEventBus = null;
            }
        }
    }
}

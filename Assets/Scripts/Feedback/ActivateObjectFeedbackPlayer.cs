using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 激活物体配置项
    /// </summary>
    [Serializable]
    public class ActivateObjectConfig
    {
        [Tooltip("触发此配置的事件类型")]
        public GameEventType eventType;
        
        [Tooltip("目标物体")]
        public GameObject targetObject;
        
        [Tooltip("激活行为：Activate=激活, Deactivate=关闭, Toggle=切换")]
        public ActivateAction action = ActivateAction.Activate;
        
        [Tooltip("激活行为延迟时间（秒）")]
        public float actionDelay = 0f;
        
        [Tooltip("激活后是否自动延迟恢复")]
        public bool autoRevert = false;
        
        [Tooltip("自动恢复的延迟时间（秒）")]
        public float revertDelay = 2f;
    }
    
    /// <summary>
    /// 激活行为枚举
    /// </summary>
    public enum ActivateAction
    {
        Activate,   // 激活
        Deactivate, // 关闭
        Toggle      // 切换
    }
    
    /// <summary>
    /// 激活物体反馈播放器
    /// 当接收到指定事件后，自动将对应物体设为 Active 或 Inactive
    /// 支持配置多个事件-物体映射
    /// </summary>
    public class ActivateObjectFeedbackPlayer : MonoBehaviour
    {
        [Header("事件配置列表")]
        [Tooltip("配置不同事件触发时激活/关闭的物体")]
        [SerializeField] private List<ActivateObjectConfig> configs = new List<ActivateObjectConfig>();
        
        // 按事件类型索引的配置（优化查找效率）
        private Dictionary<GameEventType, List<ActivateObjectConfig>> configsByEvent;
        
        // 自动恢复的协程追踪（使用 InstanceID 作为稳定键）
        private Dictionary<int, Coroutine> revertCoroutines = new Dictionary<int, Coroutine>();
        
        // 延迟激活的协程追踪
        private List<Coroutine> actionDelayCoroutines = new List<Coroutine>();
        
        private void Awake()
        {
            BuildIndex();
        }
        
        private void OnEnable()
        {
            FeedbackDispatcher.Register(this);
        }
        
        private void OnDisable()
        {
            FeedbackDispatcher.Unregister(this);
            CancelAllDelayedActions();
            CancelAllReverts();
        }
        
        /// <summary>
        /// 构建事件类型索引
        /// </summary>
        private void BuildIndex()
        {
            configsByEvent = new Dictionary<GameEventType, List<ActivateObjectConfig>>();
            
            foreach (var config in configs)
            {
                if (config == null || config.targetObject == null) continue;
                
                if (!configsByEvent.ContainsKey(config.eventType))
                {
                    configsByEvent[config.eventType] = new List<ActivateObjectConfig>();
                }
                configsByEvent[config.eventType].Add(config);
            }
        }
        
        /// <summary>
        /// 获取所有监听的事件类型
        /// </summary>
        public IEnumerable<GameEventType> GetListenedEventTypes()
        {
            if (configsByEvent == null) BuildIndex();
            return configsByEvent.Keys;
        }
        
        /// <summary>
        /// 检查是否可以处理该事件
        /// </summary>
        public bool CanPlay(FeedbackContext context)
        {
            if (context == null) return false;
            if (configsByEvent == null) BuildIndex();
            return configsByEvent.ContainsKey(context.EventType);
        }
        
        /// <summary>
        /// 处理事件
        /// </summary>
        public void Play(FeedbackContext context)
        {
            if (context == null) return;
            if (configsByEvent == null) BuildIndex();
            
            if (!configsByEvent.TryGetValue(context.EventType, out var matchedConfigs)) return;
            
            foreach (var config in matchedConfigs)
            {
                if (config.targetObject == null) continue;
                
                if (config.actionDelay > 0)
                {
                    var coroutine = StartCoroutine(ApplyActionDelayed(config));
                    actionDelayCoroutines.Add(coroutine);
                }
                else
                {
                    ApplyAction(config);
                }
            }
        }
        
        /// <summary>
        /// 延迟应用激活行为
        /// </summary>
        private System.Collections.IEnumerator ApplyActionDelayed(ActivateObjectConfig config)
        {
            yield return new WaitForSeconds(config.actionDelay);
            
            if (config.targetObject != null)
            {
                ApplyAction(config);
            }
        }
        
        /// <summary>
        /// 取消所有延迟激活协程
        /// </summary>
        private void CancelAllDelayedActions()
        {
            foreach (var coroutine in actionDelayCoroutines)
            {
                if (coroutine != null)
                {
                    StopCoroutine(coroutine);
                }
            }
            actionDelayCoroutines.Clear();
        }
        
        /// <summary>
        /// 应用激活行为
        /// </summary>
        private void ApplyAction(ActivateObjectConfig config)
        {
            var target = config.targetObject;
            int targetKey = target.GetInstanceID();
            bool previousState = target.activeSelf;
            
            switch (config.action)
            {
                case ActivateAction.Activate:
                    target.SetActive(true);
                    break;
                case ActivateAction.Deactivate:
                    target.SetActive(false);
                    break;
                case ActivateAction.Toggle:
                    target.SetActive(!target.activeSelf);
                    break;
            }
            
            // 处理自动恢复
            if (config.autoRevert && config.revertDelay > 0)
            {
                // 取消之前的恢复协程
                if (revertCoroutines.TryGetValue(targetKey, out var existingCoroutine))
                {
                    if (existingCoroutine != null)
                    {
                        StopCoroutine(existingCoroutine);
                    }
                }
                
                // 启动新的恢复协程
                var coroutine = StartCoroutine(RevertAfterDelay(target, targetKey, previousState, config.revertDelay));
                revertCoroutines[targetKey] = coroutine;
            }
        }
        
        /// <summary>
        /// 延迟恢复状态
        /// </summary>
        private System.Collections.IEnumerator RevertAfterDelay(GameObject target, int targetKey, bool previousState, float delay)
        {
            yield return new WaitForSeconds(delay);
            
            if (target != null)
            {
                target.SetActive(previousState);
            }
            
            revertCoroutines.Remove(targetKey);
        }
        
        /// <summary>
        /// 取消所有恢复协程
        /// </summary>
        private void CancelAllReverts()
        {
            foreach (var coroutine in revertCoroutines.Values)
            {
                if (coroutine != null)
                {
                    StopCoroutine(coroutine);
                }
            }
            revertCoroutines.Clear();
        }
        
        /// <summary>
        /// 运行时添加配置
        /// </summary>
        public void AddConfig(ActivateObjectConfig config)
        {
            if (config == null) return;
            
            configs.Add(config);
            
            if (configsByEvent != null && config.targetObject != null)
            {
                if (!configsByEvent.ContainsKey(config.eventType))
                {
                    configsByEvent[config.eventType] = new List<ActivateObjectConfig>();
                }
                configsByEvent[config.eventType].Add(config);
            }
        }
        
        /// <summary>
        /// 运行时移除配置
        /// </summary>
        public void RemoveConfig(ActivateObjectConfig config)
        {
            if (config == null) return;
            
            configs.Remove(config);
            
            if (configsByEvent != null && configsByEvent.TryGetValue(config.eventType, out var list))
            {
                list.Remove(config);
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 反馈播放器抽象基类 - 所有具体特效播放器的基类
    /// </summary>
    public abstract class FeedbackPlayer : MonoBehaviour
    {
        [Header("触发设置")]
        [Tooltip("触发此反馈的事件类型")]
        [SerializeField] protected GameEventType triggerEvent;
        
        [Tooltip("播放延迟（秒）")]
        [SerializeField] protected float delay = 0f;
        
        /// <summary>
        /// 触发事件类型
        /// </summary>
        public GameEventType TriggerEvent => triggerEvent;
        
        /// <summary>
        /// 播放延迟
        /// </summary>
        public float Delay => delay;
        
        /// <summary>
        /// 检查是否可以播放
        /// </summary>
        public virtual bool CanPlay(FeedbackContext context)
        {
            if (context == null) return false;
            if (context.EventType != triggerEvent) return false;
            
            return true;
        }
        
        /// <summary>
        /// 播放反馈效果
        /// </summary>
        public abstract void Play(FeedbackContext context);
        
        protected virtual void OnEnable()
        {
            FeedbackDispatcher.Register(this);
        }
        
        protected virtual void OnDisable()
        {
            FeedbackDispatcher.Unregister(this);
        }
    }
}

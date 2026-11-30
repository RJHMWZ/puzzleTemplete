using System;
using System.Collections;
using UnityEngine;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// 基于 Unity Animator 的特效播放器
    /// 封装 Animator 播放逻辑，支持播放完成回调和自动回收
    /// </summary>
    public class AnimatorEffectPlayer : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private string playTriggerName = "Play";
        [SerializeField] private string playStateName = "Play";
        
        private Action onComplete;
        private bool isPlaying;
        private Coroutine checkCompleteCoroutine;
        
        private void Awake()
        {
            if (animator == null)
                animator = GetComponent<Animator>();
        }
        
        /// <summary>
        /// 播放动画
        /// </summary>
        /// <param name="onComplete">播放完成回调（用于回收到对象池）</param>
        public void Play(Action onComplete = null)
        {
            this.onComplete = onComplete;
            isPlaying = true;
            
            if (animator == null)
            {
                Debug.LogWarning("AnimatorEffectPlayer: Animator is null, cannot play animation");
                CompleteAnimation();
                return;
            }
            
            // 重置 Animator 状态
            animator.Rebind();
            animator.Update(0f);
            
            // 直接播放指定状态（立即生效，不需要等待下一帧）
            animator.Play(playStateName, 0, 0f);
            
            // 立即更新一次，确保动画开始播放
            animator.Update(0f);
            
            // 启动完成检测协程（备用方案，如果没有使用 AnimationEvent）
            if (checkCompleteCoroutine != null)
                StopCoroutine(checkCompleteCoroutine);
            checkCompleteCoroutine = StartCoroutine(CheckAnimationComplete());
        }

        /// <summary>
        /// 停止动画
        /// </summary>
        public void Stop()
        {
            isPlaying = false;
            if (checkCompleteCoroutine != null)
            {
                StopCoroutine(checkCompleteCoroutine);
                checkCompleteCoroutine = null;
            }
            
            if (animator != null)
            {
                animator.Rebind();
            }
            
            onComplete = null;
        }
        
        /// <summary>
        /// 动画事件回调（在动画最后一帧调用）
        /// 需要在 Animation Clip 中添加 AnimationEvent 调用此方法
        /// </summary>
        public void OnAnimationComplete()
        {
            if (!isPlaying) return;
            
            CompleteAnimation();
        }
        
        /// <summary>
        /// 完成动画并触发回调
        /// </summary>
        private void CompleteAnimation()
        {
            isPlaying = false;
            if (checkCompleteCoroutine != null)
            {
                StopCoroutine(checkCompleteCoroutine);
                checkCompleteCoroutine = null;
            }
            
            var callback = onComplete;
            onComplete = null;
            callback?.Invoke();
        }
        
        /// <summary>
        /// 检测动画完成的协程（备用方案）
        /// </summary>
        private IEnumerator CheckAnimationComplete()
        {
            // 等待一帧让动画开始
            yield return null;
            
            if (animator == null)
            {
                CompleteAnimation();
                yield break;
            }
            
            // 等待进入 Play 状态
            float waitTime = 0f;
            const float maxWaitTime = 2f; // 最大等待时间
            
            while (!animator.GetCurrentAnimatorStateInfo(0).IsName(playStateName))
            {
                waitTime += Time.deltaTime;
                if (waitTime > maxWaitTime)
                {
                    Debug.LogWarning($"AnimatorEffectPlayer: Timeout waiting for state '{playStateName}'");
                    CompleteAnimation();
                    yield break;
                }
                yield return null;
            }
            
            // 等待动画播放完成
            while (animator.GetCurrentAnimatorStateInfo(0).IsName(playStateName) &&
                   animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
            {
                yield return null;
            }
            
            // 动画完成
            CompleteAnimation();
        }
        
        /// <summary>
        /// 是否正在播放
        /// </summary>
        public bool IsPlaying => isPlaying;
        
        /// <summary>
        /// Animator 组件
        /// </summary>
        public Animator Animator
        {
            get => animator;
            set => animator = value;
        }
        
        /// <summary>
        /// 播放触发器名称
        /// </summary>
        public string PlayTriggerName
        {
            get => playTriggerName;
            set => playTriggerName = value;
        }
        
        /// <summary>
        /// 播放状态名称
        /// </summary>
        public string PlayStateName
        {
            get => playStateName;
            set => playStateName = value;
        }
    }
}

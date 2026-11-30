using UnityEngine;
using DG.Tweening;

namespace BlockPuzzle.Configs
{
    /// <summary>
    /// 飘字效果配置 - 独立的 ScriptableObject
    /// </summary>
    [CreateAssetMenu(fileName = "FloatingTextConfig", menuName = "BlockPuzzle/Effects/FloatingText")]
    public class FloatingTextConfig : ScriptableObject
    {
        [Header("预制体")]
        [Tooltip("飘字预制体，需包含 SpriteRenderer 组件")]
        public GameObject Prefab;
        
        [Header("动画参数")]
        [Tooltip("向上飘动的距离（世界单位）")]
        public float FloatDistance = 0.5f;
        
        [Tooltip("动画持续时间")]
        public float Duration = 1f;
        
        [Tooltip("移动缓动曲线")]
        public Ease MoveEase = Ease.OutQuad;
        
        [Tooltip("淡出缓动曲线")]
        public Ease FadeEase = Ease.InQuad;
        
        [Header("缩放动画")]
        public float StartScale = 0.5f;
        public float MaxScale = 1.2f;
        public float EndScale = 1f;
        
        [Tooltip("缩放动画时长占总时长的比例")]
        [Range(0f, 1f)]
        public float ScaleDurationRatio = 0.3f;
    }
}

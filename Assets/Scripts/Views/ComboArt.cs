using UnityEngine;
using UnityEngine.UI;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// ComboArt 接口骨架。
    /// 仅保留对外方法与属性，具体逻辑由后续接入方实现。
    /// </summary>
    public class ComboArt : MonoBehaviour
    {
        [Header("组件引用")]
        [SerializeField] private Image imageComponent;
        [SerializeField] private Text textComponent;
        [SerializeField] private CanvasGroup canvasGroup;
        
        private void Awake()
        {
            // 仅保留生命周期入口。
        }
        
        /// <summary>
        /// 设置播放参数接口。
        /// </summary>
        /// <param name="startScale">初始缩放值</param>
        /// <param name="maxScale">最大缩放值</param>
        /// <param name="finalScale">最终缩放值</param>
        /// <param name="animDuration">动画持续时间</param>
        public void SetAnimationParams(float startScale, float maxScale, float finalScale, float animDuration)
        {
            // 接口保留：由业务侧实现。
        }

        /// <summary>
        /// 设置图片显示接口。
        /// </summary>
        /// <param name="sprite">艺术字图片</param>
        public void SetSprite(Sprite sprite)
        {
            // 接口保留：由业务侧实现。
        }
        
        /// <summary>
        /// 设置文本显示接口。
        /// </summary>
        /// <param name="text">艺术字文本</param>
        public void SetText(string text)
        {
            // 接口保留：由业务侧实现。
        }
        
        /// <summary>
        /// 设置文本颜色接口。
        /// </summary>
        /// <param name="color">文本颜色</param>
        public void SetTextColor(Color color)
        {
            // 接口保留：由业务侧实现。
        }
        
        /// <summary>
        /// 设置文本字号接口。
        /// </summary>
        /// <param name="size">字体大小</param>
        public void SetFontSize(int size)
        {
            // 接口保留：由业务侧实现。
        }
        
        /// <summary>
        /// 设置文本字体接口。
        /// </summary>
        /// <param name="font">字体</param>
        public void SetFont(Font font)
        {
            // 接口保留：由业务侧实现。
        }
        
        /// <summary>
        /// 播放接口。
        /// </summary>
        /// <param name="onAnimationComplete">动画完成回调（用于回收到对象池）</param>
        public void Play(System.Action onAnimationComplete = null)
        {
            // 接口保留：由业务侧实现。
        }
        
        /// <summary>
        /// 停止播放接口。
        /// </summary>
        public void Stop()
        {
            // 接口保留：由业务侧实现。
        }
        
        /// <summary>
        /// 重置接口。
        /// </summary>
        public void Reset()
        {
            // 接口保留：由业务侧实现。
        }
        
        /// <summary>
        /// 获取 Image 组件引用
        /// </summary>
        public Image ImageComponent => imageComponent;
        
        /// <summary>
        /// 获取 Text 组件引用
        /// </summary>
        public Text TextComponent => textComponent;
        
        /// <summary>
        /// 获取 CanvasGroup 组件引用
        /// </summary>
        public CanvasGroup CanvasGroupComponent => canvasGroup;
        
        private void OnDestroy()
        {
            // 仅保留销毁入口。
        }
    }
}

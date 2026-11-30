using UnityEngine;
using UnityEngine.UI;
using Manager;
using TMPro;
namespace BlockPuzzle.UI
{
    /// <summary>
    /// UI管理器 - 演示如何使用Luna可配置文字
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("UI元素")]
        public Image downloadHintImage;
        public Image bgButtonImage;
        public Text levelText;
        public Text scoreValueText;
        public Text bestscoreValueText;
        public Text levelValueText;

        [Header("弹窗设置")]
        public GameObject popupPanel;
        public Text popupContentText;
        public Text popupOption1Text;
        public Text popupOption2Text;

        [Header("提示文本设置")]
        [SerializeField] private TextMeshProUGUI hintTextComponent;

        private int currentPlacedSteps = 0;
        private bool popupConfigurationInitialized;
        private bool lastEnablePopup;
        private RectTransform popupRect;
        private Vector2 popupBaseAnchoredPosition;
        private bool popupBasePositionCaptured;

        /// <summary>
        /// 更新当前已放置步数（由外部调用，如 SceneInitializer）
        /// </summary>
        public void UpdatePlacedSteps(int steps)
        {
            currentPlacedSteps = steps;
        }

        private void Start()
        {
            // 初始化UI文字
            InitializeUIText();
            InitializePopup();
        }
        private void Update()
        {
            // Luna/WebGL applies Playground values after MonoBehaviour.Start in
            // some builds.  Keep the popup state and text live so a false ->
            // true toggle can reopen the panel without requiring a scene
            // reload.  This also avoids the old one-way SetActive(false)
            // behavior in InitializePopup().
            RefreshPopupConfiguration();

            // 动态检查配置更新
            if (hintTextComponent != null && ConfigManager.Instance != null)
            {
                bool enableHint = ConfigManager.Instance.EnableHintText;
                float showSteps = ConfigManager.Instance.HintShowStep;
                
                if (!enableHint || currentPlacedSteps >= showSteps)
                {
                    if (hintTextComponent.gameObject.activeSelf)
                        hintTextComponent.gameObject.SetActive(false);
                }
                else
                {
                    if (!hintTextComponent.gameObject.activeSelf)
                        hintTextComponent.gameObject.SetActive(true);
                    
                    string text = ConfigManager.Instance.HintText;
                    if (hintTextComponent.text != text)
                        hintTextComponent.text = text;
                }
            }
        }

        /// <summary>
        /// 初始化弹窗设置
        /// </summary>
        private void InitializePopup()
        {
            popupConfigurationInitialized = false;
            RefreshPopupConfiguration();
        }

        /// <summary>
        /// Applies the Text Settings popup configuration at runtime.
        /// Playground values may arrive after Start in Luna/WebGL, so this is
        /// intentionally idempotent and called from Update as well.
        /// </summary>
        private void RefreshPopupConfiguration()
        {
            ConfigManager manager = ConfigManager.Instance;
            if (manager == null)
            {
                return;
            }

            if (popupPanel != null)
            {
                if (popupRect == null)
                {
                    popupRect = popupPanel.GetComponent<RectTransform>();
                }

                if (popupRect != null && !popupBasePositionCaptured)
                {
                    popupBaseAnchoredPosition = popupRect.anchoredPosition;
                    popupBasePositionCaptured = true;
                }

                bool enablePopup = manager.EnablePopup;
                // On first application and on every configuration transition,
                // make the configured state observable.  A later HidePopup()
                // call is respected until the setting changes again.
                if (!popupConfigurationInitialized || enablePopup != lastEnablePopup)
                {
                    popupPanel.SetActive(enablePopup);
                }

                if (popupRect != null && popupBasePositionCaptured)
                {
                    popupRect.anchoredPosition = popupBaseAnchoredPosition
                        + new Vector2(manager.PopupOffsetX, manager.PopupOffsetY);
                }

                lastEnablePopup = enablePopup;
                popupConfigurationInitialized = true;
            }

            if (popupContentText != null)
            {
                popupContentText.text = manager.PopupContentText ?? string.Empty;
            }

            if (popupOption1Text != null)
            {
                popupOption1Text.text = manager.PopupOption1Text ?? string.Empty;
            }

            if (popupOption2Text != null)
            {
                popupOption2Text.text = manager.PopupOption2Text ?? string.Empty;
            }
        }

        /// <summary>
        /// 显示弹窗
        /// </summary>
        public void ShowPopup()
        {
            if (popupPanel != null && ConfigManager.Instance.EnablePopup)
            {
                popupPanel.SetActive(true);
            }
        }

        /// <summary>
        /// 隐藏弹窗
        /// </summary>
        public void HidePopup()
        {
            if (popupPanel != null)
            {
                popupPanel.SetActive(false);
            }
        }

        /// <summary>
        /// 初始化UI文字，从ConfigManager获取配置
        /// </summary>
        private void InitializeUIText()
        {
            if (downloadHintImage != null && ConfigManager.Instance.DownloadHintPic != null)
            {
                downloadHintImage.sprite = Sprite.Create(
                    ConfigManager.Instance.DownloadHintPic,
                    new Rect(0, 0, ConfigManager.Instance.DownloadHintPic.width, ConfigManager.Instance.DownloadHintPic.height),
                    new Vector2(0.5f, 0.5f)
                );
            }

            if (bgButtonImage != null && ConfigManager.Instance.BGBUTTON != null)
            {
                bgButtonImage.sprite = Sprite.Create(
                    ConfigManager.Instance.BGBUTTON,
                    new Rect(0, 0, ConfigManager.Instance.BGBUTTON.width, ConfigManager.Instance.BGBUTTON.height),
                    new Vector2(0.5f, 0.5f)
                );
            }

            // 初始化分数显示
            if (scoreValueText != null)
            {
                scoreValueText.text = ConfigManager.Instance.Score.ToString();
            }

            // 初始化最高分显示
            if (bestscoreValueText != null)
            {
                bestscoreValueText.text = ConfigManager.Instance.maxScore.ToString();
            }
        }

        /// <summary>
        /// 更新得分显示
        /// </summary>
        /// <param name="score">当前得分</param>
        public void UpdateScore(int score)
        {
            if (scoreValueText != null)
            {
                scoreValueText.text = score.ToString();
            }
        }

        /// <summary>
        /// 更新关卡显示
        /// </summary>
        /// <param name="level">当前关卡</param>
        public void UpdateLevel(int level)
        {
            if (levelValueText != null)
            {
                levelValueText.text = level.ToString();
            }
        }
    }
}

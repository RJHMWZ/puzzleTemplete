using Manager;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlockPuzzle.UI
{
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
		[SerializeField]
		private TextMeshProUGUI hintTextComponent;

		private int currentPlacedSteps = 0;

		private bool popupConfigurationInitialized;

		private bool lastEnablePopup;

		private RectTransform popupRect;

		private Vector2 popupBaseAnchoredPosition;

		private bool popupBasePositionCaptured;

		public void UpdatePlacedSteps(int steps)
		{
			currentPlacedSteps = steps;
		}

		private void Start()
		{
			InitializeUIText();
			InitializePopup();
		}

		private void Update()
		{
			RefreshPopupConfiguration();
			if (!(hintTextComponent != null) || !(ConfigManager.Instance != null))
			{
				return;
			}
			bool enableHint = ConfigManager.Instance.EnableHintText;
			float showSteps = ConfigManager.Instance.HintShowStep;
			if (!enableHint || (float)currentPlacedSteps >= showSteps)
			{
				if (hintTextComponent.gameObject.activeSelf)
				{
					hintTextComponent.gameObject.SetActive(false);
				}
				return;
			}
			if (!hintTextComponent.gameObject.activeSelf)
			{
				hintTextComponent.gameObject.SetActive(true);
			}
			string text = ConfigManager.Instance.HintText;
			if (hintTextComponent.text != text)
			{
				hintTextComponent.text = text;
			}
		}

		private void InitializePopup()
		{
			popupConfigurationInitialized = false;
			RefreshPopupConfiguration();
		}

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
				if (!popupConfigurationInitialized || enablePopup != lastEnablePopup)
				{
					popupPanel.SetActive(enablePopup);
				}
				if (popupRect != null && popupBasePositionCaptured)
				{
					popupRect.anchoredPosition = popupBaseAnchoredPosition + new Vector2(manager.PopupOffsetX, manager.PopupOffsetY);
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

		public void ShowPopup()
		{
			if (popupPanel != null && ConfigManager.Instance.EnablePopup)
			{
				popupPanel.SetActive(true);
			}
		}

		public void HidePopup()
		{
			if (popupPanel != null)
			{
				popupPanel.SetActive(false);
			}
		}

		private void InitializeUIText()
		{
			if (downloadHintImage != null && ConfigManager.Instance.DownloadHintPic != null)
			{
				downloadHintImage.sprite = Sprite.Create(ConfigManager.Instance.DownloadHintPic, new Rect(0f, 0f, ConfigManager.Instance.DownloadHintPic.width, ConfigManager.Instance.DownloadHintPic.height), new Vector2(0.5f, 0.5f));
			}
			if (bgButtonImage != null && ConfigManager.Instance.BGBUTTON != null)
			{
				bgButtonImage.sprite = Sprite.Create(ConfigManager.Instance.BGBUTTON, new Rect(0f, 0f, ConfigManager.Instance.BGBUTTON.width, ConfigManager.Instance.BGBUTTON.height), new Vector2(0.5f, 0.5f));
			}
			if (scoreValueText != null)
			{
				scoreValueText.text = ConfigManager.Instance.Score.ToString();
			}
			if (bestscoreValueText != null)
			{
				bestscoreValueText.text = ConfigManager.Instance.maxScore.ToString();
			}
		}

		public void UpdateScore(int score)
		{
			if (scoreValueText != null)
			{
				scoreValueText.text = score.ToString();
			}
		}

		public void UpdateLevel(int level)
		{
			if (levelValueText != null)
			{
				levelValueText.text = level.ToString();
			}
		}
	}
}

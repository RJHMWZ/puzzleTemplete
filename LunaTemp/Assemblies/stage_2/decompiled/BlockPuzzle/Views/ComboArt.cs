using System;
using UnityEngine;
using UnityEngine.UI;

namespace BlockPuzzle.Views
{
	public class ComboArt : MonoBehaviour
	{
		[Header("组件引用")]
		[SerializeField]
		private Image imageComponent;

		[SerializeField]
		private Text textComponent;

		[SerializeField]
		private CanvasGroup canvasGroup;

		public Image ImageComponent => imageComponent;

		public Text TextComponent => textComponent;

		public CanvasGroup CanvasGroupComponent => canvasGroup;

		private void Awake()
		{
		}

		public void SetAnimationParams(float startScale, float maxScale, float finalScale, float animDuration)
		{
		}

		public void SetSprite(Sprite sprite)
		{
		}

		public void SetText(string text)
		{
		}

		public void SetTextColor(Color color)
		{
		}

		public void SetFontSize(int size)
		{
		}

		public void SetFont(Font font)
		{
		}

		public void Play(Action onAnimationComplete = null)
		{
		}

		public void Stop()
		{
		}

		public void Reset()
		{
		}

		private void OnDestroy()
		{
		}
	}
}

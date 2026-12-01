using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DigitImageReplacer : MonoBehaviour
{
	public enum DigitAlignment
	{
		Left,
		Center,
		Right
	}

	[Header("必须设置的配置")]
	[Tooltip("0-9的数字图片，长度必须为10")]
	public Sprite[] digitSprites;

	[Tooltip("直接引用Image预制体，方便缓存和克隆")]
	public Image digitPrefab;

	[Tooltip("必须指定的源Text组件，数字将跟随它的文本变化")]
	public Text sourceText;

	[Header("布局配置")]
	public DigitAlignment alignment = DigitAlignment.Center;

	public float spacing = 5f;

	[Tooltip("整体偏移，方便在编辑器面板中直接微调参数")]
	public Vector2 offset = Vector2.zero;

	[Header("缩放设置")]
	[SerializeField]
	private float targetHeight = 50f;

	[SerializeField]
	private bool keepAspectRatio = true;

	[SerializeField]
	private Vector2 customSize = new Vector2(30f, 50f);

	private List<Image> activeDigits = new List<Image>();

	private Queue<Image> digitPool = new Queue<Image>();

	private string currentText = "";

	private bool isInitialized = false;

	public void ManualInit()
	{
		if (!isInitialized)
		{
			if (digitPrefab != null && digitPrefab.gameObject.activeSelf)
			{
				digitPrefab.gameObject.SetActive(false);
			}
			if (sourceText == null)
			{
				sourceText = GetComponent<Text>();
			}
			if (sourceText != null)
			{
				currentText = sourceText.text;
				sourceText.color = Color.clear;
			}
			else
			{
				Debug.LogError("DigitImageReplacer 必须指定或挂载一个 Text 组件！", this);
			}
			isInitialized = true;
			if (!string.IsNullOrEmpty(currentText))
			{
				UpdateDigits(currentText);
			}
		}
	}

	private void Start()
	{
		if (!isInitialized)
		{
			ManualInit();
		}
	}

	private void Update()
	{
		if (sourceText != null && sourceText.text != currentText)
		{
			UpdateDigits(sourceText.text);
		}
	}

	public void SetText(string text)
	{
		if (!isInitialized)
		{
			ManualInit();
		}
		if (!(currentText == text))
		{
			UpdateDigits(text);
		}
	}

	public void SetValue(int value)
	{
		SetText(value.ToString());
	}

	private void UpdateDigits(string text)
	{
		currentText = text;
		if (digitSprites == null || digitSprites.Length != 10)
		{
			Debug.LogError("请设置10个数字图片（索引0-9）");
			return;
		}
		if (digitPrefab == null)
		{
			Debug.LogError("请设置数字预制体");
			return;
		}
		RecycleAllDigits();
		List<int> validDigits = new List<int>();
		string text2 = currentText;
		foreach (char c in text2)
		{
			if (char.IsDigit(c))
			{
				validDigits.Add(c - 48);
			}
		}
		if (validDigits.Count == 0)
		{
			return;
		}
		List<float> digitWidths = new List<float>(validDigits.Count);
		float totalWidth = 0f;
		for (int j = 0; j < validDigits.Count; j++)
		{
			int digit = validDigits[j];
			Sprite sprite = digitSprites[digit];
			float width = 0f;
			if (sprite != null)
			{
				if (keepAspectRatio)
				{
					float originalHeight = sprite.rect.height;
					float originalWidth = sprite.rect.width;
					float scaleFactor = targetHeight / ((originalHeight == 0f) ? 1f : originalHeight);
					width = originalWidth * scaleFactor;
				}
				else
				{
					width = customSize.x;
				}
			}
			digitWidths.Add(width);
			totalWidth += width;
		}
		if (validDigits.Count > 1)
		{
			totalWidth += (float)(validDigits.Count - 1) * spacing;
		}
		float startX;
		switch (alignment)
		{
		case DigitAlignment.Left:
			startX = 0f;
			break;
		case DigitAlignment.Right:
			startX = 0f - totalWidth;
			break;
		default:
			startX = (0f - totalWidth) * 0.5f;
			break;
		}
		startX += offset.x;
		float currentX = startX;
		float currentY = offset.y;
		for (int i = 0; i < validDigits.Count; i++)
		{
			int digit2 = validDigits[i];
			Sprite sprite2 = digitSprites[digit2];
			if (sprite2 != null)
			{
				Image img = GetDigitImage();
				img.sprite = sprite2;
				RectTransform rect = img.rectTransform;
				if (keepAspectRatio)
				{
					float width2 = digitWidths[i];
					rect.sizeDelta = new Vector2(width2, targetHeight);
				}
				else
				{
					rect.sizeDelta = customSize;
					img.type = Image.Type.Simple;
					img.preserveAspect = false;
				}
				float widthCurrent = digitWidths[i];
				rect.anchoredPosition = new Vector2(currentX + widthCurrent * 0.5f, currentY);
				currentX += widthCurrent + spacing;
			}
		}
	}

	private Image GetDigitImage()
	{
		Image img;
		if (digitPool.Count > 0)
		{
			img = digitPool.Dequeue();
		}
		else
		{
			img = Object.Instantiate(digitPrefab, base.transform);
			img.name = "DigitItem";
		}
		img.gameObject.SetActive(true);
		activeDigits.Add(img);
		return img;
	}

	private void RecycleAllDigits()
	{
		for (int i = 0; i < activeDigits.Count; i++)
		{
			activeDigits[i].gameObject.SetActive(false);
			digitPool.Enqueue(activeDigits[i]);
		}
		activeDigits.Clear();
	}

	public void ClearDigits()
	{
		RecycleAllDigits();
		currentText = "";
	}

	public void ClearPool()
	{
		RecycleAllDigits();
		while (digitPool.Count > 0)
		{
			Image img = digitPool.Dequeue();
			if (img != null)
			{
				Object.Destroy(img.gameObject);
			}
		}
	}

	private void OnDestroy()
	{
		ClearPool();
	}
}

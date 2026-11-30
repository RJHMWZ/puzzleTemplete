using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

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
    [SerializeField] private float targetHeight = 50f;
    [SerializeField] private bool keepAspectRatio = true;
    [SerializeField] private Vector2 customSize = new Vector2(30f, 50f);

    // 对象池 - 用于减少内存分配，避免高频 Instantiate/Destroy
    private List<Image> activeDigits = new List<Image>();
    private Queue<Image> digitPool = new Queue<Image>();

    private string currentText = "";
    private bool isInitialized = false;

    /// <summary>
    /// 符合项目规范的手动初始化，避免 Start() 延迟引发的空引用
    /// </summary>
    public void ManualInit()
    {
        if (isInitialized) return;

        // 如果预制体在场景中激活，先隐藏它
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
            // 隐藏源文本显示
            sourceText.color = Color.clear;
        }
        else
        {
            Debug.LogError("DigitImageReplacer 必须指定或挂载一个 Text 组件！", this);
        }

        isInitialized = true;
        
        // 如果有初始文本，渲染出来
        if (!string.IsNullOrEmpty(currentText))
        {
            UpdateDigits(currentText);
        }
    }

    private void Start()
    {
        // 如果没有被外部手动初始化，则尝试自身初始化（兜底机制）
        if (!isInitialized)
        {
            ManualInit();
        }
    }

    private void Update()
    {
        // 动态读取并跟随文本变化
        if (sourceText != null && sourceText.text != currentText)
        {
            UpdateDigits(sourceText.text);
        }
    }

    /// <summary>
    /// 核心公共接口，供外部调用以更新数字
    /// </summary>
    public void SetText(string text)
    {
        if (!isInitialized) ManualInit();
        if (currentText == text) return;
        UpdateDigits(text);
    }

    /// <summary>
    /// 供外部调用，直接传入整型值
    /// </summary>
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

        // 1. 回收当前所有激活的数字图片到对象池
        RecycleAllDigits();

        // 2. 筛选出文本中的数字字符
        List<int> validDigits = new List<int>();
        foreach (char c in currentText)
        {
            if (char.IsDigit(c))
            {
                validDigits.Add(c - '0');
            }
        }

        if (validDigits.Count == 0) return;

        // 3. 计算每个数字宽度
        List<float> digitWidths = new List<float>(validDigits.Count);
        float totalWidth = 0f;

        for (int i = 0; i < validDigits.Count; i++)
        {
            int digit = validDigits[i];
            Sprite sprite = digitSprites[digit];
            float width = 0f;

            if (sprite != null)
            {
                if (keepAspectRatio)
                {
                    float originalHeight = sprite.rect.height;
                    float originalWidth = sprite.rect.width;
                    float scaleFactor = targetHeight / (originalHeight == 0 ? 1 : originalHeight);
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
            totalWidth += (validDigits.Count - 1) * spacing;
        }

        // 4. 根据对齐方式计算起始X
        float startX;
        switch (alignment)
        {
            case DigitAlignment.Left:
                startX = 0f;
                break;
            case DigitAlignment.Right:
                startX = -totalWidth;
                break;
            default: // Center
                startX = -totalWidth * 0.5f;
                break;
        }

        // 加上整体偏移
        startX += offset.x;
        float currentX = startX;
        float currentY = offset.y;

        // 5. 从对象池获取并布局
        for (int i = 0; i < validDigits.Count; i++)
        {
            int digit = validDigits[i];
            Sprite sprite = digitSprites[digit];

            if (sprite != null)
            {
                Image img = GetDigitImage();
                img.sprite = sprite;

                RectTransform rect = img.rectTransform;

                if (keepAspectRatio)
                {
                    float width = digitWidths[i];
                    rect.sizeDelta = new Vector2(width, targetHeight);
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
            img = Instantiate(digitPrefab, transform);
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

    /// <summary>
    /// 清理所有池中的对象，释放内存。在不再需要时调用。
    /// </summary>
    public void ClearPool()
    {
        RecycleAllDigits();
        while (digitPool.Count > 0)
        {
            Image img = digitPool.Dequeue();
            if (img != null)
            {
                Destroy(img.gameObject);
            }
        }
    }

    private void OnDestroy()
    {
        // 符合项目规范：在对象销毁时显式清理池资源
        ClearPool();
    }

#if UNITY_EDITOR
    // 编辑器下手动刷新
    [ContextMenu("手动更新数字(基于sourceText)")]
    public void ManualUpdateInEditor()
    {
        if (sourceText != null)
        {
            UpdateDigits(sourceText.text);
        }
    }

    [ContextMenu("清除所有数字")]
    public void ManualClearInEditor()
    {
        ClearDigits();
    }

    private void OnValidate()
    {
        // 移除多余的更新，现在由 Update() 统一处理文本动态变化
    }
#endif
}

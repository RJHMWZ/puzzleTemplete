using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 模糊Panel后面内容的UI组件
/// 使用方法：将此脚本挂载到需要模糊效果的Panel上
/// </summary>
[RequireComponent(typeof(Image))]
public class BlurPanel : MonoBehaviour
{
    [Header("模糊设置")]
    [SerializeField, Range(0f, 50f), Tooltip("模糊强度，推荐值 15-30")]
    private float blurSize = 20f;
    
    [Header("叠加颜色")]
    [SerializeField, Tooltip("叠加在模糊图像上的颜色，Alpha控制混合强度")]
    private Color tintColor = new Color(0f, 0f, 0f, 0.3f);
    
    private Material blurMaterial;
    private Image image;
    
    private static readonly int BlurSizeProperty = Shader.PropertyToID("_BlurSize");
    private static readonly int TintColorProperty = Shader.PropertyToID("_TintColor");

    public float BlurSize
    {
        get => blurSize;
        set
        {
            blurSize = Mathf.Clamp(value, 0f, 50f);
            UpdateMaterial();
        }
    }

    public Color TintColor
    {
        get => tintColor;
        set
        {
            tintColor = value;
            UpdateMaterial();
        }
    }

    private void Awake()
    {
        image = GetComponent<Image>();
        CreateMaterial();
    }

    private void OnEnable()
    {
        UpdateMaterial();
    }

    private void OnValidate()
    {
        if (blurMaterial != null)
        {
            UpdateMaterial();
        }
    }

    private void CreateMaterial()
    {
        Shader blurShader = Shader.Find("UI/BlurEffect");
        if (blurShader == null)
        {
            Debug.LogError("BlurPanel: 找不到 UI/BlurEffect shader，请确保已添加到项目中");
            return;
        }
        
        blurMaterial = new Material(blurShader);
        image.material = blurMaterial;
        UpdateMaterial();
    }

    private void UpdateMaterial()
    {
        if (blurMaterial == null) return;
        
        blurMaterial.SetFloat(BlurSizeProperty, blurSize);
        blurMaterial.SetColor(TintColorProperty, tintColor);
    }

    private void OnDestroy()
    {
        if (blurMaterial != null)
        {
            if (Application.isPlaying)
                Destroy(blurMaterial);
            else
                DestroyImmediate(blurMaterial);
        }
    }
}

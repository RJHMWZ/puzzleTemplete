using System.Collections;
using UnityEngine;

public class MoveBgDown : MonoBehaviour
{
    private static MoveBgDown _instance;
    private MoveBgDown() { }
    // 公共静态方法，用于获取实例
    public static MoveBgDown Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new MoveBgDown();
            }
            return _instance;
        }
    }
    public float speed = 355.0f; // 移动速度
    public float distance = 350.0f; // 每个物体之间的距离
    public RectTransform[] objects; // 需要循环移动的物体数组

    private float totalWidth; // 所有物体加起来的总宽度
    void Start()
    {
        // 计算所有物体的总宽度
        totalWidth = objects.Length * distance;
    }

    void Update()
    {
        // 遍历所有物体，进行位置更新
        foreach (RectTransform obj in objects)
        {
            // 向左移动物体
            obj.anchoredPosition -= new Vector2(speed * Time.deltaTime, 0);

            // 检查物体是否移出了左边界
            if (obj.anchoredPosition.x < -totalWidth / 2)
            {
                // 将物体移动到最右边
                obj.anchoredPosition = new Vector2(obj.anchoredPosition.x + totalWidth, obj.anchoredPosition.y);
            }
        }
    }
}

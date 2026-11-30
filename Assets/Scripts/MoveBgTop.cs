using System.Collections;
using UnityEngine;

public class MoveBgTop : MonoBehaviour
{
    private static MoveBgTop _instance;
    private MoveBgTop() { }
    // ������̬���������ڻ�ȡʵ��
    public static MoveBgTop Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new MoveBgTop();
            }
            return _instance;
        }
    }
    public float speed = 355.0f; // �ƶ��ٶ�
    public float distance = 350.0f; // ÿ������֮��ľ���
    public RectTransform[] objects; // ��Ҫѭ���ƶ�����������
    private float totalWidth; // ����������������ܿ��

    void Start()
    {
        // ��������������ܿ��
        totalWidth = objects.Length * distance;
    }

    void Update()
    {
        // �����������壬����λ�ø���
        foreach (RectTransform obj in objects)
        {
            // �����ƶ�����
            obj.anchoredPosition += new Vector2(speed * Time.deltaTime, 0);

            // ��������Ƿ��Ƴ����ұ߽�
            if (obj.anchoredPosition.x > totalWidth / 2)
            {
                // �������ƶ��������
                obj.anchoredPosition = new Vector2(obj.anchoredPosition.x - totalWidth, obj.anchoredPosition.y);
            }
        }
    }
}

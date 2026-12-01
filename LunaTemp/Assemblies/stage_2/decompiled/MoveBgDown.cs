using UnityEngine;

public class MoveBgDown : MonoBehaviour
{
	private static MoveBgDown _instance;

	public float speed = 355f;

	public float distance = 350f;

	public RectTransform[] objects;

	private float totalWidth;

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

	private MoveBgDown()
	{
	}

	private void Start()
	{
		totalWidth = (float)objects.Length * distance;
	}

	private void Update()
	{
		RectTransform[] array = objects;
		foreach (RectTransform obj in array)
		{
			obj.anchoredPosition -= new Vector2(speed * Time.deltaTime, 0f);
			if (obj.anchoredPosition.x < (0f - totalWidth) / 2f)
			{
				obj.anchoredPosition = new Vector2(obj.anchoredPosition.x + totalWidth, obj.anchoredPosition.y);
			}
		}
	}
}

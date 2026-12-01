using UnityEngine;

public class MoveBgTop : MonoBehaviour
{
	private static MoveBgTop _instance;

	public float speed = 355f;

	public float distance = 350f;

	public RectTransform[] objects;

	private float totalWidth;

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

	private MoveBgTop()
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
			obj.anchoredPosition += new Vector2(speed * Time.deltaTime, 0f);
			if (obj.anchoredPosition.x > totalWidth / 2f)
			{
				obj.anchoredPosition = new Vector2(obj.anchoredPosition.x - totalWidth, obj.anchoredPosition.y);
			}
		}
	}
}

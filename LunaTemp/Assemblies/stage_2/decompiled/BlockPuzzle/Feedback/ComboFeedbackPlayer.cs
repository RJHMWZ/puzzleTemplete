using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using BlockPuzzle.Views;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class ComboFeedbackPlayer : FeedbackPlayer
	{
		private class ComboInstance
		{
			public GameObject Root;

			public SpriteRenderer BaseRenderer;

			public List<SpriteRenderer> NumberRenderers;

			public GameObject CurrentLight;

			public float Timer;

			public bool IsActive;
		}

		[Header("配置")]
		[SerializeField]
		private ComboConfig comboConfig;

		[Header("对象池配置")]
		[SerializeField]
		private int initialPoolSize = 3;

		private List<ComboInstance> pool = new List<ComboInstance>();

		private GameObject persistentIdleEffect;

		private GameObject currentTriggerEffect;

		private float triggerTimer;

		private ComboLightEffect currentLightConfig;

		private IEventBus cachedEventBus;

		private void Start()
		{
			if (comboConfig != null)
			{
				for (int i = 0; i < initialPoolSize; i++)
				{
					pool.Add(CreateNewInstance());
				}
			}
			cachedEventBus = SceneInitializer.Instance?.EventBus;
			if (cachedEventBus != null)
			{
				cachedEventBus.Subscribe<ComboChangedEvent>(OnComboChanged);
			}
		}

		private ComboInstance CreateNewInstance()
		{
			GameObject root = new GameObject("ComboEffect");
			root.transform.SetParent(base.transform);
			root.SetActive(false);
			SpriteRenderer baseRenderer = null;
			if (comboConfig.BaseComboPrefab != null)
			{
				GameObject baseObj = Object.Instantiate(comboConfig.BaseComboPrefab, root.transform);
				baseRenderer = baseObj.GetComponent<SpriteRenderer>();
				baseObj.transform.localPosition = comboConfig.BaseComboElement.Offset;
				baseObj.transform.localScale = comboConfig.BaseComboElement.Scale;
			}
			List<SpriteRenderer> numRenderers = new List<SpriteRenderer>();
			if (comboConfig.NumberPrefab != null)
			{
				for (int i = 0; i < 2; i++)
				{
					GameObject numObj = Object.Instantiate(comboConfig.NumberPrefab, root.transform);
					SpriteRenderer sr = numObj.GetComponent<SpriteRenderer>();
					sr.enabled = false;
					numRenderers.Add(sr);
				}
			}
			return new ComboInstance
			{
				Root = root,
				BaseRenderer = baseRenderer,
				NumberRenderers = numRenderers,
				CurrentLight = null,
				IsActive = false
			};
		}

		private ComboInstance GetInstance()
		{
			foreach (ComboInstance inst in pool)
			{
				if (!inst.IsActive)
				{
					return inst;
				}
			}
			ComboInstance newInst = CreateNewInstance();
			pool.Add(newInst);
			return newInst;
		}

		public override bool CanPlay(FeedbackContext context)
		{
			return context.EventType == GameEventType.Combo && comboConfig != null;
		}

		public override void Play(FeedbackContext context)
		{
			Debug.Log($"[ComboSystem] ComboFeedbackPlayer.Play() 触发视觉效果! 连击数: {context.ComboCount}, 世界坐标: {context.WorldPosition}");
			ComboInstance inst = GetInstance();
			inst.IsActive = true;
			inst.Timer = comboConfig.DisplayDuration;
			inst.Root.transform.position = context.WorldPosition;
			inst.Root.SetActive(true);
			if (inst.NumberRenderers != null && inst.NumberRenderers.Count > 0)
			{
				string comboStr = context.ComboCount.ToString();
				while (inst.NumberRenderers.Count < comboStr.Length)
				{
					if (comboConfig.NumberPrefab == null)
					{
						Debug.LogWarning("[ComboSystem] NumberPrefab is null, cannot create more number renderers.");
						break;
					}
					GameObject numObj = Object.Instantiate(comboConfig.NumberPrefab, inst.Root.transform);
					SpriteRenderer sr = numObj.GetComponent<SpriteRenderer>();
					inst.NumberRenderers.Add(sr);
				}
				for (int i = comboStr.Length; i < inst.NumberRenderers.Count; i++)
				{
					inst.NumberRenderers[i].enabled = false;
				}
				float digitSpacing = 0.9f;
				float totalWidth = (float)(comboStr.Length - 1) * digitSpacing;
				float startX = (0f - totalWidth) / 2f;
				for (int j = 0; j < comboStr.Length; j++)
				{
					int digit = int.Parse(comboStr[j].ToString());
					Sprite numSprite = comboConfig.GetNumberSprite(digit);
					SpriteRenderer renderer2 = inst.NumberRenderers[j];
					if (numSprite != null)
					{
						renderer2.sprite = numSprite;
						renderer2.enabled = true;
						Vector2 baseOffset = comboConfig.NumberElement.Offset;
						Vector3 baseScale = comboConfig.NumberElement.Scale;
						if (baseScale == Vector3.zero)
						{
							baseScale = Vector3.one;
						}
						renderer2.transform.localPosition = new Vector3(baseOffset.x + startX + (float)j * digitSpacing, baseOffset.y, 0f);
						renderer2.transform.localScale = baseScale;
					}
					else
					{
						renderer2.enabled = false;
					}
				}
			}
			UpdatePersistentLightEffect(context.ComboCount);
			ComboLightEffect targetLightConfig = comboConfig.GetLightEffectForCombo(context.ComboCount);
			if (targetLightConfig != null && targetLightConfig.TriggerPrefab != null)
			{
				if (currentTriggerEffect != null)
				{
					Object.Destroy(currentTriggerEffect);
				}
				currentTriggerEffect = Object.Instantiate(targetLightConfig.TriggerPrefab, base.transform);
				Vector3 topCenterWorldPos = Vector3.zero;
				if (Camera.main != null)
				{
					topCenterWorldPos = Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 0.85f, 0f));
					topCenterWorldPos.z = -5f;
				}
				currentTriggerEffect.transform.position = topCenterWorldPos + (Vector3)targetLightConfig.Offset;
				Vector3 finalScale = ((targetLightConfig.Scale == Vector3.zero) ? Vector3.one : targetLightConfig.Scale);
				currentTriggerEffect.transform.localScale = finalScale;
				SpriteRenderer[] renderers = currentTriggerEffect.GetComponentsInChildren<SpriteRenderer>(true);
				SpriteRenderer[] array = renderers;
				foreach (SpriteRenderer renderer in array)
				{
					renderer.sortingLayerName = "UI";
					renderer.sortingOrder = 0;
				}
				AnimatorEffectPlayer animPlayer = currentTriggerEffect.GetComponent<AnimatorEffectPlayer>();
				if (animPlayer != null)
				{
					animPlayer.Play();
				}
				triggerTimer = comboConfig.DisplayDuration;
				if (persistentIdleEffect != null)
				{
					persistentIdleEffect.SetActive(false);
				}
			}
		}

		public void OnComboChanged(ComboChangedEvent evt)
		{
			UpdatePersistentLightEffect(evt.ComboCount);
		}

		private void ClearLightEffects()
		{
			if (persistentIdleEffect != null)
			{
				Object.Destroy(persistentIdleEffect);
				persistentIdleEffect = null;
			}
			if (currentTriggerEffect != null)
			{
				Object.Destroy(currentTriggerEffect);
				currentTriggerEffect = null;
			}
			triggerTimer = 0f;
		}

		private void UpdatePersistentLightEffect(int comboCount)
		{
			if (comboConfig == null)
			{
				return;
			}
			if (comboCount == 0)
			{
				ClearLightEffects();
				currentLightConfig = null;
				return;
			}
			ComboLightEffect targetLightConfig = comboConfig.GetLightEffectForCombo(comboCount);
			if (targetLightConfig == currentLightConfig)
			{
				return;
			}
			ClearLightEffects();
			currentLightConfig = targetLightConfig;
			if (currentLightConfig != null && currentLightConfig.IdlePrefab != null)
			{
				persistentIdleEffect = Object.Instantiate(currentLightConfig.IdlePrefab, base.transform);
				Vector3 topCenterWorldPos = Vector3.zero;
				if (Camera.main != null)
				{
					topCenterWorldPos = Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 0.85f, 0f));
					topCenterWorldPos.z = -5f;
				}
				persistentIdleEffect.transform.position = topCenterWorldPos + (Vector3)currentLightConfig.Offset;
				Vector3 finalScale = ((currentLightConfig.Scale == Vector3.zero) ? Vector3.one : currentLightConfig.Scale);
				persistentIdleEffect.transform.localScale = finalScale;
				SpriteRenderer[] renderers = persistentIdleEffect.GetComponentsInChildren<SpriteRenderer>(true);
				SpriteRenderer[] array = renderers;
				foreach (SpriteRenderer renderer in array)
				{
					renderer.sortingLayerName = "UI";
					renderer.sortingOrder = 0;
				}
				AnimatorEffectPlayer animPlayer = persistentIdleEffect.GetComponent<AnimatorEffectPlayer>();
				if (animPlayer != null)
				{
					animPlayer.Play();
				}
				if (triggerTimer > 0f)
				{
					persistentIdleEffect.SetActive(false);
				}
			}
		}

		private void Update()
		{
			float dt = Time.deltaTime;
			foreach (ComboInstance inst in pool)
			{
				if (inst.IsActive)
				{
					inst.Timer -= dt;
					if (inst.Timer <= 0f)
					{
						inst.IsActive = false;
						inst.Root.SetActive(false);
					}
				}
			}
			if (!(triggerTimer > 0f))
			{
				return;
			}
			triggerTimer -= dt;
			if (triggerTimer <= 0f)
			{
				if (currentTriggerEffect != null)
				{
					Object.Destroy(currentTriggerEffect);
					currentTriggerEffect = null;
				}
				if (persistentIdleEffect != null)
				{
					persistentIdleEffect.SetActive(true);
				}
			}
		}

		public void ClearPool()
		{
			foreach (ComboInstance inst in pool)
			{
				if (inst.Root != null)
				{
					Object.Destroy(inst.Root);
				}
			}
			pool.Clear();
			ClearLightEffects();
			currentLightConfig = null;
		}

		private void OnDestroy()
		{
			ClearPool();
			if (cachedEventBus != null)
			{
				cachedEventBus.Unsubscribe<ComboChangedEvent>(OnComboChanged);
				cachedEventBus = null;
			}
		}
	}
}

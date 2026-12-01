using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class SoundFeedbackPlayer : MonoBehaviour
	{
		[Header("事件音效配置")]
		[SerializeField]
		private List<EventSoundConfig> eventConfigs = new List<EventSoundConfig>();

		[Header("全局设置")]
		[SerializeField]
		private bool enablePitchVariation = false;

		[SerializeField]
		private float pitchVariationRange = 0.1f;

		[SerializeField]
		private bool respectGlobalMute = true;

		private List<AudioSource> audioSources = new List<AudioSource>();

		private const int INITIAL_POOL_SIZE = 5;

		private const int MAX_POOL_SIZE = 15;

		private int nextLunaSourceIndex;

		private static readonly HashSet<SoundFeedbackPlayer> activeLunaPlayers = new HashSet<SoundFeedbackPlayer>();

		private readonly Dictionary<GameEventType, int> comboCounts = new Dictionary<GameEventType, int>();

		private readonly Dictionary<GameEventType, float> lastTriggerTimes = new Dictionary<GameEventType, float>();

		private int singleClearStreak = 0;

		private float lastSingleClearTime = -999f;

		[Header("单消 Combo 判定")]
		[SerializeField]
		private bool enableSingleClearComboTracking = true;

		[SerializeField]
		private float singleClearComboResetTime = 999f;

		private static bool globalMuted = false;

		private static float globalVolume = 1f;

		public static bool GlobalMuted
		{
			get
			{
				return globalMuted;
			}
			set
			{
				globalMuted = value;
			}
		}

		public static float GlobalVolume
		{
			get
			{
				return globalVolume;
			}
			set
			{
				globalVolume = Mathf.Clamp01(value);
			}
		}

		private void Awake()
		{
			InitializePool();
		}

		private void OnEnable()
		{
			FeedbackDispatcher.Register(this);
			activeLunaPlayers.Add(this);
		}

		private void OnDisable()
		{
			FeedbackDispatcher.Unregister(this);
			activeLunaPlayers.Remove(this);
		}

		public static void UnlockWebAudioFromUserGestureForAll()
		{
			foreach (SoundFeedbackPlayer player in activeLunaPlayers)
			{
				if (player != null)
				{
					player.InitializePool();
				}
			}
		}

		public static void PlayOneShotThroughSharedWebPath(AudioClip clip, float volume, float pitch = 1f)
		{
			if (clip == null)
			{
				return;
			}
			foreach (SoundFeedbackPlayer player in activeLunaPlayers)
			{
				if (player == null)
				{
					continue;
				}
				player.PlayLunaSoundNow(clip, volume, pitch);
				break;
			}
		}

		private void PlayLunaSoundNow(AudioClip clip, float volume, float pitch)
		{
			AudioSource source = GetAvailableSource();
			source.pitch = pitch;
			source.PlayOneShot(clip, volume);
		}

		public bool CanPlay(FeedbackContext context)
		{
			if (context == null)
			{
				return false;
			}
			foreach (EventSoundConfig config in eventConfigs)
			{
				if (config != null && config.Enabled && config.EventType == context.EventType)
				{
					return true;
				}
			}
			return false;
		}

		public void Play(FeedbackContext context)
		{
			if (context == null || (respectGlobalMute && globalMuted))
			{
				return;
			}
			EventSoundConfig config = GetConfig(context.EventType);
			if (config == null)
			{
				return;
			}
			if (config.StopOthersBeforePlay)
			{
				StopAllGameSounds();
			}
			int normalComboCount = UpdateAndGetComboCount(config, context.EventType);
			int triggeredComboNumber;
			bool isTriggeredCombo = TryUpdateTriggeredComboState(context, config, out triggeredComboNumber);
			AudioClip clip = GetClipForContext(context, config, normalComboCount, isTriggeredCombo, triggeredComboNumber);
			if (!(clip == null))
			{
				if (config.Delay > 0f)
				{
					StartCoroutine(PlayDelayed(clip, config.Volume, config.Delay));
				}
				else
				{
					PlaySound(clip, config.Volume);
				}
			}
		}

		private static void StopAllGameSounds()
		{
			SoundFeedbackPlayer[] players = Object.FindObjectsOfType<SoundFeedbackPlayer>();
			SoundFeedbackPlayer[] array = players;
			foreach (SoundFeedbackPlayer player in array)
			{
				player.StopAllSounds();
			}
		}

		private EventSoundConfig GetConfig(GameEventType eventType)
		{
			foreach (EventSoundConfig config in eventConfigs)
			{
				if (config != null && config.Enabled && config.EventType == eventType)
				{
					return config;
				}
			}
			return null;
		}

		private int UpdateAndGetComboCount(EventSoundConfig config, GameEventType eventType)
		{
			if (config == null || !config.UseComboProgression)
			{
				return 1;
			}
			float now = Time.time;
			comboCounts.TryGetValue(eventType, out var currentCount);
			lastTriggerTimes.TryGetValue(eventType, out var lastTime);
			currentCount = ((lastTime <= 0f || now - lastTime > config.ComboResetTime) ? 1 : (currentCount + 1));
			comboCounts[eventType] = currentCount;
			lastTriggerTimes[eventType] = now;
			return currentCount;
		}

		private bool TryUpdateTriggeredComboState(FeedbackContext context, EventSoundConfig config, out int triggeredComboNumber)
		{
			triggeredComboNumber = 0;
			if (!enableSingleClearComboTracking || config == null || !config.UseTriggeredComboOverride)
			{
				return false;
			}
			int rowCount = context.ClearedRows?.Count ?? 0;
			int columnCount = context.ClearedColumns?.Count ?? 0;
			int lineCount = rowCount + columnCount;
			if (lineCount <= 0)
			{
				return false;
			}
			if (lineCount != 1)
			{
				singleClearStreak = 0;
				lastSingleClearTime = -999f;
				return false;
			}
			if (singleClearComboResetTime > 0f && Time.time - lastSingleClearTime > singleClearComboResetTime)
			{
				singleClearStreak = 0;
			}
			singleClearStreak++;
			lastSingleClearTime = Time.time;
			if (singleClearStreak >= config.ComboStartStreak)
			{
				triggeredComboNumber = singleClearStreak - config.ComboStartStreak + 1;
				return true;
			}
			return false;
		}

		private AudioClip GetClipForContext(FeedbackContext context, EventSoundConfig config, int normalComboCount, bool isTriggeredCombo, int triggeredComboNumber)
		{
			if (!string.IsNullOrEmpty(context.BlockTypeId) && config.BlockSounds != null)
			{
				foreach (BlockSoundMapping mapping in config.BlockSounds)
				{
					if (mapping?.BlockTypeId == context.BlockTypeId && mapping.Clip != null)
					{
						return mapping.Clip;
					}
				}
			}
			if (isTriggeredCombo && config.TriggeredComboSounds != null)
			{
				AudioClip comboClip = GetMappedClip(config.TriggeredComboSounds, triggeredComboNumber);
				if (comboClip != null)
				{
					return comboClip;
				}
			}
			if ((context.EventType == GameEventType.Combo || context.EventType == GameEventType.LinesCleared) && config.ComboSounds != null)
			{
				int countToCheck = (config.UseComboProgression ? normalComboCount : context.ComboCount);
				foreach (ComboSoundMapping mapping2 in config.ComboSounds)
				{
					if (mapping2 != null && !(mapping2.Clip == null))
					{
						bool minMatch = countToCheck >= mapping2.MinCombo;
						bool maxMatch = mapping2.MaxCombo <= 0 || countToCheck <= mapping2.MaxCombo;
						if (minMatch && maxMatch)
						{
							return mapping2.Clip;
						}
					}
				}
			}
			return config.DefaultClip;
		}

		private AudioClip GetMappedClip(List<ComboSoundMapping> mappings, int count)
		{
			if (mappings == null || mappings.Count == 0)
			{
				return null;
			}
			foreach (ComboSoundMapping mapping in mappings)
			{
				if (mapping != null && !(mapping.Clip == null))
				{
					bool minMatch = count >= mapping.MinCombo;
					bool maxMatch = mapping.MaxCombo <= 0 || count <= mapping.MaxCombo;
					if (minMatch && maxMatch)
					{
						return mapping.Clip;
					}
				}
			}
			return null;
		}

		public void ResetComboProgress(GameEventType eventType)
		{
			comboCounts[eventType] = 0;
			lastTriggerTimes[eventType] = -999f;
		}

		private IEnumerator PlayDelayed(AudioClip clip, float volume, float delay)
		{
			yield return new WaitForSeconds(delay);
			PlaySound(clip, volume);
		}

		private void PlaySound(AudioClip clip, float volume)
		{
			if (!(clip == null))
			{
				float pitch = (enablePitchVariation ? (1f + Random.Range(0f - pitchVariationRange, pitchVariationRange)) : 1f);
				float finalVolume = volume;
				if (respectGlobalMute)
				{
					finalVolume *= globalVolume;
				}
				PlayLunaSoundNow(clip, finalVolume, pitch);
			}
		}

		private void InitializePool()
		{
			int targetPoolSize = 5;
			targetPoolSize = 15;
			while (audioSources.Count < targetPoolSize)
			{
				CreateSource();
			}
		}

		private AudioSource CreateSource()
		{
			AudioSource source = base.gameObject.AddComponent<AudioSource>();
			source.playOnAwake = false;
			audioSources.Add(source);
			return source;
		}

		private AudioSource GetAvailableSource()
		{
			if (audioSources.Count == 0)
			{
				InitializePool();
			}
			AudioSource source = audioSources[nextLunaSourceIndex % audioSources.Count];
			nextLunaSourceIndex = (nextLunaSourceIndex + 1) % audioSources.Count;
			if (source == null)
			{
				source = CreateSource();
			}
			return source;
		}

		public void StopAllSounds()
		{
			foreach (AudioSource source in audioSources)
			{
				if ((object)source != null && source.isPlaying)
				{
					source.Stop();
				}
			}
		}

		private void OnDestroy()
		{
			StopAllSounds();
		}
	}
}

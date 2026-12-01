using System.Collections.Generic;
using BlockPuzzle.Feedback;
using UnityEngine;
using UnityEngine.Audio;

namespace MechanicPuzzle.Preview
{
	public class MechanicAudioPlayer : MonoBehaviour
	{
		private sealed class PendingCue
		{
			public MechanicAnimationRequest Request;

			public string AnimationName;

			public MechanicAudioTrigger Trigger;

			public Vector3 WorldPosition;

			public string EventName;

			public float TriggerTime;

			public float QueuedAtTime;
		}

		[SerializeField]
		private MechanicAudioRegistry registry;

		[SerializeField]
		private AudioMixerGroup outputMixerGroup;

		[SerializeField]
		[Min(1f)]
		private int initialPoolSize = 8;

		[SerializeField]
		[Min(1f)]
		private int maxPoolSize = 24;

		[SerializeField]
		[Range(0f, 1f)]
		private float volume = 1f;

		[SerializeField]
		private bool muted;

		private readonly List<AudioSource> sources = new List<AudioSource>();

		private readonly Dictionary<MechanicAudioCue, float> lastPlayTimes = new Dictionary<MechanicAudioCue, float>();

		private readonly Dictionary<string, List<MechanicAudioCue>> loopCuesByOwner = new Dictionary<string, List<MechanicAudioCue>>();

		private readonly Dictionary<MechanicAudioCue, HashSet<string>> loopOwnersByCue = new Dictionary<MechanicAudioCue, HashSet<string>>();

		private readonly Dictionary<MechanicAudioCue, AudioSource> loopSources = new Dictionary<MechanicAudioCue, AudioSource>();

		private const string RegistryResourcePath = "Config/Mechanic/MechanicAudioRegistry";

		private float nextRegistryRetryTime;

		private MechanicAudioRegistry preloadedRegistry;

		private int nextLunaSourceIndex;

		private bool webAudioUnlocked;

		private readonly List<PendingCue> pendingCues = new List<PendingCue>();

		private const float PendingCueRetryInterval = 0.1f;

		private float nextPendingCueRetryTime;

		private float replayingPendingCueQueuedAtTime = -1f;

		public static MechanicAudioPlayer Instance { get; private set; }

		public MechanicAudioRegistry Registry
		{
			get
			{
				return registry;
			}
			set
			{
				registry = value;
				PreloadRegistryClips();
			}
		}

		public float Volume
		{
			get
			{
				return volume;
			}
			set
			{
				volume = Mathf.Clamp01(value);
			}
		}

		public bool Muted
		{
			get
			{
				return muted;
			}
			set
			{
				muted = value;
			}
		}

		private void Awake()
		{
			if (Instance != null && Instance != this)
			{
				Object.Destroy(base.gameObject);
				return;
			}
			Instance = this;
			int poolSize = Mathf.Max(1, initialPoolSize);
			for (int i = 0; i < poolSize; i++)
			{
				CreateSource();
			}
			PreloadRegistryClips();
		}

		private void Update()
		{
			if (registry == null && Time.unscaledTime >= nextRegistryRetryTime)
			{
				nextRegistryRetryTime = Time.unscaledTime + 0.25f;
				registry = Resources.Load<MechanicAudioRegistry>("Config/Mechanic/MechanicAudioRegistry");
				PreloadRegistryClips();
				FlushPendingCues();
			}
			if (registry != null && pendingCues.Count > 0 && Time.unscaledTime >= nextPendingCueRetryTime)
			{
				nextPendingCueRetryTime = Time.unscaledTime + 0.1f;
				FlushPendingCues();
			}
		}

		public void UnlockWebAudioFromUserGesture()
		{
			if (!webAudioUnlocked)
			{
				if (registry == null)
				{
					registry = Resources.Load<MechanicAudioRegistry>("Config/Mechanic/MechanicAudioRegistry");
				}
				PreloadRegistryClips();
				AudioClip warmupClip = FindFirstRegisteredClip();
				if (!(warmupClip == null))
				{
					AudioSource source = GetAvailableSource();
					source.pitch = 1f;
					source.PlayOneShot(warmupClip, 0.0001f);
					webAudioUnlocked = true;
				}
			}
		}

		private void PreloadRegistryClips()
		{
			if (registry == null || registry == preloadedRegistry || registry.bindings == null)
			{
				return;
			}
			preloadedRegistry = registry;
			for (int bindingIndex = 0; bindingIndex < registry.bindings.Count; bindingIndex++)
			{
				MechanicAudioBinding binding = registry.bindings[bindingIndex];
				if (binding?.cues == null)
				{
					continue;
				}
				for (int cueIndex = 0; cueIndex < binding.cues.Count; cueIndex++)
				{
					MechanicAudioCue cue = binding.cues[cueIndex];
					if (cue?.clips == null)
					{
						continue;
					}
					for (int clipIndex = 0; clipIndex < cue.clips.Count; clipIndex++)
					{
						AudioClip clip = cue.clips[clipIndex];
						if (clip != null)
						{
						}
					}
				}
			}
			FlushPendingCues();
		}

		private void QueuePendingCue(MechanicAnimationRequest request, string animationName, MechanicAudioTrigger trigger, Vector3 worldPosition, string eventName, float triggerTime)
		{
			if (pendingCues.Count >= 8)
			{
				pendingCues.RemoveAt(0);
			}
			pendingCues.Add(new PendingCue
			{
				Request = request,
				AnimationName = animationName,
				Trigger = trigger,
				WorldPosition = worldPosition,
				EventName = eventName,
				TriggerTime = triggerTime,
				QueuedAtTime = ((replayingPendingCueQueuedAtTime >= 0f) ? replayingPendingCueQueuedAtTime : Time.unscaledTime)
			});
		}

		private void FlushPendingCues()
		{
			if (registry == null || pendingCues.Count == 0)
			{
				return;
			}
			List<PendingCue> queued = new List<PendingCue>(pendingCues);
			pendingCues.Clear();
			for (int i = 0; i < queued.Count; i++)
			{
				PendingCue pending = queued[i];
				replayingPendingCueQueuedAtTime = pending.QueuedAtTime;
				try
				{
					Play(pending.Request, pending.AnimationName, pending.Trigger, pending.WorldPosition, pending.EventName, pending.TriggerTime);
				}
				finally
				{
					replayingPendingCueQueuedAtTime = -1f;
				}
			}
		}

		private AudioClip FindFirstRegisteredClip()
		{
			if (registry?.bindings == null)
			{
				return null;
			}
			for (int bindingIndex = 0; bindingIndex < registry.bindings.Count; bindingIndex++)
			{
				MechanicAudioBinding binding = registry.bindings[bindingIndex];
				if (binding?.cues == null)
				{
					continue;
				}
				for (int cueIndex = 0; cueIndex < binding.cues.Count; cueIndex++)
				{
					MechanicAudioCue cue = binding.cues[cueIndex];
					if (cue?.clips == null)
					{
						continue;
					}
					for (int clipIndex = 0; clipIndex < cue.clips.Count; clipIndex++)
					{
						if (cue.clips[clipIndex] != null)
						{
							return cue.clips[clipIndex];
						}
					}
				}
			}
			return null;
		}

		public void Play(MechanicAnimationRequest request, string animationName, MechanicAudioTrigger trigger, Vector3 worldPosition, string eventName = null, float triggerTime = -1f)
		{
			if (registry == null)
			{
				registry = Resources.Load<MechanicAudioRegistry>("Config/Mechanic/MechanicAudioRegistry");
				PreloadRegistryClips();
			}
			if (muted)
			{
				return;
			}
			if (registry == null)
			{
				QueuePendingCue(request, animationName, trigger, worldPosition, eventName, triggerTime);
				return;
			}
			MechanicAudioBinding binding = registry.Resolve(request, animationName);
			if (binding?.cues == null)
			{
				return;
			}
			for (int i = 0; i < binding.cues.Count; i++)
			{
				MechanicAudioCue cue = binding.cues[i];
				if (cue != null && cue.enabled && cue.trigger == trigger && (trigger != MechanicAudioTrigger.SpineEvent || !(cue.eventName != eventName)) && (trigger != MechanicAudioTrigger.AnimationTime || Mathf.Approximately(cue.time, triggerTime)))
				{
					PlayCue(cue, worldPosition);
				}
			}
		}

		public void SetLoopActive(string ownerKey, MechanicAnimationRequest request, string animationName, Vector3 worldPosition, bool active)
		{
			if (string.IsNullOrEmpty(ownerKey))
			{
				return;
			}
			if (!active)
			{
				StopOwnerLoops(ownerKey);
			}
			else
			{
				if (muted || registry == null || loopCuesByOwner.ContainsKey(ownerKey))
				{
					return;
				}
				MechanicAudioBinding binding = registry.Resolve(request, animationName);
				if (binding?.cues == null)
				{
					return;
				}
				List<MechanicAudioCue> ownerCues = new List<MechanicAudioCue>();
				for (int i = 0; i < binding.cues.Count; i++)
				{
					MechanicAudioCue cue = binding.cues[i];
					if (cue == null || !cue.enabled || !cue.loop || cue.trigger != 0)
					{
						continue;
					}
					ownerCues.Add(cue);
					if (!loopOwnersByCue.TryGetValue(cue, out var owners))
					{
						owners = new HashSet<string>();
						loopOwnersByCue[cue] = owners;
					}
					if (owners.Add(ownerKey) && !loopSources.ContainsKey(cue))
					{
						AudioClip clip = cue.ChooseClip();
						if (!(clip == null))
						{
							AudioSource source = GetAvailableSource();
							ConfigureSource(source, cue, worldPosition);
							source.clip = clip;
							source.loop = true;
							source.volume = cue.volume * volume;
							source.Play();
							loopSources[cue] = source;
						}
					}
				}
				if (ownerCues.Count > 0)
				{
					loopCuesByOwner[ownerKey] = ownerCues;
				}
			}
		}

		public List<float> GetTimedCueTimes(MechanicAnimationRequest request, string animationName)
		{
			List<float> times = new List<float>();
			if (registry == null)
			{
				return times;
			}
			MechanicAudioBinding binding = registry.Resolve(request, animationName);
			if (binding?.cues == null)
			{
				return times;
			}
			for (int i = 0; i < binding.cues.Count; i++)
			{
				MechanicAudioCue cue = binding.cues[i];
				if (cue != null && cue.enabled && cue.trigger == MechanicAudioTrigger.AnimationTime && !times.Contains(cue.time))
				{
					times.Add(Mathf.Max(0f, cue.time));
				}
			}
			return times;
		}

		private void PlayCue(MechanicAudioCue cue, Vector3 worldPosition)
		{
			if (!cue.loop && (!(cue.cooldown > 0f) || !lastPlayTimes.TryGetValue(cue, out var lastPlayTime) || !(Time.unscaledTime - lastPlayTime < cue.cooldown)))
			{
				AudioClip clip = cue.ChooseClip();
				if (!(clip == null))
				{
					SoundFeedbackPlayer.PlayOneShotThroughSharedWebPath(clip, cue.volume * volume, GetCuePitch(cue));
					lastPlayTimes[cue] = Time.unscaledTime;
				}
			}
		}

		private static float GetCuePitch(MechanicAudioCue cue)
		{
			return Random.Range(Mathf.Min(cue.pitchRange.x, cue.pitchRange.y), Mathf.Max(cue.pitchRange.x, cue.pitchRange.y));
		}

		private void ConfigureSource(AudioSource source, MechanicAudioCue cue, Vector3 worldPosition)
		{
			source.loop = false;
			source.clip = null;
			source.volume = 1f;
			source.spatialBlend = cue.spatialBlend;
			if (cue.spatialBlend > 0f)
			{
				source.transform.position = worldPosition;
			}
			source.pitch = GetCuePitch(cue);
		}

		private void StopOwnerLoops(string ownerKey)
		{
			if (!loopCuesByOwner.TryGetValue(ownerKey, out var cues))
			{
				return;
			}
			loopCuesByOwner.Remove(ownerKey);
			for (int i = 0; i < cues.Count; i++)
			{
				MechanicAudioCue cue = cues[i];
				if (!loopOwnersByCue.TryGetValue(cue, out var owners))
				{
					continue;
				}
				owners.Remove(ownerKey);
				if (owners.Count <= 0)
				{
					loopOwnersByCue.Remove(cue);
					if (loopSources.TryGetValue(cue, out var source))
					{
						source.Stop();
						source.loop = false;
						source.clip = null;
						loopSources.Remove(cue);
					}
				}
			}
		}

		private AudioSource GetAvailableSource()
		{
			if (sources.Count == 0)
			{
				return CreateSource();
			}
			AudioSource lunaSource = sources[nextLunaSourceIndex % sources.Count];
			nextLunaSourceIndex = (nextLunaSourceIndex + 1) % sources.Count;
			return lunaSource;
		}

		private AudioSource CreateSource()
		{
			AudioSource source = base.gameObject.AddComponent<AudioSource>();
			source.playOnAwake = false;
			source.outputAudioMixerGroup = outputMixerGroup;
			sources.Add(source);
			return source;
		}

		private void OnDestroy()
		{
			foreach (AudioSource source in loopSources.Values)
			{
				if (source != null)
				{
					source.Stop();
				}
			}
			loopSources.Clear();
			loopOwnersByCue.Clear();
			loopCuesByOwner.Clear();
			if (Instance == this)
			{
				Instance = null;
			}
		}
	}
}

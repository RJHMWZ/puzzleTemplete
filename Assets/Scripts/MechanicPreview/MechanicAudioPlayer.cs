using System.Collections.Generic;
using BlockPuzzle.Feedback;
using UnityEngine;
using UnityEngine.Audio;

namespace MechanicPuzzle.Preview
{
    public class MechanicAudioPlayer : MonoBehaviour
    {
        public static MechanicAudioPlayer Instance { get; private set; }

        [SerializeField] private MechanicAudioRegistry registry;
        [SerializeField] private AudioMixerGroup outputMixerGroup;
        [SerializeField, Min(1)] private int initialPoolSize = 8;
        [SerializeField, Min(1)] private int maxPoolSize = 24;
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField] private bool muted;

        private readonly List<AudioSource> sources = new List<AudioSource>();
        private readonly Dictionary<MechanicAudioCue, float> lastPlayTimes =
            new Dictionary<MechanicAudioCue, float>();
        private readonly Dictionary<string, List<MechanicAudioCue>> loopCuesByOwner =
            new Dictionary<string, List<MechanicAudioCue>>();
        private readonly Dictionary<MechanicAudioCue, HashSet<string>> loopOwnersByCue =
            new Dictionary<MechanicAudioCue, HashSet<string>>();
        private readonly Dictionary<MechanicAudioCue, AudioSource> loopSources =
            new Dictionary<MechanicAudioCue, AudioSource>();
        private const string RegistryResourcePath = "Config/Mechanic/MechanicAudioRegistry";
        private float nextRegistryRetryTime;
        private MechanicAudioRegistry preloadedRegistry;
#if UNITY_LUNA
        // Match SoundFeedbackPlayer's proven WebGL path: initialized AudioSource
        // components plus deterministic round-robin selection.
        private int nextLunaSourceIndex;
        private bool webAudioUnlocked;
        private readonly List<PendingCue> pendingCues = new List<PendingCue>();
        private const float PendingCueRetryInterval = 0.1f;
        private float nextPendingCueRetryTime;
        private float replayingPendingCueQueuedAtTime = -1f;

        /// <summary>
        /// A cue that arrived before the audio registry finished loading. Luna
        /// can finish the Resources/complex-asset bundle after the scene's
        /// Start() callback, so the very first gameplay cues would otherwise be
        /// discarded permanently and the level would start in silence.
        /// </summary>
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
#endif

        public MechanicAudioRegistry Registry
        {
            get => registry;
            set
            {
                registry = value;
                PreloadRegistryClips();
            }
        }

        public float Volume
        {
            get => volume;
            set => volume = Mathf.Clamp01(value);
        }

        public bool Muted
        {
            get => muted;
            set => muted = value;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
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
            // Luna can finish the Resources/complex-asset bundle after the
            // scene's Start() callback.  The first interaction used to see a
            // null registry and its cue was discarded permanently; a refresh
            // appeared to fix audio only because the bundle was then cached.
            // Retry lazily until the registry becomes available, without
            // touching the user's mute setting or adding per-frame logging.
            if (registry == null && Time.unscaledTime >= nextRegistryRetryTime)
            {
                nextRegistryRetryTime = Time.unscaledTime + 0.25f;
                registry = Resources.Load<MechanicAudioRegistry>(RegistryResourcePath);
                PreloadRegistryClips();
#if UNITY_LUNA
                FlushPendingCues();
#endif
            }

#if UNITY_LUNA
            if (registry != null
                && pendingCues.Count > 0
                && Time.unscaledTime >= nextPendingCueRetryTime)
            {
                nextPendingCueRetryTime = Time.unscaledTime + PendingCueRetryInterval;
                FlushPendingCues();
            }
#endif
        }

        /// <summary>
        /// Primes Luna audio from the first gameplay interaction. InputHandler
        /// is frame-polled, so this is not itself a browser DOM unlock callback;
        /// the native Luna listener performs the actual context resume. Keep
        /// the priming cue on PlayOneShot so it can wait for that resume without
        /// entering Luna's clip + Play pause/resume-offset path.
        /// </summary>
        public void UnlockWebAudioFromUserGesture()
        {
#if UNITY_LUNA
            if (webAudioUnlocked)
            {
                return;
            }

            if (registry == null)
            {
                registry = Resources.Load<MechanicAudioRegistry>(RegistryResourcePath);
            }

            PreloadRegistryClips();
            AudioClip warmupClip = FindFirstRegisteredClip();
            if (warmupClip == null)
            {
                return;
            }

            AudioSource source = GetAvailableSource();
            source.pitch = 1f;
            source.PlayOneShot(warmupClip, 0.0001f);
            webAudioUnlocked = true;
#endif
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
                            // Luna's AudioClip shim does not expose Unity's
                            // optional LoadAudioData API. Registration itself
                            // is enough to keep the clip in the exported
                            // resource closure; decode happens on playback.
                        }
                    }
                }
            }

#if UNITY_LUNA
            FlushPendingCues();
#endif
        }

#if UNITY_LUNA
        private void QueuePendingCue(
            MechanicAnimationRequest request,
            string animationName,
            MechanicAudioTrigger trigger,
            Vector3 worldPosition,
            string eventName,
            float triggerTime)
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
                QueuedAtTime = replayingPendingCueQueuedAtTime >= 0f
                    ? replayingPendingCueQueuedAtTime
                    : Time.unscaledTime
            });
        }

        private void FlushPendingCues()
        {
            if (registry == null
                || pendingCues.Count == 0)
            {
                return;
            }

            var queued = new List<PendingCue>(pendingCues);
            pendingCues.Clear();
            for (int i = 0; i < queued.Count; i++)
            {
                PendingCue pending = queued[i];
                replayingPendingCueQueuedAtTime = pending.QueuedAtTime;
                try
                {
                    Play(
                        pending.Request,
                        pending.AnimationName,
                        pending.Trigger,
                        pending.WorldPosition,
                        pending.EventName,
                        pending.TriggerTime);
                }
                finally
                {
                    replayingPendingCueQueuedAtTime = -1f;
                }
            }
        }
#endif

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

        public void Play(
            MechanicAnimationRequest request,
            string animationName,
            MechanicAudioTrigger trigger,
            Vector3 worldPosition,
            string eventName = null,
            float triggerTime = -1f)
        {
            if (registry == null)
            {
                registry = Resources.Load<MechanicAudioRegistry>(RegistryResourcePath);
                PreloadRegistryClips();
            }

            if (muted)
            {
                return;
            }

#if UNITY_LUNA
            if (registry == null)
            {
                // The registry bundle may still be downloading on first load.
                // Keep the cue and replay it when that real dependency is ready.
                QueuePendingCue(request, animationName, trigger, worldPosition, eventName, triggerTime);
                return;
            }
#else
            if (registry == null)
            {
                return;
            }
#endif

            MechanicAudioBinding binding = registry.Resolve(request, animationName);
            if (binding?.cues == null)
            {
                return;
            }

            for (int i = 0; i < binding.cues.Count; i++)
            {
                MechanicAudioCue cue = binding.cues[i];
                if (cue == null
                    || !cue.enabled
                    || cue.trigger != trigger
                    || (trigger == MechanicAudioTrigger.SpineEvent
                        && cue.eventName != eventName)
                    || (trigger == MechanicAudioTrigger.AnimationTime
                        && !Mathf.Approximately(cue.time, triggerTime)))
                {
                    continue;
                }

                PlayCue(cue, worldPosition);
            }
        }

        public void SetLoopActive(
            string ownerKey,
            MechanicAnimationRequest request,
            string animationName,
            Vector3 worldPosition,
            bool active)
        {
            if (string.IsNullOrEmpty(ownerKey))
            {
                return;
            }

            if (!active)
            {
                StopOwnerLoops(ownerKey);
                return;
            }

            if (muted || registry == null || loopCuesByOwner.ContainsKey(ownerKey))
            {
                return;
            }

            MechanicAudioBinding binding = registry.Resolve(request, animationName);
            if (binding?.cues == null)
            {
                return;
            }

            var ownerCues = new List<MechanicAudioCue>();
            for (int i = 0; i < binding.cues.Count; i++)
            {
                MechanicAudioCue cue = binding.cues[i];
                if (cue == null
                    || !cue.enabled
                    || !cue.loop
                    || cue.trigger != MechanicAudioTrigger.AnimationStart)
                {
                    continue;
                }

                ownerCues.Add(cue);
                if (!loopOwnersByCue.TryGetValue(cue, out HashSet<string> owners))
                {
                    owners = new HashSet<string>();
                    loopOwnersByCue[cue] = owners;
                }

                if (!owners.Add(ownerKey))
                {
                    continue;
                }

                if (loopSources.ContainsKey(cue))
                {
                    continue;
                }

                AudioClip clip = cue.ChooseClip();
                if (clip == null)
                {
                    continue;
                }

                AudioSource source = GetAvailableSource();
                ConfigureSource(source, cue, worldPosition);
                source.clip = clip;
                source.loop = true;
                source.volume = cue.volume * volume;
                source.Play();
                loopSources[cue] = source;
            }

            if (ownerCues.Count > 0)
            {
                loopCuesByOwner[ownerKey] = ownerCues;
            }
        }

        public List<float> GetTimedCueTimes(
            MechanicAnimationRequest request,
            string animationName)
        {
            var times = new List<float>();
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
                if (cue == null
                    || !cue.enabled
                    || cue.trigger != MechanicAudioTrigger.AnimationTime
                    || times.Contains(cue.time))
                {
                    continue;
                }

                times.Add(Mathf.Max(0f, cue.time));
            }

            return times;
        }

        private void PlayCue(MechanicAudioCue cue, Vector3 worldPosition)
        {
            if (cue.loop)
            {
                return;
            }

            if (cue.cooldown > 0f
                && lastPlayTimes.TryGetValue(cue, out float lastPlayTime)
                && Time.unscaledTime - lastPlayTime < cue.cooldown)
            {
                return;
            }

            AudioClip clip = cue.ChooseClip();
            if (clip == null)
            {
                return;
            }

#if UNITY_LUNA
            SoundFeedbackPlayer.PlayOneShotThroughSharedWebPath(
                clip,
                cue.volume * volume,
                GetCuePitch(cue));
#else
            AudioSource source = GetAvailableSource();
            ConfigureSource(source, cue, worldPosition);
            source.PlayOneShot(clip, cue.volume * volume);
#endif
            lastPlayTimes[cue] = Time.unscaledTime;
        }

        private static float GetCuePitch(MechanicAudioCue cue)
        {
            return Random.Range(
                Mathf.Min(cue.pitchRange.x, cue.pitchRange.y),
                Mathf.Max(cue.pitchRange.x, cue.pitchRange.y));
        }

        private void ConfigureSource(
            AudioSource source,
            MechanicAudioCue cue,
            Vector3 worldPosition)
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
            if (!loopCuesByOwner.TryGetValue(ownerKey, out List<MechanicAudioCue> cues))
            {
                return;
            }

            loopCuesByOwner.Remove(ownerKey);
            for (int i = 0; i < cues.Count; i++)
            {
                MechanicAudioCue cue = cues[i];
                if (!loopOwnersByCue.TryGetValue(cue, out HashSet<string> owners))
                {
                    continue;
                }

                owners.Remove(ownerKey);
                if (owners.Count > 0)
                {
                    continue;
                }

                loopOwnersByCue.Remove(cue);
                if (loopSources.TryGetValue(cue, out AudioSource source))
                {
                    source.Stop();
                    source.loop = false;
                    source.clip = null;
                    loopSources.Remove(cue);
                }
            }
        }

        private AudioSource GetAvailableSource()
        {
#if UNITY_LUNA
            if (sources.Count == 0)
            {
                return CreateSource();
            }

            AudioSource lunaSource = sources[nextLunaSourceIndex % sources.Count];
            nextLunaSourceIndex = (nextLunaSourceIndex + 1) % sources.Count;
            return lunaSource;
#else
            for (int i = 0; i < sources.Count; i++)
            {
                if (sources[i] != null && !sources[i].isPlaying)
                {
                    return sources[i];
                }
            }

            if (sources.Count < Mathf.Max(initialPoolSize, maxPoolSize))
            {
                return CreateSource();
            }

            AudioSource source = sources[0];
            source.Stop();
            return source;
#endif
        }

        private AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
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

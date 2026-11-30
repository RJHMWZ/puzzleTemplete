using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 方块类型到音效的映射
    /// </summary>
    [Serializable]
    public class BlockSoundMapping
    {
        public string BlockTypeId;
        public AudioClip Clip;
    }
    
    /// <summary>
    /// 连击数到音效的映射
    /// </summary>
    [Serializable]
    public class ComboSoundMapping
    {
        [Tooltip("最小连击数（包含）")]
        public int MinCombo;
        [Tooltip("最大连击数（包含，0表示无上限）")]
        public int MaxCombo;
        public AudioClip Clip;
    }
    
    /// <summary>
    /// 事件音效配置 - 为每个事件类型配置独立的音效
    /// </summary>
    [Serializable]
    public class EventSoundConfig
    {
        [Tooltip("触发事件类型")]
        public GameEventType EventType;
        
        [Tooltip("是否启用")]
        public bool Enabled = true;
        
        [Tooltip("默认音效")]
        public AudioClip DefaultClip;
        
        [Tooltip("音量")]
        [Range(0f, 1f)]
        public float Volume = 1f;
        
        [Tooltip("播放延迟")]
        public float Delay = 0f;
        
        [Tooltip("播放前停止所有其他音效（用于胜利/失败等高优先级音效）")]
        public bool StopOthersBeforePlay = false;
        
        [Tooltip("方块类型音效映射（可选）")]
        public List<BlockSoundMapping> BlockSounds = new List<BlockSoundMapping>();
        
        [Tooltip("连击/消除行数音效映射（对 Combo 和 LinesCleared 事件有效）")]
        public List<ComboSoundMapping> ComboSounds = new List<ComboSoundMapping>();

        // 与客户端 SoundFeedbackPlayer 协议保持一致。
        // 旧的 puzzleTemplate 场景未序列化这些字段，默认值保持旧配置行为。
        [Header("客户端连续触发设置")]
        [Tooltip("是否按事件连续触发次数选择音效")]
        public bool UseComboProgression = false;

        [Tooltip("连续触发时间窗口（0 表示只接受同一帧内的连续触发）")]
        public float ComboResetTime = 1.5f;

        [Tooltip("是否启用基于连续单消次数的 Combo 替换音效")]
        public bool UseTriggeredComboOverride = false;

        [Tooltip("触发 Combo 所需的最少连续单消次数")]
        public int ComboStartStreak = 3;

        [Tooltip("客户端 Combo 替换音效映射")]
        public List<ComboSoundMapping> TriggeredComboSounds = new List<ComboSoundMapping>();
    }
    
    /// <summary>
    /// 音效播放器 - 支持多事件监听，每个事件可单独配置
    /// </summary>
    public class SoundFeedbackPlayer : MonoBehaviour
    {
        [Header("事件音效配置")]
        [SerializeField] private List<EventSoundConfig> eventConfigs = new List<EventSoundConfig>();
        
        [Header("全局设置")]
        [SerializeField] private bool enablePitchVariation = false;
        [SerializeField] private float pitchVariationRange = 0.1f;
        [SerializeField] private bool respectGlobalMute = true;
        
        // AudioSource 池
        private List<AudioSource> audioSources = new List<AudioSource>();
        private const int INITIAL_POOL_SIZE = 5;
        private const int MAX_POOL_SIZE = 15;
        private int nextLunaSourceIndex;
#if UNITY_LUNA
        private static readonly HashSet<SoundFeedbackPlayer> activeLunaPlayers =
            new HashSet<SoundFeedbackPlayer>();
#endif

        // 客户端连续触发状态。仅当场景配置启用对应开关时参与选音，
        // 因此不会改变 1004 等旧场景的 ComboSounds 行为。
        private readonly Dictionary<GameEventType, int> comboCounts = new Dictionary<GameEventType, int>();
        private readonly Dictionary<GameEventType, float> lastTriggerTimes = new Dictionary<GameEventType, float>();
        private int singleClearStreak = 0;
        private float lastSingleClearTime = -999f;

        [Header("单消 Combo 判定")]
        [SerializeField] private bool enableSingleClearComboTracking = true;
        [SerializeField] private float singleClearComboResetTime = 999f;
        
        // 全局静态控制
        private static bool globalMuted = false;
        private static float globalVolume = 1f;
        
        public static bool GlobalMuted
        {
            get => globalMuted;
            set => globalMuted = value;
        }
        
        public static float GlobalVolume
        {
            get => globalVolume;
            set => globalVolume = Mathf.Clamp01(value);
        }
        
        private void Awake()
        {
            InitializePool();
        }
        
        private void OnEnable()
        {
            FeedbackDispatcher.Register(this);
#if UNITY_LUNA
            activeLunaPlayers.Add(this);
#endif
        }
        
        private void OnDisable()
        {
            FeedbackDispatcher.Unregister(this);
#if UNITY_LUNA
            activeLunaPlayers.Remove(this);
#endif
        }

        /// <summary>
        /// Prepares the AudioSource pool when gameplay first observes pointer
        /// input. Luna's native DOM listener owns the actual AudioContext resume;
        /// this frame-polled callback only makes the one-shot path ready.
        /// </summary>
        public static void UnlockWebAudioFromUserGestureForAll()
        {
#if UNITY_LUNA
            foreach (SoundFeedbackPlayer player in activeLunaPlayers)
            {
                if (player != null)
                {
                    player.InitializePool();
                }
            }
#endif
        }

        /// <summary>
        /// Shared Luna one-shot entry used by line-clear art and mechanic cues.
        /// It intentionally uses the active SoundFeedbackPlayer AudioSource pool,
        /// which is the exact route used by the working pickup sound.
        /// </summary>
        public static void PlayOneShotThroughSharedWebPath(
            AudioClip clip,
            float volume,
            float pitch = 1f)
        {
#if UNITY_LUNA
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
                return;
            }
#endif
        }

#if UNITY_LUNA
        private void PlayLunaSoundNow(AudioClip clip, float volume, float pitch)
        {
            AudioSource source = GetAvailableSource();
            source.pitch = pitch;
            // Keep the client's one-shot path. Luna's clip + Play path pauses a
            // newly-started SoundInstance while the first AudioContext is still
            // suspended, then resumes it from Time.unscaledTime. For short SFX
            // that offset is already past the clip and the first cue is silent.
            // PlayOneShot queues the decoded BufferSource until the context is
            // resumed and also preserves overlapping placement/clear/art cues.
            source.PlayOneShot(clip, volume);
        }
#endif
        
        /// <summary>
        /// 检查是否可以处理该事件
        /// </summary>
        public bool CanPlay(FeedbackContext context)
        {
            if (context == null) return false;
            
            // 检查是否有匹配的事件配置
            foreach (var config in eventConfigs)
            {
                if (config != null && config.Enabled && config.EventType == context.EventType)
                {
                    return true;
                }
            }
            return false;
        }
        
        /// <summary>
        /// 播放音效
        /// </summary>
        public void Play(FeedbackContext context)
        {
            if (context == null) return;
            if (respectGlobalMute && globalMuted) return;
            
            // 查找匹配的事件配置
            EventSoundConfig config = GetConfig(context.EventType);
            
            if (config == null) return;
            
            // 高优先级音效：播放前停止所有其他音效
            if (config.StopOthersBeforePlay)
            {
                StopAllGameSounds();
            }
            
            int normalComboCount = UpdateAndGetComboCount(config, context.EventType);
            int triggeredComboNumber;
            bool isTriggeredCombo = TryUpdateTriggeredComboState(context, config, out triggeredComboNumber);

            AudioClip clip = GetClipForContext(context, config, normalComboCount, isTriggeredCombo, triggeredComboNumber);
            if (clip == null) return;
            
            if (config.Delay > 0)
            {
                StartCoroutine(PlayDelayed(clip, config.Volume, config.Delay));
            }
            else
            {
                PlaySound(clip, config.Volume);
            }
        }
        
        /// <summary>
        /// 停止所有游戏音效（所有 SoundFeedbackPlayer 实例）
        /// </summary>
        private static void StopAllGameSounds()
        {
            var players = FindObjectsOfType<SoundFeedbackPlayer>();
            foreach (var player in players)
            {
                player.StopAllSounds();
            }
        }

        
        private EventSoundConfig GetConfig(GameEventType eventType)
        {
            foreach (var config in eventConfigs)
            {
                if (config != null && config.Enabled && config.EventType == eventType)
                {
                    return config;
                }
            }

            return null;
        }

        /// <summary>
        /// 客户端的普通连续触发计数。
        /// 未启用时返回 1，由旧版 puzzleTemplate 配置继续使用 context.ComboCount。
        /// </summary>
        private int UpdateAndGetComboCount(EventSoundConfig config, GameEventType eventType)
        {
            if (config == null || !config.UseComboProgression)
            {
                return 1;
            }

            float now = Time.time;
            comboCounts.TryGetValue(eventType, out int currentCount);
            lastTriggerTimes.TryGetValue(eventType, out float lastTime);

            if (lastTime <= 0f || now - lastTime > config.ComboResetTime)
            {
                currentCount = 1;
            }
            else
            {
                currentCount++;
            }

            comboCounts[eventType] = currentCount;
            lastTriggerTimes[eventType] = now;
            return currentCount;
        }

        /// <summary>
        /// 客户端的连续单消 Combo 判定。
        /// </summary>
        private bool TryUpdateTriggeredComboState(
            FeedbackContext context,
            EventSoundConfig config,
            out int triggeredComboNumber)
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

            if (singleClearComboResetTime > 0f &&
                Time.time - lastSingleClearTime > singleClearComboResetTime)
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

        private AudioClip GetClipForContext(
            FeedbackContext context,
            EventSoundConfig config,
            int normalComboCount,
            bool isTriggeredCombo,
            int triggeredComboNumber)
        {
            // 优先检查方块类型映射
            if (!string.IsNullOrEmpty(context.BlockTypeId) && config.BlockSounds != null)
            {
                foreach (var mapping in config.BlockSounds)
                {
                    if (mapping?.BlockTypeId == context.BlockTypeId && mapping.Clip != null)
                    {
                        return mapping.Clip;
                    }
                }
            }

            // 客户端的连续单消 Combo 替换音效。
            if (isTriggeredCombo && config.TriggeredComboSounds != null)
            {
                AudioClip comboClip = GetMappedClip(config.TriggeredComboSounds, triggeredComboNumber);
                if (comboClip != null)
                {
                    return comboClip;
                }
            }
            
            // 检查连击数映射
            if ((context.EventType == GameEventType.Combo || context.EventType == GameEventType.LinesCleared) && config.ComboSounds != null)
            {
                // 启用客户端连续计数时使用播放器计数；旧场景保持原来的 context.ComboCount。
                int countToCheck = config.UseComboProgression ? normalComboCount : context.ComboCount;
                foreach (var mapping in config.ComboSounds)
                {
                    if (mapping == null || mapping.Clip == null) continue;

                    bool minMatch = countToCheck >= mapping.MinCombo;
                    bool maxMatch = mapping.MaxCombo <= 0 || countToCheck <= mapping.MaxCombo;
                    
                    if (minMatch && maxMatch)
                    {
                        return mapping.Clip;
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

            foreach (var mapping in mappings)
            {
                if (mapping == null || mapping.Clip == null) continue;

                bool minMatch = count >= mapping.MinCombo;
                bool maxMatch = mapping.MaxCombo <= 0 || count <= mapping.MaxCombo;
                if (minMatch && maxMatch)
                {
                    return mapping.Clip;
                }
            }

            return null;
        }

        public void ResetComboProgress(GameEventType eventType)
        {
            comboCounts[eventType] = 0;
            lastTriggerTimes[eventType] = -999f;
        }
        
        private System.Collections.IEnumerator PlayDelayed(AudioClip clip, float volume, float delay)
        {
            yield return new WaitForSeconds(delay);
            PlaySound(clip, volume);
        }
        
        private void PlaySound(AudioClip clip, float volume)
        {
            if (clip == null) return;

            float pitch = enablePitchVariation
                ? 1f + UnityEngine.Random.Range(-pitchVariationRange, pitchVariationRange) 
                : 1f;
            
            float finalVolume = volume;
            if (respectGlobalMute)
            {
                finalVolume *= globalVolume;
            }
            
#if UNITY_LUNA
            PlayLunaSoundNow(clip, finalVolume, pitch);
#else
            var source = GetAvailableSource();
            source.pitch = pitch;
            source.PlayOneShot(clip, finalVolume);
#endif
        }
        
        #region AudioSource 池
        
        private void InitializePool()
        {
            int targetPoolSize = INITIAL_POOL_SIZE;
#if UNITY_LUNA
            // Luna's PlayOneShot never marks its SoundInstance as playing, so
            // AudioSource.isPlaying cannot protect overlapping cues. Pre-create
            // the client's full pool and rotate it explicitly instead.
            targetPoolSize = MAX_POOL_SIZE;
#endif
            while (audioSources.Count < targetPoolSize)
            {
                CreateSource();
            }
        }
        
        private AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            audioSources.Add(source);
            return source;
        }
        
        private AudioSource GetAvailableSource()
        {
#if UNITY_LUNA
            if (audioSources.Count == 0)
            {
                InitializePool();
            }

            // Luna's PlayOneShot leaves isPlaying false and stores only the
            // newest BufferSource on an AudioSource. Reusing that component
            // lets an older one-shot's onended callback stop the newer cue.
            // Rotate across the full 15-source client pool without consulting
            // the invalid state flag.
            AudioSource source = audioSources[nextLunaSourceIndex % audioSources.Count];
            nextLunaSourceIndex = (nextLunaSourceIndex + 1) % audioSources.Count;
            if (source == null)
            {
                source = CreateSource();
            }

            return source;
#else
            foreach (var source in audioSources)
            {
                if (!source.isPlaying) return source;
            }
            
            return audioSources.Count < MAX_POOL_SIZE ? CreateSource() : audioSources[0];
#endif
        }
        
        #endregion
        
        public void StopAllSounds()
        {
            foreach (var source in audioSources)
            {
                if (source?.isPlaying == true) source.Stop();
            }
        }
        
        private void OnDestroy()
        {
            StopAllSounds();
        }
    }
}

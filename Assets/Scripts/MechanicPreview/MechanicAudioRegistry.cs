using System;
using System.Collections.Generic;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
    public enum MechanicAudioTrigger
    {
        AnimationStart,
        SpineEvent,
        AnimationComplete,
        AnimationTime
    }

    [CreateAssetMenu(fileName = "MechanicAudioRegistry", menuName = "Mechanic/Audio Registry")]
    public class MechanicAudioRegistry : ScriptableObject
    {
        public List<MechanicAudioBinding> bindings = new List<MechanicAudioBinding>();

        public MechanicAudioBinding Resolve(
            MechanicAnimationRequest request,
            string animationName)
        {
            MechanicAudioBinding bestMatch = null;
            int bestScore = -1;
            if (bindings == null)
            {
                return null;
            }

            for (int i = 0; i < bindings.Count; i++)
            {
                MechanicAudioBinding binding = bindings[i];
                if (binding == null
                    || !binding.enabled
                    || !binding.TryGetMatchScore(request, animationName, out int score)
                    || score <= bestScore)
                {
                    continue;
                }

                bestMatch = binding;
                bestScore = score;
            }

            return bestMatch;
        }
    }

    [Serializable]
    public class MechanicAudioBinding
    {
        public bool enabled = true;
        public int type;

        [Tooltip("-1 表示匹配该机制的全部 variant")]
        public int variant = -1;

        public MechanicAnimationAction action;

        [Tooltip("-1 表示不限制动画开始前的 HP")]
        public int fromHp = -1;

        [Tooltip("-1 表示不限制动画结束后的 HP")]
        public int toHp = -1;

        [Tooltip("留空表示不限制实际播放的动画名")]
        public string animationName;

        public List<MechanicAudioCue> cues = new List<MechanicAudioCue>();

        public bool TryGetMatchScore(
            MechanicAnimationRequest request,
            string actualAnimationName,
            out int score)
        {
            score = 0;
            if (request.type != type || request.action != action)
            {
                return false;
            }

            if (variant >= 0)
            {
                int requestVariant = request.fromVariant > 0
                    ? request.fromVariant
                    : request.variant;
                if (requestVariant != variant)
                {
                    return false;
                }

                score += 8;
            }

            if (fromHp >= 0)
            {
                if (request.hp != fromHp)
                {
                    return false;
                }

                score += 4;
            }

            if (toHp >= 0)
            {
                if (request.toHp != toHp)
                {
                    return false;
                }

                score += 4;
            }

            if (!string.IsNullOrEmpty(animationName))
            {
                if (!string.Equals(animationName, actualAnimationName, StringComparison.Ordinal))
                {
                    return false;
                }

                score += 16;
            }

            return true;
        }
    }

    [Serializable]
    public class MechanicAudioCue
    {
        public bool enabled = true;
        public MechanicAudioTrigger trigger = MechanicAudioTrigger.AnimationStart;

        [Tooltip("Trigger 为 SpineEvent 时使用")]
        public string eventName;

        [Tooltip("Trigger 为 AnimationTime 时使用，单位为秒")]
        [Min(0f)]
        public float time;

        [Tooltip("持续音效。需要由机制显式开始和停止，例如 Pointer 的预览提示。")]
        public bool loop;

        public List<AudioClip> clips = new List<AudioClip>();

        [Range(0f, 1f)]
        public float volume = 1f;

        public Vector2 pitchRange = Vector2.one;

        [Tooltip("同一个 Cue 两次播放之间的最小时间，0 表示不限制")]
        public float cooldown;

        [Range(0f, 1f)]
        public float spatialBlend;

        public AudioClip ChooseClip()
        {
            if (clips == null || clips.Count == 0)
            {
                return null;
            }

            int start = UnityEngine.Random.Range(0, clips.Count);
            for (int i = 0; i < clips.Count; i++)
            {
                AudioClip clip = clips[(start + i) % clips.Count];
                if (clip != null)
                {
                    return clip;
                }
            }

            return null;
        }
    }
}

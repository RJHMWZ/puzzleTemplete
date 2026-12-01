using System;
using System.Collections.Generic;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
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

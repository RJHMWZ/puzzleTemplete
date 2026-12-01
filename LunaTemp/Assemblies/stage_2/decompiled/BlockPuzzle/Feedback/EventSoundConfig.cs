using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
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
}

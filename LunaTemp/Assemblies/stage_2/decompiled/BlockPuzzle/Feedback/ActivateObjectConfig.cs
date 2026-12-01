using System;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	[Serializable]
	public class ActivateObjectConfig
	{
		[Tooltip("触发此配置的事件类型")]
		public GameEventType eventType;

		[Tooltip("目标物体")]
		public GameObject targetObject;

		[Tooltip("激活行为：Activate=激活, Deactivate=关闭, Toggle=切换")]
		public ActivateAction action = ActivateAction.Activate;

		[Tooltip("激活行为延迟时间（秒）")]
		public float actionDelay = 0f;

		[Tooltip("激活后是否自动延迟恢复")]
		public bool autoRevert = false;

		[Tooltip("自动恢复的延迟时间（秒）")]
		public float revertDelay = 2f;
	}
}

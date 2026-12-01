using System;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[Serializable]
	public class CollectionGoal
	{
		[Tooltip("需要收集的方块类型ID")]
		public string BlockTypeId;

		[Tooltip("需要收集的数量")]
		public int RequiredCount;

		[Tooltip("自定义收集图标。设置后，飞行动画和目标显示都将使用此图片；如果不设置，则使用方块类型对应的图片")]
		public Sprite CustomGoalIcon;

		[Tooltip("收集目标 UI 上显示的图标。为空时使用方块类型图标")]
		public Sprite GoalIconSprite;

		[Tooltip("收集飞行动画使用的图标。为空时优先使用目标 UI 图标，再回退到方块类型图标")]
		public Sprite FlyIconSprite;

		public Sprite IconSprite
		{
			get
			{
				return (GoalIconSprite != null) ? GoalIconSprite : ((FlyIconSprite != null) ? FlyIconSprite : CustomGoalIcon);
			}
			set
			{
				GoalIconSprite = value;
				FlyIconSprite = value;
				CustomGoalIcon = value;
			}
		}

		public Sprite GetIconSprite(BlockTypeCollection collection)
		{
			return GetGoalIconSprite(collection);
		}

		public Sprite GetGoalIconSprite(BlockTypeCollection collection)
		{
			Sprite icon = ((GoalIconSprite != null) ? GoalIconSprite : ((CustomGoalIcon != null) ? CustomGoalIcon : null));
			if (icon != null)
			{
				return icon;
			}
			if (collection == null || string.IsNullOrEmpty(BlockTypeId))
			{
				return null;
			}
			return collection.GetType(BlockTypeId)?.Sprite;
		}

		public Sprite GetFlyIconSprite(BlockTypeCollection collection)
		{
			Sprite icon = ((FlyIconSprite != null) ? FlyIconSprite : GetGoalIconSprite(null));
			if (icon != null)
			{
				return icon;
			}
			if (collection == null || string.IsNullOrEmpty(BlockTypeId))
			{
				return null;
			}
			return collection.GetType(BlockTypeId)?.Sprite;
		}
	}
}

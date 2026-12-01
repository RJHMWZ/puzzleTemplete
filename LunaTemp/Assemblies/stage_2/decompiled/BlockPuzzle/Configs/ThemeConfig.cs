using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[CreateAssetMenu(fileName = "ThemeConfig", menuName = "BlockPuzzle/ThemeConfig")]
	public class ThemeConfig : ScriptableObject
	{
		[Header("全局图片替换开关")]
		[Tooltip("是否使用背景图片")]
		public bool UseBackgroundImage;

		[Tooltip("是否使用棋盘图片")]
		public bool UseBoardImage;

		[Space]
		[Tooltip("是否启用主题自动切换")]
		public bool EnableAutoThemeSwitch = true;

		[Tooltip("主题列表")]
		public List<ThemeConfigEntry> Themes = new List<ThemeConfigEntry>();
	}
}

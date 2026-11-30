using UnityEngine;
using System.Collections.Generic;

namespace BlockPuzzle.Configs
{
    [System.Serializable]
    public class ThemeConfigEntry
    {
        [Tooltip("主题名称")]
        public string ThemeName;
        
        [Tooltip("游戏主背景颜色")]
        public Color BackgroundColor = new Color(0.2f, 0.2f, 0.2f, 1f);
        
        [Tooltip("对应方块的类型ID，所有生成的方块将变为此类型")]
        public string BlockTypeId;

        [Header("背景图片配置")]
        [Tooltip("游戏主背景图片")]
        public Sprite BackgroundImage;

        [Header("棋盘图片配置")]
        [Tooltip("棋盘背景图片")]
        public Sprite BoardImage;
        
        [Tooltip("棋盘背景图片独立缩放（不影响棋盘本身大小，仅改变背景图）")]
        public Vector2 BoardImageScale = Vector2.one;
    }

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

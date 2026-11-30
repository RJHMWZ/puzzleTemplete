using UnityEngine;
using Luna.Unity;

namespace Manager
{
    // Luna uses enum member names as dropdown labels. Keep these names readable
    // and their values stable so existing scene/configuration values still load.
    public enum AnalyticsProgressSelection
    {
        关闭进度 = 0,
        有限步数 = 1,
        无限步数 = 2,
        收集目标 = 3,
        计时 = 4,
        分数 = 5
    }

    public enum AnalyticsStepSourceSelection
    {
        关卡总步限 = 0,
        试玩提前结束步数 = 1,
        首次商店跳转步数 = 2,
        弹尾卡步数 = 3,
        自动 = 4
    }

    public enum AnalyticsTimeSourceSelection
    {
        尾卡时限 = 0,
        商店跳转时限 = 1,
        自动 = 2
    }

    public class ConfigManager : MonoBehaviour
    {
        private static ConfigManager instance;

        private static bool IsPersistentInstance(ConfigManager candidate)
        {
            return candidate != null
                && candidate.gameObject != null
                && candidate.gameObject.scene.IsValid()
                && string.Equals(candidate.gameObject.scene.name, "DontDestroyOnLoad", System.StringComparison.Ordinal);
        }

        private void Awake()
        {
            if (instance == null || instance == this)
            {
                instance = this;
                return;
            }

            bool existingIsPersistent = IsPersistentInstance(instance);
            bool sameScene = instance.gameObject != null
                && instance.gameObject.scene.IsValid()
                && gameObject.scene.IsValid()
                && string.Equals(instance.gameObject.scene.name, gameObject.scene.name, System.StringComparison.Ordinal);

            // A scene ConfigManager is authoritative for that scene.  Replace a
            // stale auto-created DontDestroyOnLoad instance (or an instance left
            // over from a previous scene) before UI scripts read its defaults.
            if (existingIsPersistent || !sameScene)
            {
                Destroy(instance.gameObject);
                instance = this;
                return;
            }

            // Two ConfigManagers in the same scene are a duplicate; keep the
            // first one so the serialized scene configuration remains stable.
            Destroy(gameObject);
        }

        public static ConfigManager Instance
        {
            get
            {
                if (instance != null && !IsPersistentInstance(instance))
                {
                    return instance;
                }

                // If an earlier scene created a persistent fallback, prefer the
                // currently loaded scene's serialized object before returning it.
                ConfigManager sceneInstance = null;
                ConfigManager[] sceneCandidates = FindObjectsOfType<ConfigManager>();
                for (int i = 0; i < sceneCandidates.Length; i++)
                {
                    if (!IsPersistentInstance(sceneCandidates[i]))
                    {
                        sceneInstance = sceneCandidates[i];
                        break;
                    }
                }

                if (sceneInstance != null)
                {
                    if (instance != null && instance != sceneInstance)
                    {
                        Destroy(instance.gameObject);
                    }

                    instance = sceneInstance;
                    return instance;
                }

                if (instance != null)
                {
                    return instance;
                }

                // 如果场景中没有则创建一个新实例
                var gameObject = new GameObject(typeof(ConfigManager).Name);
                DontDestroyOnLoad(gameObject);
                instance = gameObject.AddComponent<ConfigManager>();
                return instance;
            }
        }

        // ================== 核心图片资产 ==================

        [LunaPlaygroundAsset("Logo", 1, "Image Settings")]
        public Texture2D LogPic;

        [LunaPlaygroundAsset("Icon", 2, "Image Settings")]
        public Texture2D IconPic;

        [LunaPlaygroundAsset("棋盘 (Window)", 3, "Image Settings")]
        public Texture2D WinPic;

        [LunaPlaygroundAsset("背景图 (Background)", 4, "Image Settings")]
        public Texture2D BGPic;

        [LunaPlaygroundAsset("下载按钮背景", 5, "Image Settings")]
        public Texture2D BGBUTTON;

        [LunaPlaygroundAsset("下载提示图", 6, "Image Settings")]
        public Texture2D DownloadHintPic;

        [LunaPlaygroundAsset("背景图", 26, "Image Settings")]
        public Texture2D ReferenceImagePic;

        // ================== 外部编辑器 JSON ==================

        [LunaPlaygroundField("试玩配置 JSON", 27, "JSON Settings")]
        [TextArea(5, 20)]
        public string ExternalPreviewJson = "";

        // ================== 方块图片配置 ==================
        
        [LunaPlaygroundAsset("赤色方块", 7, "Block Settings")]
        public Texture2D RedBlockPic;

        [LunaPlaygroundAsset("橙色方块", 8, "Block Settings")]
        public Texture2D OrangeBlockPic;

        [LunaPlaygroundAsset("黄色方块", 9, "Block Settings")]
        public Texture2D YellowBlockPic;

        [LunaPlaygroundAsset("绿色方块", 10, "Block Settings")]
        public Texture2D GreenBlockPic;

        [LunaPlaygroundAsset("青色方块", 11, "Block Settings")]
        public Texture2D CyanBlockPic;

        [LunaPlaygroundAsset("蓝色方块", 12, "Block Settings")]
        public Texture2D BlueBlockPic;

        [LunaPlaygroundAsset("紫色方块", 13, "Block Settings")]
        public Texture2D PurpleBlockPic;

        [LunaPlaygroundAsset("粉色方块", 14, "Block Settings")]
        public Texture2D PinkBlockPic;

        // ================== 文本与 UI 设置 ==================

        [LunaPlaygroundField("是否启用弹窗", 15, "Text Settings")]
        public bool EnablePopup = true;

        [LunaPlaygroundField("弹窗内容文本", 16, "Text Settings")]
        public string PopupContentText = "Do you want to continue?";

        [LunaPlaygroundField("弹窗选项1文本", 17, "Text Settings")]
        public string PopupOption1Text = "YES";

        [LunaPlaygroundField("弹窗选项2文本", 18, "Text Settings")]
        public string PopupOption2Text = "NO";

        [LunaPlaygroundField("弹窗位置X偏移", 19, "Text Settings")]
        public float PopupOffsetX = 0f;

        [LunaPlaygroundField("弹窗位置Y偏移", 20, "Text Settings")]
        public float PopupOffsetY = 0f;

        [LunaPlaygroundField("提示文本内容", 21, "Text Settings")]
        public string HintText = "Great!";

        // ================== 游戏规则与条件 ==================

        [LunaPlaygroundField("过x秒后弹尾卡 (秒, 0为不限制)", 22, "Game Rules")]
        public float TimeLimit = 0f;
        
        [LunaPlaygroundField("x步跳转 (0为不限制)", 23, "Game Rules")]
        public float AutoSkipStep = 0;

        [LunaPlaygroundField("第x次点击块跳转商店 (0为不限制)", 44, "Game Rules")]
        public float AutoSkipStep3 = 0;
        [LunaPlaygroundField("每x步自动跳转商店(循环,0为不限制)", 45, "Game Rules")]
        public float AutoSkipStep2 = 0;

        [LunaPlaygroundField("第x步弹尾卡(0为不限制)", 46, "Game Rules")]
        public float AutoSkipStep4 = 0;
        // [LunaPlaygroundField("第x步跳转商店然后再每x步跳转商店 (0为不限制)", 36, "Game Rules")]
        // public int AutoSkipStep5 = 0;
        [LunaPlaygroundField("x秒后跳转商店(0为不限制)", 47, "Game Rules")]
        public float AutoSkipStep6 = 0;
        [LunaPlaygroundField("每隔x步递进跳转商店（如：首次x步触发，之后间隔递增（x+1步、x+2步、x+3步..）(0为不限制)", 48, "Game Rules")]
        public float AutoSkipStep7 = 0;

        [LunaPlaygroundField("特殊关卡结束时：动画/字幕后跳商店再显示尾卡", 51, "Game Rules")]
        public bool EnableChallengeEndFlow = true;

        [LunaPlaygroundField("分数初始值", 49, "Game Rules")]
        public float Score;

        [LunaPlaygroundField("最高分初始值", 50, "Game Rules")]
        public float maxScore; 

        // ================== 进度打点 ==================
        [Header("进度打点")]
        [InspectorName("是否使用中台配置")]
        [Tooltip("开启时使用中台打点和步数／时间规则；关闭时使用场景原有设置。")]
        [LunaPlaygroundField("是否使用中台配置", 0, "Analytics")]
        public bool UsePlatformConfig = true;

        [LunaPlaygroundField("进度类型", 52, "Analytics")]
        public AnalyticsProgressSelection AnalyticsProgressType = AnalyticsProgressSelection.关闭进度;

        [LunaPlaygroundField("目标总分（仅分数模式）", 58, "Analytics")]
        public int AnalyticsTargetScore = 0;

        [Header("打点高级设置（可选）")]
        [Tooltip("自动使用最先达到的有效步数限制。")]
        [LunaPlaygroundField("步数来源", 53, "打点高级设置")]
        public AnalyticsStepSourceSelection AnalyticsStepSource = AnalyticsStepSourceSelection.自动;

        [Tooltip("自动使用先到期的游戏时钟。")]
        [LunaPlaygroundField("时间来源", 54, "打点高级设置")]
        public AnalyticsTimeSourceSelection AnalyticsTimeSource = AnalyticsTimeSourceSelection.自动;

        [LunaPlaygroundField("无限步数25%阶段(成功放置次数)", 55, "打点高级设置")]
        public int AnalyticsUnlimited25 = 15;

        [LunaPlaygroundField("无限步数50%阶段(成功放置次数)", 56, "打点高级设置")]
        public int AnalyticsUnlimited50 = 20;

        [LunaPlaygroundField("无限步数75%阶段(成功放置次数)", 57, "打点高级设置")]
        public int AnalyticsUnlimited75 = 25;

        [LunaPlaygroundField("输出打点调试日志", 59, "打点高级设置")]
        public bool AnalyticsDebugLog = false;

        // Serialized in older scenes and addressed by older Playground configs.
        [HideInInspector]
        public bool UseConfigManagerGameRules = false;

        [LunaPlaygroundField("是否启用提示文本", 24, "Game Rules")]
        public bool EnableHintText = true;

        [LunaPlaygroundField("提示文本显示步数", 25, "Game Rules")]
        public float HintShowStep = 3;

        // ================== 音效资源 ==================

        [LunaPlaygroundAsset("Good 音效", 28, "Sound Settings")]
        public AudioClip GoodClip;

        [LunaPlaygroundAsset("Great 音效", 29, "Sound Settings")]
        public AudioClip GreatClip;

        [LunaPlaygroundAsset("Excellent 音效", 30, "Sound Settings")]
        public AudioClip ExcellentClip;

        [LunaPlaygroundAsset("Amazing 音效", 31, "Sound Settings")]
        public AudioClip AmazingClip;

        [LunaPlaygroundAsset("Cool 音效", 32, "Sound Settings")]
        public AudioClip CoolClip;

        [LunaPlaygroundAsset("Sweet 音效", 33, "Sound Settings")]
        public AudioClip SweetClip;

        [LunaPlaygroundAsset("Brilliant 音效", 34, "Sound Settings")]
        public AudioClip BrilliantClip;

        [LunaPlaygroundAsset("Fantastic 音效", 35, "Sound Settings")]
        public AudioClip FantasticClip;

        /// <summary>
        /// 获取赞赏类音效（Good/Great/Excellent/Amazing/Cool/Sweet/Brilliant/Fantastic）
        /// </summary>
        /// <param name="keyword">音效关键词（不区分大小写），未匹配时返回 null</param>
        public AudioClip GetPraiseClip(string keyword)
        {
            if (string.IsNullOrEmpty(keyword)) return null;

            switch (keyword.Trim().ToLowerInvariant())
            {
                case "good": return GoodClip;
                case "great": return GreatClip;
                case "excellent": return ExcellentClip;
                case "amazing": return AmazingClip;
                case "cool": return CoolClip;
                case "sweet": return SweetClip;
                case "brilliant": return BrilliantClip;
                case "fantastic": return FantasticClip;
                default: return null;
            }
        }

        // ================== 音效配套图片 ==================

        [LunaPlaygroundAsset("Good 图片", 36, "Praise Image Settings")]
        public Texture2D GoodImage;

        [LunaPlaygroundAsset("Great 图片", 37, "Praise Image Settings")]
        public Texture2D GreatImage;

        [LunaPlaygroundAsset("Excellent 图片", 38, "Praise Image Settings")]
        public Texture2D ExcellentImage;

        [LunaPlaygroundAsset("Amazing 图片", 39, "Praise Image Settings")]
        public Texture2D AmazingImage;

        [LunaPlaygroundAsset("Cool 图片", 40, "Praise Image Settings")]
        public Texture2D CoolImage;

        [LunaPlaygroundAsset("Sweet 图片", 41, "Praise Image Settings")]
        public Texture2D SweetImage;

        [LunaPlaygroundAsset("Brilliant 图片", 42, "Praise Image Settings")]
        public Texture2D BrilliantImage;

        [LunaPlaygroundAsset("Fantastic 图片", 43, "Praise Image Settings")]
        public Texture2D FantasticImage;

        /// <summary>
        /// 获取赞赏类配套图片（Good/Great/Excellent/Amazing/Cool/Sweet/Brilliant/Fantastic）
        /// </summary>
        /// <param name="keyword">关键词（不区分大小写），未匹配时返回 null</param>
        public Texture2D GetPraiseImage(string keyword)
        {
            if (string.IsNullOrEmpty(keyword)) return null;

            switch (keyword.Trim().ToLowerInvariant())
            {
                case "good": return GoodImage;
                case "great": return GreatImage;
                case "excellent": return ExcellentImage;
                case "amazing": return AmazingImage;
                case "cool": return CoolImage;
                case "sweet": return SweetImage;
                case "brilliant": return BrilliantImage;
                case "fantastic": return FantasticImage;
                default: return null;
            }
        }

    }
}

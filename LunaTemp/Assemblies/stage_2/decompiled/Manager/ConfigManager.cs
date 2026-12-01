using System;
using UnityEngine;

namespace Manager
{
	public class ConfigManager : MonoBehaviour
	{
		private static ConfigManager instance;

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

		[LunaPlaygroundField("试玩配置 JSON", 27, "JSON Settings", false, null)]
		[TextArea(5, 20)]
		public string ExternalPreviewJson = "";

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

		[LunaPlaygroundField("是否启用弹窗", 15, "Text Settings", false, null)]
		public bool EnablePopup = true;

		[LunaPlaygroundField("弹窗内容文本", 16, "Text Settings", false, null)]
		public string PopupContentText = "Do you want to continue?";

		[LunaPlaygroundField("弹窗选项1文本", 17, "Text Settings", false, null)]
		public string PopupOption1Text = "YES";

		[LunaPlaygroundField("弹窗选项2文本", 18, "Text Settings", false, null)]
		public string PopupOption2Text = "NO";

		[LunaPlaygroundField("弹窗位置X偏移", 19, "Text Settings", false, null)]
		public float PopupOffsetX = 0f;

		[LunaPlaygroundField("弹窗位置Y偏移", 20, "Text Settings", false, null)]
		public float PopupOffsetY = 0f;

		[LunaPlaygroundField("提示文本内容", 21, "Text Settings", false, null)]
		public string HintText = "Great!";

		[LunaPlaygroundField("过x秒后弹尾卡 (秒, 0为不限制)", 22, "Game Rules", false, null)]
		public float TimeLimit = 0f;

		[LunaPlaygroundField("x步跳转 (0为不限制)", 23, "Game Rules", false, null)]
		public float AutoSkipStep = 0f;

		[LunaPlaygroundField("第x次点击块跳转商店 (0为不限制)", 44, "Game Rules", false, null)]
		public float AutoSkipStep3 = 0f;

		[LunaPlaygroundField("每x步自动跳转商店(循环,0为不限制)", 45, "Game Rules", false, null)]
		public float AutoSkipStep2 = 0f;

		[LunaPlaygroundField("第x步弹尾卡(0为不限制)", 46, "Game Rules", false, null)]
		public float AutoSkipStep4 = 0f;

		[LunaPlaygroundField("x秒后跳转商店(0为不限制)", 47, "Game Rules", false, null)]
		public float AutoSkipStep6 = 0f;

		[LunaPlaygroundField("每隔x步递进跳转商店（如：首次x步触发，之后间隔递增（x+1步、x+2步、x+3步..）(0为不限制)", 48, "Game Rules", false, null)]
		public float AutoSkipStep7 = 0f;

		[LunaPlaygroundField("特殊关卡结束时：动画/字幕后跳商店再显示尾卡", 51, "Game Rules", false, null)]
		public bool EnableChallengeEndFlow = true;

		[LunaPlaygroundField("分数初始值", 49, "Game Rules", false, null)]
		public float Score;

		[LunaPlaygroundField("最高分初始值", 50, "Game Rules", false, null)]
		public float maxScore;

		[Header("进度打点")]
		[InspectorName("是否使用中台配置")]
		[Tooltip("开启时使用中台打点和步数／时间规则；关闭时使用场景原有设置。")]
		[LunaPlaygroundField("是否使用中台配置", 0, "Analytics", false, null)]
		public bool UsePlatformConfig = true;

		[LunaPlaygroundField("进度类型", 52, "Analytics", false, null)]
		public AnalyticsProgressSelection AnalyticsProgressType = AnalyticsProgressSelection.关闭进度;

		[LunaPlaygroundField("目标总分（仅分数模式）", 58, "Analytics", false, null)]
		public int AnalyticsTargetScore = 0;

		[Header("打点高级设置（可选）")]
		[Tooltip("自动使用最先达到的有效步数限制。")]
		[LunaPlaygroundField("步数来源", 53, "打点高级设置", false, null)]
		public AnalyticsStepSourceSelection AnalyticsStepSource = AnalyticsStepSourceSelection.自动;

		[Tooltip("自动使用先到期的游戏时钟。")]
		[LunaPlaygroundField("时间来源", 54, "打点高级设置", false, null)]
		public AnalyticsTimeSourceSelection AnalyticsTimeSource = AnalyticsTimeSourceSelection.自动;

		[LunaPlaygroundField("无限步数25%阶段(成功放置次数)", 55, "打点高级设置", false, null)]
		public int AnalyticsUnlimited25 = 15;

		[LunaPlaygroundField("无限步数50%阶段(成功放置次数)", 56, "打点高级设置", false, null)]
		public int AnalyticsUnlimited50 = 20;

		[LunaPlaygroundField("无限步数75%阶段(成功放置次数)", 57, "打点高级设置", false, null)]
		public int AnalyticsUnlimited75 = 25;

		[LunaPlaygroundField("输出打点调试日志", 59, "打点高级设置", false, null)]
		public bool AnalyticsDebugLog = false;

		[HideInInspector]
		public bool UseConfigManagerGameRules = false;

		[LunaPlaygroundField("是否启用提示文本", 24, "Game Rules", false, null)]
		public bool EnableHintText = true;

		[LunaPlaygroundField("提示文本显示步数", 25, "Game Rules", false, null)]
		public float HintShowStep = 3f;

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

		public static ConfigManager Instance
		{
			get
			{
				if (instance != null && !IsPersistentInstance(instance))
				{
					return instance;
				}
				ConfigManager sceneInstance = null;
				ConfigManager[] sceneCandidates = UnityEngine.Object.FindObjectsOfType<ConfigManager>();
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
						UnityEngine.Object.Destroy(instance.gameObject);
					}
					instance = sceneInstance;
					return instance;
				}
				if (instance != null)
				{
					return instance;
				}
				GameObject gameObject = new GameObject(typeof(ConfigManager).Name);
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
				instance = gameObject.AddComponent<ConfigManager>();
				return instance;
			}
		}

		private static bool IsPersistentInstance(ConfigManager candidate)
		{
			return candidate != null && candidate.gameObject != null && candidate.gameObject.scene.IsValid() && string.Equals(candidate.gameObject.scene.name, "DontDestroyOnLoad", StringComparison.Ordinal);
		}

		private void Awake()
		{
			if (instance == null || instance == this)
			{
				instance = this;
				return;
			}
			bool existingIsPersistent = IsPersistentInstance(instance);
			bool sameScene = instance.gameObject != null && instance.gameObject.scene.IsValid() && base.gameObject.scene.IsValid() && string.Equals(instance.gameObject.scene.name, base.gameObject.scene.name, StringComparison.Ordinal);
			if (existingIsPersistent || !sameScene)
			{
				UnityEngine.Object.Destroy(instance.gameObject);
				instance = this;
			}
			else
			{
				UnityEngine.Object.Destroy(base.gameObject);
			}
		}

		public AudioClip GetPraiseClip(string keyword)
		{
			if (string.IsNullOrEmpty(keyword))
			{
				return null;
			}
			switch (keyword.Trim().ToLowerInvariant())
			{
			case "good":
				return GoodClip;
			case "great":
				return GreatClip;
			case "excellent":
				return ExcellentClip;
			case "amazing":
				return AmazingClip;
			case "cool":
				return CoolClip;
			case "sweet":
				return SweetClip;
			case "brilliant":
				return BrilliantClip;
			case "fantastic":
				return FantasticClip;
			default:
				return null;
			}
		}

		public Texture2D GetPraiseImage(string keyword)
		{
			if (string.IsNullOrEmpty(keyword))
			{
				return null;
			}
			switch (keyword.Trim().ToLowerInvariant())
			{
			case "good":
				return GoodImage;
			case "great":
				return GreatImage;
			case "excellent":
				return ExcellentImage;
			case "amazing":
				return AmazingImage;
			case "cool":
				return CoolImage;
			case "sweet":
				return SweetImage;
			case "brilliant":
				return BrilliantImage;
			case "fantastic":
				return FantasticImage;
			default:
				return null;
			}
		}
	}
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BlockPuzzle.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace ChristmasBlockBlast
{
	public sealed class GameUIController : MonoBehaviour
	{
		[SerializeField]
		[FormerlySerializedAs("<Root>k__BackingField")]
		private RectTransform sceneRoot;

		[SerializeField]
		[FormerlySerializedAs("<BoardRoot>k__BackingField")]
		private RectTransform boardRoot;

		[SerializeField]
		[FormerlySerializedAs("<Slots>k__BackingField")]
		private RectTransform[] slots;

		private GameFlowController game;

		private ChristmasAssetCatalog art;

		private AudioController audioPlayer;

		private VFXController effects;

		[SerializeField]
		private RectTransform background;

		[SerializeField]
		private RectTransform cat;

		[SerializeField]
		private RectTransform warehouse;

		[SerializeField]
		private RectTransform targets;

		[SerializeField]
		private RectTransform tray;

		[SerializeField]
		private RectTransform overlay;

		[SerializeField]
		private RectTransform panel;

		[SerializeField]
		private RectTransform hand;

		[SerializeField]
		private RectTransform clock;

		[SerializeField]
		private RectTransform chatbox;

		[SerializeField]
		private RectTransform installRoot;

		[SerializeField]
		private RectTransform installIcon;

		[SerializeField]
		private RectTransform transients;

		[SerializeField]
		private Image clockHand;

		[SerializeField]
		private Text title;

		[SerializeField]
		private Text hint;

		[SerializeField]
		private RectTransform scoreRoot;

		[SerializeField]
		private RectTransform scoreDigits;

		[SerializeField]
		private RectTransform bestRoot;

		[SerializeField]
		private RectTransform installLayer;

		private float warehouseBaseScale = 1f;

		private readonly Image[,] boardImages = new Image[8, 8];

		private readonly Image[,] boardIcons = new Image[8, 8];

		private readonly Image[] targetImages = new Image[2];

		private readonly RectTransform[] targetCounts = new RectTransform[2];

		[SerializeField]
		private ClearHintGraphic clearHint;

		[SerializeField]
		private GuideOutlineGraphic guideOutline;

		private RectTransform guideProxy;

		private bool guideNeedsBuild = true;

		private float guideStarted;

		private RectTransform dragProxy;

		private int dragSlot = -1;

		private int candidateX = -1;

		private int candidateY = -1;

		private Vector2 lastPointer;

		private bool landscape;

		private bool firstMove = true;

		private int displayScore;

		private int bestScore = 30280000;

		[SerializeField]
		private Image successLogo;

		[SerializeField]
		private Image failureLogo;

		private readonly int[] displayedRemaining = new int[2];

		[SerializeField]
		private RectTransform retry;

		[SerializeField]
		private Font font;

		private float endPanelScale = 1f;

		private SnowController snow;

		private Vector2 layoutRootPosition;

		private static readonly Vector2 CellSize = new Vector2(79f, 79f);

		public RectTransform Root
		{
			get
			{
				return sceneRoot;
			}
			private set
			{
				sceneRoot = value;
			}
		}

		public RectTransform BoardRoot
		{
			get
			{
				return boardRoot;
			}
			private set
			{
				boardRoot = value;
			}
		}

		public RectTransform[] Slots
		{
			get
			{
				return slots;
			}
			private set
			{
				slots = value;
			}
		}

		public Vector2 ViewportSize => Root ? ((RectTransform)Root.parent).rect.size : Vector2.zero;

		public bool Busy { get; private set; }

		public ReferenceLayout CurrentLayout { get; private set; }

		public bool RejectedSafeArea { get; private set; }

		public void Initialize(GameFlowController controller)
		{
			game = controller;
			art = game.Art;
			if (!font && (bool)title)
			{
				font = title.font;
			}
			if (!font)
			{
				throw new InvalidOperationException("Assign the Christmas UI font in the scene before exporting");
			}
			audioPlayer = GetComponent<AudioController>() ?? base.gameObject.AddComponent<AudioController>();
			if (Application.isPlaying)
			{
				audioPlayer.Initialize(art);
			}
			effects = GetComponent<VFXController>() ?? base.gameObject.AddComponent<VFXController>();
			effects.Art = art;
			if ((bool)Root)
			{
				BindScene();
				InitializeLayoutAndSnow();
				return;
			}
			GameObject canvas = new GameObject("ChristmasCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
			canvas.transform.SetParent(base.transform, false);
			canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.GetComponent<Canvas>().sortingOrder = 100;
			Root = Box("OriginalDesignSpace", canvas.transform, Vector2.zero, new Vector2(720f, 1280f));
			Vector2 vector3 = (Root.anchorMin = (Root.anchorMax = new Vector2(0.5f, 0.5f)));
			Root.pivot = new Vector2(0.5f, 0.5f);
			BuildBackground();
			BoardRoot = Box("Grid", Root, new Vector2(30f, 230f), new Vector2(660f, 660f));
			Picture("BoardFrame", BoardRoot, "kuang", new Vector2(-5f, -15f), new Vector2(668f, 678f));
			for (int y = 0; y < 8; y++)
			{
				for (int x = 0; x < 8; x++)
				{
					boardImages[x, y] = Picture("Cell_" + x + "_" + y, BoardRoot, "M8", CellPoint(x, y), CellSize);
					boardIcons[x, y] = Picture("Item", boardImages[x, y].transform, "Icon_GiftBox", Vector2.zero, new Vector2(45f, 45f));
					Center(boardIcons[x, y].rectTransform);
					boardIcons[x, y].preserveAspect = true;
				}
			}
			clearHint = Box("ClearHint", BoardRoot, Vector2.zero, new Vector2(660f, 660f)).gameObject.AddComponent<ClearHintGraphic>();
			clearHint.raycastTarget = false;
			clearHint.Clear();
			guideOutline = Box("GuideOutline", BoardRoot, Vector2.zero, new Vector2(660f, 660f)).gameObject.AddComponent<GuideOutlineGraphic>();
			guideOutline.raycastTarget = false;
			cat = Picture("Cat", Root, "Cat", new Vector2(493f, 45f), new Vector2(200f, 256f)).rectTransform;
			warehouse = Picture("Warehouse", Root, "Warehouse", new Vector2(9f, 15f), new Vector2(244f, 296f)).rectTransform;
			warehouse.localEulerAngles = new Vector3(0f, 0f, -4f);
			targets = Box("ItemBox", Root, new Vector2(262f, 108f), new Vector2(223f, 108f));
			for (int j = 0; j < 2; j++)
			{
				RectTransform slot = Box("Item_" + j, targets, new Vector2(8 + 111 * j, 8f), new Vector2(96f, 92f));
				Rounded("Frame", slot, new Vector2(10f, -8f), new Vector2(76f, 76f), 16f, new Color(0.94f, 0.95f, 0.94f), 3f);
				targetImages[j] = Picture("Icon", slot, "Icon_GiftBox", new Vector2(18f, 0f), new Vector2(60f, 60f));
				targetImages[j].preserveAspect = true;
				targetCounts[j] = Box("Count", slot, new Vector2(0f, 72f), new Vector2(96f, 28f));
			}
			scoreRoot = Box("Score", Root, Vector2.zero, new Vector2(353f, 453f));
			scoreDigits = Box("ScoreClip", scoreRoot, new Vector2(0f, 268f), new Vector2(441.25f, 91f));
			scoreDigits.localScale = Vector3.one * 0.8f;
			bestRoot = Box("HighestScore", Root, Vector2.zero, new Vector2(287f, 102f));
			Picture("Crown", bestRoot, "backgroundscore_highest3_material_3033", new Vector2(5f, 16f), new Vector2(90f, 70f));
			Label("Value", bestRoot, "30280000", new Vector2(103f, 14f), new Vector2(173f, 75f), 60, new Color(1f, 0.86f, 0.22f));
			scoreRoot.gameObject.SetActive(false);
			bestRoot.gameObject.SetActive(false);
			RoundedRectGraphic bubble = Rounded("Chatbox", Root, Vector2.zero, new Vector2(255f, 106f), 18f, Color.white, 2f);
			chatbox = bubble.rectTransform;
			Label("Text", bubble.transform, "Let's collect\nChristmas items!", new Vector2(12f, 12f), new Vector2(231f, 82f), 27, new Color(0.36f, 0.25f, 0.22f));
			clock = Box("ComboTimer", Root, Vector2.zero, new Vector2(234f, 102f));
			Picture("Frame", clock, "Clock_Frame", new Vector2(27f, -48f), new Vector2(180f, 180f));
			Picture("Tick", clock, "Clock_Tick", new Vector2(27f, -36f), new Vector2(180f, 180f));
			clockHand = Picture("Hand", clock, "Clock_Hand", new Vector2(116f, 54f), new Vector2(180f, 180f));
			clockHand.rectTransform.pivot = new Vector2(0.55f, 91f / 180f);
			tray = Box("Tray", Root, new Vector2(30f, 950f), new Vector2(660f, 200f));
			Slots = new RectTransform[3];
			for (int i = 0; i < 3; i++)
			{
				Slots[i] = Box("TraySlot_" + i, tray, new Vector2(220 * i, 0f), new Vector2(220f, 200f));
				Image hit = Slots[i].gameObject.AddComponent<Image>();
				hit.color = Color.clear;
				PieceDragController drag = Slots[i].gameObject.AddComponent<PieceDragController>();
				drag.View = this;
				drag.Slot = i;
			}
			Image install = Picture("Install", Root, "Install", new Vector2(528f, 1190f), new Vector2(180f, 80f));
			installRoot = install.rectTransform;
			Label("Label", install.transform, "Install", new Vector2(26f, 33f), new Vector2(110f, 34f), 29, new Color(1f, 0.98f, 0.6f));
			installIcon = Picture("Icon_BlockBlast", Root, "Icon", new Vector2(435f, 1176f), new Vector2(100f, 100f)).rectTransform;
			installIcon.GetComponent<Image>().preserveAspect = true;
			installLayer = Box("InstallOverlay", Root, Vector2.zero, new Vector2(720f, 1280f));
			installIcon.SetParent(installLayer, false);
			installRoot.SetParent(installLayer, false);
			transients = Box("TransientEffects", Root, Vector2.zero, Vector2.zero);
			hand = Picture("GuideHand", Root, "GuideHand", new Vector2(350f, 950f), new Vector2(114f, 163f)).rectTransform;
			BuildEndPanel();
			InitializeLayoutAndSnow();
		}

		private void BindScene()
		{
			for (int y = 0; y < 8; y++)
			{
				for (int x = 0; x < 8; x++)
				{
					boardImages[x, y] = BoardRoot.Find("Cell_" + x + "_" + y).GetComponent<Image>();
					boardIcons[x, y] = boardImages[x, y].transform.Find("Item").GetComponent<Image>();
				}
			}
			for (int i = 0; i < 2; i++)
			{
				targetImages[i] = targets.Find("Item_" + i + "/Icon").GetComponent<Image>();
				targetCounts[i] = (RectTransform)targets.Find("Item_" + i + "/Count");
			}
			Button button = retry.GetComponentInChildren<Button>(true);
			button.onClick.RemoveListener(game.Restart);
			button.onClick.AddListener(game.Restart);
		}

		private void InitializeLayoutAndSnow()
		{
			LayoutTargetIcons();
			BindInstallButton(installRoot);
			BindInstallButton(installIcon);
			IvyAnalyticsVisibilityObserver.ObserveForSession(panel.gameObject, game.Analytics);
			cat.SetSiblingIndex(1);
			warehouse.SetSiblingIndex(2);
			targets.SetSiblingIndex(3);
			Image pattern = background.Find("BgMask").GetComponent<Image>();
			pattern.type = Image.Type.Tiled;
			pattern.pixelsPerUnitMultiplier = 5f / 9f;
			snow = GetComponent<SnowController>() ?? base.gameObject.AddComponent<SnowController>();
			snow.Initialize(Root, art.Sprite("Icon_Snowflake"));
			ResponsiveLayoutController layout = GetComponent<ResponsiveLayoutController>() ?? base.gameObject.AddComponent<ResponsiveLayoutController>();
			layout.View = this;
			if (!UnityEngine.Object.FindObjectOfType<EventSystem>())
			{
				new GameObject("ChristmasEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
			}
			Canvas.ForceUpdateCanvases();
			ApplyLayout(Screen.safeArea, true);
			installLayer.SetAsLastSibling();
		}

		public static RectTransform Box(string name, Transform parent, Vector2 position, Vector2 size)
		{
			RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
			rect.SetParent(parent, false);
			Vector2 vector3 = (rect.anchorMin = (rect.anchorMax = new Vector2(0f, 1f)));
			rect.pivot = new Vector2(0f, 1f);
			rect.anchoredPosition = new Vector2(position.x, 0f - position.y);
			rect.sizeDelta = size;
			return rect;
		}

		private Image Picture(string name, Transform parent, string sprite, Vector2 position, Vector2 size)
		{
			Image image = Box(name, parent, position, size).gameObject.AddComponent<Image>();
			image.sprite = art.Sprite(sprite);
			image.raycastTarget = false;
			return image;
		}

		private Text Label(string name, Transform parent, string text, Vector2 position, Vector2 size, int sizeFont, Color color)
		{
			Text label = Box(name, parent, position, size).gameObject.AddComponent<Text>();
			label.font = font;
			label.text = text;
			label.fontSize = sizeFont;
			label.fontStyle = FontStyle.Bold;
			label.color = color;
			label.alignment = TextAnchor.MiddleCenter;
			label.raycastTarget = false;
			return label;
		}

		private RoundedRectGraphic Rounded(string name, Transform parent, Vector2 position, Vector2 size, float radius, Color color, float border = 0f)
		{
			RoundedRectGraphic graphic = Box(name, parent, position, size).gameObject.AddComponent<RoundedRectGraphic>();
			graphic.Radius = radius;
			graphic.color = color;
			graphic.BorderWidth = border;
			graphic.raycastTarget = false;
			return graphic;
		}

		private static void Center(RectTransform rect)
		{
			Vector2 vector2 = (rect.pivot = new Vector2(0.5f, 0.5f));
			Vector2 vector5 = (rect.anchorMin = (rect.anchorMax = vector2));
			rect.anchoredPosition = Vector2.zero;
		}

		private static Vector2 CellPoint(int x, int y)
		{
			return new Vector2(16f + (float)x * 78.5f, 15f + (float)y * 78.5f);
		}

		private void BuildBackground()
		{
			background = Box("Background", Root, Vector2.zero, new Vector2(720f, 1280f));
			Picture("Bg", background, "bg", Vector2.zero, new Vector2(720f, 1280f));
			Image mask = Picture("BgMask", background, "BgMask", Vector2.zero, new Vector2(720f, 1280f));
			mask.color = new Color(1f, 1f, 1f, 0.15f);
			Picture("Frame_1", background, "Frame_1", Vector2.zero, new Vector2(360f, 621f));
			Picture("Frame_2", background, "Frame_2", new Vector2(310f, 0f), new Vector2(410f, 447f));
			Picture("Frame_3", background, "Frame_3", new Vector2(0f, 957f), new Vector2(300f, 323f));
			Picture("Frame_4", background, "Frame_4", new Vector2(306f, 244f), new Vector2(414f, 1036f));
		}

		private void BuildEndPanel()
		{
			overlay = Box("GameOver", Root, Vector2.zero, new Vector2(720f, 1280f));
			Image dim = overlay.gameObject.AddComponent<Image>();
			dim.color = new Color(2f / 51f, 0.02745098f, 2f / 15f, 0.72f);
			panel = Box("Panel", overlay, new Vector2(70f, 370f), new Vector2(580f, 500f));
			failureLogo = Picture("FailureLogo", panel, "Logo 1", new Vector2(-20f, -208f), new Vector2(620f, 332f));
			failureLogo.preserveAspect = true;
			successLogo = Picture("SuccessLogo", panel, "Logo 1", new Vector2(-20f, -208f), new Vector2(620f, 332f));
			successLogo.sprite = game.Config.SuccessLogo;
			successLogo.preserveAspect = true;
			title = Label("Title", panel, "GAME OVER", new Vector2(0f, 212f), new Vector2(580f, 92f), 64, new Color(0.99f, 0.99f, 0.92f));
			retry = Box("TryBtn", panel, new Vector2(115f, 482f), new Vector2(350f, 90f));
			Rounded("Shadow", retry, new Vector2(0f, 8f), new Vector2(350f, 82f), 24f, new Color(0f, 0.44f, 0f));
			RoundedRectGraphic buttonImage = Rounded("Bg", retry, Vector2.zero, new Vector2(350f, 82f), 24f, new Color(0.26f, 0.79f, 0.25f));
			buttonImage.raycastTarget = true;
			Button button = buttonImage.gameObject.AddComponent<Button>();
			button.onClick.AddListener(game.Restart);
			Label("Label", retry, "TRY AGAIN", Vector2.zero, new Vector2(350f, 82f), 34, Color.white);
			hint = Label("Hint", panel, "One more move can change everything!", new Vector2(80f, 623f), new Vector2(420f, 30f), 22, new Color(0.73f, 0.68f, 1f));
			overlay.gameObject.SetActive(false);
		}

		public void ApplyLayout(Rect safeArea, bool mapScreenToCanvas = false)
		{
			if (!Root)
			{
				return;
			}
			Vector2 viewport = ViewportSize;
			if (viewport.x <= 0f || viewport.y <= 0f)
			{
				return;
			}
			if (mapScreenToCanvas)
			{
				Canvas canvas = Root.GetComponentInParent<Canvas>();
				Vector2 screen = new Vector2(Screen.width, Screen.height);
				RejectedSafeArea = !ReferenceLayout.ValidSafeArea(screen, canvas.pixelRect, safeArea);
				safeArea = ReferenceLayout.CanvasSafeArea(viewport, canvas.pixelRect, screen, safeArea);
			}
			CancelDrag();
			ReferenceLayout layout = (CurrentLayout = new ReferenceLayout(safeArea.size));
			landscape = layout.Landscape;
			Root.sizeDelta = layout.RootSize;
			Root.localScale = Vector3.one * layout.TotalScale;
			layoutRootPosition = safeArea.center - viewport * 0.5f;
			Root.anchoredPosition = layoutRootPosition;
			Vector2 parent = layout.RootSize;
			ReferenceLayout.CenterNode(BoardRoot, parent, new Vector2(660f, 660f), Vector2.one, Vector2.zero, new Vector2(0f, (!landscape) ? (-80) : 0));
			ReferenceLayout.CenterNode(tray, parent, landscape ? new Vector2(198f, 660f) : new Vector2(660f, 200f), Vector2.one, Vector2.zero, landscape ? new Vector2(526.5f, 0f) : new Vector2(0f, 410f));
			float left = -525f;
			ReferenceLayout.CenterNode(targets, parent, new Vector2(223f, 108f), Vector2.one, Vector2.zero, landscape ? new Vector2(left, Mathf.Max(layout.HighestCenterY, -276f)) : new Vector2(13f, -478f));
			warehouseBaseScale = (landscape ? 0.7f : 1f);
			ReferenceLayout.CenterNode(warehouse, parent, new Vector2(244f, 296f), Vector2.one * warehouseBaseScale, new Vector2(0.49204573f, 0.7391761f), landscape ? new Vector2(left, layout.WarehouseCenterY) : new Vector2(-229f, -477f));
			ReferenceLayout.CenterNode(cat, parent, new Vector2(200f, 256f), new Vector2((!landscape) ? 1 : (-1), 1f), new Vector2(0.58508176f, 0.7335947f), landscape ? new Vector2(left, layout.TimerCenterY) : new Vector2(233f, -467f));
			ReferenceLayout.CenterNode(scoreRoot, parent, new Vector2(353f, 453f), Vector2.one * 0.77f, new Vector2(0.50141644f, 0.6512141f), landscape ? new Vector2(left, layout.ScoreCenterY) : new Vector2(0f, -544f));
			ReferenceLayout.CenterNode(bestRoot, parent, new Vector2(287f, 102f), Vector2.one * (landscape ? 1f : 0.7f), Vector2.zero, landscape ? new Vector2(left, layout.HighestCenterY) : new Vector2(-219f, -579f));
			ReferenceLayout.CenterNode(clock, parent, new Vector2(234f, 102f), Vector2.one * 0.5f, new Vector2(0.5f, 0.5f), landscape ? new Vector2(left, layout.TimerCenterY) : new Vector2(249f, -465f));
			ReferenceLayout.CenterNode(chatbox, parent, new Vector2(255f, 106f), Vector2.one * 0.75f, Vector2.zero, landscape ? new Vector2(left + 90f, layout.TimerCenterY - 132f) : new Vector2(95f, -579f));
			for (int i = 0; i < 3; i++)
			{
				SetRect(Slots[i], landscape ? new Vector2(0f, i * 220) : new Vector2(i * 220, 0f), landscape ? new Vector2(198f, 220f) : new Vector2(220f, 200f));
			}
			Vector3 vector3 = (installLayer.localScale = (overlay.localScale = Vector3.one / layout.GameplayScale));
			SetRect(installLayer, Vector2.zero, layout.StageSize);
			SetRect(overlay, Vector2.zero, layout.StageSize);
			Vector2 installOrigin = layout.StageSize - new Vector2(356f, 135f) * 0.8f;
			SetRect(installIcon, installOrigin + new Vector2(0f, 4f), new Vector2(100f, 100f));
			SetRect(installRoot, installOrigin + new Vector2(98.8f, 5.6f), new Vector2(180f, 80f));
			endPanelScale = 1f;
			panel.localScale = Vector3.one;
			panel.anchoredPosition = new Vector2(layout.StageSize.x / 2f - 290f, 0f - (layout.StageSize.y / 2f - 270f));
			Vector2 backdropOffset = new Vector2((0f - safeArea.x) / layout.TotalScale - 4f, (0f - (viewport.y - safeArea.yMax)) / layout.TotalScale - 8f);
			Vector2 backdropSize = viewport / layout.TotalScale + new Vector2(8f, 16f);
			SetRect(background, backdropOffset, backdropSize);
			foreach (RectTransform child in background)
			{
				if (child.name == "Bg" || child.name == "BgMask")
				{
					child.sizeDelta = backdropSize;
				}
			}
			RectTransform frame2 = background.Find("Frame_2") as RectTransform;
			frame2.anchoredPosition = new Vector2(backdropSize.x - 410f, 0f);
			RectTransform frame3 = background.Find("Frame_3") as RectTransform;
			frame3.anchoredPosition = new Vector2(0f, 0f - (backdropSize.y - 323f));
			RectTransform frame4 = background.Find("Frame_4") as RectTransform;
			frame4.anchoredPosition = new Vector2(backdropSize.x - 414f, 0f - (backdropSize.y - 1036f));
			if (game.Tray != null)
			{
				RenderTray();
			}
			if (game.Board != null)
			{
				Number(scoreDigits, displayScore, 85f);
			}
		}

		private static void SetRect(RectTransform rect, Vector2 pos, Vector2 size)
		{
			rect.anchoredPosition = new Vector2(pos.x, 0f - pos.y);
			rect.sizeDelta = size;
		}

		private void LayoutTargetIcons()
		{
			Image[] array = targetImages;
			foreach (Image image in array)
			{
				RectTransform rect = image.rectTransform;
				RectTransform frame = (RectTransform)rect.parent.Find("Frame");
				rect.anchorMin = frame.anchorMin;
				rect.anchorMax = frame.anchorMax;
				rect.pivot = new Vector2(0.5f, 0.5f);
				rect.anchoredPosition = frame.anchoredPosition + frame.rect.center;
				rect.sizeDelta = new Vector2(Mathf.Min(60f, frame.rect.width - 16f), Mathf.Min(60f, frame.rect.height - 16f));
				rect.localScale = Vector3.one;
				image.preserveAspect = true;
			}
		}

		private void BindInstallButton(RectTransform target)
		{
			Image image = target.GetComponent<Image>();
			image.raycastTarget = true;
			Button button = target.GetComponent<Button>() ?? target.gameObject.AddComponent<Button>();
			button.targetGraphic = image;
			button.transition = Selectable.Transition.None;
			button.onClick.RemoveListener(game.OnCtaClicked);
			for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
			{
				if (button.onClick.GetPersistentTarget(i) == game && button.onClick.GetPersistentMethodName(i) == "OnCtaClicked")
				{
					return;
				}
			}
			button.onClick.AddListener(game.OnCtaClicked);
		}

		public void ResetView()
		{
			StopAllCoroutines();
			CancelDrag();
			Busy = false;
			firstMove = true;
			displayScore = 0;
			for (int i = BoardRoot.childCount - 1; i >= 0; i--)
			{
				Transform child = BoardRoot.GetChild(i);
				if (child.name != "BoardFrame" && !child.name.StartsWith("Cell_") && child != clearHint.transform && child != guideOutline.transform)
				{
					UnityEngine.Object.Destroy(child.gameObject);
				}
			}
			if ((bool)guideProxy)
			{
				UnityEngine.Object.Destroy(guideProxy.gameObject);
			}
			guideProxy = null;
			guideNeedsBuild = true;
			guideStarted = Time.unscaledTime;
			guideOutline.gameObject.SetActive(false);
			for (int k = transients.childCount - 1; k >= 0; k--)
			{
				UnityEngine.Object.Destroy(transients.GetChild(k).gameObject);
			}
			LayoutTargetIcons();
			for (int j = 0; j < 2; j++)
			{
				displayedRemaining[j] = game.Targets.Remaining[j];
				targetImages[j].transform.parent.gameObject.SetActive(true);
			}
			warehouse.localScale = Vector3.one * warehouseBaseScale;
			overlay.gameObject.SetActive(false);
			RenderBoard();
			RenderTray();
			RenderTargets();
			Number(scoreDigits, 0, 85f);
			StartCoroutine(Opening());
		}

		private void RenderBoard()
		{
			for (int y = 0; y < 8; y++)
			{
				for (int x = 0; x < 8; x++)
				{
					Image image = boardImages[x, y];
					int skin = game.Board.Skins[x, y];
					image.gameObject.SetActive(skin >= 0);
					if (skin >= 0)
					{
						image.sprite = art.Sprite("M" + (skin + 1));
					}
					image.color = Color.white;
					image.rectTransform.localScale = Vector3.one;
					int item = game.Board.Items[x, y];
					boardIcons[x, y].gameObject.SetActive(item >= 0);
					if (item >= 0)
					{
						boardIcons[x, y].sprite = art.Sprite(ChristmasAssetCatalog.ItemNames[item]);
					}
				}
			}
		}

		private void RenderTargets()
		{
			for (int i = 0; i < 2; i++)
			{
				targetImages[i].sprite = art.Sprite(ChristmasAssetCatalog.ItemNames[game.Targets.ItemIds[i]]);
				Number(targetCounts[i], game.Targets.Remaining[i], 28f);
			}
		}

		private void Number(RectTransform parent, int value, float height)
		{
			for (int i = parent.childCount - 1; i >= 0; i--)
			{
				if (Application.isPlaying)
				{
					UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
				}
				else
				{
					UnityEngine.Object.DestroyImmediate(parent.GetChild(i).gameObject);
				}
			}
			string text = value.ToString();
			height = Mathf.Min(height, parent.rect.width / ((float)text.Length * 0.682f));
			float width = height * 0.682f;
			for (int j = 0; j < text.Length; j++)
			{
				Picture("Digit", parent, "Digit_" + text[j], new Vector2((parent.rect.width - (float)text.Length * width) / 2f + (float)j * width, 0f), new Vector2(width, height));
			}
		}

		private void RenderTray()
		{
			for (int slot = 0; slot < 3; slot++)
			{
				RectTransform root = Slots[slot];
				for (int i = root.childCount - 1; i >= 0; i--)
				{
					UnityEngine.Object.Destroy(root.GetChild(i).gameObject);
				}
				root.gameObject.SetActive(true);
				PieceData piece = game.Tray[slot];
				if (piece != null)
				{
					float scale = 0.6f * ((Mathf.Max(piece.Width, piece.Height) > 4) ? (4f / (float)Mathf.Max(piece.Width, piece.Height)) : 1f);
					RectTransform holder = Box("Piece", root, new Vector2((root.rect.width - (float)(piece.Width * 79) * scale) / 2f, (root.rect.height - (float)(piece.Height * 79) * scale) / 2f), new Vector2(piece.Width * 79, piece.Height * 79));
					holder.localScale = Vector3.one * scale;
					DrawPiece(holder, piece);
				}
			}
		}

		private void DrawPiece(RectTransform parent, PieceData piece, bool showItems = true)
		{
			for (int i = 0; i < piece.Cells.Length; i++)
			{
				CellPosition c = piece.Cells[i];
				Image image = Picture("Block", parent, "M" + (piece.Skin + 1), new Vector2(c.X * 79, c.Y * 79), CellSize);
				if (showItems && piece.Items[i] >= 0)
				{
					Image icon = Picture("Item", image.transform, ChristmasAssetCatalog.ItemNames[piece.Items[i]], Vector2.zero, new Vector2(45f, 45f));
					Center(icon.rectTransform);
					icon.preserveAspect = true;
				}
			}
		}

		public void UnlockAudio()
		{
			audioPlayer.Unlock();
		}

		public bool BeginDrag(int slot, Vector2 screen)
		{
			if (Busy || dragSlot >= 0 || game.Ended || game.Tray[slot] == null)
			{
				return false;
			}
			game.NotifyTargetPickup();
			dragSlot = slot;
			candidateX = (candidateY = -1);
			if (Slots[slot].childCount > 0)
			{
				Slots[slot].GetChild(0).gameObject.SetActive(false);
			}
			hand.gameObject.SetActive(false);
			if ((bool)guideProxy)
			{
				guideProxy.gameObject.SetActive(false);
			}
			PieceData piece = game.Tray[slot];
			dragProxy = Box("DragProxy", Root, Vector2.zero, new Vector2(piece.Width * 79, piece.Height * 79));
			DrawPiece(dragProxy, piece);
			audioPlayer.Play("chu", 0.5f);
			Drag(screen);
			return true;
		}

		public void Drag(Vector2 screen)
		{
			if (dragSlot < 0 || !dragProxy)
			{
				return;
			}
			lastPointer = screen;
			PieceData piece = game.Tray[dragSlot];
			RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screen, null, out var local);
			Vector2 topLeft = local + new Vector2(Root.rect.width / 2f, (0f - Root.rect.height) / 2f);
			topLeft.y = 0f - topLeft.y;
			topLeft -= new Vector2((float)(piece.Width * 79) / 2f, (float)(piece.Height * 79) / 2f + Mathf.Min(320f, (float)(piece.Height * 79) * 0.5f));
			dragProxy.anchoredPosition = new Vector2(topLeft.x, 0f - topLeft.y);
			Vector2 board = new Vector2(topLeft.x - BoardRoot.anchoredPosition.x, topLeft.y + BoardRoot.anchoredPosition.y);
			int x = Mathf.RoundToInt((board.x - 16f) / 78.5f);
			int y = Mathf.RoundToInt((board.y - 15f) / 78.5f);
			if (x == candidateX && y == candidateY && game.Board.CanPlace(piece, x, y))
			{
				return;
			}
			ClearPreview();
			if (!game.Board.CanPlace(piece, x, y))
			{
				candidateX = (candidateY = -1);
				return;
			}
			candidateX = x;
			candidateY = y;
			LineClearResult lines = game.Board.Preview(piece, x, y);
			foreach (CellPosition c in lines.Cells)
			{
				Image image2 = boardImages[c.X, c.Y];
				if (image2.gameObject.activeSelf)
				{
					image2.sprite = ClearSkin(lines, c.X, c.Y);
				}
			}
			for (int i = 0; i < piece.Cells.Length; i++)
			{
				CellPosition cell = piece.Cells[i];
				int gx = x + cell.X;
				int gy = y + cell.Y;
				Image image = boardImages[gx, gy];
				image.gameObject.SetActive(true);
				image.sprite = (lines.Cells.Contains(new CellPosition(gx, gy)) ? ClearSkin(lines, gx, gy) : art.Sprite("M" + (piece.Skin + 1)));
				image.color = new Color(1f, 1f, 1f, 0.5f);
				Image icon = boardIcons[gx, gy];
				icon.gameObject.SetActive(piece.Items[i] >= 0);
				if (piece.Items[i] >= 0)
				{
					icon.sprite = art.Sprite(ChristmasAssetCatalog.ItemNames[piece.Items[i]]);
				}
				Image proxyCell = dragProxy.GetChild(i).GetComponent<Image>();
				proxyCell.sprite = image.sprite;
			}
			clearHint.SetLines(lines);
			clearHint.transform.SetAsLastSibling();
		}

		private Sprite ClearSkin(LineClearResult lines, int x, int y)
		{
			return art.Sprite("S" + ((lines.Rows.Contains(y) ? x : y) % 8 + 1));
		}

		private void ClearPreview()
		{
			if ((bool)clearHint)
			{
				clearHint.Clear();
			}
			if (game != null && game.Board != null)
			{
				RenderBoard();
			}
			if (!dragProxy || dragSlot < 0 || game.Tray == null || game.Tray[dragSlot] == null)
			{
				return;
			}
			foreach (Transform child in dragProxy)
			{
				child.GetComponent<Image>().sprite = art.Sprite("M" + (game.Tray[dragSlot].Skin + 1));
			}
		}

		public void EndDrag(Vector2 screen)
		{
			if (dragSlot >= 0)
			{
				Drag(screen);
				int slot = dragSlot;
				int x = candidateX;
				int y = candidateY;
				ClearPreview();
				dragSlot = -1;
				if (x < 0 || !game.TryPlace(slot, x, y))
				{
					StartCoroutine(ReturnPiece(slot));
				}
			}
		}

		private IEnumerator ReturnPiece(int slot)
		{
			Busy = true;
			RectTransform proxy = dragProxy;
			dragProxy = null;
			Vector3 start = proxy.position;
			Vector3 end = Slots[slot].TransformPoint(new Vector3(Slots[slot].rect.width / 2f, (0f - Slots[slot].rect.height) / 2f));
			Vector3 scale = proxy.localScale;
			for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
			{
				float p = 1f - Mathf.Pow(1f - t / 0.25f, 2f);
				proxy.position = Vector3.Lerp(start, end, p);
				proxy.localScale = Vector3.Lerp(scale, Vector3.one * 0.6f, p);
				yield return null;
			}
			UnityEngine.Object.Destroy(proxy.gameObject);
			if (Slots[slot].childCount > 0)
			{
				Slots[slot].GetChild(0).gameObject.SetActive(true);
			}
			Busy = false;
		}

		private void CancelDrag()
		{
			if ((bool)dragProxy)
			{
				UnityEngine.Object.Destroy(dragProxy.gameObject);
			}
			dragProxy = null;
			ClearPreview();
			if (dragSlot >= 0 && Slots != null && Slots[dragSlot].childCount > 0)
			{
				Slots[dragSlot].GetChild(0).gameObject.SetActive(true);
			}
			dragSlot = -1;
		}

		public void Placed(PieceData piece, int x, int y, LineClearResult clear)
		{
			if ((bool)dragProxy)
			{
				UnityEngine.Object.Destroy(dragProxy.gameObject);
			}
			dragProxy = null;
			firstMove = false;
			hand.gameObject.SetActive(false);
			audioPlayer.Play("luo");
			guideOutline.gameObject.SetActive(false);
			if ((bool)guideProxy)
			{
				guideProxy.gameObject.SetActive(false);
			}
			StartCoroutine(PlaceFlash(piece, x, y));
			StartCoroutine(PlacementFeedback(piece, x, y, clear));
		}

		private IEnumerator PlaceFlash(PieceData piece, int x, int y)
		{
			List<RoundedRectGraphic> flashes = new List<RoundedRectGraphic>();
			CellPosition[] cells = piece.Cells;
			for (int i = 0; i < cells.Length; i++)
			{
				CellPosition c = cells[i];
				RoundedRectGraphic flash = Rounded("PlacementEdge", BoardRoot, CellPoint(x + c.X, y + c.Y), CellSize, 6.5f, Color.clear, 2f);
				flash.BorderColor = new Color(1f, 0.82f, 0.92f);
				flashes.Add(flash);
			}
			for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
			{
				foreach (RoundedRectGraphic flash2 in flashes)
				{
					if ((bool)flash2)
					{
						flash2.BorderColor = new Color(1f, 0.82f, 0.92f, 1f - t / 0.8f);
						flash2.SetVerticesDirty();
					}
				}
				yield return null;
			}
			foreach (RoundedRectGraphic flash3 in flashes)
			{
				if ((bool)flash3)
				{
					UnityEngine.Object.Destroy(flash3.gameObject);
				}
			}
		}

		private IEnumerator PlacementFeedback(PieceData piece, int x, int y, LineClearResult clear)
		{
			Busy = true;
			bool refreshed = false;
			try
			{
				CellPosition[] cells = piece.Cells;
				for (int j = 0; j < cells.Length; j++)
				{
					CellPosition c = cells[j];
					Image image = boardImages[x + c.X, y + c.Y];
					image.gameObject.SetActive(true);
					image.sprite = art.Sprite("M" + (piece.Skin + 1));
				}
				if (clear.LineCount > 0)
				{
					audioPlayer.Clear(clear.LineCount);
					snow.Burst(clear.LineCount);
					StartCoroutine(Shake());
					StartCoroutine(FloatingScore(clear.Score + game.Combo.Level * 100, CellPoint(x, y), (game.Combo.Level > 0) ? Color.yellow : Color.white));
					foreach (CellPosition cell in clear.Cells)
					{
						boardImages[cell.X, cell.Y].sprite = ClearSkin(clear, cell.X, cell.Y);
					}
					foreach (int row in clear.Rows)
					{
						effects.Spine(BoardRoot, "playgame_elimination", "colour_elimination_Hor_L", new Vector2(330f, 15f + ((float)row + 0.5f) * 78.5f));
					}
					foreach (int column in clear.Columns)
					{
						effects.Spine(BoardRoot, "playgame_elimination", "colour_elimination_Ver_T", new Vector2(16f + ((float)column + 0.5f) * 78.5f, 330f));
					}
					if (clear.Rows.Count > 0)
					{
						effects.Spine(BoardRoot, "playgame_elimination", "diffusion_hor_in_L", new Vector2(330f, 15f + ((float)clear.Rows.Average() + 0.5f) * 78.5f));
					}
					if (clear.Columns.Count > 0)
					{
						effects.Spine(BoardRoot, "playgame_elimination", "diffusion_ver_in_T", new Vector2(16f + ((float)clear.Columns.Average() + 0.5f) * 78.5f, 330f));
					}
					int index = 0;
					foreach (CellPosition c2 in clear.Cells)
					{
						if (clear.CellItems.TryGetValue(c2, out var item))
						{
							StartCoroutine(FlyItem(item, boardImages[c2.X, c2.Y].rectTransform.position, (float)index++ * 0.025f));
						}
					}
					if (game.Board.EmptyCount == 64)
					{
						effects.Spine(BoardRoot, "gameplay_clear_unbelievable", "in", new Vector2(330f, 310f), 0.77f);
						audioPlayer.Play("unbelievable", 0.5f);
						StartCoroutine(AllClearFill());
					}
					else
					{
						if (game.Combo.Level > 0)
						{
							effects.PlayCombo(BoardRoot, game.Combo.Level);
						}
						string word = ((clear.LineCount >= 5) ? "excellect" : ((clear.LineCount == 4) ? "amazing" : ((clear.LineCount == 3) ? "great" : ((clear.LineCount == 2) ? "good" : null))));
						if (word != null)
						{
							effects.Spine(BoardRoot, "gameplay_word", word + "_blue", new Vector2(330f, 330f), 1f);
							if (word == "great" || word == "good")
							{
								audioPlayer.Play(word, 0.5f);
							}
						}
					}
					for (float t = 0f; t < 0.32f; t += Time.unscaledDeltaTime)
					{
						foreach (CellPosition c3 in clear.Cells)
						{
							int offset = (clear.Rows.Contains(c3.Y) ? c3.X : c3.Y);
							if (t >= 0.04f + 0.035f * (float)offset)
							{
								boardImages[c3.X, c3.Y].gameObject.SetActive(false);
							}
						}
						yield return null;
					}
				}
				RenderBoard();
				RenderTray();
				StartCoroutine(RollScore());
				if (clear.LineCount > 0)
				{
					yield return new WaitForSecondsRealtime(0.9f);
				}
				RenderTargets();
				for (int i = 0; i < 2; i++)
				{
					if (game.Targets.Remaining[i] == 0)
					{
						IEnumerator delivery = FlyToWarehouse(i);
						while (delivery.MoveNext())
						{
							yield return delivery.Current;
						}
					}
				}
				refreshed = true;
				Busy = false;
				if (game.Ended)
				{
					IEnumerator ending = ShowEnd();
					while (ending.MoveNext())
					{
						yield return ending.Current;
					}
				}
			}
			finally
			{
				try
				{
					if (!refreshed)
					{
						RenderBoard();
						RenderTray();
						RenderTargets();
					}
				}
				finally
				{
					Busy = false;
				}
			}
		}

		private IEnumerator AllClearFill()
		{
			yield return new WaitForSecondsRealtime(0.5f);
			RectTransform root = Box("AllClearFill", BoardRoot, Vector2.zero, new Vector2(660f, 660f));
			Image[,] tiles = new Image[8, 8];
			for (int y2 = 0; y2 < 8; y2++)
			{
				for (int x = 0; x < 8; x++)
				{
					tiles[x, y2] = Picture("FillTile", root, "M" + (ShapeLibrary.OpeningSkins[y2 * 8 + x] + 1), CellPoint(x, y2), CellSize);
					tiles[x, y2].color = Color.clear;
				}
			}
			for (float t = 0f; t < 0.63f; t += Time.unscaledDeltaTime)
			{
				for (int y = 0; y < 8; y++)
				{
					for (int x2 = 0; x2 < 8; x2++)
					{
						float appear = 0.03f * (float)(7 - y);
						float disappear = 0.39f + 0.03f * (float)y;
						float alpha = Mathf.Clamp01((t - appear) / 0.03f) * (1f - Mathf.Clamp01((t - disappear) / 0.03f));
						tiles[x2, y].color = new Color(1f, 1f, 1f, alpha);
					}
				}
				yield return null;
			}
			UnityEngine.Object.Destroy(root.gameObject);
		}

		private IEnumerator FloatingScore(int score, Vector2 position, Color color)
		{
			Text text = Label("FloatingScore", BoardRoot, "+" + score, position - new Vector2(75f, 0f), new Vector2(250f, 90f), 60, color);
			Outline outline = text.gameObject.AddComponent<Outline>();
			outline.effectColor = new Color(0.1f, 0.14f, 0.49f);
			outline.effectDistance = new Vector2(3f, -3f);
			Vector2 start = text.rectTransform.anchoredPosition;
			for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
			{
				text.rectTransform.anchoredPosition = start + Vector2.up * 90f * (1f - Mathf.Pow(1f - t / 0.8f, 2f));
				text.color = new Color(color.r, color.g, color.b, Mathf.Clamp01((0.8f - t) / 0.6f));
				yield return null;
			}
			UnityEngine.Object.Destroy(text.gameObject);
		}

		private IEnumerator Shake()
		{
			Vector2[] offsets = new Vector2[4]
			{
				new Vector2(20f, -20f),
				new Vector2(-20f, 20f),
				new Vector2(10f, -10f),
				Vector2.zero
			};
			Vector2 previous = Vector2.zero;
			Vector2[] array = offsets;
			foreach (Vector2 next in array)
			{
				for (float t = 0f; t < 0.1f; t += Time.unscaledDeltaTime)
				{
					Root.anchoredPosition = layoutRootPosition + Vector2.Lerp(previous, next, Mathf.SmoothStep(0f, 1f, t / 0.1f)) * CurrentLayout.StageScale;
					yield return null;
				}
				previous = next;
			}
			Root.anchoredPosition = layoutRootPosition;
		}

		private IEnumerator FlyItem(int item, Vector3 start, float delay)
		{
			yield return new WaitForSecondsRealtime(delay);
			int slot = Array.IndexOf(game.Targets.ItemIds, item);
			if (slot >= 0)
			{
				Image icon = Picture("FlyingItem", transients, ChristmasAssetCatalog.ItemNames[item], Vector2.zero, new Vector2(45f, 45f));
				icon.preserveAspect = true;
				icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
				Vector3 end = targetImages[slot].rectTransform.TransformPoint(targetImages[slot].rectTransform.rect.center);
				Vector3 control = (start + end) / 2f + Vector3.up * 180f * Root.localScale.x;
				for (float time = 0f; time < 0.7f; time += Time.unscaledDeltaTime)
				{
					float p = time / 0.7f;
					float q = 1f - p;
					icon.transform.position = q * q * start + 2f * q * p * control + p * p * end;
					yield return null;
				}
				UnityEngine.Object.Destroy(icon.gameObject);
				displayedRemaining[slot] = Mathf.Max(0, displayedRemaining[slot] - 1);
				Number(targetCounts[slot], displayedRemaining[slot], 28f);
			}
		}

		private IEnumerator FlyToWarehouse(int slot)
		{
			Image source = targetImages[slot];
			if (source.transform.parent.gameObject.activeSelf)
			{
				Image image = Picture("CompletedTarget", transients, ChristmasAssetCatalog.ItemNames[game.Targets.ItemIds[slot]], Vector2.zero, new Vector2(60f, 60f));
				image.preserveAspect = true;
				Vector3 start = source.transform.position;
				Vector3 end = warehouse.TransformPoint(warehouse.rect.center);
				Vector3 control = (start + end) / 2f + Vector3.up * 180f * Root.localScale.x;
				source.transform.parent.gameObject.SetActive(false);
				for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
				{
					float p = t / 0.7f;
					float q = 1f - p;
					image.transform.position = q * q * start + 2f * q * p * control + p * p * end;
					image.transform.localScale = Vector3.one * (1f - 0.6f * p);
					yield return null;
				}
				UnityEngine.Object.Destroy(image.gameObject);
				IEnumerator bounce = effects.Bounce(warehouse, 1.03f, 0.32f, () => Vector3.one * warehouseBaseScale);
				while (bounce.MoveNext())
				{
					yield return bounce.Current;
				}
			}
		}

		private IEnumerator RollScore()
		{
			int previous = displayScore;
			int next = game.Board.Score;
			for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
			{
				Number(scoreDigits, Mathf.RoundToInt(Mathf.Lerp(previous, next, 1f - Mathf.Pow(1f - t / 0.4f, 4f))), 85f);
				yield return null;
			}
			displayScore = next;
			Number(scoreDigits, next, 85f);
			if (next >= bestScore)
			{
				bestScore = next;
				bestRoot.GetComponentInChildren<Text>().text = next.ToString();
				effects.Spine(BoardRoot, "gameplay_word", "newhighscore", new Vector2(330f, 150f));
				audioPlayer.Play("xiaochu6", 0.5f);
			}
		}

		private IEnumerator Opening()
		{
			Busy = true;
			hand.gameObject.SetActive(false);
			for (int y2 = 7; y2 >= 0; y2--)
			{
				for (int x = 0; x < 8; x++)
				{
					boardImages[x, y2].gameObject.SetActive(true);
					boardImages[x, y2].sprite = art.Sprite("M" + (ShapeLibrary.OpeningSkins[y2 * 8 + x] + 1));
				}
				yield return new WaitForSecondsRealtime(0.03f);
			}
			yield return new WaitForSecondsRealtime(0.15f);
			for (int y = 0; y < 8; y++)
			{
				for (int x2 = 0; x2 < 8; x2++)
				{
					boardImages[x2, y].gameObject.SetActive(game.Board.Skins[x2, y] >= 0);
				}
				yield return new WaitForSecondsRealtime(0.03f);
			}
			RenderBoard();
			Busy = false;
			yield return null;
			game.Analytics.SceneReady();
		}

		private IEnumerator ShowEnd()
		{
			if (!game.Won)
			{
				audioPlayer.Play("fail");
			}
			title.text = (game.Won ? "COLLECTED!" : "GAME OVER");
			hint.text = (game.Won ? "You collected all the missing Christmas items!" : "One more move can change everything!");
			successLogo.sprite = game.Config.SuccessLogo;
			successLogo.gameObject.SetActive(game.Won && (bool)successLogo.sprite);
			failureLogo.gameObject.SetActive(!game.Won);
			overlay.gameObject.SetActive(true);
			for (float t = 0f; t < 0.32f; t += Time.unscaledDeltaTime)
			{
				float p = t / 0.32f - 1f;
				panel.localScale = Vector3.one * endPanelScale * (1f + 2.70158f * p * p * p + 1.70158f * p * p);
				yield return null;
			}
			panel.localScale = Vector3.one * endPanelScale;
		}

		private void Update()
		{
			if (!(game == null) && game.Combo != null)
			{
				clock.gameObject.SetActive(game.Combo.Level > 0);
				clockHand.rectTransform.localEulerAngles = new Vector3(0f, 0f, 0f - (float)((game.Combo.ExpiresAt - Time.unscaledTimeAsDouble) / 10.0 * 360.0));
				cat.localEulerAngles = new Vector3(0f, 0f, 0.5f + 1.5f * Mathf.Sin(Time.unscaledTime * MathF.PI * 2f / 5f));
				if (overlay.gameObject.activeSelf)
				{
					retry.localScale = Vector3.one * (1f + 0.07f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * MathF.PI / 0.62f)));
				}
				UpdateTutorial();
			}
		}

		private void UpdateTutorial()
		{
			bool show = firstMove && !Busy && !game.Ended && game.Tray[1] != null;
			guideOutline.gameObject.SetActive(show);
			if (!show)
			{
				hand.gameObject.SetActive(false);
				if ((bool)guideProxy)
				{
					guideProxy.gameObject.SetActive(false);
				}
				return;
			}
			PieceData piece = game.Tray[1];
			if (guideNeedsBuild)
			{
				guideOutline.SetCells(piece.Cells.Select((CellPosition c) => new CellPosition(c.X + 4, c.Y + 1)));
				guideStarted = Time.unscaledTime;
				guideNeedsBuild = false;
				guideProxy = Box("TutorialPiece", Root, Vector2.zero, new Vector2((float)piece.Width * 78.5f, (float)piece.Height * 78.5f));
				DrawPiece(guideProxy, piece, false);
				Image[] componentsInChildren = guideProxy.GetComponentsInChildren<Image>();
				foreach (Image image in componentsInChildren)
				{
					image.color = new Color(1f, 1f, 1f, 0.4f);
				}
			}
			if (dragSlot >= 0)
			{
				hand.gameObject.SetActive(false);
				guideProxy.gameObject.SetActive(false);
				guideStarted = Time.unscaledTime;
				return;
			}
			float elapsed = Time.unscaledTime - guideStarted;
			float cycle = Mathf.Repeat(Mathf.Max(0f, elapsed - 0.5f), 3.26f);
			bool moving = elapsed >= 0.5f && cycle >= 0.46f && cycle < 2.76f;
			hand.gameObject.SetActive(moving);
			guideProxy.gameObject.SetActive(moving);
			if (moving)
			{
				RectTransform slot = Slots[1];
				Vector3 start = slot.TransformPoint(slot.rect.center);
				Vector3 end = BoardRoot.TransformPoint(new Vector3(16f + (4f + (float)piece.Width / 2f) * 78.5f, 0f - (15f + (1f + (float)piece.Height / 2f) * 78.5f)));
				float p = Mathf.Clamp01((cycle - 0.46f) / 1.8f);
				p = 1f - Mathf.Pow(1f - p, 3f);
				Vector3 center = Vector3.Lerp(start, end, p);
				guideProxy.position = center - guideProxy.TransformVector(new Vector3(guideProxy.rect.width / 2f, (0f - guideProxy.rect.height) / 2f));
				hand.position = center + Root.TransformVector(new Vector3(-30f, 10f));
				hand.localEulerAngles = new Vector3(0f, 0f, 45f);
				hand.SetAsLastSibling();
			}
		}
	}
}

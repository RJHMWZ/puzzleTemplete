using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ChristmasBlockBlast
{
    public sealed class GameUIController : MonoBehaviour
    {
        [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("<Root>k__BackingField")]
        private RectTransform sceneRoot;
        [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("<BoardRoot>k__BackingField")]
        private RectTransform boardRoot;
        [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("<Slots>k__BackingField")]
        private RectTransform[] slots;
        public RectTransform Root { get => sceneRoot; private set => sceneRoot = value; }
        public RectTransform BoardRoot { get => boardRoot; private set => boardRoot = value; }
        public RectTransform[] Slots { get => slots; private set => slots = value; }
        public Vector2 ViewportSize => Root ? ((RectTransform)Root.parent).rect.size : Vector2.zero;
        public bool Busy { get; private set; }
        public ReferenceLayout CurrentLayout { get; private set; }
        public bool RejectedSafeArea { get; private set; }
        private GameFlowController game;
        private ChristmasAssetCatalog art;
        private AudioController audioPlayer;
        private VFXController effects;
        [SerializeField] private RectTransform background, cat, warehouse, targets, tray, overlay, panel, hand, clock, chatbox, installRoot, installIcon, transients;
        [SerializeField] private Image clockHand;
        [SerializeField] private Text title, hint;
        [SerializeField] private RectTransform scoreRoot, scoreDigits, bestRoot, installLayer;
        private float warehouseBaseScale = 1;
        private readonly Image[,] boardImages = new Image[8, 8], boardIcons = new Image[8, 8];
        private readonly Image[] targetImages = new Image[2];
        private readonly RectTransform[] targetCounts = new RectTransform[2];
        [SerializeField] private ClearHintGraphic clearHint;
        [SerializeField] private GuideOutlineGraphic guideOutline;
        private RectTransform guideProxy;
        private bool guideNeedsBuild = true;
        private float guideStarted;
        private RectTransform dragProxy;
        private int dragSlot = -1, candidateX = -1, candidateY = -1;
        private Vector2 lastPointer;
        private bool landscape, firstMove = true;
        private int displayScore, bestScore = 30280000;
        [SerializeField] private Image successLogo, failureLogo;
        private readonly int[] displayedRemaining = new int[2];
        [SerializeField] private RectTransform retry;
        [SerializeField] private Font font;
        private float endPanelScale = 1;
        private SnowController snow;
        private Vector2 layoutRootPosition;
        private static readonly Vector2 CellSize = new Vector2(79, 79);

        public void Initialize(GameFlowController controller)
        {
            game = controller; art = game.Art;
            if (!font && title) font = title.font;
            if (!font) throw new System.InvalidOperationException("Assign the Christmas UI font in the scene before exporting");
            audioPlayer = GetComponent<AudioController>() ?? gameObject.AddComponent<AudioController>();
            if (Application.isPlaying) audioPlayer.Initialize(art);
            effects = GetComponent<VFXController>() ?? gameObject.AddComponent<VFXController>(); effects.Art = art;
            if (Root)
            {
                BindScene();
                InitializeLayoutAndSnow();
                return;
            }
            var canvas = new GameObject("ChristmasCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 100;
            Root = Box("OriginalDesignSpace", canvas.transform, Vector2.zero, new Vector2(720, 1280));
            Root.anchorMin = Root.anchorMax = new Vector2(.5f, .5f);
            Root.pivot = new Vector2(.5f, .5f);
            BuildBackground();
            BoardRoot = Box("Grid", Root, new Vector2(30, 230), new Vector2(660, 660));
            Picture("BoardFrame", BoardRoot, "kuang", new Vector2(-5, -15), new Vector2(668, 678));
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++)
            {
                boardImages[x, y] = Picture("Cell_" + x + "_" + y, BoardRoot, "M8", CellPoint(x, y), CellSize);
                boardIcons[x, y] = Picture("Item", boardImages[x, y].transform, "Icon_GiftBox", Vector2.zero, new Vector2(45, 45));
                Center(boardIcons[x, y].rectTransform);
                boardIcons[x, y].preserveAspect = true;
            }
            clearHint = Box("ClearHint", BoardRoot, Vector2.zero, new Vector2(660, 660)).gameObject.AddComponent<ClearHintGraphic>();
            clearHint.raycastTarget = false; clearHint.Clear();
            guideOutline = Box("GuideOutline", BoardRoot, Vector2.zero, new Vector2(660, 660)).gameObject.AddComponent<GuideOutlineGraphic>();
            guideOutline.raycastTarget = false;
            cat = Picture("Cat", Root, "Cat", new Vector2(493, 45), new Vector2(200, 256)).rectTransform;
            warehouse = Picture("Warehouse", Root, "Warehouse", new Vector2(9, 15), new Vector2(244, 296)).rectTransform;
            warehouse.localEulerAngles = new Vector3(0, 0, -4);
            targets = Box("ItemBox", Root, new Vector2(262, 108), new Vector2(223, 108));
            for (int i = 0; i < 2; i++)
            {
                var slot = Box("Item_" + i, targets, new Vector2(8 + 111 * i, 8), new Vector2(96, 92));
                Rounded("Frame", slot, new Vector2(10, -8), new Vector2(76, 76), 16, new Color(.94f, .95f, .94f), 3);
                targetImages[i] = Picture("Icon", slot, "Icon_GiftBox", new Vector2(18, 0), new Vector2(60, 60));
                targetImages[i].preserveAspect = true;
                targetCounts[i] = Box("Count", slot, new Vector2(0, 72), new Vector2(96, 28));
            }
            scoreRoot = Box("Score", Root, Vector2.zero, new Vector2(353, 453));
            scoreDigits = Box("ScoreClip", scoreRoot, new Vector2(0, 268), new Vector2(353 / .8f, 91)); scoreDigits.localScale = Vector3.one * .8f;
            bestRoot = Box("HighestScore", Root, Vector2.zero, new Vector2(287, 102));
            Picture("Crown", bestRoot, "backgroundscore_highest3_material_3033", new Vector2(5, 16), new Vector2(90, 70));
            Label("Value", bestRoot, "30280000", new Vector2(103, 14), new Vector2(173, 75), 60, new Color(1, .86f, .22f));
            // Match the reference prefab's visibility, as explicitly confirmed by the user.
            scoreRoot.gameObject.SetActive(false);
            bestRoot.gameObject.SetActive(false);
            var bubble = Rounded("Chatbox", Root, Vector2.zero, new Vector2(255, 106), 18, Color.white, 2);
            chatbox = bubble.rectTransform;
            Label("Text", bubble.transform, "Let's collect\nChristmas items!", new Vector2(12, 12), new Vector2(231, 82), 27, new Color(.36f, .25f, .22f));
            clock = Box("ComboTimer", Root, Vector2.zero, new Vector2(234, 102));
            Picture("Frame", clock, "Clock_Frame", new Vector2(27, -48), new Vector2(180, 180));
            Picture("Tick", clock, "Clock_Tick", new Vector2(27, -36), new Vector2(180, 180));
            clockHand = Picture("Hand", clock, "Clock_Hand", new Vector2(116, 54), new Vector2(180, 180)); clockHand.rectTransform.pivot = new Vector2(.55f, 1 - .49444444f);
            tray = Box("Tray", Root, new Vector2(30, 950), new Vector2(660, 200));
            Slots = new RectTransform[3];
            for (int i = 0; i < 3; i++)
            {
                Slots[i] = Box("TraySlot_" + i, tray, new Vector2(220 * i, 0), new Vector2(220, 200));
                var hit = Slots[i].gameObject.AddComponent<Image>(); hit.color = Color.clear;
                var drag = Slots[i].gameObject.AddComponent<PieceDragController>(); drag.View = this; drag.Slot = i;
            }
            var install = Picture("Install", Root, "Install", new Vector2(528, 1190), new Vector2(180, 80));
            installRoot = install.rectTransform;
            Label("Label", install.transform, "Install", new Vector2(26, 33), new Vector2(110, 34), 29, new Color(1, .98f, .6f));
            installIcon = Picture("Icon_BlockBlast", Root, "Icon", new Vector2(435, 1176), new Vector2(100, 100)).rectTransform;
            installIcon.GetComponent<Image>().preserveAspect = true;
            installLayer = Box("InstallOverlay", Root, Vector2.zero, new Vector2(720, 1280));
            installIcon.SetParent(installLayer, false); installRoot.SetParent(installLayer, false);
            transients = Box("TransientEffects", Root, Vector2.zero, Vector2.zero);
            hand = Picture("GuideHand", Root, "GuideHand", new Vector2(350, 950), new Vector2(114, 163)).rectTransform;
            BuildEndPanel();
            InitializeLayoutAndSnow();
        }
        private void BindScene()
        {
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++)
            {
                boardImages[x, y] = BoardRoot.Find("Cell_" + x + "_" + y).GetComponent<Image>();
                boardIcons[x, y] = boardImages[x, y].transform.Find("Item").GetComponent<Image>();
            }
            for (int i = 0; i < 2; i++)
            {
                targetImages[i] = targets.Find("Item_" + i + "/Icon").GetComponent<Image>();
                targetCounts[i] = (RectTransform)targets.Find("Item_" + i + "/Count");
            }
            var button = retry.GetComponentInChildren<Button>(true);
            button.onClick.RemoveListener(game.Restart);
            button.onClick.AddListener(game.Restart);
        }
        private void InitializeLayoutAndSnow()
        {
            LayoutTargetIcons();
            BindInstallButton(installRoot);
            BindInstallButton(installIcon);
            BlockPuzzle.Systems.IvyAnalyticsVisibilityObserver.ObserveForSession(panel.gameObject, game.Analytics);
            // Match the source prefab: the board is in front of the header artwork.
            cat.SetSiblingIndex(1); warehouse.SetSiblingIndex(2); targets.SetSiblingIndex(3);
            // The source atlas marks BgMask as repeating; its prefab scales tiles by 1.8.
            var pattern = background.Find("BgMask").GetComponent<Image>();
            pattern.type = Image.Type.Tiled;
            pattern.pixelsPerUnitMultiplier = 1f / 1.8f;
            snow = GetComponent<SnowController>() ?? gameObject.AddComponent<SnowController>();
            snow.Initialize(Root, art.Sprite("Icon_Snowflake"));
            var layout = GetComponent<ResponsiveLayoutController>() ?? gameObject.AddComponent<ResponsiveLayoutController>(); layout.View = this;
            if (!FindObjectOfType<EventSystem>()) new GameObject("ChristmasEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Canvas.ForceUpdateCanvases();
            ApplyLayout(Screen.safeArea, true);
            // Keep both CTA hit areas above the full-screen endcard dimmer.
            installLayer.SetAsLastSibling();
        }
#if UNITY_EDITOR
        public void PrepareScenePreview(GameFlowController controller)
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Stop play mode before preparing the scene");
            Initialize(controller);
            var board = new BoardController(); board.Prefill();
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++)
            {
                int skin = board.Skins[x, y];
                boardImages[x, y].gameObject.SetActive(skin >= 0);
                if (skin >= 0) boardImages[x, y].sprite = art.Sprite("M" + (skin + 1));
                boardIcons[x, y].gameObject.SetActive(false);
            }
            for (int i = 0; i < 2; i++)
            {
                targetImages[i].sprite = art.Sprite(ChristmasAssetCatalog.ItemNames[i == 0 ? controller.Config.FirstTargetItem : controller.Config.SecondTargetItem]);
                Number(targetCounts[i], controller.RequiredTargetCount(i), 28);
            }
            clock.gameObject.SetActive(false); hand.gameObject.SetActive(false);
            guideOutline.gameObject.SetActive(false); overlay.gameObject.SetActive(false);
        }
#endif
        public static RectTransform Box(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(position.x, -position.y); rect.sizeDelta = size; return rect;
        }
        private Image Picture(string name, Transform parent, string sprite, Vector2 position, Vector2 size)
        {
            var image = Box(name, parent, position, size).gameObject.AddComponent<Image>(); image.sprite = art.Sprite(sprite); image.raycastTarget = false; return image;
        }
        private Text Label(string name, Transform parent, string text, Vector2 position, Vector2 size, int sizeFont, Color color)
        {
            var label = Box(name, parent, position, size).gameObject.AddComponent<Text>(); label.font = font;
            label.text = text; label.fontSize = sizeFont; label.fontStyle = FontStyle.Bold; label.color = color;
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false; return label;
        }
        private RoundedRectGraphic Rounded(string name, Transform parent, Vector2 position, Vector2 size, float radius, Color color, float border = 0)
        {
            var graphic = Box(name, parent, position, size).gameObject.AddComponent<RoundedRectGraphic>();
            graphic.Radius = radius; graphic.color = color; graphic.BorderWidth = border; graphic.raycastTarget = false;
            return graphic;
        }
        private static void Center(RectTransform rect) { rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = Vector2.zero; }
        private static Vector2 CellPoint(int x, int y) => new Vector2(16 + x * 78.5f, 15 + y * 78.5f);
        private void BuildBackground()
        {
            background = Box("Background", Root, Vector2.zero, new Vector2(720, 1280));
            Picture("Bg", background, "bg", Vector2.zero, new Vector2(720, 1280));
            var mask = Picture("BgMask", background, "BgMask", Vector2.zero, new Vector2(720, 1280)); mask.color = new Color(1, 1, 1, .15f);
            Picture("Frame_1", background, "Frame_1", Vector2.zero, new Vector2(360, 621));
            Picture("Frame_2", background, "Frame_2", new Vector2(310, 0), new Vector2(410, 447));
            Picture("Frame_3", background, "Frame_3", new Vector2(0, 957), new Vector2(300, 323));
            Picture("Frame_4", background, "Frame_4", new Vector2(306, 244), new Vector2(414, 1036));
        }
        private void BuildEndPanel()
        {
            overlay = Box("GameOver", Root, Vector2.zero, new Vector2(720, 1280));
            var dim = overlay.gameObject.AddComponent<Image>(); dim.color = new Color(10 / 255f, 7 / 255f, 34 / 255f, .72f);
            panel = Box("Panel", overlay, new Vector2(70, 370), new Vector2(580, 500));
            // Keep the original logo's center and visible width with the wider brand artwork.
            failureLogo = Picture("FailureLogo", panel, "Logo 1", new Vector2(-20, -208), new Vector2(620, 332));
            failureLogo.preserveAspect = true;
            successLogo = Picture("SuccessLogo", panel, "Logo 1", new Vector2(-20, -208), new Vector2(620, 332)); successLogo.sprite = game.Config.SuccessLogo; successLogo.preserveAspect = true;
            title = Label("Title", panel, "GAME OVER", new Vector2(0, 212), new Vector2(580, 92), 64, new Color(.99f, .99f, .92f));
            retry = Box("TryBtn", panel, new Vector2(115, 482), new Vector2(350, 90));
            Rounded("Shadow", retry, new Vector2(0, 8), new Vector2(350, 82), 24, new Color(0, .44f, 0));
            var buttonImage = Rounded("Bg", retry, Vector2.zero, new Vector2(350, 82), 24, new Color(.26f, .79f, .25f)); buttonImage.raycastTarget = true;
            var button = buttonImage.gameObject.AddComponent<Button>(); button.onClick.AddListener(game.Restart);
            Label("Label", retry, "TRY AGAIN", Vector2.zero, new Vector2(350, 82), 34, Color.white);
            hint = Label("Hint", panel, "One more move can change everything!", new Vector2(80, 623), new Vector2(420, 30), 22, new Color(.73f, .68f, 1));
            overlay.gameObject.SetActive(false);
        }
        public void ApplyLayout(Rect safeArea, bool mapScreenToCanvas = false)
        {
            if (!Root) return;
            Vector2 viewport = ViewportSize;
            if (viewport.x <= 0 || viewport.y <= 0) return;
            if (mapScreenToCanvas)
            {
                var canvas = Root.GetComponentInParent<Canvas>();
                var screen = new Vector2(Screen.width, Screen.height);
                RejectedSafeArea = !ReferenceLayout.ValidSafeArea(screen, canvas.pixelRect, safeArea);
                safeArea = ReferenceLayout.CanvasSafeArea(viewport, canvas.pixelRect, screen, safeArea);
            }
            CancelDrag();
            var layout = new ReferenceLayout(safeArea.size); CurrentLayout = layout; landscape = layout.Landscape;
            Root.sizeDelta = layout.RootSize;
            Root.localScale = Vector3.one * layout.TotalScale;
            layoutRootPosition = safeArea.center - viewport * .5f;
            Root.anchoredPosition = layoutRootPosition;
            Vector2 parent = layout.RootSize;
            ReferenceLayout.CenterNode(BoardRoot, parent, new Vector2(660, 660), Vector2.one, Vector2.zero,
                new Vector2(0, landscape ? 0 : -80));
            ReferenceLayout.CenterNode(tray, parent, landscape ? new Vector2(198, 660) : new Vector2(660, 200),
                Vector2.one, Vector2.zero, landscape ? new Vector2(ReferenceLayout.TrayCenter, 0) : new Vector2(0, 410));
            float left = ReferenceLayout.LeftCenter;
            ReferenceLayout.CenterNode(targets, parent, new Vector2(223, 108), Vector2.one, Vector2.zero,
                landscape ? new Vector2(left, Mathf.Max(layout.HighestCenterY, -330 + 54)) : new Vector2(13, -478));
            warehouseBaseScale = landscape ? .7f : 1;
            ReferenceLayout.CenterNode(warehouse, parent, new Vector2(244, 296), Vector2.one * warehouseBaseScale,
                new Vector2(.49204573f, .73917609f), landscape ? new Vector2(left, layout.WarehouseCenterY) : new Vector2(-229, -477));
            ReferenceLayout.CenterNode(cat, parent, new Vector2(200, 256), new Vector2(landscape ? -1 : 1, 1),
                new Vector2(.58508178f, .73359471f), landscape ? new Vector2(left, layout.TimerCenterY) : new Vector2(233, -467));
            ReferenceLayout.CenterNode(scoreRoot, parent, new Vector2(353, 453), Vector2.one * .77f,
                new Vector2(.50141643f, ReferenceLayout.ScoreAnchorY), landscape ? new Vector2(left, layout.ScoreCenterY) : new Vector2(0, -544));
            ReferenceLayout.CenterNode(bestRoot, parent, new Vector2(287, 102), Vector2.one * (landscape ? 1 : .7f),
                Vector2.zero, landscape ? new Vector2(left, layout.HighestCenterY) : new Vector2(-219, -579));
            ReferenceLayout.CenterNode(clock, parent, new Vector2(234, 102), Vector2.one * .5f,
                new Vector2(.5f, .5f), landscape ? new Vector2(left, layout.TimerCenterY) : new Vector2(249, -465));
            ReferenceLayout.CenterNode(chatbox, parent, new Vector2(255, 106), Vector2.one * .75f,
                Vector2.zero, landscape ? new Vector2(left + 90, layout.TimerCenterY - 132) : new Vector2(95, -579));
            for (int i = 0; i < 3; i++) SetRect(Slots[i], landscape ? new Vector2(0, i * 220) : new Vector2(i * 220, 0),
                landscape ? new Vector2(198, 220) : new Vector2(220, 200));
            // UI_Base and the end card are stage overlays; undo only the gameplay group's scale.
            installLayer.localScale = overlay.localScale = Vector3.one / layout.GameplayScale;
            SetRect(installLayer, Vector2.zero, layout.StageSize); SetRect(overlay, Vector2.zero, layout.StageSize);
            Vector2 installOrigin = layout.StageSize - new Vector2(356, 135) * .8f;
            SetRect(installIcon, installOrigin + new Vector2(0, 4), new Vector2(100, 100));
            SetRect(installRoot, installOrigin + new Vector2((236 - 112.5f) * .8f, (57 - 50) * .8f), new Vector2(180, 80));
            endPanelScale = 1; panel.localScale = Vector3.one;
            panel.anchoredPosition = new Vector2(layout.StageSize.x / 2 - 290, -(layout.StageSize.y / 2 - 270));
            // Extend the original background through safe-area insets, keeping all artwork proportions.
            Vector2 backdropOffset = new Vector2(-safeArea.x / layout.TotalScale - 4,
                -(viewport.y - safeArea.yMax) / layout.TotalScale - 8);
            Vector2 backdropSize = viewport / layout.TotalScale + new Vector2(8, 16);
            SetRect(background, backdropOffset, backdropSize);
            foreach (RectTransform child in background) if (child.name == "Bg" || child.name == "BgMask") child.sizeDelta = backdropSize;
            var frame2 = background.Find("Frame_2") as RectTransform; frame2.anchoredPosition = new Vector2(backdropSize.x - 410, 0);
            var frame3 = background.Find("Frame_3") as RectTransform; frame3.anchoredPosition = new Vector2(0, -(backdropSize.y - 323));
            var frame4 = background.Find("Frame_4") as RectTransform; frame4.anchoredPosition = new Vector2(backdropSize.x - 414, -(backdropSize.y - 1036));
            if (game.Tray != null) RenderTray();
            if (game.Board != null) Number(scoreDigits, displayScore, 85);
        }
        private static void SetRect(RectTransform rect, Vector2 pos, Vector2 size) { rect.anchoredPosition = new Vector2(pos.x, -pos.y); rect.sizeDelta = size; }
        private void LayoutTargetIcons()
        {
            foreach (var image in targetImages)
            {
                var rect = image.rectTransform;
                var frame = (RectTransform)rect.parent.Find("Frame");
                // Icon and frame are siblings. Share anchors, then place the icon's
                // center at the frame's center with eight units of padding per side.
                rect.anchorMin = frame.anchorMin;
                rect.anchorMax = frame.anchorMax;
                rect.pivot = new Vector2(.5f, .5f);
                rect.anchoredPosition = frame.anchoredPosition + frame.rect.center;
                rect.sizeDelta = new Vector2(Mathf.Min(60, frame.rect.width - 16), Mathf.Min(60, frame.rect.height - 16));
                rect.localScale = Vector3.one;
                image.preserveAspect = true;
            }
        }
        private void BindInstallButton(RectTransform target)
        {
            var image = target.GetComponent<Image>();
            image.raycastTarget = true;
            var button = target.GetComponent<Button>() ?? target.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.onClick.RemoveListener(game.OnCtaClicked);
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                if (button.onClick.GetPersistentTarget(i) == game
                    && button.onClick.GetPersistentMethodName(i) == nameof(GameFlowController.OnCtaClicked)) return;
            button.onClick.AddListener(game.OnCtaClicked);
        }
        public void ResetView()
        {
            StopAllCoroutines(); CancelDrag(); Busy = false; firstMove = true; displayScore = 0;
            for (int i = BoardRoot.childCount - 1; i >= 0; i--)
            {
                var child = BoardRoot.GetChild(i);
                if (child.name != "BoardFrame" && !child.name.StartsWith("Cell_") && child != clearHint.transform && child != guideOutline.transform) Destroy(child.gameObject);
            }
            if (guideProxy) Destroy(guideProxy.gameObject);
            guideProxy = null; guideNeedsBuild = true; guideStarted = Time.unscaledTime;
            guideOutline.gameObject.SetActive(false);
            for (int i = transients.childCount - 1; i >= 0; i--) Destroy(transients.GetChild(i).gameObject);
            LayoutTargetIcons();
            for (int i = 0; i < 2; i++) { displayedRemaining[i] = game.Targets.Remaining[i]; targetImages[i].transform.parent.gameObject.SetActive(true); }
            warehouse.localScale = Vector3.one * warehouseBaseScale;
            overlay.gameObject.SetActive(false); RenderBoard(); RenderTray(); RenderTargets(); Number(scoreDigits, 0, 85);
            StartCoroutine(Opening());
        }
        private void RenderBoard()
        {
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++)
            {
                var image = boardImages[x, y]; int skin = game.Board.Skins[x, y]; image.gameObject.SetActive(skin >= 0);
                if (skin >= 0) image.sprite = art.Sprite("M" + (skin + 1)); image.color = Color.white;
                image.rectTransform.localScale = Vector3.one;
                int item = game.Board.Items[x, y]; boardIcons[x, y].gameObject.SetActive(item >= 0);
                if (item >= 0) boardIcons[x, y].sprite = art.Sprite(ChristmasAssetCatalog.ItemNames[item]);
            }
        }
        private void RenderTargets()
        {
            for (int i = 0; i < 2; i++)
            {
                targetImages[i].sprite = art.Sprite(ChristmasAssetCatalog.ItemNames[game.Targets.ItemIds[i]]);
                Number(targetCounts[i], game.Targets.Remaining[i], 28);
            }
        }
        private void Number(RectTransform parent, int value, float height)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying) Destroy(parent.GetChild(i).gameObject);
                else DestroyImmediate(parent.GetChild(i).gameObject);
            }
            string text = value.ToString(); height = Mathf.Min(height, parent.rect.width / (text.Length * .682f)); float width = height * .682f;
            for (int i = 0; i < text.Length; i++) Picture("Digit", parent, "Digit_" + text[i], new Vector2((parent.rect.width - text.Length * width) / 2 + i * width, 0), new Vector2(width, height));
        }
        private void RenderTray()
        {
            for (int slot = 0; slot < 3; slot++)
            {
                var root = Slots[slot]; for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);
                root.gameObject.SetActive(true); var piece = game.Tray[slot]; if (piece == null) continue;
                float scale = .6f * (Mathf.Max(piece.Width, piece.Height) > 4 ? 4f / Mathf.Max(piece.Width, piece.Height) : 1);
                var holder = Box("Piece", root, new Vector2((root.rect.width - piece.Width * 79 * scale) / 2, (root.rect.height - piece.Height * 79 * scale) / 2), new Vector2(piece.Width * 79, piece.Height * 79)); holder.localScale = Vector3.one * scale;
                DrawPiece(holder, piece);
            }
        }
        private void DrawPiece(RectTransform parent, PieceData piece, bool showItems = true)
        {
            for (int i = 0; i < piece.Cells.Length; i++)
            {
                var c = piece.Cells[i]; var image = Picture("Block", parent, "M" + (piece.Skin + 1), new Vector2(c.X * 79, c.Y * 79), CellSize);
                if (!showItems || piece.Items[i] < 0) continue;
                var icon = Picture("Item", image.transform, ChristmasAssetCatalog.ItemNames[piece.Items[i]], Vector2.zero, new Vector2(45, 45)); Center(icon.rectTransform); icon.preserveAspect = true;
            }
        }
        public void UnlockAudio() => audioPlayer.Unlock();
        public bool BeginDrag(int slot, Vector2 screen)
        {
            if (Busy || dragSlot >= 0 || game.Ended || game.Tray[slot] == null) return false;
            game.NotifyTargetPickup();
            dragSlot = slot; candidateX = candidateY = -1;
            if (Slots[slot].childCount > 0) Slots[slot].GetChild(0).gameObject.SetActive(false);
            hand.gameObject.SetActive(false);
            if (guideProxy) guideProxy.gameObject.SetActive(false);
            var piece = game.Tray[slot]; dragProxy = Box("DragProxy", Root, Vector2.zero, new Vector2(piece.Width * 79, piece.Height * 79)); DrawPiece(dragProxy, piece);
            audioPlayer.Play("chu", .5f); Drag(screen); return true;
        }
        public void Drag(Vector2 screen)
        {
            if (dragSlot < 0 || !dragProxy) return;
            lastPointer = screen; var piece = game.Tray[dragSlot];
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screen, null, out var local);
            Vector2 topLeft = local + new Vector2(Root.rect.width / 2, -Root.rect.height / 2);
            topLeft.y = -topLeft.y;
            // Reference drag lift is based on half the piece height, capped at 320.
            topLeft -= new Vector2(piece.Width * 79 / 2f, piece.Height * 79 / 2f + Mathf.Min(320, piece.Height * 79 * .5f));
            dragProxy.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
            Vector2 board = new Vector2(topLeft.x - BoardRoot.anchoredPosition.x, topLeft.y + BoardRoot.anchoredPosition.y);
            int x = Mathf.RoundToInt((board.x - 16) / 78.5f), y = Mathf.RoundToInt((board.y - 15) / 78.5f);
            if (x == candidateX && y == candidateY && game.Board.CanPlace(piece, x, y)) return;
            ClearPreview();
            if (!game.Board.CanPlace(piece, x, y)) { candidateX = candidateY = -1; return; }
            candidateX = x; candidateY = y;
            var lines = game.Board.Preview(piece, x, y);
            foreach (var c in lines.Cells)
            {
                var image = boardImages[c.X, c.Y];
                if (image.gameObject.activeSelf) image.sprite = ClearSkin(lines, c.X, c.Y);
            }
            for (int i = 0; i < piece.Cells.Length; i++)
            {
                var cell = piece.Cells[i]; int gx = x + cell.X, gy = y + cell.Y;
                var image = boardImages[gx, gy]; image.gameObject.SetActive(true);
                image.sprite = lines.Cells.Contains(new CellPosition(gx, gy)) ? ClearSkin(lines, gx, gy) : art.Sprite("M" + (piece.Skin + 1));
                image.color = new Color(1, 1, 1, .5f);
                var icon = boardIcons[gx, gy]; icon.gameObject.SetActive(piece.Items[i] >= 0);
                if (piece.Items[i] >= 0) icon.sprite = art.Sprite(ChristmasAssetCatalog.ItemNames[piece.Items[i]]);
                var proxyCell = dragProxy.GetChild(i).GetComponent<Image>();
                proxyCell.sprite = image.sprite;
            }
            clearHint.SetLines(lines); clearHint.transform.SetAsLastSibling();
        }
        private Sprite ClearSkin(LineClearResult lines, int x, int y) => art.Sprite("S" + ((lines.Rows.Contains(y) ? x : y) % 8 + 1));
        private void ClearPreview()
        {
            if (clearHint) clearHint.Clear();
            if (game != null && game.Board != null) RenderBoard();
            if (dragProxy && dragSlot >= 0 && game.Tray != null && game.Tray[dragSlot] != null)
                foreach (Transform child in dragProxy) child.GetComponent<Image>().sprite = art.Sprite("M" + (game.Tray[dragSlot].Skin + 1));
        }
        public void EndDrag(Vector2 screen)
        {
            if (dragSlot < 0) return; Drag(screen); int slot = dragSlot, x = candidateX, y = candidateY;
            ClearPreview(); dragSlot = -1;
            if (x >= 0 && game.TryPlace(slot, x, y)) return;
            StartCoroutine(ReturnPiece(slot));
        }
        private IEnumerator ReturnPiece(int slot)
        {
            Busy = true; var proxy = dragProxy; dragProxy = null; Vector3 start = proxy.position, end = Slots[slot].TransformPoint(new Vector3(Slots[slot].rect.width / 2, -Slots[slot].rect.height / 2));
            Vector3 scale = proxy.localScale;
            for (float t = 0; t < .25f; t += Time.unscaledDeltaTime) { float p = 1 - Mathf.Pow(1 - t / .25f, 2); proxy.position = Vector3.Lerp(start, end, p); proxy.localScale = Vector3.Lerp(scale, Vector3.one * .6f, p); yield return null; }
            Destroy(proxy.gameObject);
            if (Slots[slot].childCount > 0) Slots[slot].GetChild(0).gameObject.SetActive(true);
            Busy = false;
        }
        private void CancelDrag()
        {
            if (dragProxy) Destroy(dragProxy.gameObject); dragProxy = null; ClearPreview();
            if (dragSlot >= 0 && Slots != null && Slots[dragSlot].childCount > 0) Slots[dragSlot].GetChild(0).gameObject.SetActive(true); dragSlot = -1;
        }
        public void Placed(PieceData piece, int x, int y, LineClearResult clear)
        {
            // The model has committed this move. Remove its drag artwork before starting effects.
            if (dragProxy) Destroy(dragProxy.gameObject);
            dragProxy = null;
            firstMove = false; hand.gameObject.SetActive(false); audioPlayer.Play("luo");
            guideOutline.gameObject.SetActive(false); if (guideProxy) guideProxy.gameObject.SetActive(false);
            StartCoroutine(PlaceFlash(piece, x, y));
            StartCoroutine(PlacementFeedback(piece, x, y, clear));
        }
        private IEnumerator PlaceFlash(PieceData piece, int x, int y)
        {
            var flashes = new List<RoundedRectGraphic>();
            foreach (var c in piece.Cells)
            {
                var flash = Rounded("PlacementEdge", BoardRoot, CellPoint(x + c.X, y + c.Y), CellSize, 6.5f, Color.clear, 2);
                flash.BorderColor = new Color(1, .82f, .92f); flashes.Add(flash);
            }
            for (float t = 0; t < .8f; t += Time.unscaledDeltaTime)
            {
                foreach (var flash in flashes) if (flash) { flash.BorderColor = new Color(1, .82f, .92f, 1 - t / .8f); flash.SetVerticesDirty(); }
                yield return null;
            }
            foreach (var flash in flashes) if (flash) Destroy(flash.gameObject);
        }
        private IEnumerator PlacementFeedback(PieceData piece, int x, int y, LineClearResult clear)
        {
            Busy = true;
            bool refreshed = false;
            try
            {
                // Preserve the cleared artwork until all cell origins have been captured.
                foreach (var c in piece.Cells)
                {
                    var image = boardImages[x + c.X, y + c.Y]; image.gameObject.SetActive(true); image.sprite = art.Sprite("M" + (piece.Skin + 1));
                }
                if (clear.LineCount > 0)
                {
                    audioPlayer.Clear(clear.LineCount);
                    snow.Burst(clear.LineCount);
                    StartCoroutine(Shake());
                    StartCoroutine(FloatingScore(clear.Score + game.Combo.Level * 100, CellPoint(x, y), game.Combo.Level > 0 ? Color.yellow : Color.white));
                    foreach (var cell in clear.Cells) boardImages[cell.X, cell.Y].sprite = ClearSkin(clear, cell.X, cell.Y);
                    foreach (int row in clear.Rows) effects.Spine(BoardRoot, "playgame_elimination", "colour_elimination_Hor_L", new Vector2(330, 15 + (row + .5f) * 78.5f));
                    foreach (int column in clear.Columns) effects.Spine(BoardRoot, "playgame_elimination", "colour_elimination_Ver_T", new Vector2(16 + (column + .5f) * 78.5f, 330));
                    if (clear.Rows.Count > 0) effects.Spine(BoardRoot, "playgame_elimination", "diffusion_hor_in_L", new Vector2(330, 15 + ((float)clear.Rows.Average() + .5f) * 78.5f));
                    if (clear.Columns.Count > 0) effects.Spine(BoardRoot, "playgame_elimination", "diffusion_ver_in_T", new Vector2(16 + ((float)clear.Columns.Average() + .5f) * 78.5f, 330));
                    int index = 0;
                    foreach (var c in clear.Cells)
                    {
                        if (clear.CellItems.TryGetValue(c, out int item))
                            StartCoroutine(FlyItem(item, boardImages[c.X, c.Y].rectTransform.position, index++ * .025f));
                    }
                    if (game.Board.EmptyCount == 64)
                    {
                        effects.Spine(BoardRoot, "gameplay_clear_unbelievable", "in", new Vector2(330, 310), .77f);
                        audioPlayer.Play("unbelievable", .5f); StartCoroutine(AllClearFill());
                    }
                    else
                    {
                        if (game.Combo.Level > 0) effects.PlayCombo(BoardRoot, game.Combo.Level);
                        string word = clear.LineCount >= 5 ? "excellect" : clear.LineCount == 4 ? "amazing" : clear.LineCount == 3 ? "great" : clear.LineCount == 2 ? "good" : null;
                        if (word != null) { effects.Spine(BoardRoot, "gameplay_word", word + "_blue", new Vector2(330, 330), 1); if (word == "great" || word == "good") audioPlayer.Play(word, .5f); }
                    }
                    for (float t = 0; t < .32f; t += Time.unscaledDeltaTime)
                    {
                        foreach (var c in clear.Cells)
                        {
                            int offset = clear.Rows.Contains(c.Y) ? c.X : c.Y;
                            if (t >= .04f + .035f * offset) boardImages[c.X, c.Y].gameObject.SetActive(false);
                        }
                        yield return null;
                    }
                }
                RenderBoard(); RenderTray(); StartCoroutine(RollScore());
                if (clear.LineCount > 0) yield return new WaitForSecondsRealtime(.9f);
                RenderTargets();
                for (int i = 0; i < 2; i++) if (game.Targets.Remaining[i] == 0)
                {
                    // Luna stops the whole coroutine when a completed child also completes its parent.
                    // Advance delivery here so this placement always resumes and releases Busy.
                    var delivery = FlyToWarehouse(i);
                    while (delivery.MoveNext()) yield return delivery.Current;
                }
                refreshed = true;
                Busy = false;
                if (game.Ended)
                {
                    var ending = ShowEnd();
                    while (ending.MoveNext()) yield return ending.Current;
                }
            }
            finally
            {
                // A presentation failure must not leave the committed board hidden behind stale artwork.
                try
                {
                    if (!refreshed) { RenderBoard(); RenderTray(); RenderTargets(); }
                }
                finally { Busy = false; }
            }
        }
        private IEnumerator AllClearFill()
        {
            yield return new WaitForSecondsRealtime(.5f);
            var root = Box("AllClearFill", BoardRoot, Vector2.zero, new Vector2(660, 660));
            var tiles = new Image[8, 8];
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++)
            {
                tiles[x, y] = Picture("FillTile", root, "M" + (ShapeLibrary.OpeningSkins[y * 8 + x] + 1), CellPoint(x, y), CellSize);
                tiles[x, y].color = Color.clear;
            }
            for (float t = 0; t < .63f; t += Time.unscaledDeltaTime)
            {
                for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++)
                {
                    float appear = .03f * (7 - y), disappear = .39f + .03f * y;
                    float alpha = Mathf.Clamp01((t - appear) / .03f) * (1 - Mathf.Clamp01((t - disappear) / .03f));
                    tiles[x, y].color = new Color(1, 1, 1, alpha);
                }
                yield return null;
            }
            Destroy(root.gameObject);
        }
        private IEnumerator FloatingScore(int score, Vector2 position, Color color)
        {
            var text = Label("FloatingScore", BoardRoot, "+" + score, position - new Vector2(75, 0), new Vector2(250, 90), 60, color);
            var outline = text.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(.1f, .14f, .49f); outline.effectDistance = new Vector2(3, -3);
            Vector2 start = text.rectTransform.anchoredPosition;
            for (float t = 0; t < .8f; t += Time.unscaledDeltaTime)
            {
                text.rectTransform.anchoredPosition = start + Vector2.up * 90 * (1 - Mathf.Pow(1 - t / .8f, 2));
                text.color = new Color(color.r, color.g, color.b, Mathf.Clamp01((.8f - t) / .6f)); yield return null;
            }
            Destroy(text.gameObject);
        }
        private IEnumerator Shake()
        {
            Vector2[] offsets = { new Vector2(20, -20), new Vector2(-20, 20), new Vector2(10, -10), Vector2.zero };
            Vector2 previous = Vector2.zero;
            foreach (var next in offsets)
            {
                for (float t = 0; t < .1f; t += Time.unscaledDeltaTime) { Root.anchoredPosition = layoutRootPosition + Vector2.Lerp(previous, next, Mathf.SmoothStep(0, 1, t / .1f)) * CurrentLayout.StageScale; yield return null; }
                previous = next;
            }
            Root.anchoredPosition = layoutRootPosition;
        }
        private IEnumerator FlyItem(int item, Vector3 start, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            int slot = System.Array.IndexOf(game.Targets.ItemIds, item);
            if (slot < 0) yield break;
            var icon = Picture("FlyingItem", transients, ChristmasAssetCatalog.ItemNames[item], Vector2.zero, new Vector2(45, 45)); icon.preserveAspect = true; icon.rectTransform.pivot = new Vector2(.5f, .5f);
            Vector3 end = targetImages[slot].rectTransform.TransformPoint(targetImages[slot].rectTransform.rect.center);
            Vector3 control = (start + end) / 2 + Vector3.up * 180 * Root.localScale.x;
            for (float time = 0; time < .7f; time += Time.unscaledDeltaTime)
            {
                float p = time / .7f, q = 1 - p; icon.transform.position = q * q * start + 2 * q * p * control + p * p * end; yield return null;
            }
            Destroy(icon.gameObject);
            displayedRemaining[slot] = Mathf.Max(0, displayedRemaining[slot] - 1);
            Number(targetCounts[slot], displayedRemaining[slot], 28);
        }
        private IEnumerator FlyToWarehouse(int slot)
        {
            var source = targetImages[slot]; if (!source.transform.parent.gameObject.activeSelf) yield break;
            var image = Picture("CompletedTarget", transients, ChristmasAssetCatalog.ItemNames[game.Targets.ItemIds[slot]], Vector2.zero, new Vector2(60, 60)); image.preserveAspect = true;
            Vector3 start = source.transform.position, end = warehouse.TransformPoint(warehouse.rect.center), control = (start + end) / 2 + Vector3.up * 180 * Root.localScale.x;
            source.transform.parent.gameObject.SetActive(false);
            for (float t = 0; t < .7f; t += Time.unscaledDeltaTime) { float p = t / .7f, q = 1 - p; image.transform.position = q * q * start + 2 * q * p * control + p * p * end; image.transform.localScale = Vector3.one * (1 - .6f * p); yield return null; }
            Destroy(image.gameObject);
            var bounce = effects.Bounce(warehouse, 1.03f, .32f, () => Vector3.one * warehouseBaseScale);
            while (bounce.MoveNext()) yield return bounce.Current;
        }
        private IEnumerator RollScore()
        {
            int previous = displayScore, next = game.Board.Score;
            for (float t = 0; t < .4f; t += Time.unscaledDeltaTime) { Number(scoreDigits, Mathf.RoundToInt(Mathf.Lerp(previous, next, 1 - Mathf.Pow(1 - t / .4f, 4))), 85); yield return null; }
            displayScore = next; Number(scoreDigits, next, 85);
            if (next >= bestScore) { bestScore = next; bestRoot.GetComponentInChildren<Text>().text = next.ToString(); effects.Spine(BoardRoot, "gameplay_word", "newhighscore", new Vector2(330, 150)); audioPlayer.Play("xiaochu6", .5f); }
        }
        private IEnumerator Opening()
        {
            Busy = true; hand.gameObject.SetActive(false);
            for (int y = 7; y >= 0; y--) { for (int x = 0; x < 8; x++) { boardImages[x, y].gameObject.SetActive(true); boardImages[x, y].sprite = art.Sprite("M" + (ShapeLibrary.OpeningSkins[y * 8 + x] + 1)); } yield return new WaitForSecondsRealtime(.03f); }
            yield return new WaitForSecondsRealtime(.15f);
            for (int y = 0; y < 8; y++) { for (int x = 0; x < 8; x++) boardImages[x, y].gameObject.SetActive(game.Board.Skins[x, y] >= 0); yield return new WaitForSecondsRealtime(.03f); }
            RenderBoard(); Busy = false;
            yield return null;
            game.Analytics.SceneReady();
        }
        private IEnumerator ShowEnd()
        {
            if (!game.Won) audioPlayer.Play("fail");
            title.text = game.Won ? "COLLECTED!" : "GAME OVER";
            hint.text = game.Won ? "You collected all the missing Christmas items!" : "One more move can change everything!";
            successLogo.sprite = game.Config.SuccessLogo; successLogo.gameObject.SetActive(game.Won && successLogo.sprite); failureLogo.gameObject.SetActive(!game.Won);
            overlay.gameObject.SetActive(true);
            for (float t = 0; t < .32f; t += Time.unscaledDeltaTime) { float p = t / .32f - 1; panel.localScale = Vector3.one * endPanelScale * (1 + 2.70158f * p * p * p + 1.70158f * p * p); yield return null; }
            panel.localScale = Vector3.one * endPanelScale;
        }
        private void Update()
        {
            if (game == null || game.Combo == null) return;
            clock.gameObject.SetActive(game.Combo.Level > 0);
            clockHand.rectTransform.localEulerAngles = new Vector3(0, 0, -(float)((game.Combo.ExpiresAt - Time.unscaledTimeAsDouble) / 10 * 360));
            cat.localEulerAngles = new Vector3(0, 0, .5f + 1.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2 / 5));
            if (overlay.gameObject.activeSelf) retry.localScale = Vector3.one * (1 + .07f * (.5f + .5f * Mathf.Sin(Time.unscaledTime * Mathf.PI / .62f)));
            UpdateTutorial();
        }
        private void UpdateTutorial()
        {
            bool show = firstMove && !Busy && !game.Ended && game.Tray[1] != null;
            guideOutline.gameObject.SetActive(show);
            if (!show) { hand.gameObject.SetActive(false); if (guideProxy) guideProxy.gameObject.SetActive(false); return; }
            var piece = game.Tray[1];
            if (guideNeedsBuild)
            {
                guideOutline.SetCells(piece.Cells.Select(c => new CellPosition(c.X + 4, c.Y + 1)));
                guideStarted = Time.unscaledTime; guideNeedsBuild = false;
                guideProxy = Box("TutorialPiece", Root, Vector2.zero, new Vector2(piece.Width * 78.5f, piece.Height * 78.5f));
                DrawPiece(guideProxy, piece, false);
                foreach (var image in guideProxy.GetComponentsInChildren<Image>()) image.color = new Color(1, 1, 1, .4f);
            }
            if (dragSlot >= 0) { hand.gameObject.SetActive(false); guideProxy.gameObject.SetActive(false); guideStarted = Time.unscaledTime; return; }
            float elapsed = Time.unscaledTime - guideStarted;
            float cycle = Mathf.Repeat(Mathf.Max(0, elapsed - .5f), 3.26f);
            bool moving = elapsed >= .5f && cycle >= .46f && cycle < 2.76f;
            hand.gameObject.SetActive(moving); guideProxy.gameObject.SetActive(moving);
            if (!moving) return;
            var slot = Slots[1]; var start = slot.TransformPoint(slot.rect.center);
            var end = BoardRoot.TransformPoint(new Vector3(16 + (4 + piece.Width / 2f) * 78.5f, -(15 + (1 + piece.Height / 2f) * 78.5f)));
            float p = Mathf.Clamp01((cycle - .46f) / 1.8f); p = 1 - Mathf.Pow(1 - p, 3);
            Vector3 center = Vector3.Lerp(start, end, p);
            guideProxy.position = center - guideProxy.TransformVector(new Vector3(guideProxy.rect.width / 2, -guideProxy.rect.height / 2));
            hand.position = center + Root.TransformVector(new Vector3(-30, 10));
            hand.localEulerAngles = new Vector3(0, 0, 45);
            hand.SetAsLastSibling();
        }
    }
}

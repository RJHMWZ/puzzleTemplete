using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using BlockPuzzle.Configs;
using MechanicPuzzle.Preview;
using MechanicPuzzle.Shared;

namespace BlockPuzzle.Editor
{
    /// <summary>
    /// LevelConfig Inspector 中的特殊关卡编辑区。
    /// 这里编辑的是中台可直接消费的完整 legacy Mechanic JSON；普通关卡字段仍由
    /// LevelConfig 原有编辑器负责。文本源和结构化编辑共用一个文档，避免两套语义。
    /// </summary>
    internal static class SpecialMechanicInspector
    {
        private const int BoardWidth = 8;
        private const int BoardHeight = 8;
        private const int QueueSize = 5;
        private const float MaxCellSize = 46f;
        private const float MinCellSize = 24f;
        private static readonly int[] QueueColorValues =
        {
            0,
            1,
            MechanicProjectAdapter.ExplicitFirstNormalColorQueueValue,
            2,
            3,
            4,
            5,
            6,
            7
        };

        private enum WorkspaceSection
        {
            Board,
            Targets,
            Json
        }

        private enum BoardTool
        {
            Paint,
            Select,
            Erase
        }

        private enum Layer
        {
            Base,
            Overlay
        }

        private sealed class State
        {
            public MechanicLevelDocument document;
            public string inputJson = string.Empty;
            public string sourceJson = string.Empty;
            public bool textDirty;
            public bool expanded = true;
            public bool showJson = true;
            public Layer layer;
            public WorkspaceSection section;
            public BoardTool boardTool = BoardTool.Paint;
            public int selectedType = MechanicBlockTypes.Normal;
            public int selectedVariant = 1;
            public int selectedQueue;
            public int selectedBoardX = -1;
            public int selectedBoardY = -1;
            public int dragButton = -1;
            public int lastDragX = -1;
            public int lastDragY = -1;
            public int curtainColor = 1;
            public int curtainClearCount = 1;
            public int queueColor = 1;
            public string validationMessage;
            public MessageType validationType = MessageType.Info;
            public List<MechanicVisualBinding> palette = new List<MechanicVisualBinding>();
        }

        private static readonly Dictionary<int, State> States = new Dictionary<int, State>();

        public static void Draw(LevelConfig levelConfig)
        {
            if (levelConfig == null)
            {
                return;
            }

            State state = GetState(levelConfig);
            state.expanded = EditorGUILayout.Foldout(state.expanded, "ChallengeLevel 特殊关卡编辑器", true, EditorStyles.foldoutHeader);
            if (!state.expanded)
            {
                return;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            DrawDocumentToolbar(levelConfig, state);

            if (state.document == null)
            {
                state.section = WorkspaceSection.Json;
                DrawWorkspaceTabs(state);
                DrawJsonSource(levelConfig, state);
                EditorGUILayout.HelpBox("请粘贴完整关卡 JSON 后点击“应用 JSON”。", MessageType.Info);
                EditorGUILayout.EndVertical();
                return;
            }

            string beforeEditJson = state.document.ToJson();
            DrawWorkspaceTabs(state);
            switch (state.section)
            {
                case WorkspaceSection.Board:
                    DrawDocumentSummary(levelConfig, state);
                    DrawPalette(state);
                    DrawBoard(state);
                    DrawSelectedElement(state);
                    break;
                case WorkspaceSection.Targets:
                    DrawTargets(state);
                    break;
                case WorkspaceSection.Json:
                    DrawJsonSource(levelConfig, state);
                    if (state.document != null)
                    {
                        DrawVersionAndRounds(state);
                    }
                    break;
            }

            if (!string.IsNullOrEmpty(state.validationMessage))
            {
                EditorGUILayout.HelpBox(state.validationMessage, state.validationType);
            }

            if (state.document != null && !string.Equals(beforeEditJson, state.document.ToJson(), StringComparison.Ordinal))
            {
                ValidateDocument(state);
                SaveDocument(levelConfig, state, "Edit Special Mechanic JSON");
            }
            EditorGUILayout.EndVertical();
        }

        private static void DrawWorkspaceTabs(State state)
        {
            EditorGUILayout.Space(4f);
            // The removed legacy queue tab may leave a stale enum value when
            // an Inspector survives a script reload. Clamp it to the three
            // supported workspaces before drawing the toolbar.
            state.section = (WorkspaceSection)Mathf.Clamp((int)state.section, 0, 2);
            state.section = (WorkspaceSection)GUILayout.Toolbar(
                (int)state.section,
                new[] { "1 棋盘与元素", "2 通关目标", "3 JSON / 校验" },
                GUILayout.Height(28f));
        }

        private static State GetState(LevelConfig levelConfig)
        {
            int id = levelConfig.GetInstanceID();
            if (!States.TryGetValue(id, out State state))
            {
                state = new State();
                States[id] = state;
            }

            string source = levelConfig.SpecialMechanicJson ?? string.Empty;
            if (state.document == null && !state.textDirty)
            {
                state.inputJson = source;
                state.sourceJson = source;
                TryParse(state, source, false);
            }
            else if (!state.textDirty && state.sourceJson != source)
            {
                state.inputJson = source;
                state.sourceJson = source;
                TryParse(state, source, false);
            }

            if (state.palette.Count == 0)
            {
                LoadPalette(state);
            }

            return state;
        }

        private static void DrawDocumentToolbar(LevelConfig levelConfig, State state)
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("导入 JSON", GUILayout.Width(85f)))
            {
                string path = EditorUtility.OpenFilePanel("导入特殊关卡 JSON", Application.dataPath, "json");
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    state.inputJson = File.ReadAllText(path);
                    state.textDirty = true;
                    TryParse(state, state.inputJson, true);
                    if (state.document != null)
                    {
                        SaveDocument(levelConfig, state, "Import Special Mechanic JSON");
                    }
                }
            }

            if (GUILayout.Button("导出 JSON", GUILayout.Width(85f)))
            {
                ExportToFile(state);
            }

            GUILayout.FlexibleSpace();
            if ((state.section == WorkspaceSection.Json || state.document == null)
                && GUILayout.Button("应用 JSON", GUILayout.Width(85f)))
            {
                TryParse(state, state.inputJson, true);
                if (state.document != null)
                {
                    SaveDocument(levelConfig, state, "Apply Special Mechanic JSON");
                }
            }

            if (GUILayout.Button("保存", GUILayout.Width(65f)))
            {
                SaveDocument(levelConfig, state, "Write Special Mechanic JSON");
            }

            if (GUILayout.Button("校验", GUILayout.Width(60f)))
            {
                ValidateDocument(state);
            }
            EditorGUILayout.EndHorizontal();
        }

        private static void DrawJsonSource(LevelConfig levelConfig, State state)
        {
            state.showJson = EditorGUILayout.Foldout(state.showJson, "完整 JSON（可直接粘贴）", true);
            if (!state.showJson)
            {
                return;
            }

            EditorGUI.BeginChangeCheck();
            string next = EditorGUILayout.TextArea(state.inputJson ?? string.Empty, GUILayout.MinHeight(150f));
            if (EditorGUI.EndChangeCheck())
            {
                state.inputJson = next;
                state.textDirty = true;
                state.document = null;
                state.validationMessage = null;
            }

        }

        private static void DrawDocumentSummary(LevelConfig levelConfig, State state)
        {
            MechanicLevelConfig config = state.document.Config;
            string version = state.document.HasVersion ? config.version.ToString() : "缺失（按协议原样保留）";
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("关卡概览", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField(
                "目标 " + GetTargetCount(config)
                    + "  ·  窗帘 " + (config.curtains?.Count ?? 0)
                    + "  ·  出块队列：使用 LevelConfig ShapeLibrary/Rounds",
                EditorStyles.miniLabel,
                GUILayout.Width(300f));
            EditorGUILayout.EndHorizontal();

            config.stepCount = Mathf.Max(1, EditorGUILayout.IntField("关卡总步数（Moves）", config.stepCount));
            int earlyEndStep = levelConfig.EnableEarlyEndStepLimit
                ? Mathf.Max(0, levelConfig.EarlyEndStepLimit)
                : 0;
            EditorGUI.BeginChangeCheck();
            int nextEarlyEndStep = Mathf.Max(
                0,
                EditorGUILayout.IntField("试玩提前结束步数（尾卡）", earlyEndStep));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Edit Challenge Early End Step");
                levelConfig.EnableEarlyEndStepLimit = nextEarlyEndStep > 0;
                levelConfig.EarlyEndStepLimit = nextEarlyEndStep;
                EditorUtility.SetDirty(levelConfig);
            }
            EditorGUILayout.HelpBox(
                "只统计成功放置：达到此步数后走项目现有 GameOver → 尾卡流程。0 表示关闭。"
                    + "它不改变上面的关卡总步数，也不改变 PlayMode 的 Moves 显示。",
                MessageType.None);
            EditorGUILayout.LabelField("协议版本", version);
            EditorGUILayout.LabelField("棋盘尺寸", BoardWidth + " × " + BoardHeight);
            EditorGUILayout.EndVertical();
        }

        private static void DrawPalette(State state)
        {
            EditorGUILayout.Space(4f);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("元素库", EditorStyles.boldLabel);

            List<int> types = GetPaletteTypes(state);
            GUIContent[] typeContents = new GUIContent[types.Count];
            int selectedTypeIndex = 0;
            for (int i = 0; i < types.Count; i++)
            {
                int type = types[i];
                MechanicVisualBinding representative = GetFirstBindingForType(state, type);
                typeContents[i] = new GUIContent(
                    GetTypeDisplayName(type),
                    GetPreviewTexture(representative),
                    "选择" + GetTypeDisplayName(type));
                if (type == state.selectedType)
                {
                    selectedTypeIndex = i;
                }
            }

            GUIStyle typeStyle = new GUIStyle(GUI.skin.button)
            {
                imagePosition = ImagePosition.ImageAbove,
                alignment = TextAnchor.MiddleCenter,
                fixedHeight = 58f,
                wordWrap = true,
                fontSize = 10
            };
            int nextTypeIndex = GUILayout.SelectionGrid(selectedTypeIndex, typeContents, 5, typeStyle);
            if (types.Count > 0 && nextTypeIndex >= 0 && nextTypeIndex < types.Count && types[nextTypeIndex] != state.selectedType)
            {
                state.selectedType = types[nextTypeIndex];
                MechanicVisualBinding first = GetFirstBindingForType(state, state.selectedType);
                state.selectedVariant = first != null ? first.variant : 1;
                state.layer = state.selectedType == MechanicBlockTypes.Curtain || MechanicBlockDefs.Get(state.selectedType, state.selectedVariant).isOverlay
                    ? Layer.Overlay
                    : Layer.Base;
            }

            List<MechanicVisualBinding> variants = GetPaletteVariants(state, state.selectedType);
            GUIContent[] variantContents = new GUIContent[variants.Count];
            int selectedVariantIndex = 0;
            for (int i = 0; i < variants.Count; i++)
            {
                MechanicVisualBinding binding = variants[i];
                variantContents[i] = binding.type == MechanicBlockTypes.Pipe
                    ? new GUIContent(GetPreviewTexture(binding))
                    : new GUIContent(
                        GetVariantDisplayName(binding.type, binding.variant),
                        GetPreviewTexture(binding),
                        GetRuleDescription(binding.type, binding.variant));
                if (binding.variant == state.selectedVariant
                    || (binding.type == MechanicBlockTypes.Pipe
                        && state.selectedVariant >= 11
                        && binding.variant == state.selectedVariant - 2))
                {
                    selectedVariantIndex = i;
                }
            }

            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("状态 / 方向 / 尺寸", EditorStyles.miniBoldLabel);
            GUIStyle variantStyle = new GUIStyle(typeStyle)
            {
                fixedHeight = 64f
            };
            int nextVariantIndex = GUILayout.SelectionGrid(selectedVariantIndex, variantContents, 4, variantStyle);
            if (variants.Count > 0 && nextVariantIndex >= 0 && nextVariantIndex < variants.Count)
            {
                state.selectedVariant = variants[nextVariantIndex].variant;
            }

            EditorGUILayout.Space(4f);
            state.boardTool = (BoardTool)GUILayout.Toolbar(
                (int)state.boardTool,
                new[] { "绘制", "选择并编辑", "擦除" },
                GUILayout.Height(24f));
            state.layer = (Layer)GUILayout.Toolbar((int)state.layer, new[] { "基础层", "覆盖层" }, GUILayout.Height(22f));

            MechanicVisualBinding selectedBinding = FindBinding(state, state.selectedType, state.selectedVariant);
            if (selectedBinding != null)
            {
                EditorGUILayout.BeginHorizontal();
                Sprite displaySprite = GetEditorBoardSprite(selectedBinding);
                EditorGUILayout.ObjectField("棋盘预览", displaySprite, typeof(Sprite), false);
                if (selectedBinding.spinePrefab != null && GUILayout.Button("定位动画预制体", GUILayout.Width(110f)))
                {
                    EditorGUIUtility.PingObject(selectedBinding.spinePrefab);
                }
                EditorGUILayout.EndHorizontal();
                if (displaySprite == null && selectedBinding.spinePrefab == null)
                {
                    EditorGUILayout.HelpBox("该变体在 MechanicVisualRegistry 中没有可用贴图或动画预制体。", MessageType.Warning);
                }
            }

            if (state.selectedType == MechanicBlockTypes.Curtain)
            {
                state.curtainColor = DrawColorPopup("窗帘颜色", state.curtainColor);
                state.curtainClearCount = Mathf.Max(1, EditorGUILayout.IntField("同色方块收集数量", state.curtainClearCount));
            }

            EditorGUILayout.HelpBox(GetRuleDescription(state.selectedType, state.selectedVariant), MessageType.None);
            EditorGUILayout.EndVertical();
        }

        private static void DrawBoard(State state)
        {
            MechanicLevelConfig config = state.document.Config;
            EnsureBoard(config);
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("8 × 8 棋盘", EditorStyles.boldLabel);
            float availableWidth = Mathf.Max(
                BoardWidth * MinCellSize,
                EditorGUIUtility.currentViewWidth - 54f);
            float cellSize = Mathf.Clamp(
                Mathf.Floor(availableWidth / BoardWidth),
                MinCellSize,
                MaxCellSize);
            float boardSize = BoardWidth * cellSize;
            Rect boardRect = GUILayoutUtility.GetRect(boardSize, boardSize, GUILayout.ExpandWidth(false));
            EditorGUI.DrawRect(boardRect, new Color(0.08f, 0.10f, 0.17f));

            for (int jsonY = 0; jsonY < BoardHeight; jsonY++)
            {
                for (int x = 0; x < BoardWidth; x++)
                {
                    Rect cellRect = GetBoardCellRect(boardRect, cellSize, x, jsonY, 1, 1);
                    Color cellColor = (x + jsonY) % 2 == 0
                        ? new Color(0.13f, 0.16f, 0.27f)
                        : new Color(0.11f, 0.14f, 0.24f);
                    EditorGUI.DrawRect(cellRect, cellColor);
                }
            }

            // Draw explicit anchors only. Multi-cell footprints are reconstructed
            // exactly like the client; empty footprint cells are not duplicated in JSON.
            for (int jsonY = 0; jsonY < BoardHeight; jsonY++)
            {
                for (int x = 0; x < BoardWidth; x++)
                {
                    List<int> cell = config.board[jsonY][x];
                    int type = GetPair(cell, 0);
                    int variant = GetPair(cell, 1);
                    if (type > 0 && variant > 0)
                    {
                        DrawBoardEntity(state, boardRect, cellSize, x, jsonY, type, variant, false);
                    }
                }
            }

            for (int jsonY = 0; jsonY < BoardHeight; jsonY++)
            {
                for (int x = 0; x < BoardWidth; x++)
                {
                    List<int> cell = config.board[jsonY][x];
                    int type = GetPair(cell, 2);
                    int variant = GetPair(cell, 3);
                    if (type > 0 && variant > 0)
                    {
                        DrawBoardEntity(state, boardRect, cellSize, x, jsonY, type, variant, true);
                    }
                }
            }

            if (config.curtains != null)
            {
                for (int i = 0; i < config.curtains.Count; i++)
                {
                    MechanicCurtainConfig curtain = config.curtains[i];
                    if (curtain != null)
                    {
                        DrawBoardEntity(state, boardRect, cellSize, curtain.x, curtain.y, MechanicBlockTypes.Curtain, curtain.variant, true);
                    }
                }
            }

            for (int y = 0; y <= BoardHeight; y++)
            {
                float lineY = boardRect.y + y * cellSize;
                EditorGUI.DrawRect(new Rect(boardRect.x, lineY, boardRect.width, 1f), new Color(0.28f, 0.32f, 0.46f));
            }
            for (int x = 0; x <= BoardWidth; x++)
            {
                float lineX = boardRect.x + x * cellSize;
                EditorGUI.DrawRect(new Rect(lineX, boardRect.y, 1f, boardRect.height), new Color(0.28f, 0.32f, 0.46f));
            }

            if (state.selectedBoardX >= 0 && state.selectedBoardY >= 0)
            {
                Rect selectedRect = GetBoardCellRect(boardRect, cellSize, state.selectedBoardX, state.selectedBoardY, 1, 1);
                Handles.DrawSolidRectangleWithOutline(selectedRect, new Color(1f, 0.8f, 0.1f, 0.08f), new Color(1f, 0.75f, 0.05f));
            }

            HandleBoardInput(state, boardRect, cellSize);

            EditorGUILayout.HelpBox(
                "绘制：先选元素再点击格子；选择并编辑：点击已有元素后在下方修改该实例；右键始终擦除。多格元素只写一个锚点，显示范围与客户端一致。",
                MessageType.None);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("清空棋盘和窗帘"))
            {
                if (EditorUtility.DisplayDialog("清空特殊棋盘", "确认清空 8 × 8 基础层、覆盖层和全部窗帘？", "清空", "取消"))
                {
                    for (int y = 0; y < BoardHeight; y++)
                    {
                        for (int x = 0; x < BoardWidth; x++)
                        {
                            state.document.Config.board[y][x].Clear();
                        }
                    }
                    config.curtains?.Clear();
                    config.blockGroupScatters?.Clear();
                    state.selectedBoardX = -1;
                    state.selectedBoardY = -1;
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        private static void DrawSelectedElement(State state)
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("所选实例属性", EditorStyles.boldLabel);
            if (state.selectedBoardX < 0 || state.selectedBoardY < 0)
            {
                EditorGUILayout.HelpBox("切换到“选择并编辑”，再点击棋盘上的特殊元素。", MessageType.Info);
                EditorGUILayout.EndVertical();
                return;
            }

            MechanicLevelConfig config = state.document.Config;
            MechanicCurtainConfig curtain = state.layer == Layer.Overlay
                ? FindCurtainAt(config, state.selectedBoardX, state.selectedBoardY)
                : null;
            if (curtain != null)
            {
                DrawSelectedCurtain(state, curtain);
                EditorGUILayout.EndVertical();
                return;
            }

            if (!TryFindFootprintAt(
                    config,
                    state.selectedBoardX,
                    state.selectedBoardY,
                    state.layer,
                    out int type,
                    out int variant,
                    out int anchorX,
                    out int anchorY))
            {
                Layer otherLayer = state.layer == Layer.Base ? Layer.Overlay : Layer.Base;
                bool hasOther = TryFindFootprintAt(
                    config,
                    state.selectedBoardX,
                    state.selectedBoardY,
                    otherLayer,
                    out _,
                    out _,
                    out _,
                    out _);
                EditorGUILayout.HelpBox(
                    hasOther
                        ? "当前编辑层没有元素；请切换到" + (otherLayer == Layer.Base ? "基础层" : "覆盖层") + "查看。"
                        : "当前格没有可编辑元素。",
                    MessageType.Info);
                EditorGUILayout.EndVertical();
                return;
            }

            MechanicVisualBinding binding = FindBinding(state, type, variant);
            EditorGUILayout.BeginHorizontal();
            Sprite sprite = GetEditorBoardSprite(binding);
            EditorGUILayout.ObjectField(sprite, typeof(Sprite), false, GUILayout.Width(64f));
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(GetTypeDisplayName(type), EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "锚点 (" + anchorX + ", " + anchorY + ")  ·  "
                    + (state.layer == Layer.Base ? "基础层" : "覆盖层"),
                EditorStyles.miniLabel);

            List<MechanicVisualBinding> variants = GetPaletteVariants(state, type);
            if (variants.Count > 0)
            {
                string[] labels = new string[variants.Count];
                int selected = 0;
                for (int i = 0; i < variants.Count; i++)
                {
                    labels[i] = GetVariantDisplayName(type, variants[i].variant);
                    if (variants[i].variant == variant
                        || (type == MechanicBlockTypes.Pipe && variant >= 11
                            && variants[i].variant == variant - 2))
                    {
                        selected = i;
                    }
                }

                int next = type == MechanicBlockTypes.Pipe
                    ? GUILayout.SelectionGrid(
                        selected,
                        variants.ConvertAll(binding => new GUIContent(GetPreviewTexture(binding))).ToArray(),
                        4,
                        new GUIStyle(EditorStyles.miniButton) { fixedHeight = 56f })
                    : EditorGUILayout.Popup("实例状态", selected, labels);
                if (next >= 0 && next < variants.Count && next != selected
                    && variants[next].variant != variant)
                {
                    if (ChangeBoardElementVariant(state, anchorX, anchorY, state.layer, type, variants[next].variant))
                    {
                        variant = variants[next].variant;
                    }
                }
            }
            else
            {
                EditorGUILayout.LabelField("实例状态", "未知 " + type + ":" + variant);
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.HelpBox(GetRuleDescription(type, variant), MessageType.None);
            if (state.layer == Layer.Base && type == MechanicBlockTypes.BlockGroup)
            {
                DrawSelectedBlockGroup(state, anchorX, anchorY);
            }
            if (GUILayout.Button("删除所选实例"))
            {
                ClearLayerFootprint(config, anchorX, anchorY, state.layer);
                state.selectedBoardX = -1;
                state.selectedBoardY = -1;
            }
            EditorGUILayout.EndVertical();
        }

        private static void DrawSelectedBlockGroup(State state, int x, int jsonY)
        {
            MechanicLevelConfig config = state.document.Config;
            config.blockGroupScatters ??= new List<MechanicBlockGroupScatterConfig>();
            MechanicBlockGroupScatterConfig scatter = config.blockGroupScatters.Find(
                entry => entry != null && entry.x == x && entry.y == jsonY);
            int[] choices = { 0, 1, 2, 3, 4, 5, 6, 7 };
            string[] labels = { "默认随机（全部颜色）", "黄", "绿", "紫", "天蓝", "蓝", "橙", "红" };
            EditorGUILayout.LabelField("分散出的四个普通方块", EditorStyles.boldLabel);
            for (int i = 0; i < 4; i++)
            {
                int current = scatter?.variants != null && i < scatter.variants.Count
                    ? scatter.variants[i]
                    : 0;
                int next = EditorGUILayout.IntPopup("第 " + (i + 1) + " 块", current, labels, choices);
                if (next == current)
                {
                    continue;
                }

                if (scatter == null)
                {
                    scatter = new MechanicBlockGroupScatterConfig { x = x, y = jsonY };
                    config.blockGroupScatters.Add(scatter);
                }
                scatter.variants[i] = next;
            }

            if (scatter != null && scatter.variants.TrueForAll(value => value == 0))
            {
                config.blockGroupScatters.Remove(scatter);
            }
        }

        private static void DrawSelectedCurtain(State state, MechanicCurtainConfig curtain)
        {
            EditorGUILayout.LabelField(
                "窗帘实例 · 锚点 (" + curtain.x + ", " + curtain.y + ")",
                EditorStyles.boldLabel);

            List<MechanicVisualBinding> variants = GetPaletteVariants(state, MechanicBlockTypes.Curtain);
            string[] labels = new string[variants.Count];
            int selected = 0;
            for (int i = 0; i < variants.Count; i++)
            {
                labels[i] = GetVariantDisplayName(MechanicBlockTypes.Curtain, variants[i].variant);
                if (variants[i].variant == curtain.variant)
                {
                    selected = i;
                }
            }

            int next = EditorGUILayout.Popup("尺寸", selected, labels);
            if (variants.Count > 0 && next >= 0 && next < variants.Count)
            {
                int nextVariant = variants[next].variant;
                if (nextVariant != curtain.variant)
                {
                    if (CanPlaceCurtain(state.document.Config, curtain.x, curtain.y, nextVariant, curtain))
                    {
                        curtain.variant = nextVariant;
                    }
                    else
                    {
                        SetValidation(state, "该窗帘尺寸会越界或与另一窗帘重叠，未修改。", MessageType.Error);
                    }
                }
            }

            curtain.color = DrawColorPopup("收集颜色", curtain.color);
            curtain.requiredClearCount = Mathf.Max(
                1,
                EditorGUILayout.IntField("解锁所需同色方块", curtain.requiredClearCount));
            EditorGUILayout.HelpBox(
                "原客户端规则：任意位置消除一个同色普通方块，就向这个窗帘累计 1；累计达到设定数量后窗帘播放死亡动画并移除。每个窗帘独立计数。",
                MessageType.None);
            if (GUILayout.Button("删除这个窗帘"))
            {
                state.document.Config.curtains.Remove(curtain);
                state.selectedBoardX = -1;
                state.selectedBoardY = -1;
            }
        }

        private static void HandleBoardInput(State state, Rect boardRect, float cellSize)
        {
            Event current = Event.current;
            if (current.type == EventType.MouseUp)
            {
                if (current.button == state.dragButton)
                {
                    current.Use();
                }
                state.dragButton = -1;
                return;
            }

            bool starting = current.type == EventType.MouseDown &&
                (current.button == 0 || current.button == 1) && boardRect.Contains(current.mousePosition);
            bool dragging = current.type == EventType.MouseDrag &&
                current.button == state.dragButton && state.dragButton >= 0;
            if (!starting && !dragging)
            {
                return;
            }

            if (starting)
            {
                state.dragButton = current.button;
                state.lastDragX = -1;
                state.lastDragY = -1;
            }
            if (!boardRect.Contains(current.mousePosition))
            {
                return;
            }

            int x = Mathf.Clamp((int)((current.mousePosition.x - boardRect.x) / cellSize), 0, BoardWidth - 1);
            int y = Mathf.Clamp((int)((current.mousePosition.y - boardRect.y) / cellSize), 0, BoardHeight - 1);
            if (x == state.lastDragX && y == state.lastDragY)
            {
                current.Use();
                return;
            }

            int fromX = state.lastDragX < 0 ? x : state.lastDragX;
            int fromY = state.lastDragY < 0 ? y : state.lastDragY;
            int steps = Mathf.Max(Mathf.Abs(x - fromX), Mathf.Abs(y - fromY));
            for (int step = steps == 0 ? 0 : 1; step <= steps; step++)
            {
                int cellX = steps == 0 ? x : Mathf.RoundToInt(Mathf.Lerp(fromX, x, (float)step / steps));
                int cellY = steps == 0 ? y : Mathf.RoundToInt(Mathf.Lerp(fromY, y, (float)step / steps));
                ApplyBoardInputAt(state, cellX, cellY, state.dragButton);
            }
            state.lastDragX = x;
            state.lastDragY = y;
            GUI.changed = true;
            current.Use();
        }

        private static void ApplyBoardInputAt(State state, int x, int y, int button)
        {
            state.selectedBoardX = x;
            state.selectedBoardY = y;

            if (button == 1 || state.boardTool == BoardTool.Erase)
            {
                EraseBoardAt(state, x, y);
            }
            else if (button == 0 && state.boardTool == BoardTool.Paint)
            {
                if (state.selectedType == MechanicBlockTypes.Curtain)
                {
                    PlaceCurtainAt(state, x, y);
                }
                else
                {
                    EditBoardCell(state, x, y);
                }
            }
        }

        private static void PlaceCurtainAt(State state, int x, int jsonY)
        {
            MechanicLevelConfig config = state.document.Config;
            if (config.curtains == null)
            {
                config.curtains = new List<MechanicCurtainConfig>();
            }

            if (!CanPlaceCurtain(config, x, jsonY, state.selectedVariant, null))
            {
                SetValidation(state, "窗帘会越界或与已有窗帘重叠，未放置。", MessageType.Error);
                return;
            }

            config.curtains.Add(new MechanicCurtainConfig
            {
                x = x,
                y = jsonY,
                type = MechanicBlockTypes.Curtain,
                variant = state.selectedVariant,
                color = Mathf.Clamp(state.curtainColor, 1, 7),
                requiredClearCount = Mathf.Max(1, state.curtainClearCount)
            });
            state.layer = Layer.Overlay;
        }

        private static bool CanPlaceCurtain(
            MechanicLevelConfig config,
            int x,
            int jsonY,
            int variant,
            MechanicCurtainConfig ignored)
        {
            MechanicBlockDef def = MechanicBlockDefs.Get(MechanicBlockTypes.Curtain, variant);
            int width = Mathf.Max(1, def.width);
            int height = Mathf.Max(1, def.height);
            if (x < 0 || jsonY < 0 || x + width > BoardWidth || jsonY + height > BoardHeight)
            {
                return false;
            }

            if (config?.curtains == null)
            {
                return true;
            }

            foreach (MechanicCurtainConfig existing in config.curtains)
            {
                if (existing == null || ReferenceEquals(existing, ignored))
                {
                    continue;
                }

                MechanicBlockDef existingDef = MechanicBlockDefs.Get(MechanicBlockTypes.Curtain, existing.variant);
                int existingWidth = Mathf.Max(1, existingDef.width);
                int existingHeight = Mathf.Max(1, existingDef.height);
                bool overlaps = x < existing.x + existingWidth
                    && x + width > existing.x
                    && jsonY < existing.y + existingHeight
                    && jsonY + height > existing.y;
                if (overlaps)
                {
                    return false;
                }
            }

            return true;
        }

        private static MechanicCurtainConfig FindCurtainAt(MechanicLevelConfig config, int x, int jsonY)
        {
            if (config?.curtains == null)
            {
                return null;
            }

            foreach (MechanicCurtainConfig curtain in config.curtains)
            {
                if (curtain == null)
                {
                    continue;
                }

                MechanicBlockDef def = MechanicBlockDefs.Get(MechanicBlockTypes.Curtain, curtain.variant);
                int width = Mathf.Max(1, def.width);
                int height = Mathf.Max(1, def.height);
                if (x >= curtain.x && x < curtain.x + width && jsonY >= curtain.y && jsonY < curtain.y + height)
                {
                    return curtain;
                }
            }

            return null;
        }

        private static void EraseBoardAt(State state, int x, int jsonY)
        {
            MechanicCurtainConfig curtain = FindCurtainAt(state.document.Config, x, jsonY);
            if (curtain != null)
            {
                state.document.Config.curtains.Remove(curtain);
                return;
            }

            ClearLayerFootprint(state.document.Config, x, jsonY, state.layer);
        }

        private static bool ChangeBoardElementVariant(
            State state,
            int anchorX,
            int anchorY,
            Layer layer,
            int type,
            int nextVariant)
        {
            string snapshot = state.document.ToJson();
            int oldType = state.selectedType;
            int oldVariant = state.selectedVariant;
            BoardTool oldTool = state.boardTool;

            ClearLayerFootprint(state.document.Config, anchorX, anchorY, layer);
            state.selectedType = type;
            state.selectedVariant = nextVariant;
            state.boardTool = BoardTool.Paint;
            state.layer = layer;
            EditBoardCell(state, anchorX, anchorY);

            List<int> anchor = state.document.Config.board[anchorY][anchorX];
            int actualType = layer == Layer.Base ? GetPair(anchor, 0) : GetPair(anchor, 2);
            int actualVariant = layer == Layer.Base ? GetPair(anchor, 1) : GetPair(anchor, 3);
            if (actualType != type || actualVariant != nextVariant)
            {
                state.document = MechanicLevelDocument.FromJson(snapshot);
                state.selectedType = oldType;
                state.selectedVariant = oldVariant;
                state.boardTool = oldTool;
                return false;
            }

            state.selectedType = type;
            state.selectedVariant = nextVariant;
            state.boardTool = oldTool;
            return true;
        }

        private static Rect GetBoardCellRect(Rect boardRect, float cellSize, int x, int jsonY, int width, int height)
        {
            return new Rect(
                boardRect.x + x * cellSize,
                boardRect.y + jsonY * cellSize,
                Mathf.Max(1, width) * cellSize,
                Mathf.Max(1, height) * cellSize);
        }

        /// <summary>
        /// Returns the authoring footprint from the same visual registry that the
        /// client uses. MechanicBlockDefs contains legacy gameplay defaults, but
        /// some visual variants intentionally have a different footprint (for
        /// example BirdNest 9-5 is the spawned one-cell cat).
        /// </summary>
        private static void GetElementFootprint(int type, int variant, out int width, out int height)
        {
            MechanicBlockDef definition = MechanicBlockDefs.Get(type, variant);
            width = Mathf.Max(1, definition != null ? definition.width : 1);
            height = Mathf.Max(1, definition != null ? definition.height : 1);

            MechanicVisualRegistry registry = Resources.Load<MechanicVisualRegistry>(
                "Config/Mechanic/MechanicVisualRegistry");
            if (registry == null
                || !registry.TryGetBinding(type, variant, out MechanicVisualBinding binding)
                || binding == null)
            {
                return;
            }

            // Explicit registry dimensions are authoritative. This preserves the
            // client's 2x2 BirdNest stages (9-1..9-4) and its 1x1 cat state (9-5).
            if (binding.width > 0 && binding.height > 0)
            {
                width = Mathf.Max(1, binding.width);
                height = Mathf.Max(1, binding.height);
            }
            else if (!binding.isMultiCell)
            {
                width = 1;
                height = 1;
            }
        }

        private static void DrawBoardEntity(
            State state,
            Rect boardRect,
            float cellSize,
            int x,
            int jsonY,
            int type,
            int variant,
            bool overlay)
        {
            if (x < 0 || jsonY < 0 || x >= BoardWidth || jsonY >= BoardHeight)
            {
                return;
            }

            GetElementFootprint(type, variant, out int elementWidth, out int elementHeight);
            int width = Mathf.Min(BoardWidth - x, elementWidth);
            int height = Mathf.Min(BoardHeight - jsonY, elementHeight);
            Rect rect = GetBoardCellRect(boardRect, cellSize, x, jsonY, width, height);
            rect = new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f);
            MechanicVisualBinding binding = FindBinding(state, type, variant);

            // CupHolder is the protocol name for a lamp rack. Its lamps are runtime-owned
            // children, not separate JSON blocks, so preview those automatic children here.
            if (type == MechanicBlockTypes.CupHolder)
            {
                DrawCupHolderEditorPreview(
                    binding,
                    boardRect,
                    cellSize,
                    x,
                    jsonY,
                    width,
                    height,
                    rect,
                    overlay);
                return;
            }

            Sprite sprite = GetEditorBoardSprite(binding);
            if (sprite != null)
            {
                DrawSprite(rect, sprite, overlay ? new Color(1f, 1f, 1f, 0.96f) : Color.white);
            }
            else
            {
                EditorGUI.DrawRect(rect, overlay
                    ? new Color(0.65f, 0.35f, 0.75f, 0.8f)
                    : new Color(0.25f, 0.45f, 0.7f, 0.8f));
                GUI.Label(rect, type + ":" + variant, EditorStyles.centeredGreyMiniLabel);
            }
        }

        private static void DrawCupHolderEditorPreview(
            MechanicVisualBinding binding,
            Rect boardRect,
            float cellSize,
            int x,
            int jsonY,
            int width,
            int height,
            Rect rackRect,
            bool overlay)
        {
            Color tint = overlay ? new Color(1f, 1f, 1f, 0.96f) : Color.white;
            if (binding?.boardSprite != null)
            {
                DrawSprite(rackRect, binding.boardSprite, tint);
            }
            else
            {
                // Some lengths only have a Spine board visual. Keep their footprint
                // visible because animated prefabs cannot be rendered in this Inspector.
                EditorGUI.DrawRect(rackRect, new Color(0.48f, 0.31f, 0.13f, 0.88f));
            }

            Sprite lightSprite = GetCupHolderLightPreviewSprite(binding);
            for (int localY = 0; localY < height; localY++)
            {
                for (int localX = 0; localX < width; localX++)
                {
                    Rect lightRect = GetBoardCellRect(
                        boardRect,
                        cellSize,
                        x + localX,
                        jsonY + localY,
                        1,
                        1);
                    float inset = Mathf.Max(2f, cellSize * 0.08f);
                    lightRect = new Rect(
                        lightRect.x + inset,
                        lightRect.y + inset,
                        lightRect.width - inset * 2f,
                        lightRect.height - inset * 2f);

                    if (lightSprite != null)
                    {
                        DrawSpriteAspectFit(lightRect, lightSprite, Color.white);
                    }
                    else
                    {
                        GUI.Label(lightRect, "灯", EditorStyles.centeredGreyMiniLabel);
                    }
                }
            }
        }

        private static Sprite GetCupHolderLightPreviewSprite(MechanicVisualBinding binding)
        {
            if (binding == null)
            {
                return null;
            }

            if (binding.hpStates != null)
            {
                foreach (MechanicHpVisualState state in binding.hpStates)
                {
                    if (state?.contentSprite != null)
                    {
                        return state.contentSprite;
                    }
                }
            }

            if (binding.contentSprite != null)
            {
                return binding.contentSprite;
            }

            if (binding.hpStates != null)
            {
                foreach (MechanicHpVisualState state in binding.hpStates)
                {
                    if (state?.boardSprite != null)
                    {
                        return state.boardSprite;
                    }
                }
            }

            return binding.goalSprite;
        }

        private static void DrawSprite(Rect rect, Sprite sprite, Color tint)
        {
            if (sprite == null || sprite.texture == null)
            {
                return;
            }

            Rect textureRect = sprite.textureRect;
            Texture2D texture = sprite.texture;
            Rect uv = new Rect(
                textureRect.x / texture.width,
                textureRect.y / texture.height,
                textureRect.width / texture.width,
                textureRect.height / texture.height);
            Color oldColor = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(rect, texture, uv, true);
            GUI.color = oldColor;
        }

        private static void DrawSpriteAspectFit(Rect rect, Sprite sprite, Color tint)
        {
            if (sprite == null || sprite.rect.height <= 0f || rect.height <= 0f)
            {
                return;
            }

            float spriteAspect = sprite.rect.width / sprite.rect.height;
            float rectAspect = rect.width / rect.height;
            Rect fitted = rect;
            if (spriteAspect > rectAspect)
            {
                float height = rect.width / spriteAspect;
                fitted.y += (rect.height - height) * 0.5f;
                fitted.height = height;
            }
            else
            {
                float width = rect.height * spriteAspect;
                fitted.x += (rect.width - width) * 0.5f;
                fitted.width = width;
            }

            DrawSprite(fitted, sprite, tint);
        }

        private static void DrawTargets(State state)
        {
            MechanicTargetConfig target = state.document.Config.target ?? new MechanicTargetConfig();
            state.document.Config.target = target;
            if (target.values == null)
            {
                target.values = new List<int>();
            }

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("通关收集目标", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "这里是特殊关卡唯一的通关目标来源。目标类型和目标变体遵循原关卡编辑器：宝石保留颜色变体；其他特殊元素统一写目标变体 1。数量是通关所需收集数，不会生成棋盘元素。普通关卡的 CollectionGoals 不参与本关卡。",
                MessageType.Info);

            List<MechanicVisualBinding> choices = GetTargetChoices(state);
            int count = target.values.Count / 3;
            for (int i = 0; i < count; i++)
            {
                int offset = i * 3;
                int currentType = target.values[offset];
                int currentVariant = target.values[offset + 1];
                int selected = FindTargetChoiceIndex(choices, currentType, currentVariant);
                bool hasUnknown = selected < 0;
                string[] labels = new string[choices.Count + (hasUnknown ? 1 : 0)];
                for (int choiceIndex = 0; choiceIndex < choices.Count; choiceIndex++)
                {
                    MechanicVisualBinding choice = choices[choiceIndex];
                    labels[choiceIndex] = GetTargetDisplayName(choice.type, choice.variant);
                }
                if (hasUnknown)
                {
                    selected = choices.Count;
                    labels[selected] = "保留未知目标 " + currentType + ":" + currentVariant;
                }

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                MechanicVisualBinding currentBinding = FindBinding(state, currentType, currentVariant)
                    ?? FindBinding(state, currentType, 1);
                Sprite goalSprite = currentBinding != null && currentBinding.goalSprite != null
                    ? currentBinding.goalSprite
                    : GetBindingDisplaySprite(currentBinding);
                EditorGUILayout.ObjectField(goalSprite, typeof(Sprite), false, GUILayout.Width(64f));

                EditorGUILayout.BeginVertical();
                int next = EditorGUILayout.Popup("收集对象", selected, labels);
                if (next >= 0 && next < choices.Count)
                {
                    target.values[offset] = choices[next].type;
                    target.values[offset + 1] = choices[next].variant;
                }
                target.values[offset + 2] = Mathf.Max(1, EditorGUILayout.IntField("需要数量", target.values[offset + 2]));
                EditorGUILayout.EndVertical();

                if (GUILayout.Button("删除", GUILayout.Width(48f), GUILayout.Height(38f)))
                {
                    target.values.RemoveRange(offset, 3);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("新增目标"))
            {
                int type = CanBeTarget(state.selectedType, state.selectedVariant)
                    ? state.selectedType
                    : (choices.Count > 0 ? choices[0].type : MechanicBlockTypes.Gem);
                int variant = NormalizeTargetVariant(
                    type,
                    CanBeTarget(state.selectedType, state.selectedVariant)
                        ? state.selectedVariant
                        : (choices.Count > 0 ? choices[0].variant : 1));
                target.values.Add(type);
                target.values.Add(variant);
                target.values.Add(1);
            }
            if (GUILayout.Button("按棋盘同步目标"))
            {
                SyncTargetsFromBoard(state);
            }
            if (target.values.Count > 0 && GUILayout.Button("清空目标"))
            {
                if (EditorUtility.DisplayDialog("清空通关目标", "确认删除全部特殊关卡通关目标？", "清空", "取消"))
                {
                    target.values.Clear();
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        private static void DrawQueue(State state)
        {
            MechanicLevelConfig config = state.document.Config;
            if (config.blockQueue == null)
            {
                config.blockQueue = new List<List<List<int>>>();
            }

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("出块队列", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "队列顺序就是客户端发块顺序。先选择绘制颜色，再点击 5 × 5 草图。"
                    + "“原版随机”会写入原客户端使用的占位值 1，并在运行时为整块随机一种颜色；"
                    + "选择具体颜色时，编辑器会写入兼容值并使用与运行时相同的普通块资源。",
                MessageType.Info);
            if (config.blockQueue.Count == 0)
            {
                EditorGUILayout.HelpBox("当前没有候选队列。", MessageType.Info);
            }
            else
            {
                state.selectedQueue = Mathf.Clamp(state.selectedQueue, 0, config.blockQueue.Count - 1);
                EditorGUILayout.BeginHorizontal();
                GUI.enabled = state.selectedQueue > 0;
                if (GUILayout.Button("上一块", GUILayout.Width(70f)))
                {
                    state.selectedQueue--;
                }
                GUI.enabled = true;
                EditorGUILayout.LabelField(
                    "第 " + (state.selectedQueue + 1) + " / " + config.blockQueue.Count + " 块",
                    EditorStyles.boldLabel,
                    GUILayout.Width(100f));
                GUI.enabled = state.selectedQueue < config.blockQueue.Count - 1;
                if (GUILayout.Button("下一块", GUILayout.Width(70f)))
                {
                    state.selectedQueue++;
                }
                GUI.enabled = true;
                EditorGUILayout.EndHorizontal();

                List<List<int>> matrix = EnsureQueueMatrix(config.blockQueue[state.selectedQueue]);
                config.blockQueue[state.selectedQueue] = matrix;

                EditorGUILayout.Space(4f);
                EditorGUILayout.LabelField("绘制颜色", EditorStyles.miniBoldLabel);
                GUIContent[] colorChoices = new GUIContent[QueueColorValues.Length];
                colorChoices[0] = new GUIContent("擦除", "清空点击的草图格子");
                for (int choice = 1; choice < QueueColorValues.Length; choice++)
                {
                    int encodedColor = QueueColorValues[choice];
                    int previewVariant = GetQueuePreviewVariant(encodedColor);
                    MechanicVisualBinding colorBinding = encodedColor == 1
                        ? null
                        : FindBinding(state, MechanicBlockTypes.Normal, previewVariant);
                    colorChoices[choice] = new GUIContent(
                        GetQueueColorDisplayName(encodedColor),
                        GetPreviewTexture(colorBinding),
                        GetQueueColorTooltip(encodedColor));
                }

                GUIStyle colorChoiceStyle = new GUIStyle(GUI.skin.button)
                {
                    imagePosition = ImagePosition.ImageAbove,
                    alignment = TextAnchor.MiddleCenter,
                    fixedHeight = 58f,
                    wordWrap = true,
                    fontSize = 10
                };
                int selectedColorChoice = Mathf.Max(0, Array.IndexOf(QueueColorValues, state.queueColor));
                selectedColorChoice = GUILayout.SelectionGrid(
                    selectedColorChoice,
                    colorChoices,
                    4,
                    colorChoiceStyle);
                state.queueColor = QueueColorValues[Mathf.Clamp(selectedColorChoice, 0, QueueColorValues.Length - 1)];

                EditorGUILayout.BeginHorizontal();
                GUI.enabled = state.queueColor > 0;
                if (GUILayout.Button("将当前颜色应用到整块"))
                {
                    ApplyQueueColor(matrix, state.queueColor);
                }
                GUI.enabled = true;
                EditorGUILayout.EndHorizontal();

                for (int y = 0; y < QueueSize; y++)
                {
                    EditorGUILayout.BeginHorizontal();
                    for (int x = 0; x < QueueSize; x++)
                    {
                        int value = matrix[y][x];
                        Rect cellRect = GUILayoutUtility.GetRect(
                            38f,
                            38f,
                            GUILayout.Width(38f),
                            GUILayout.Height(38f));
                        Color oldBackground = GUI.backgroundColor;
                        GUI.backgroundColor = value > 0
                            ? new Color(0.35f, 0.38f, 0.48f)
                            : new Color(0.20f, 0.20f, 0.22f);
                        if (GUI.Button(cellRect, GUIContent.none))
                        {
                            matrix[y][x] = state.queueColor;
                        }
                        GUI.backgroundColor = oldBackground;

                        if (value > 0)
                        {
                            Sprite blockSprite = value == 1
                                ? null
                                : GetBindingDisplaySprite(
                                    FindBinding(state, MechanicBlockTypes.Normal, GetQueuePreviewVariant(value)));
                            Rect spriteRect = new Rect(
                                cellRect.x + 3f,
                                cellRect.y + 3f,
                                cellRect.width - 6f,
                                cellRect.height - 6f);
                            if (blockSprite != null)
                            {
                                DrawSpriteAspectFit(spriteRect, blockSprite, Color.white);
                            }
                            else
                            {
                                GUI.Label(spriteRect, value == 1 ? "?" : "■", EditorStyles.centeredGreyMiniLabel);
                            }

                            if (value == 1)
                            {
                                GUI.Label(
                                    new Rect(cellRect.x + 1f, cellRect.yMax - 15f, cellRect.width - 2f, 14f),
                                    "随机",
                                    EditorStyles.centeredGreyMiniLabel);
                            }
                        }
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("新增空白块"))
            {
                config.blockQueue.Add(CreateEmptyQueueMatrix());
                state.selectedQueue = config.blockQueue.Count - 1;
            }
            if (config.blockQueue.Count > 0 && GUILayout.Button("复制当前块"))
            {
                List<List<int>> source = EnsureQueueMatrix(config.blockQueue[state.selectedQueue]);
                List<List<int>> copy = new List<List<int>>();
                for (int y = 0; y < QueueSize; y++)
                {
                    copy.Add(new List<int>(source[y]));
                }
                config.blockQueue.Insert(state.selectedQueue + 1, copy);
                state.selectedQueue++;
            }
            if (config.blockQueue.Count > 0 && GUILayout.Button("清空当前块"))
            {
                config.blockQueue[state.selectedQueue] = CreateEmptyQueueMatrix();
            }
            if (config.blockQueue.Count > 0 && GUILayout.Button("删除当前块"))
            {
                config.blockQueue.RemoveAt(Mathf.Clamp(state.selectedQueue, 0, config.blockQueue.Count - 1));
                state.selectedQueue = Mathf.Max(0, state.selectedQueue - 1);
            }
            EditorGUILayout.EndHorizontal();
        }

        private static void ApplyQueueColor(List<List<int>> matrix, int color)
        {
            if (matrix == null || color <= 0)
            {
                return;
            }

            for (int y = 0; y < matrix.Count; y++)
            {
                if (matrix[y] == null)
                {
                    continue;
                }

                for (int x = 0; x < matrix[y].Count; x++)
                {
                    if (matrix[y][x] > 0)
                    {
                        matrix[y][x] = color;
                    }
                }
            }
        }

        private static string GetQueueColorDisplayName(int color)
        {
            if (color == 1)
            {
                return "原版随机";
            }

            if (color == MechanicProjectAdapter.ExplicitFirstNormalColorQueueValue)
            {
                return "黄";
            }

            string[] names = { "", "", "绿", "紫", "天蓝", "蓝", "橙", "红" };
            return color >= 2 && color < names.Length ? names[color] : "颜色 " + color;
        }

        private static string GetQueueColorTooltip(int color)
        {
            return color == 1
                ? "原客户端占位值 1：运行时为整块随机一种普通方块颜色"
                : "把点击的草图格设置为" + GetQueueColorDisplayName(color) + "色普通方块";
        }

        private static int GetQueuePreviewVariant(int encodedColor)
        {
            return encodedColor == MechanicProjectAdapter.ExplicitFirstNormalColorQueueValue
                ? 1
                : Mathf.Clamp(encodedColor, 1, 7);
        }

        private static List<int> GetPaletteTypes(State state)
        {
            List<int> result = new List<int>();
            foreach (MechanicVisualBinding binding in state.palette)
            {
                if (binding != null && !result.Contains(binding.type))
                {
                    result.Add(binding.type);
                }
            }
            result.Sort();
            return result;
        }

        private static MechanicVisualBinding GetFirstBindingForType(State state, int type)
        {
            // Use the client's already-hatched cat as the type thumbnail. The
            // first BirdNest stage is a 2x2 nest illustration containing a
            // rabbit, which is correct for that stage but misleading as the
            // palette icon for the "小猫咪" element.
            if (type == MechanicBlockTypes.BirdNest)
            {
                foreach (MechanicVisualBinding binding in state.palette)
                {
                    if (binding != null && binding.type == type && binding.variant == 5
                        && GetBindingDisplaySprite(binding) != null)
                    {
                        return binding;
                    }
                }
            }

            MechanicVisualBinding fallback = null;
            foreach (MechanicVisualBinding binding in state.palette)
            {
                if (binding == null || binding.type != type)
                {
                    continue;
                }

                fallback = fallback ?? binding;
                if (GetBindingDisplaySprite(binding) != null)
                {
                    return binding;
                }
            }
            return fallback;
        }

        private static List<MechanicVisualBinding> GetPaletteVariants(State state, int type)
        {
            List<MechanicVisualBinding> result = new List<MechanicVisualBinding>();
            foreach (MechanicVisualBinding binding in state.palette)
            {
                if (binding != null && binding.type == type
                    && (type != MechanicBlockTypes.Pipe || binding.variant <= 10))
                {
                    result.Add(binding);
                }
            }
            result.Sort((a, b) => type == MechanicBlockTypes.JewelryBox
                ? b.variant.CompareTo(a.variant)
                : a.variant.CompareTo(b.variant));
            return result;
        }

        private static Texture2D GetPreviewTexture(MechanicVisualBinding binding)
        {
            Sprite sprite = GetEditorBoardSprite(binding);
            if (sprite == null)
            {
                return null;
            }

            return AssetPreview.GetAssetPreview(sprite)
                ?? AssetPreview.GetMiniThumbnail(sprite);
        }

        private static Sprite GetEditorBoardSprite(MechanicVisualBinding binding)
        {
            if (binding == null)
            {
                return null;
            }

            // These two-state palette entries have legacy boardSprite assignments
            // that can remain cached in an open Inspector. Resolve the authoring
            // preview from the actual state art, leaving runtime animation data alone.
            if (binding.type == MechanicBlockTypes.JewelryBox && binding.variant >= 1 && binding.variant <= 2)
            {
                return AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/Resources/Journey/block/中层/首饰盒/7-" + binding.variant + ".png");
            }
            if (binding.type == MechanicBlockTypes.Pointer && binding.variant >= 1 && binding.variant <= 2)
            {
                return AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/Resources/Journey/block/中层/指针/指南针" + (3 - binding.variant) + ".png");
            }

            // The client renders BirdNest stages from their HP state. The
            // binding-level sprite is the already-hatched cat fallback, so using
            // it for every stage makes a 2x2 nest look like a stretched cat.
            if (binding.type == MechanicBlockTypes.BirdNest
                && binding.variant >= 1
                && binding.variant <= 4
                && binding.TryGetHpState(binding.variant, out MechanicHpVisualState hpState)
                && hpState != null
                && hpState.boardSprite != null)
            {
                return hpState.boardSprite;
            }

            return GetBindingDisplaySprite(binding);
        }

        private static Sprite GetBindingDisplaySprite(MechanicVisualBinding binding)
        {
            if (binding == null)
            {
                return null;
            }
            if (binding.boardSprite != null)
            {
                return binding.boardSprite;
            }
            if (binding.contentSprite != null)
            {
                return binding.contentSprite;
            }
            if (binding.goalSprite != null)
            {
                return binding.goalSprite;
            }
            if (binding.hpStates != null)
            {
                foreach (MechanicHpVisualState state in binding.hpStates)
                {
                    if (state?.boardSprite != null)
                    {
                        return state.boardSprite;
                    }
                    if (state?.contentSprite != null)
                    {
                        return state.contentSprite;
                    }
                }
            }
            return null;
        }

        #region Editor display text - edit returned Chinese strings here

        private static string GetTypeDisplayName(int type)
        {
            switch (type)
            {
                case MechanicBlockTypes.Normal: return "普通块";
                case MechanicBlockTypes.Gem: return "宝石块";
                case MechanicBlockTypes.FruitBasket: return "木块";
                case MechanicBlockTypes.MailBox: return "烤面包机";
                case MechanicBlockTypes.GiftBox: return "小熊礼盒";
                case MechanicBlockTypes.TargetBox: return "冰箱";
                case MechanicBlockTypes.JewelryBox: return "首饰盒";
                case MechanicBlockTypes.CupHolder: return "灯架";
                case MechanicBlockTypes.BirdNest: return "小猫咪";
                case MechanicBlockTypes.Pointer: return "指南针";
                case MechanicBlockTypes.Rabbit: return "邪恶挼比";
                case MechanicBlockTypes.Penguin: return "企鹅";
                case MechanicBlockTypes.Pipe: return "管道";
                case MechanicBlockTypes.Crystal: return "削笔器";
                case MechanicBlockTypes.CrystalBlue: return "蓝色水晶柱";
                case MechanicBlockTypes.BlockGroup: return "多色方块组";
                case MechanicBlockTypes.Curtain: return "窗帘";
                case MechanicBlockTypes.Gopher: return "地鼠";
                case MechanicBlockTypes.Ice: return "冰层";
                default: return "未知 " + type;
            }
        }

        private static string GetVariantDisplayName(int type, int variant)
        {
            string[] colorNames = { "黄", "绿", "紫", "天蓝", "蓝", "橙", "红" };
            if (type == MechanicBlockTypes.Normal)
            {
                return variant >= 1 && variant <= colorNames.Length ? colorNames[variant - 1] : "颜色 " + variant;
            }
            if (type == MechanicBlockTypes.Gem)
            {
                // Gem variants use the order authored by MechanicVisualRegistry
                // (2_1..2_6 = red/yellow/blue/green/purple/orange), which is
                // different from the Normal colour palette order above.
                string[] gemColorNames = { "红", "黄", "蓝", "绿", "紫", "橙" };
                return (variant >= 1 && variant <= gemColorNames.Length
                    ? gemColorNames[variant - 1]
                    : "颜色 " + variant) + "宝石";
            }
            if (type == MechanicBlockTypes.FruitBasket
                || type == MechanicBlockTypes.GiftBox
                || type == MechanicBlockTypes.Rabbit
                || type == MechanicBlockTypes.Gopher
                || type == MechanicBlockTypes.Ice)
            {
                return variant + " 层 / 命中 " + variant + " 次";
            }
            if (type == MechanicBlockTypes.BirdNest)
            {
                return variant == 5
                    ? "小猫咪（1 × 1）"
                    : variant + " 阶猫窝（2 × 2）";
            }
            if (type == MechanicBlockTypes.MailBox)
            {
                return "客户端初始状态";
            }
            if (type == MechanicBlockTypes.TargetBox)
            {
                return "2 × 2 / 四个目标";
            }
            if (type == MechanicBlockTypes.JewelryBox)
            {
                return variant == 1 ? "可消除状态" : "锁定状态";
            }
            if (type == MechanicBlockTypes.CupHolder)
            {
                MechanicBlockDef def = MechanicBlockDefs.Get(type, variant);
                int width = Mathf.Max(1, def.width);
                int height = Mathf.Max(1, def.height);
                return width >= height
                    ? "横向 " + width + " 盏灯"
                    : "纵向 " + height + " 盏灯";
            }
            if (type == MechanicBlockTypes.Curtain)
            {
                MechanicBlockDef def = MechanicBlockDefs.Get(type, variant);
                return Mathf.Max(1, def.width) + " × " + Mathf.Max(1, def.height);
            }
            if (type == MechanicBlockTypes.Pointer)
            {
                return variant == 1 ? "横向指示牌" : "纵向指示牌";
            }
            if (type == MechanicBlockTypes.Penguin)
            {
                return "落底收集";
            }
            if (type == MechanicBlockTypes.Pipe)
            {
                string[] names =
                {
                    "上起点", "右起点", "下起点", "左起点",
                    "右下拐角", "下左拐角", "左上拐角", "上右拐角",
                    "上延伸", "右延伸", "下延伸", "左延伸"
                };
                return variant >= 1 && variant <= names.Length ? names[variant - 1] : "管道 " + variant;
            }
            if (MechanicBlockTypes.IsCrystal(type))
            {
                string[] names =
                {
                    // MechanicBoardRuntime.DirectionToVector and the client
                    // protocol use clockwise directions: up, right, down,
                    // left. The old labels used a different order, so the
                    // editor description did not match the displayed sprite.
                    "上底座", "右底座", "下底座", "左底座",
                    "上延伸", "右延伸", "下延伸", "左延伸"
                };
                return variant >= 1 && variant <= names.Length ? names[variant - 1] : "水晶柱 " + variant;
            }
            if (type == MechanicBlockTypes.BlockGroup)
            {
                return "散落块组";
            }
            return "状态 " + variant;
        }

        private static string GetRuleDescription(int type, int variant)
        {
            switch (type)
            {
                case MechanicBlockTypes.Normal:
                    return "原客户端规则：普通颜色块，参与正常行列消除。";
                case MechanicBlockTypes.Gem:
                    return "原客户端规则：宝石按颜色分别计入收集目标。";
                case MechanicBlockTypes.FruitBasket:
                    return "原客户端规则：参与消除时扣 1 层；初始层数由当前状态决定。";
                case MechanicBlockTypes.MailBox:
                    return "原客户端规则：消除波命中打开的邮件箱时产生收集，关闭状态不收集；开关时机由客户端批次逻辑控制。";
                case MechanicBlockTypes.GiftBox:
                    return "原客户端规则：2 × 2 多格礼盒，初始耐久等于所选层数，受击逐层变化。";
                case MechanicBlockTypes.TargetBox:
                    return "原客户端规则：2 × 2 目标箱包含四个可分别收集的目标。";
                case MechanicBlockTypes.JewelryBox:
                    return "原客户端规则：每次放置后在“可消除/锁定”之间切换；只有可消除状态会被行列消除。";
                case MechanicBlockTypes.CupHolder:
                    return "原客户端规则：灯不是独立棋盘元素；放置灯架后，每个占用格会自动生成一盏灯。对应行列被消除时逐盏收集。";
                case MechanicBlockTypes.BirdNest:
                    return variant == 5
                        ? "原客户端规则：孵化后的小猫咪是 1 × 1 单格目标。"
                        : "原客户端规则：2 × 2 猫窝按所选初始阶段受击，完成后散出三个子目标。";
                case MechanicBlockTypes.Pointer:
                    return variant == 1
                        ? "原客户端规则：横向指示牌由列消除触发；其他方向的消除只播放受击反馈。"
                        : "原客户端规则：纵向指示牌由行消除触发；其他方向的消除只播放受击反馈。";
                case MechanicBlockTypes.Rabbit:
                    return "原客户端规则：初始耐久等于所选层数，受击逐层变化，并参与客户端既有下落逻辑。";
                case MechanicBlockTypes.Penguin:
                    return "原客户端规则：普通消除不会直接收集企鹅；企鹅下落到棋盘底部后才计入目标。";
                case MechanicBlockTypes.Pipe:
                    return "原客户端规则：起点、拐角和延伸段必须组成合法路径；只有起点作为收集目标。";
                case MechanicBlockTypes.Crystal:
                case MechanicBlockTypes.CrystalBlue:
                    return "原客户端规则：底座和延伸段必须方向一致并连续；只有底座作为收集目标。";
                case MechanicBlockTypes.BlockGroup:
                    return "原客户端规则：命中后移除块组并散出普通方块，不作为收集目标。";
                case MechanicBlockTypes.Curtain:
                    return "原客户端规则：收集与窗帘同色的普通块达到设定数量后解锁并移除；每个窗帘独立计数。";
                case MechanicBlockTypes.Gopher:
                    return "原客户端规则：覆盖层耐久等于所选层数；每放置三步移动一次，受击归零后收集。";
                case MechanicBlockTypes.Ice:
                    return "原客户端规则：覆盖在基础块上，每次命中扣一层；归零后只移除冰层。";
                default:
                    return "该元素仅保留原客户端既有行为。";
            }
        }

        #endregion

        private static int DrawColorPopup(string label, int color)
        {
            string[] labels = { "1 红", "2 黄", "3 蓝", "4 绿", "5 橙", "6 紫", "7 天蓝" };
            int selected = Mathf.Clamp(color, 1, 7) - 1;
            return EditorGUILayout.Popup(label, selected, labels) + 1;
        }

        private static Color GetEditorColor(int color)
        {
            switch (color)
            {
                case 1: return new Color(0.95f, 0.28f, 0.32f);
                case 2: return new Color(1f, 0.76f, 0.12f);
                case 3: return new Color(0.22f, 0.48f, 0.95f);
                case 4: return new Color(0.20f, 0.78f, 0.30f);
                case 5: return new Color(1f, 0.48f, 0.14f);
                case 6: return new Color(0.62f, 0.28f, 0.88f);
                case 7: return new Color(0.18f, 0.76f, 0.92f);
                default: return new Color(0.25f, 0.25f, 0.25f);
            }
        }

        private static List<MechanicVisualBinding> GetTargetChoices(State state)
        {
            List<MechanicVisualBinding> choices = new List<MechanicVisualBinding>();
            HashSet<string> seen = new HashSet<string>();
            foreach (MechanicVisualBinding binding in state.palette)
            {
                if (binding == null || !CanBeTarget(binding.type, binding.variant))
                {
                    continue;
                }

                int variant = NormalizeTargetVariant(binding.type, binding.variant);
                string key = binding.type + ":" + variant;
                if (!seen.Add(key))
                {
                    continue;
                }

                choices.Add(FindBinding(state, binding.type, variant) ?? binding);
            }
            choices.Sort((a, b) =>
            {
                int typeOrder = a.type.CompareTo(b.type);
                return typeOrder != 0 ? typeOrder : a.variant.CompareTo(b.variant);
            });
            return choices;
        }

        private static int FindTargetChoiceIndex(List<MechanicVisualBinding> choices, int type, int variant)
        {
            for (int i = 0; i < choices.Count; i++)
            {
                if (choices[i].type == type && choices[i].variant == variant)
                {
                    return i;
                }
            }
            return -1;
        }

        private static string GetTargetDisplayName(int type, int variant)
        {
            return type == MechanicBlockTypes.Gem
                ? GetVariantDisplayName(type, variant)
                : GetTypeDisplayName(type);
        }

        private static bool CanBeTarget(int type, int variant)
        {
            switch (type)
            {
                case MechanicBlockTypes.Gem:
                case MechanicBlockTypes.FruitBasket:
                case MechanicBlockTypes.MailBox:
                case MechanicBlockTypes.GiftBox:
                case MechanicBlockTypes.TargetBox:
                case MechanicBlockTypes.JewelryBox:
                case MechanicBlockTypes.CupHolder:
                case MechanicBlockTypes.BirdNest:
                case MechanicBlockTypes.Pointer:
                case MechanicBlockTypes.Rabbit:
                case MechanicBlockTypes.Penguin:
                case MechanicBlockTypes.Pipe:
                case MechanicBlockTypes.Crystal:
                case MechanicBlockTypes.CrystalBlue:
                case MechanicBlockTypes.Gopher:
                    return true;
                default:
                    return false;
            }
        }

        private static int NormalizeTargetVariant(int type, int variant)
        {
            return type == MechanicBlockTypes.Gem ? Mathf.Clamp(variant, 1, 6) : 1;
        }

        private static void SyncTargetsFromBoard(State state)
        {
            MechanicLevelConfig config = state.document.Config;
            EnsureBoard(config);
            Dictionary<string, int> counts = new Dictionary<string, int>();
            List<string> order = new List<string>();
            Dictionary<string, Vector2Int> ids = new Dictionary<string, Vector2Int>();

            for (int y = 0; y < BoardHeight; y++)
            {
                for (int x = 0; x < BoardWidth; x++)
                {
                    List<int> cell = config.board[y][x];
                    AddTargetFromBoard(counts, order, ids, GetPair(cell, 0), GetPair(cell, 1));
                    AddTargetFromBoard(counts, order, ids, GetPair(cell, 2), GetPair(cell, 3));
                }
            }

            config.target = config.target ?? new MechanicTargetConfig();
            config.target.values = config.target.values ?? new List<int>();
            config.target.values.Clear();
            foreach (string key in order)
            {
                Vector2Int id = ids[key];
                config.target.values.Add(id.x);
                config.target.values.Add(id.y);
                config.target.values.Add(counts[key]);
            }
            SetValidation(state, "已按原关卡编辑器规则从棋盘同步收集目标。", MessageType.Info);
        }

        private static void AddTargetFromBoard(
            Dictionary<string, int> counts,
            List<string> order,
            Dictionary<string, Vector2Int> ids,
            int type,
            int variant)
        {
            if (type <= 0 || variant <= 0 || !CanBeTarget(type, variant))
            {
                return;
            }

            // A crystal pillar is authored as one base cell followed by one
            // or more directional extension cells. Sync the pillar (base),
            // not every visual segment, as the collectible target.
            if (MechanicBlockTypes.IsCrystal(type) && (variant < 1 || variant > 4))
            {
                return;
            }

            int targetVariant = NormalizeTargetVariant(type, variant);
            string key = type + ":" + targetVariant;
            MechanicBlockDef def = MechanicBlockDefs.Get(type, variant);
            int amount;
            if (type == MechanicBlockTypes.TargetBox)
            {
                amount = 4;
            }
            else if (type == MechanicBlockTypes.CupHolder)
            {
                amount = Mathf.Max(1, def.width * def.height);
            }
            else if (type == MechanicBlockTypes.BirdNest)
            {
                // A 2x2 nest (variants 1-4) produces three cats when it
                // finishes. Registry variant 5 is the already-hatched,
                // one-cell cat and therefore contributes one target.
                amount = variant == 5 ? 1 : 3;
            }
            else
            {
                amount = 1;
            }

            if (!counts.ContainsKey(key))
            {
                counts[key] = 0;
                ids[key] = new Vector2Int(type, targetVariant);
                order.Add(key);
            }
            counts[key] += amount;
        }

        private static void DrawVersionAndRounds(State state)
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("协议字段保留", EditorStyles.boldLabel);
            bool isCheckDie;
            int count = state.document.CountIsCheckDieFields();
            if (state.document.TryGetUniformIsCheckDie(out isCheckDie))
            {
                bool next = EditorGUILayout.Toggle("isCheckDie（仅写回 JSON，不新增玩法）", isCheckDie);
                if (next != isCheckDie && state.document.TrySetIsCheckDie(next))
                {
                    SetValidation(state, "已更新 rounds.groups[].isCheckDie；运行时仍按现有 Normal/Jewel 逻辑处理。", MessageType.Info);
                }
            }
            else
            {
                EditorGUILayout.LabelField("isCheckDie", count == 0 ? "未出现（原样保留）" : "多个值（原样保留）");
            }
            EditorGUILayout.LabelField("rounds", state.document.HasRounds ? "存在并原样保留" : "未出现");
            EditorGUILayout.LabelField("未知根字段", string.Join(", ", GetUnknownRootFields(state.document)));
        }

        private static void EditBoardCell(State state, int x, int jsonY)
        {
            MechanicLevelConfig config = state.document.Config;
            EnsureBoard(config);
            if (state.boardTool == BoardTool.Erase)
            {
                ClearLayerFootprint(config, x, jsonY, state.layer);
                return;
            }

            if (state.layer == Layer.Base && state.selectedType == MechanicBlockTypes.BlockGroup &&
                TryFindFootprintAt(config, x, jsonY, Layer.Base, out int existingType, out int paintedVariant, out _, out _) &&
                existingType == MechanicBlockTypes.BlockGroup && paintedVariant == state.selectedVariant)
            {
                return;
            }

            MechanicBlockDef def = MechanicBlockDefs.Get(state.selectedType, state.selectedVariant);
            bool overlay = state.layer == Layer.Overlay || def.isOverlay;
            if (state.selectedType == MechanicBlockTypes.Curtain)
            {
                SetValidation(state, "窗帘是独立多格实体，请在下方“窗帘”列表编辑，不能写入 board。", MessageType.Warning);
                return;
            }

            if (state.layer == Layer.Base && def.isOverlay)
            {
                SetValidation(state, "当前类型是覆盖层元素，请把编辑层切换为 Overlay。", MessageType.Warning);
                return;
            }

            if (state.layer == Layer.Overlay && !def.isOverlay)
            {
                SetValidation(state, "当前类型是基础层元素，请把编辑层切换为 Base。", MessageType.Warning);
                return;
            }

            GetElementFootprint(state.selectedType, state.selectedVariant, out int width, out int height);
            if (x + width > BoardWidth || jsonY + height > BoardHeight)
            {
                SetValidation(state, "元素 footprint 超出 8 x 8 棋盘，未写入。", MessageType.Error);
                return;
            }

            if (overlay)
            {
                for (int dy = 0; dy < height; dy++)
                {
                    for (int dx = 0; dx < width; dx++)
                    {
                        if (!TryFindFootprintAt(config, x + dx, jsonY + dy, Layer.Base, out _, out _, out _, out _))
                        {
                            SetValidation(state, "覆盖层必须落在已有基础层方块上，未写入。", MessageType.Warning);
                            return;
                        }
                        int existingOverlay = GetPair(config.board[jsonY + dy][x + dx], 2);
                        if (existingOverlay > 0 && (existingOverlay != state.selectedType || GetPair(config.board[jsonY + dy][x + dx], 3) != state.selectedVariant))
                        {
                            SetValidation(state, "覆盖层 footprint 与现有覆盖元素重叠，未写入。", MessageType.Warning);
                            return;
                        }
                    }
                }
            }
            else
            {
                for (int dy = 0; dy < height; dy++)
                {
                    for (int dx = 0; dx < width; dx++)
                    {
                        if (TryFindFootprintAt(config, x + dx, jsonY + dy, Layer.Base, out int existingBase, out int existingVariant, out _, out _)
                            && (existingBase != state.selectedType || existingVariant != state.selectedVariant))
                        {
                            SetValidation(state, "基础层 footprint 与现有元素重叠，未写入。", MessageType.Warning);
                            return;
                        }

                        if ((width > 1 || height > 1) && GetPair(config.board[jsonY + dy][x + dx], 2) > 0)
                        {
                            SetValidation(state, "多格基础元素不能覆盖已有覆盖层，未写入。", MessageType.Warning);
                            return;
                        }
                    }
                }
            }

            ClearLayerFootprint(config, x, jsonY, state.layer);
            // 客户端 legacy board 协议只在多格实体的 JSON 顶部锚点写入一组
            // [type, variant]；运行时会根据 MechanicBlockDefs 的 footprint 还原
            // 其余占用格。重复写入 footprint 会被运行时误判为多个实体。
            List<int> anchor = config.board[jsonY][x];
            if (overlay)
            {
                EnsurePair(anchor, 4);
                anchor[2] = state.selectedType;
                anchor[3] = state.selectedVariant;
            }
            else
            {
                EnsurePair(anchor, 2);
                anchor[0] = state.selectedType;
                anchor[1] = state.selectedVariant;
            }
        }

        private static void ClearLayerFootprint(MechanicLevelConfig config, int x, int jsonY, Layer layer)
        {
            if (!TryFindFootprintAt(config, x, jsonY, layer, out int type, out int variant, out int startX, out int startY))
            {
                return;
            }

            GetElementFootprint(type, variant, out int width, out int height);
            if (layer == Layer.Base && type == MechanicBlockTypes.BlockGroup)
            {
                config.blockGroupScatters?.RemoveAll(entry => entry != null && entry.x == startX && entry.y == startY);
            }
            for (int y = startY; y < startY + height; y++)
            {
                for (int xx = startX; xx < startX + width; xx++)
                {
                    List<int> cell = config.board[y][xx];
                    if (layer == Layer.Base && GetPair(cell, 0) == type && GetPair(cell, 1) == variant)
                    {
                        RemoveBasePair(cell);
                    }
                    else if (layer == Layer.Overlay && GetPair(cell, 2) == type && GetPair(cell, 3) == variant)
                    {
                        RemoveOverlayPair(cell);
                    }
                }
            }
        }

        private static bool TryFindFootprintAt(
            MechanicLevelConfig config,
            int x,
            int jsonY,
            Layer layer,
            out int type,
            out int variant,
            out int foundX,
            out int foundY)
        {
            type = 0;
            variant = 0;
            foundX = -1;
            foundY = -1;
            if (config == null || config.board == null || x < 0 || x >= BoardWidth || jsonY < 0 || jsonY >= BoardHeight)
            {
                return false;
            }

            for (int candidateY = 0; candidateY < BoardHeight; candidateY++)
            {
                for (int candidateX = 0; candidateX < BoardWidth; candidateX++)
                {
                    List<int> candidate = config.board[candidateY][candidateX];
                    int candidateType = layer == Layer.Base ? GetPair(candidate, 0) : GetPair(candidate, 2);
                    int candidateVariant = layer == Layer.Base ? GetPair(candidate, 1) : GetPair(candidate, 3);
                    if (candidateType <= 0 || candidateVariant <= 0)
                    {
                        continue;
                    }

                    GetElementFootprint(candidateType, candidateVariant, out int width, out int height);
                    if (x >= candidateX && x < candidateX + width && jsonY >= candidateY && jsonY < candidateY + height)
                    {
                        type = candidateType;
                        variant = candidateVariant;
                        foundX = candidateX;
                        foundY = candidateY;
                        return true;
                    }
                }
            }

            return false;
        }

        private static int GetPair(List<int> cell, int offset)
        {
            return cell != null && cell.Count > offset ? cell[offset] : 0;
        }

        private static void EnsurePair(List<int> cell, int count)
        {
            while (cell.Count < count)
            {
                cell.Add(0);
            }
        }

        private static void RemoveBasePair(List<int> cell)
        {
            if (cell.Count >= 4)
            {
                // legacy 协议不允许只有 overlay 没有 base；擦除 base 时一并清掉
                // 其覆盖层，避免生成无法被运行时接受的半单元。
                cell.Clear();
            }
            else if (cell.Count >= 2)
            {
                cell.Clear();
            }
        }

        private static void RemoveOverlayPair(List<int> cell)
        {
            if (cell.Count >= 4)
            {
                cell.RemoveRange(2, cell.Count - 2);
                if (GetPair(cell, 0) <= 0)
                {
                    cell.Clear();
                }
            }
            else if (cell.Count > 0 && GetPair(cell, 0) <= 0)
            {
                cell.Clear();
            }
        }

        private static void EnsureBoard(MechanicLevelConfig config)
        {
            if (config.board == null)
            {
                config.board = new List<List<List<int>>>();
            }
            while (config.board.Count < BoardHeight)
            {
                config.board.Add(new List<List<int>>());
            }
            if (config.board.Count > BoardHeight)
            {
                config.board.RemoveRange(BoardHeight, config.board.Count - BoardHeight);
            }
            for (int y = 0; y < BoardHeight; y++)
            {
                if (config.board[y] == null)
                {
                    config.board[y] = new List<List<int>>();
                }
                while (config.board[y].Count < BoardWidth)
                {
                    config.board[y].Add(new List<int>());
                }
                if (config.board[y].Count > BoardWidth)
                {
                    config.board[y].RemoveRange(BoardWidth, config.board[y].Count - BoardWidth);
                }
                for (int x = 0; x < BoardWidth; x++)
                {
                    if (config.board[y][x] == null)
                    {
                        config.board[y][x] = new List<int>();
                    }
                }
            }
        }

        private static List<List<int>> EnsureQueueMatrix(List<List<int>> matrix)
        {
            if (matrix == null)
            {
                matrix = new List<List<int>>();
            }
            while (matrix.Count < QueueSize)
            {
                matrix.Add(new List<int>());
            }
            if (matrix.Count > QueueSize)
            {
                matrix.RemoveRange(QueueSize, matrix.Count - QueueSize);
            }
            for (int y = 0; y < QueueSize; y++)
            {
                if (matrix[y] == null)
                {
                    matrix[y] = new List<int>();
                }
                while (matrix[y].Count < QueueSize)
                {
                    matrix[y].Add(0);
                }
                if (matrix[y].Count > QueueSize)
                {
                    matrix[y].RemoveRange(QueueSize, matrix[y].Count - QueueSize);
                }
            }
            return matrix;
        }

        private static List<List<int>> CreateEmptyQueueMatrix()
        {
            return EnsureQueueMatrix(null);
        }

        private static void TryParse(State state, string json, bool showError)
        {
            try
            {
                state.document = string.IsNullOrWhiteSpace(json)
                    ? MechanicLevelDocument.CreateEmpty()
                    : MechanicLevelDocument.FromJson(json);
                state.inputJson = json ?? string.Empty;
                state.textDirty = false;
                state.validationMessage = null;
                ValidateDocument(state);
            }
            catch (Exception ex)
            {
                state.document = null;
                state.textDirty = true;
                SetValidation(state, "JSON 解析失败：" + ex.Message, showError ? MessageType.Error : MessageType.Warning);
            }
        }

        private static void SaveDocument(LevelConfig levelConfig, State state, string undoName)
        {
            if (state.document == null)
            {
                return;
            }
            Undo.RecordObject(levelConfig, undoName);
            levelConfig.SpecialMechanicJson = state.document.ToJson();
            state.inputJson = levelConfig.SpecialMechanicJson;
            state.sourceJson = state.inputJson;
            state.textDirty = false;
            EditorUtility.SetDirty(levelConfig);
            AssetDatabase.SaveAssets();
        }

        private static void ExportToFile(State state)
        {
            if (state.document == null)
            {
                return;
            }
            string path = EditorUtility.SaveFilePanel("导出特殊关卡 JSON", Application.dataPath, "special_level", "json");
            if (!string.IsNullOrEmpty(path))
            {
                File.WriteAllText(path, state.document.ToJson());
                SetValidation(state, "已导出：" + path, MessageType.Info);
            }
        }

        private static void ValidateDocument(State state)
        {
            if (state.document == null)
            {
                return;
            }
            List<string> errors = MechanicValidator.Validate(state.document.Config);
            if (errors.Count == 0)
            {
                List<string> unrepresentedTargets = GetUnrepresentedTargetWarnings(state.document.Config);
                if (unrepresentedTargets.Count > 0)
                {
                    SetValidation(
                        state,
                        "结构校验通过，但以下收集目标没有显式棋盘/窗帘实体："
                            + string.Join("、", unrepresentedTargets)
                            + "。原始运行时不会凭目标列表自动生成它们；请补充对应 board 实体或使用中台约定的生成字段。",
                        MessageType.Warning);
                }
                else
                {
                    SetValidation(state, "结构校验通过；未知字段、rounds、isCheckDie 会在回写时保留。", MessageType.Info);
                }
            }
            else
            {
                SetValidation(state, string.Join("\n", errors.ToArray()), MessageType.Error);
            }
        }

        private static void SetValidation(State state, string message, MessageType type)
        {
            state.validationMessage = message;
            state.validationType = type;
        }

        private static int GetTargetCount(MechanicLevelConfig config)
        {
            return config?.target?.values == null ? 0 : config.target.values.Count / 3;
        }

        private static List<string> GetUnrepresentedTargetWarnings(MechanicLevelConfig config)
        {
            var result = new List<string>();
            if (config?.target?.values == null || config.target.values.Count < 3)
            {
                return result;
            }

            var representedTypes = new HashSet<int>();
            if (config.board != null)
            {
                foreach (List<List<int>> row in config.board)
                {
                    if (row == null)
                    {
                        continue;
                    }

                    foreach (List<int> cell in row)
                    {
                        if (cell == null || cell.Count < 2)
                        {
                            continue;
                        }

                        representedTypes.Add(cell[0]);
                        if (cell.Count >= 4)
                        {
                            representedTypes.Add(cell[2]);
                        }
                    }
                }
            }

            if (config.curtains != null)
            {
                foreach (MechanicCurtainConfig curtain in config.curtains)
                {
                    if (curtain != null)
                    {
                        representedTypes.Add(curtain.type);
                    }
                }
            }

            for (int i = 0; i + 2 < config.target.values.Count; i += 3)
            {
                int type = config.target.values[i];
                int variant = config.target.values[i + 1];
                int count = config.target.values[i + 2];
                if (!representedTypes.Contains(type))
                {
                    result.Add(type + "_" + variant + " x" + count);
                }
            }

            return result;
        }

        private static void LoadPalette(State state)
        {
            MechanicVisualRegistry registry = Resources.Load<MechanicVisualRegistry>("Config/Mechanic/MechanicVisualRegistry");
            state.palette.Clear();

            // This is intentionally the same authoring surface as the original
            // moreblockpuzzle editor. Runtime-only visual states (for example the
            // closed mailbox) are not exposed as placeable variants.
            AddPlacementVariants(state, registry, MechanicBlockTypes.Normal, 1, 7);
            AddPlacementVariants(state, registry, MechanicBlockTypes.Gem, 1, 6);
            AddPlacementVariants(state, registry, MechanicBlockTypes.FruitBasket, 1, 3);
            AddPlacementVariants(state, registry, MechanicBlockTypes.MailBox, 1, 1);
            AddPlacementVariants(state, registry, MechanicBlockTypes.GiftBox, 1, 5);
            AddPlacementVariants(state, registry, MechanicBlockTypes.TargetBox, 1, 1);
            AddPlacementVariants(state, registry, MechanicBlockTypes.JewelryBox, 1, 2);
            AddPlacementVariants(state, registry, MechanicBlockTypes.CupHolder, 1, 12);
            AddPlacementVariants(state, registry, MechanicBlockTypes.BirdNest, 1, 5);
            AddPlacementVariants(state, registry, MechanicBlockTypes.Pointer, 1, 2);
            AddPlacementVariants(state, registry, MechanicBlockTypes.Rabbit, 1, 3);
            AddPlacementVariants(state, registry, MechanicBlockTypes.Penguin, 1, 1);
            AddPlacementVariants(state, registry, MechanicBlockTypes.Pipe, 1, 12);
            AddPlacementVariants(state, registry, MechanicBlockTypes.Crystal, 1, 8);
            AddPlacementVariants(state, registry, MechanicBlockTypes.CrystalBlue, 1, 8);
            AddPlacementVariants(state, registry, MechanicBlockTypes.BlockGroup, 1, 1);
            AddPlacementVariants(state, registry, MechanicBlockTypes.Curtain, 1, 23);
            AddPlacementVariants(state, registry, MechanicBlockTypes.Gopher, 1, 3);
            AddPlacementVariants(state, registry, MechanicBlockTypes.Ice, 1, 2);

            state.palette.Sort((a, b) =>
            {
                int type = a.type.CompareTo(b.type);
                return type != 0 ? type : a.variant.CompareTo(b.variant);
            });
        }

        private static void AddPlacementVariants(
            State state,
            MechanicVisualRegistry registry,
            int type,
            int firstVariant,
            int lastVariant)
        {
            for (int variant = firstVariant; variant <= lastVariant; variant++)
            {
                MechanicVisualBinding binding = null;
                if (registry != null)
                {
                    registry.TryGetBinding(type, variant, out binding);
                }
                if (binding == null)
                {
                    MechanicBlockDef def = MechanicBlockDefs.Get(type, variant);
                    binding = new MechanicVisualBinding
                    {
                        type = type,
                        variant = variant,
                        isOverlay = def.isOverlay,
                        isMultiCell = def.isMultiCellVisual,
                        width = Mathf.Max(1, def.width),
                        height = Mathf.Max(1, def.height)
                    };
                }

                state.palette.Add(binding);
            }
        }

        private static MechanicVisualBinding FindBinding(State state, int type, int variant)
        {
            return FindBinding(state.palette, type, variant);
        }

        private static MechanicVisualBinding FindBinding(List<MechanicVisualBinding> palette, int type, int variant)
        {
            foreach (MechanicVisualBinding binding in palette)
            {
                if (binding != null && binding.type == type && binding.variant == variant)
                {
                    return binding;
                }
            }
            return null;
        }

        private static List<string> GetUnknownRootFields(MechanicLevelDocument document)
        {
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "version", "target", "board", "stepCount", "curtains", "blockQueue", "rounds"
            };
            var result = new List<string>();
            foreach (string name in document.GetRootPropertyNames())
            {
                if (!known.Contains(name))
                {
                    result.Add(name);
                }
            }
            return result;
        }
    }
}

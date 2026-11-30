using System;
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Systems;
using MechanicPuzzle.Shared;
using MechanicPuzzle.Preview;

namespace BlockPuzzle.Editor
{
    /// <summary>
    /// 关卡配置可视化编辑器
    /// 支持笔刷绘制棋盘初始布局
    /// </summary>
    [CustomEditor(typeof(LevelConfig))]
    public class LevelConfigEditor : UnityEditor.Editor
    {
        private const float CellSize = 25f;
        private const float Spacing = 2f;

        private LevelConfig levelConfig;
        private GridConfig[] availableGridConfigs;
        private BlockTypeData[] availableBlockTypes;
        // Special queue entries are not part of the ordinary colour palette.
        // ChallengeLevel supports the client queue's concrete target blocks
        // and the six Gem variants from MechanicVisualRegistry (2_1..2_6).
        // Other board-only mechanisms remain in the special-element board
        // editor and are deliberately not exposed here.
        private BlockTypeData[] availableSpecialBlockTypes;
        private Dictionary<string, BlockTypeData> blockTypeLookup = new Dictionary<string, BlockTypeData>();
        private Dictionary<string, BlockTypeData> specialBlockTypeLookup = new Dictionary<string, BlockTypeData>();
        
        private int selectedGridEntryIndex = -1;
        private bool showGridList = true;
        private bool showShapePool = true;
        private Vector2 gridListScrollPos;
        private Vector2 shapePoolScrollPos;
        
        // 响应式布局预览
        private ScreenOrientationType previewOrientation = ScreenOrientationType.Landscape;
        private bool showOrientationLayouts = true;

        // 笔刷绘制状态
        private bool isPainting = false;
        private bool isErasing = false;
        private HashSet<Vector2Int> paintedThisStroke = new HashSet<Vector2Int>();
        
        // 笔刷大小
        private int brushSize = 1;
        
        // 当前选择的方块类型
        private BlockTypeData selectedBlockType;
        
        // 绘制模式
        private enum BrushMode
        {
            PlaceBlock,      // 放置方块（固定颜色）
            PlaceRandom,     // 放置方块（随机颜色）
            EraseBlock,      // 擦除方块
            SetUnavailable,  // 设置不可用
            SetAvailable,    // 设置可用
            SetGroup         // 设置分组
        }
        private BrushMode currentBrushMode = BrushMode.PlaceBlock;
        
        // 当前选择的分组ID
        private int selectedGroupId = 1;
        
        // 随机颜色池选择
        private HashSet<string> selectedRandomColors = new HashSet<string>();

        private void OnEnable()
        {
            levelConfig = (LevelConfig)target;
            LoadAvailableConfigs();
            
            // 验证选中的棋盘索引
            if (levelConfig.GridConfigs == null || levelConfig.GridConfigs.Length == 0)
            {
                selectedGridEntryIndex = -1;
            }
            else if (selectedGridEntryIndex >= levelConfig.GridConfigs.Length)
            {
                selectedGridEntryIndex = levelConfig.GridConfigs.Length - 1;
            }
        }

        private void LoadAvailableConfigs()
        {
            // Load GridConfigs
            string[] gridGuids = AssetDatabase.FindAssets("t:GridConfig");
            List<GridConfig> grids = new List<GridConfig>();
            foreach (string guid in gridGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GridConfig config = AssetDatabase.LoadAssetAtPath<GridConfig>(path);
                if (config != null) grids.Add(config);
            }
            availableGridConfigs = grids.ToArray();

            // 只从选中的 BlockTypeCollection 加载普通方块。特殊队列候选项
            // 单独加载，避免把宝石/机制视觉污染到普通颜色池。
            List<BlockTypeData> blocks = new List<BlockTypeData>();
            
            if (levelConfig.BlockTypeCollection != null)
            {
                var types = levelConfig.BlockTypeCollection.GetAllTypes();
                if (types != null)
                    blocks.AddRange(types);
            }
            
            availableBlockTypes = blocks.ToArray();
            
            blockTypeLookup.Clear();
            foreach (var data in availableBlockTypes)
            {
                if (data != null && !string.IsNullOrEmpty(data.TypeId))
                    blockTypeLookup[data.TypeId] = data;
            }

            LoadAvailableSpecialBlockTypes();

            if (availableBlockTypes.Length > 0 && selectedBlockType == null)
                selectedBlockType = availableBlockTypes[0];
        }

        private void LoadAvailableSpecialBlockTypes()
        {
            var special = new List<BlockTypeData>();
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void Add(BlockTypeData data)
            {
                if (data == null || string.IsNullOrEmpty(data.TypeId) || !ids.Add(data.TypeId))
                    return;
                // A queue cell needs a concrete visual from the block collection.
                if (data.Sprite == null && data.BackgroundSprite == null)
                    return;
                special.Add(data);
            }

            // The client TargetLevel uses TargetBlock_red/green in
            // ShapeVariant.SpecialBlocks. Preserve those entries, and add all
            // six Gem variants from the same visual registry used by the
            // special-element editor. Ordinary palette colours remain
            // selectable through BlockTypeId or RandomColorPool.
            if (levelConfig?.BlockTypeCollection != null)
            {
                foreach (var data in levelConfig.BlockTypeCollection.GetAllTypes())
                {
                    if (IsClientQueueSpecialType(data?.TypeId))
                        Add(data);
                }
            }

            var targetCollection = AssetDatabase.LoadAssetAtPath<BlockTypeCollection>(
                "Assets/Resources/Config/Block/TargetBlockTypeCollection.asset");
            if (targetCollection != null)
            {
                foreach (var data in targetCollection.GetAllTypes())
                {
                    if (data != null && (data.TypeId?.StartsWith("TargetBlock_", StringComparison.OrdinalIgnoreCase) ?? false))
                        Add(data);
                }
            }

            AddGemQueueTypes(special, ids);
            AddBlockGroupQueueType(special, ids);

            // Preserve already-authored client-compatible IDs so changing the
            // collection does not make a valid TargetBlock_* entry disappear.
            if (levelConfig?.ShapeVariants != null)
            {
                foreach (var variant in levelConfig.ShapeVariants)
                {
                    if (variant?.SpecialBlocks == null) continue;
                    foreach (var config in variant.SpecialBlocks)
                    {
                        if (config == null || string.IsNullOrEmpty(config.BlockTypeId) || ids.Contains(config.BlockTypeId))
                            continue;
                        if (TryResolveSpecialBlockType(config.BlockTypeId, out var authoredType))
                            Add(authoredType);
                    }
                }
            }

            availableSpecialBlockTypes = special.ToArray();
            specialBlockTypeLookup.Clear();
            foreach (var data in availableSpecialBlockTypes)
            {
                if (data != null && !string.IsNullOrEmpty(data.TypeId))
                    specialBlockTypeLookup[data.TypeId] = data;
            }
        }

        private bool TryResolveSpecialBlockType(string typeId, out BlockTypeData data)
        {
            data = null;
            if (!IsClientQueueSpecialType(typeId)) return false;

            if (levelConfig?.BlockTypeCollection != null)
            {
                data = levelConfig.BlockTypeCollection.GetType(typeId);
                if (data != null) return true;
            }

            var targetCollection = AssetDatabase.LoadAssetAtPath<BlockTypeCollection>(
                "Assets/Resources/Config/Block/TargetBlockTypeCollection.asset");
            data = targetCollection?.GetType(typeId);
            if (data != null) return true;

            if (TryParseGemQueueType(typeId, out int gemVariant))
            {
                MechanicVisualRegistry registry = AssetDatabase.LoadAssetAtPath<MechanicVisualRegistry>(
                    "Assets/Resources/Config/Mechanic/MechanicVisualRegistry.asset");
                if (registry != null)
                {
                    var gem = MechanicVisualResolver.CreateBlockTypeData(
                        registry,
                        levelConfig,
                        MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Gem, gemVariant),
                        typeId);
                    if (gem != null)
                    {
                        gem.TypeId = typeId;
                        data = gem;
                        return true;
                    }
                }
            }

            if (typeId == $"{MechanicBlockTypes.BlockGroup}_1")
            {
                var registry = AssetDatabase.LoadAssetAtPath<MechanicVisualRegistry>(
                    "Assets/Resources/Config/Mechanic/MechanicVisualRegistry.asset");
                data = MechanicVisualResolver.CreateBlockTypeData(
                    registry, levelConfig,
                    MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.BlockGroup, 1), typeId);
            }

            return data != null;
        }

        private static bool IsClientQueueSpecialType(string typeId)
        {
            return !string.IsNullOrEmpty(typeId)
                && (typeId.StartsWith("TargetBlock_", StringComparison.OrdinalIgnoreCase)
                    || TryParseGemQueueType(typeId, out _)
                    || typeId == $"{MechanicBlockTypes.BlockGroup}_1");
        }

        private static bool TryParseGemQueueType(string typeId, out int variant)
        {
            variant = 0;
            if (string.IsNullOrEmpty(typeId)) return false;

            string[] parts = typeId.Split('_');
            return parts.Length == 2
                && int.TryParse(parts[0], out int type)
                && type == MechanicBlockTypes.Gem
                && int.TryParse(parts[1], out variant)
                && variant >= 1
                && variant <= 6;
        }

        private void AddGemQueueTypes(List<BlockTypeData> special, HashSet<string> ids)
        {
            MechanicVisualRegistry registry = AssetDatabase.LoadAssetAtPath<MechanicVisualRegistry>(
                "Assets/Resources/Config/Mechanic/MechanicVisualRegistry.asset");
            if (registry == null) return;

            for (int variant = 1; variant <= 6; variant++)
            {
                string typeId = $"{MechanicBlockTypes.Gem}_{variant}";
                var gem = MechanicVisualResolver.CreateBlockTypeData(
                    registry,
                    levelConfig,
                    MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Gem, variant),
                    typeId);
                if (gem == null) continue;
                gem.TypeId = typeId;
                if (!ids.Add(typeId)) continue;
                special.Add(gem);
            }
        }

        private void AddBlockGroupQueueType(List<BlockTypeData> special, HashSet<string> ids)
        {
            string typeId = $"{MechanicBlockTypes.BlockGroup}_1";
            if (ids.Contains(typeId) || !TryResolveSpecialBlockType(typeId, out var data)) return;
            if (data.Sprite == null && data.BackgroundSprite == null) return;
            ids.Add(typeId);
            special.Add(data);
        }

        private static string GetClientQueueSpecialDisplayName(BlockTypeData data)
        {
            if (data == null || string.IsNullOrEmpty(data.TypeId))
                return "未配置";

            string suffix = data.TypeId.StartsWith("TargetBlock_", StringComparison.OrdinalIgnoreCase)
                ? data.TypeId.Substring("TargetBlock_".Length)
                : data.TypeId;
            switch (suffix.ToLowerInvariant())
            {
                case "red": return "目标块·红色";
                case "green": return "目标块·绿色";
                case "blue": return "目标块·蓝色";
                case "yellow": return "目标块·黄色";
                case "purple": return "目标块·紫色";
                case "pink": return "目标块·粉色";
                case "orange": return "目标块·橙色";
                default: return "目标块·" + suffix;
            }
        }

        private static string GetGemQueueDisplayName(string typeId)
        {
            if (!TryParseGemQueueType(typeId, out int variant))
                return typeId;

            // Gem variants follow the actual MechanicVisualRegistry bindings,
            // not the Normal block palette order.  The registry maps 2_1..2_6
            // to hong/huang/lan/lv/zi/cheng respectively.
            string[] colorNames = { "红", "黄", "蓝", "绿", "紫", "橙" };
            return colorNames[variant - 1] + "宝石";
        }

        private GUIContent[] BuildClientQueueSpecialLabels(
            BlockTypeData[] options,
            string currentId,
            out int currentIndex)
        {
            var labels = new List<GUIContent>();
            currentIndex = -1;
            if (options == null)
                return labels.ToArray();

            bool enforceClientQueueProtocol = IsLegacySpecialLevel();
            if (enforceClientQueueProtocol && !string.IsNullOrEmpty(currentId)
                && Array.FindIndex(options, item =>
                    item != null && string.Equals(item.TypeId, currentId, StringComparison.OrdinalIgnoreCase)) < 0)
            {
                labels.Add(new GUIContent("无效旧配置·" + currentId,
                    "该 ID 不是客户端出块 SpecialBlocks 协议，机制元素请放在棋盘元素编辑器中。"));
                currentIndex = 0;
            }

            foreach (var option in options)
            {
                if (option == null) continue;
                int index = labels.Count;
                labels.Add(new GUIContent(
                    enforceClientQueueProtocol
                        ? (option.TypeId == $"{MechanicBlockTypes.BlockGroup}_1"
                            ? "BlockGroup（多色方块组）"
                            : TryParseGemQueueType(option.TypeId, out _)
                            ? GetGemQueueDisplayName(option.TypeId)
                            : GetClientQueueSpecialDisplayName(option))
                        : option.TypeId,
                    option.Sprite != null ? option.Sprite.texture : null,
                    option.TypeId));
                if (string.Equals(option.TypeId, currentId, StringComparison.OrdinalIgnoreCase))
                    currentIndex = index;
            }

            if (currentIndex < 0 && labels.Count > 0)
                currentIndex = 0;
            return labels.ToArray();
        }
        
        private BlockTypeData GetBlockTypeByTypeId(string typeId)
        {
            if (string.IsNullOrEmpty(typeId)) return null;
            blockTypeLookup.TryGetValue(typeId, out var data);
            return data;
        }

        private BlockTypeData GetSpecialBlockTypeByTypeId(string typeId)
        {
            if (string.IsNullOrEmpty(typeId)) return null;
            specialBlockTypeLookup.TryGetValue(typeId, out var data);
            return data ?? GetBlockTypeByTypeId(typeId);
        }

        private string GetSpecialBlockDisplayName(string typeId)
        {
            var data = GetSpecialBlockTypeByTypeId(typeId);
            if (TryParseGemQueueType(typeId, out _))
                return GetGemQueueDisplayName(typeId);
            if (typeId == $"{MechanicBlockTypes.BlockGroup}_1")
                return "BlockGroup（多色方块组）";
            return data != null && !IsLegacySpecialLevel()
                ? data.TypeId
                : data != null && IsClientQueueSpecialType(typeId)
                    ? GetClientQueueSpecialDisplayName(data)
                : "不支持的旧配置·" + (string.IsNullOrEmpty(typeId) ? "未配置" : typeId);
        }

        private BlockTypeData[] GetSpecialBlockOptions()
        {
            return IsLegacySpecialLevel()
                ? (availableSpecialBlockTypes ?? new BlockTypeData[0])
                : (availableBlockTypes ?? new BlockTypeData[0]);
        }

        private int GetSpecialOptionOffset(string currentId)
        {
            return IsLegacySpecialLevel()
                && !string.IsNullOrEmpty(currentId)
                && !IsClientQueueSpecialType(currentId)
                ? 1
                : 0;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            DrawBasicProperties();
            EditorGUILayout.Space(10);
            if (IsLegacySpecialLevel())
            {
                DrawSpecialGoalSourceNotice();
            }
            else
            {
                DrawCollectionGoalsSection();
            }
            EditorGUILayout.Space(10);
            DrawGridConfigList();
            EditorGUILayout.Space(10);
            DrawBoardEditor();
            if (IsMainBoardSelected())
            {
                EditorGUILayout.Space(10);
                DrawSpecialMechanicsToggle();
                if (levelConfig.EnableSpecialMechanics)
                {
                    SpecialMechanicInspector.Draw(levelConfig);
                }
            }
            EditorGUILayout.Space(10);
            DrawShapePoolEditor();

            serializedObject.ApplyModifiedProperties();
        }


        #region Basic Properties

        private void DrawBasicProperties()
        {
            EditorGUILayout.LabelField("基本属性", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            string newLevelId = EditorGUILayout.TextField("关卡ID", levelConfig.LevelId);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Level ID");
                levelConfig.LevelId = newLevelId;
                EditorUtility.SetDirty(levelConfig);
            }

            EditorGUI.BeginChangeCheck();
            string newLevelName = EditorGUILayout.TextField("关卡名称", levelConfig.LevelName);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Level Name");
                levelConfig.LevelName = newLevelName;
                EditorUtility.SetDirty(levelConfig);
            }
            
            // BlockTypeCollection 引用
            EditorGUILayout.Space(5);
            EditorGUI.BeginChangeCheck();
            var newCollection = (BlockTypeCollection)EditorGUILayout.ObjectField(
                "方块类型集合", 
                levelConfig.BlockTypeCollection, 
                typeof(BlockTypeCollection), 
                false
            );
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Block Type Collection");
                levelConfig.BlockTypeCollection = newCollection;
                EditorUtility.SetDirty(levelConfig);
                LoadAvailableConfigs();  // 重新加载方块类型
            }
            
            // ThemeConfig 引用
            EditorGUI.BeginChangeCheck();
            var newThemeConfig = (ThemeConfig)EditorGUILayout.ObjectField(
                "主题配置", 
                levelConfig.ThemeConfig, 
                typeof(ThemeConfig), 
                false
            );
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Theme Config");
                levelConfig.ThemeConfig = newThemeConfig;
                EditorUtility.SetDirty(levelConfig);
            }
            
            // ShapeLibrary 引用
            EditorGUI.BeginChangeCheck();
            var newLibrary = (ShapeLibrary)EditorGUILayout.ObjectField(
                "形状模板库", 
                levelConfig.ShapeLibrary, 
                typeof(ShapeLibrary), 
                false
            );
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Shape Library");
                levelConfig.ShapeLibrary = newLibrary;
                EditorUtility.SetDirty(levelConfig);
            }
            
            // 布局切换选项
            EditorGUILayout.Space(5);
            EditorGUI.BeginChangeCheck();
            bool newEnableProgression = EditorGUILayout.Toggle("启用布局切换", levelConfig.EnableLayoutProgression);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Toggle Layout Progression");
                levelConfig.EnableLayoutProgression = newEnableProgression;
                EditorUtility.SetDirty(levelConfig);
            }
            if (levelConfig.EnableLayoutProgression)
            {
                EditorGUILayout.HelpBox("全消后将按顺序切换到下一个棋盘布局", MessageType.Info);
            }
            
            // 形状获取模式
            EditorGUI.BeginChangeCheck();
            var newFetchMode = (ShapeFetchMode)EditorGUILayout.EnumPopup("形状获取模式", levelConfig.ShapeFetchMode);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Shape Fetch Mode");
                levelConfig.ShapeFetchMode = newFetchMode;
                EditorUtility.SetDirty(levelConfig);
            }
            
            if (levelConfig.ShapeFetchMode == ShapeFetchMode.Stream)
            {
                EditorGUILayout.HelpBox("流式：放一个取一个，指定轮次不足时从随机池补充", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox("批次：每次取固定数量（=自动填充Grid数），当前批次全部放置后再取下一批", MessageType.Info);
                
                // 批次模式下的补充选项
                EditorGUI.BeginChangeCheck();
                bool newFillFromPool = EditorGUILayout.Toggle("批次不足时从随机池补充", levelConfig.FillBatchFromRandomPool);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(levelConfig, "Toggle Fill Batch From Random Pool");
                    levelConfig.FillBatchFromRandomPool = newFillFromPool;
                    EditorUtility.SetDirty(levelConfig);
                }
            }
            
            // 游戏失败检测选项
            EditorGUILayout.Space(5);
            EditorGUI.BeginChangeCheck();
            bool newEnableGameOverCheck = EditorGUILayout.Toggle("启用游戏失败检测", levelConfig.EnableGameOverCheck);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Toggle Game Over Check");
                levelConfig.EnableGameOverCheck = newEnableGameOverCheck;
                EditorUtility.SetDirty(levelConfig);
            }
            if (!levelConfig.EnableGameOverCheck)
            {
                EditorGUILayout.HelpBox("已禁用游戏失败检测，适用于多Grid交互等特殊玩法", MessageType.Info);
            }

            // 步数限制选项
            EditorGUILayout.Space(5);
            EditorGUI.BeginChangeCheck();
            bool newEnableStepLimit = EditorGUILayout.Toggle("启用步数限制玩法", levelConfig.EnableStepLimit);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Toggle Step Limit");
                levelConfig.EnableStepLimit = newEnableStepLimit;
                EditorUtility.SetDirty(levelConfig);
            }

            if (levelConfig.EnableStepLimit)
            {
                EditorGUI.BeginChangeCheck();
                int newStepLimit = EditorGUILayout.IntField("关卡总步数（Moves）", levelConfig.StepLimit);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(levelConfig, "Change Step Limit");
                    levelConfig.StepLimit = Mathf.Max(1, newStepLimit);
                    EditorUtility.SetDirty(levelConfig);
                }
            }

            EditorGUI.BeginChangeCheck();
            bool newEnableEarlyEnd = EditorGUILayout.Toggle(
                "启用试玩提前跳尾卡",
                levelConfig.EnableEarlyEndStepLimit);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Toggle Challenge Early End");
                levelConfig.EnableEarlyEndStepLimit = newEnableEarlyEnd;
                EditorUtility.SetDirty(levelConfig);
            }

            if (levelConfig.EnableEarlyEndStepLimit)
            {
                EditorGUI.BeginChangeCheck();
                int newEarlyEndStep = EditorGUILayout.IntField(
                    "提前跳尾卡步数",
                    levelConfig.EarlyEndStepLimit);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(levelConfig, "Change Challenge Early End Step");
                    levelConfig.EarlyEndStepLimit = Mathf.Max(1, newEarlyEndStep);
                    EditorUtility.SetDirty(levelConfig);
                }
            }
            
            // 警告提示
            if (levelConfig.BlockTypeCollection == null)
            {
                EditorGUILayout.HelpBox("⚠️ 未设置方块类型集合！运行时将无法正确显示方块颜色和贴图。", MessageType.Warning);
            }
        }

        #endregion

        #region Collection Goals

        private bool IsLegacySpecialLevel()
        {
            return levelConfig != null && levelConfig.EnableSpecialMechanics;
        }

        private bool IsMainBoardSelected()
        {
            return levelConfig != null && levelConfig.GridConfigs != null
                && selectedGridEntryIndex >= 0
                && selectedGridEntryIndex < levelConfig.GridConfigs.Length
                && levelConfig.GridConfigs[selectedGridEntryIndex].Config != null
                && levelConfig.GridConfigs[selectedGridEntryIndex].Config.AllowPlaceShape;
        }

        private void DrawSpecialMechanicsToggle()
        {
            EditorGUI.BeginChangeCheck();
            bool enabled = EditorGUILayout.ToggleLeft("特殊元素关卡", levelConfig.EnableSpecialMechanics);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Toggle Special Mechanics");
                levelConfig.EnableSpecialMechanics = enabled;
                EditorUtility.SetDirty(levelConfig);
            }
        }

        private void DrawSpecialGoalSourceNotice()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("🎯 通关目标", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "特殊关卡只使用“ChallengeLevel 特殊关卡编辑器 → 通关目标”中的 target.values。\n" +
                "普通关卡的 CollectionGoals 已停用，避免两套目标重复计数或显示不一致。",
                MessageType.Info);
            EditorGUILayout.EndVertical();
        }

        private bool showCollectionGoals = true;
        private Vector2 collectionGoalsScrollPos;

        private void DrawCollectionGoalsSection()
        {
            EditorGUILayout.BeginHorizontal();
            showCollectionGoals = EditorGUILayout.Foldout(showCollectionGoals, "🎯 收集目标", true, EditorStyles.foldoutHeader);
            int goalCount = levelConfig.CollectionGoals?.Length ?? 0;
            string summary = goalCount > 0 ? $"({goalCount}个目标)" : "(无通关条件)";
            EditorGUILayout.LabelField(summary, EditorStyles.miniLabel, GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();

            if (!showCollectionGoals) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            // 说明
            EditorGUILayout.HelpBox(
                "收集目标：定义玩家需要收集的方块类型和数量。\n" +
                "• 全部目标完成即通关\n" +
                "• 为空则无通关条件（无尽模式）",
                MessageType.Info);

            // 检查是否有 BlockTypeCollection
            if (levelConfig.BlockTypeCollection == null)
            {
                EditorGUILayout.HelpBox("⚠️ 请先设置方块类型集合（BlockTypeCollection）才能配置收集目标", MessageType.Warning);
                EditorGUILayout.EndVertical();
                return;
            }

            // 显示收集目标列表
            if (levelConfig.CollectionGoals != null && levelConfig.CollectionGoals.Length > 0)
            {
                collectionGoalsScrollPos = EditorGUILayout.BeginScrollView(collectionGoalsScrollPos, GUILayout.MaxHeight(150));
                for (int i = 0; i < levelConfig.CollectionGoals.Length; i++)
                {
                    DrawCollectionGoalEntry(i);
                }
                EditorGUILayout.EndScrollView();
            }
            else
            {
                EditorGUILayout.LabelField("暂无收集目标（无尽模式）", EditorStyles.centeredGreyMiniLabel);
            }

            EditorGUILayout.Space(5);

            // 操作按钮
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ 添加收集目标"))
            {
                AddCollectionGoal();
            }
            if (levelConfig.CollectionGoals != null && levelConfig.CollectionGoals.Length > 0)
            {
                if (GUILayout.Button("清空所有目标"))
                {
                    if (EditorUtility.DisplayDialog("确认", "确定要清空所有收集目标吗？\n这将使关卡变为无尽模式。", "确定", "取消"))
                    {
                        Undo.RecordObject(levelConfig, "Clear Collection Goals");
                        levelConfig.CollectionGoals = null;
                        EditorUtility.SetDirty(levelConfig);
                    }
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawCollectionGoalEntry(int index)
        {
            var goal = levelConfig.CollectionGoals[index];
            if (goal == null) return;

            EditorGUILayout.BeginHorizontal();

            // 序号
            EditorGUILayout.LabelField($"#{index + 1}", EditorStyles.miniLabel, GUILayout.Width(25));

            // 方块类型下拉选择
            var allTypes = levelConfig.BlockTypeCollection.GetAllTypes();
            if (allTypes != null && allTypes.Length > 0)
            {
                string[] typeIds = new string[allTypes.Length];
                int currentIndex = 0;
                for (int i = 0; i < allTypes.Length; i++)
                {
                    typeIds[i] = allTypes[i].TypeId;
                    if (typeIds[i] == goal.BlockTypeId)
                        currentIndex = i;
                }

                EditorGUI.BeginChangeCheck();
                int newIndex = EditorGUILayout.Popup(currentIndex, typeIds, GUILayout.Width(80));
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(levelConfig, "Change Collection Goal Block Type");
                    goal.BlockTypeId = typeIds[newIndex];
                    EditorUtility.SetDirty(levelConfig);
                }

                // 显示颜色预览
                var blockType = allTypes[newIndex];
                if (blockType != null)
                {
                    Rect colorRect = GUILayoutUtility.GetRect(20, 18, GUILayout.Width(20));
                    EditorGUI.DrawRect(colorRect, blockType.Color);
                }
            }
            else
            {
                EditorGUILayout.LabelField("无可用方块类型", EditorStyles.miniLabel, GUILayout.Width(100));
            }

            // 需要收集的数量
            EditorGUILayout.LabelField("数量:", GUILayout.Width(35));
            EditorGUI.BeginChangeCheck();
            int newCount = EditorGUILayout.IntField(goal.RequiredCount, GUILayout.Width(50));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Collection Goal Count");
                goal.RequiredCount = Mathf.Max(1, newCount);
                EditorUtility.SetDirty(levelConfig);
            }

            // 自定义图标
            EditorGUILayout.LabelField("图标:", GUILayout.Width(35));
            EditorGUI.BeginChangeCheck();
            Sprite newIcon = (Sprite)EditorGUILayout.ObjectField(goal.CustomGoalIcon, typeof(Sprite), false, GUILayout.Width(60));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Collection Goal Custom Icon");
                goal.CustomGoalIcon = newIcon;
                EditorUtility.SetDirty(levelConfig);
            }

            // 删除按钮
            if (GUILayout.Button("X", GUILayout.Width(22)))
            {
                RemoveCollectionGoal(index);
                EditorGUILayout.EndHorizontal();
                return;
            }

            EditorGUILayout.EndHorizontal();
        }

        private void AddCollectionGoal()
        {
            Undo.RecordObject(levelConfig, "Add Collection Goal");
            var list = levelConfig.CollectionGoals != null
                ? new List<CollectionGoal>(levelConfig.CollectionGoals)
                : new List<CollectionGoal>();

            // 获取默认方块类型ID
            string defaultBlockTypeId = "";
            if (levelConfig.BlockTypeCollection != null)
            {
                var allTypes = levelConfig.BlockTypeCollection.GetAllTypes();
                if (allTypes != null && allTypes.Length > 0)
                    defaultBlockTypeId = allTypes[0].TypeId;
            }

            list.Add(new CollectionGoal
            {
                BlockTypeId = defaultBlockTypeId,
                RequiredCount = 5
            });

            levelConfig.CollectionGoals = list.ToArray();
            EditorUtility.SetDirty(levelConfig);
        }

        private void RemoveCollectionGoal(int index)
        {
            Undo.RecordObject(levelConfig, "Remove Collection Goal");
            var list = new List<CollectionGoal>(levelConfig.CollectionGoals);
            list.RemoveAt(index);
            levelConfig.CollectionGoals = list.Count > 0 ? list.ToArray() : null;
            EditorUtility.SetDirty(levelConfig);
        }

        #endregion

        #region Grid Config List

        private void DrawGridConfigList()
        {
            EditorGUILayout.BeginHorizontal();
            showGridList = EditorGUILayout.Foldout(showGridList, "棋盘布局", true, EditorStyles.foldoutHeader);
            int gridCount = levelConfig.GridConfigs != null ? levelConfig.GridConfigs.Length : 0;
            var slotIds = levelConfig.GetAllSlotIds();
            string summary = $"({gridCount}个, {slotIds.Count}个槽位)";
            EditorGUILayout.LabelField(summary, EditorStyles.miniLabel, GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();

            if (!showGridList) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            // 说明
            EditorGUILayout.HelpBox(
                "棋盘槽位机制：\n" +
                "• SlotId：标识棋盘位置（如 A, B, Main）\n" +
                "• LayoutIndex：同一槽位内的切换序号\n" +
                "• 每个槽位独立切换：该槽位全消后切换到下一个LayoutIndex", 
                MessageType.Info);

            if (levelConfig.GridConfigs == null || levelConfig.GridConfigs.Length == 0)
            {
                EditorGUILayout.HelpBox("暂无棋盘，点击下方按钮添加", MessageType.Info);
            }
            else
            {
                // 按槽位分组显示
                DrawGridListBySlot();
            }

            EditorGUILayout.Space(5);
            DrawGridListButtons();
            EditorGUILayout.EndVertical();
        }
        
        private void DrawGridListBySlot()
        {
            if (levelConfig.GridConfigs == null) return;
            
            // 收集所有槽位
            var slotIds = levelConfig.GetAllSlotIds();
            slotIds.Sort();
            
            gridListScrollPos = EditorGUILayout.BeginScrollView(gridListScrollPos, GUILayout.MaxHeight(300));
            
            foreach (string slotId in slotIds)
            {
                DrawGridSlotGroup(slotId);
            }
            
            EditorGUILayout.EndScrollView();
        }
        
        private void DrawGridSlotGroup(string slotId)
        {
            // 安全检查
            if (levelConfig.GridConfigs == null) return;
            
            // 收集该槽位的条目索引，按LayoutIndex排序
            List<(int index, int layoutIndex)> entries = new List<(int, int)>();
            for (int i = 0; i < levelConfig.GridConfigs.Length; i++)
            {
                if (levelConfig.GridConfigs[i].SlotId == slotId)
                    entries.Add((i, levelConfig.GridConfigs[i].LayoutIndex));
            }
            entries.Sort((a, b) => a.layoutIndex.CompareTo(b.layoutIndex));
            
            if (entries.Count == 0) return;
            
            // 槽位标题
            int maxLayout = levelConfig.GetMaxLayoutIndexForSlot(slotId);
            string groupTitle = $"📍 槽位 [{slotId}]";
            Color groupColor = GetSlotColor(slotId);
            
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            // 标题行
            Rect headerRect = EditorGUILayout.BeginHorizontal();
            EditorGUI.DrawRect(new Rect(headerRect.x, headerRect.y, headerRect.width, 22), groupColor);
            
            EditorGUILayout.LabelField(groupTitle, EditorStyles.boldLabel, GUILayout.Height(20));
            EditorGUILayout.LabelField($"({entries.Count}个布局)", EditorStyles.miniLabel, GUILayout.Width(60));
            
            // 添加到此槽位按钮
            if (GUILayout.Button("+", GUILayout.Width(25), GUILayout.Height(18)))
            {
                AddGridEntryToSlot(slotId, maxLayout + 1);
            }
            
            EditorGUILayout.EndHorizontal();
            
            // 绘制该槽位的条目
            foreach (var entry in entries)
            {
                DrawGridEntryItem(entry.index);
            }
            
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(3);
        }
        
        private Color GetSlotColor(string slotId)
        {
            // 根据槽位ID生成不同颜色
            int hash = slotId.GetHashCode();
            float hue = Mathf.Abs(hash % 360) / 360f;
            return Color.HSVToRGB(hue, 0.3f, 0.5f) * new Color(1, 1, 1, 0.3f);
        }

        private void DrawGridEntryItem(int index)
        {
            // 安全检查
            if (levelConfig.GridConfigs == null || index < 0 || index >= levelConfig.GridConfigs.Length)
                return;
                
            GridConfigEntry entry = levelConfig.GridConfigs[index];
            bool isSelected = selectedGridEntryIndex == index;

            Color bgColor = isSelected ? new Color(0.3f, 0.5f, 0.8f, 0.3f) : Color.clear;
            Rect itemRect = EditorGUILayout.BeginHorizontal();
            EditorGUI.DrawRect(itemRect, bgColor);
            
            // 槽位ID
            EditorGUI.BeginChangeCheck();
            string newSlotId = EditorGUILayout.TextField(entry.SlotId, GUILayout.Width(40));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Slot ID");
                entry.SlotId = string.IsNullOrEmpty(newSlotId) ? "Main" : newSlotId;
                EditorUtility.SetDirty(levelConfig);
            }
            
            // 布局序号
            EditorGUI.BeginChangeCheck();
            int newLayoutIndex = EditorGUILayout.IntField(entry.LayoutIndex, GUILayout.Width(25));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Layout Index");
                entry.LayoutIndex = Mathf.Max(0, newLayoutIndex);
                EditorUtility.SetDirty(levelConfig);
            }
            
            // 布局序号说明
            string layoutLabel = entry.LayoutIndex == 0 ? "初始" : $"第{entry.LayoutIndex}次";
            EditorGUILayout.LabelField(layoutLabel, EditorStyles.miniLabel, GUILayout.Width(35));

            // 选择按钮
            if (GUILayout.Button(isSelected ? "▼" : "▶", GUILayout.Width(22)))
            {
                selectedGridEntryIndex = isSelected ? -1 : index;
                Repaint();
            }

            // 棋盘名称
            EditorGUI.BeginChangeCheck();
            string newName = EditorGUILayout.TextField(entry.GridName, GUILayout.Width(55));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Grid Name");
                entry.GridName = newName;
                EditorUtility.SetDirty(levelConfig);
            }

            // GridConfig 引用
            EditorGUI.BeginChangeCheck();
            GridConfig newConfig = (GridConfig)EditorGUILayout.ObjectField(entry.Config, typeof(GridConfig), false, GUILayout.MinWidth(50));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Grid Config");
                entry.Config = newConfig;
                entry.InitialBlocks = null;
                entry.CellStates = null;
                EditorUtility.SetDirty(levelConfig);
                Repaint();
            }

            // 尺寸信息
            if (entry.Config != null)
            {
                EditorGUILayout.LabelField($"{entry.Config.Width}x{entry.Config.Height}", EditorStyles.miniLabel, GUILayout.Width(35));
            }

            // 删除按钮
            if (GUILayout.Button("X", GUILayout.Width(22)))
            {
                RemoveGridEntry(index);
                EditorGUILayout.EndHorizontal();
                return;
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawGridListButtons()
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ 添加新槽位"))
            {
                // 生成新槽位ID
                var existingIds = levelConfig.GetAllSlotIds();
                string newSlotId = "A";
                int suffix = 1;
                while (existingIds.Contains(newSlotId))
                {
                    newSlotId = ((char)('A' + suffix)).ToString();
                    suffix++;
                    if (suffix > 25) newSlotId = $"Slot_{suffix}";
                }
                AddGridEntryToSlot(newSlotId, 0);
            }
            if (GUILayout.Button("刷新"))
            {
                LoadAvailableConfigs();
            }
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("清空全部"))
            {
                if (EditorUtility.DisplayDialog("确认", "确定要清空所有棋盘吗？", "确定", "取消"))
                {
                    Undo.RecordObject(levelConfig, "Clear All Grids");
                    levelConfig.GridConfigs = null;
                    selectedGridEntryIndex = -1;
                    EditorUtility.SetDirty(levelConfig);
                }
            }
            EditorGUILayout.EndHorizontal();
        }
        
        private void AddGridEntryToSlot(string slotId, int layoutIndex)
        {
            Undo.RecordObject(levelConfig, "Add Grid Entry");
            List<GridConfigEntry> entries = levelConfig.GridConfigs != null
                ? new List<GridConfigEntry>(levelConfig.GridConfigs)
                : new List<GridConfigEntry>();

            entries.Add(new GridConfigEntry
            {
                SlotId = slotId,
                LayoutIndex = layoutIndex,
                GridName = $"{slotId}_{layoutIndex}",
                ScreenPosition = Vector2.zero
            });

            levelConfig.GridConfigs = entries.ToArray();
            selectedGridEntryIndex = entries.Count - 1;
            EditorUtility.SetDirty(levelConfig);
        }

        private void RemoveGridEntry(int index)
        {
            Undo.RecordObject(levelConfig, "Remove Grid Entry");
            List<GridConfigEntry> entries = new List<GridConfigEntry>(levelConfig.GridConfigs);
            entries.RemoveAt(index);
            levelConfig.GridConfigs = entries.Count > 0 ? entries.ToArray() : null;

            if (selectedGridEntryIndex >= entries.Count)
                selectedGridEntryIndex = entries.Count - 1;

            EditorUtility.SetDirty(levelConfig);
        }

        #endregion


        #region Board Editor (Brush Painting)

        private void DrawBoardEditor()
        {
            if (selectedGridEntryIndex < 0 || levelConfig.GridConfigs == null ||
                selectedGridEntryIndex >= levelConfig.GridConfigs.Length)
            {
                EditorGUILayout.HelpBox("选择一个棋盘以编辑其初始布局", MessageType.Info);
                return;
            }

            GridConfigEntry entry = levelConfig.GridConfigs[selectedGridEntryIndex];

            if (entry.Config == null)
            {
                EditorGUILayout.HelpBox("请先为此棋盘选择 GridConfig", MessageType.Warning);
                return;
            }

            EditorGUILayout.LabelField($"棋盘编辑器: {entry.GridName}", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            // 位置设置
            DrawPositionSettings(entry);
            EditorGUILayout.Space(5);

            // 笔刷工具栏
            DrawBrushToolbar();
            EditorGUILayout.Space(5);

            // 方块类型选择
            DrawBlockTypeSelector();
            EditorGUILayout.Space(5);

            // 棋盘绘制区域
            DrawBoardGrid(entry);
            EditorGUILayout.Space(5);

            // 操作按钮
            DrawBoardActions(entry);

            EditorGUILayout.EndVertical();
        }

        private void DrawPositionSettings(GridConfigEntry entry)
        {
            EditorGUILayout.LabelField("位置设置", EditorStyles.miniBoldLabel);
            
            // 响应式布局预览切换按钮
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("布局预览:", GUILayout.Width(60));
            
            GUI.backgroundColor = previewOrientation == ScreenOrientationType.Landscape ? new Color(0.3f, 0.7f, 1f) : Color.white;
            if (GUILayout.Button("📱 横屏", GUILayout.Height(22)))
            {
                previewOrientation = ScreenOrientationType.Landscape;
            }
            
            GUI.backgroundColor = previewOrientation == ScreenOrientationType.Portrait ? new Color(0.3f, 0.7f, 1f) : Color.white;
            if (GUILayout.Button("📱 竖屏", GUILayout.Height(22)))
            {
                previewOrientation = ScreenOrientationType.Portrait;
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();
            
            // 显示当前预览方向的位置
            var layoutData = entry.GetLayoutForOrientation(previewOrientation);
            bool hasOrientationLayout = entry.HasLayoutForOrientation(previewOrientation);
            
            string positionLabel = hasOrientationLayout 
                ? $"屏幕位置 ({previewOrientation})" 
                : $"屏幕位置 (默认)";
            
            EditorGUI.BeginChangeCheck();
            Vector2 newPos = EditorGUILayout.Vector2Field(positionLabel, 
                hasOrientationLayout ? layoutData.ScreenPosition : entry.ScreenPosition);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Position");
                if (hasOrientationLayout)
                {
                    // 更新对应方向的布局数据
                    UpdateOrientationLayoutPosition(entry, previewOrientation, newPos);
                }
                else
                {
                    // 更新默认位置
                    entry.ScreenPosition = newPos;
                }
                EditorUtility.SetDirty(levelConfig);
            }
            
            // 如果没有配置当前方向的布局，显示提示
            if (!hasOrientationLayout)
            {
                EditorGUILayout.HelpBox($"当前使用默认位置。点击下方按钮为 {previewOrientation} 方向添加专用布局。", MessageType.Info);
            }
            
            // 背景图设置
            EditorGUILayout.Space(3);
            EditorGUILayout.LabelField("背景设置", EditorStyles.miniBoldLabel);
            EditorGUI.BeginChangeCheck();
            Sprite newBgSprite = (Sprite)EditorGUILayout.ObjectField(
                "背景图", 
                entry.BackgroundSprite, 
                typeof(Sprite), 
                false
            );
            
            Vector2 newBgScale = EditorGUILayout.Vector2Field(
                new GUIContent("背景图缩放", "棋盘背景图片独立缩放（不影响棋盘本身大小，仅改变背景图）"), 
                entry.BoardImageScale
            );
            
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Background Settings");
                entry.BackgroundSprite = newBgSprite;
                entry.BoardImageScale = newBgScale;
                EditorUtility.SetDirty(levelConfig);
            }
            
            // 响应式布局编辑区域
            EditorGUILayout.Space(5);
            DrawOrientationLayoutsEditor(entry);
        }
        
        /// <summary>
        /// 更新指定方向的布局位置
        /// </summary>
        private void UpdateOrientationLayoutPosition(GridConfigEntry entry, ScreenOrientationType orientation, Vector2 newPosition)
        {
            if (entry.OrientationLayouts == null) return;
            
            for (int i = 0; i < entry.OrientationLayouts.Length; i++)
            {
                if (entry.OrientationLayouts[i] != null && entry.OrientationLayouts[i].Orientation == orientation)
                {
                    entry.OrientationLayouts[i].ScreenPosition = newPosition;
                    return;
                }
            }
        }
        
        /// <summary>
        /// 绘制响应式布局编辑区域
        /// </summary>
        private void DrawOrientationLayoutsEditor(GridConfigEntry entry)
        {
            EditorGUILayout.BeginHorizontal();
            showOrientationLayouts = EditorGUILayout.Foldout(showOrientationLayouts, "📐 响应式布局", true, EditorStyles.foldoutHeader);
            int layoutCount = entry.OrientationLayouts?.Length ?? 0;
            EditorGUILayout.LabelField($"({layoutCount}个)", EditorStyles.miniLabel, GUILayout.Width(40));
            EditorGUILayout.EndHorizontal();
            
            if (!showOrientationLayouts) return;
            
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            // 说明
            EditorGUILayout.HelpBox(
                "响应式布局：为不同屏幕方向配置独立的位置和缩放。\n" +
                "• 横屏(Landscape)：宽度 > 高度\n" +
                "• 竖屏(Portrait)：高度 >= 宽度\n" +
                "• 未配置时使用默认的 ScreenPosition", 
                MessageType.Info);
            
            // 显示已配置的布局
            if (entry.OrientationLayouts != null && entry.OrientationLayouts.Length > 0)
            {
                for (int i = 0; i < entry.OrientationLayouts.Length; i++)
                {
                    DrawOrientationLayoutEntry(entry, i);
                }
            }
            else
            {
                EditorGUILayout.LabelField("暂无响应式布局配置", EditorStyles.centeredGreyMiniLabel);
            }
            
            EditorGUILayout.Space(3);
            
            // 添加布局按钮
            EditorGUILayout.BeginHorizontal();
            
            bool hasLandscape = entry.HasLayoutForOrientation(ScreenOrientationType.Landscape);
            bool hasPortrait = entry.HasLayoutForOrientation(ScreenOrientationType.Portrait);
            
            EditorGUI.BeginDisabledGroup(hasLandscape);
            if (GUILayout.Button("+ 添加横屏布局"))
            {
                AddOrientationLayout(entry, ScreenOrientationType.Landscape);
            }
            EditorGUI.EndDisabledGroup();
            
            EditorGUI.BeginDisabledGroup(hasPortrait);
            if (GUILayout.Button("+ 添加竖屏布局"))
            {
                AddOrientationLayout(entry, ScreenOrientationType.Portrait);
            }
            EditorGUI.EndDisabledGroup();
            
            EditorGUILayout.EndHorizontal();
            
            // 快捷操作
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("📋 复制到另一方向"))
            {
                CopyLayoutToOtherOrientation(entry);
            }
            
            if (entry.OrientationLayouts != null && entry.OrientationLayouts.Length > 0)
            {
                if (GUILayout.Button("🗑️ 清空所有布局"))
                {
                    if (EditorUtility.DisplayDialog("确认", "确定要清空所有响应式布局配置吗？", "确定", "取消"))
                    {
                        Undo.RecordObject(levelConfig, "Clear Orientation Layouts");
                        entry.OrientationLayouts = null;
                        EditorUtility.SetDirty(levelConfig);
                    }
                }
            }
            
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.EndVertical();
        }
        
        /// <summary>
        /// 绘制单个方向布局条目
        /// </summary>
        private void DrawOrientationLayoutEntry(GridConfigEntry entry, int index)
        {
            var layout = entry.OrientationLayouts[index];
            if (layout == null) return;
            
            bool isCurrentPreview = layout.Orientation == previewOrientation;
            Color bgColor = isCurrentPreview ? new Color(0.3f, 0.5f, 0.8f, 0.3f) : Color.clear;
            
            Rect entryRect = EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUI.DrawRect(entryRect, bgColor);
            
            EditorGUILayout.BeginHorizontal();
            
            // 方向标识
            string orientationIcon = layout.Orientation == ScreenOrientationType.Landscape ? "📱↔" : "📱↕";
            string orientationName = layout.Orientation == ScreenOrientationType.Landscape ? "横屏" : "竖屏";
            EditorGUILayout.LabelField($"{orientationIcon} {orientationName}", EditorStyles.boldLabel, GUILayout.Width(70));
            
            // 预览按钮
            if (!isCurrentPreview)
            {
                if (GUILayout.Button("预览", GUILayout.Width(40)))
                {
                    previewOrientation = layout.Orientation;
                }
            }
            else
            {
                EditorGUILayout.LabelField("(当前)", EditorStyles.miniLabel, GUILayout.Width(40));
            }
            
            GUILayout.FlexibleSpace();
            
            // 删除按钮
            if (GUILayout.Button("X", GUILayout.Width(22)))
            {
                RemoveOrientationLayout(entry, index);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                return;
            }
            
            EditorGUILayout.EndHorizontal();
            
            // 位置
            EditorGUI.BeginChangeCheck();
            Vector2 newPos = EditorGUILayout.Vector2Field("位置", layout.ScreenPosition);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Layout Position");
                layout.ScreenPosition = newPos;
                EditorUtility.SetDirty(levelConfig);
            }
            
            // FitToArea
            EditorGUI.BeginChangeCheck();
            Vector2 newFitToArea = EditorGUILayout.Vector2Field("自适应区域", layout.FitToArea);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Layout FitToArea");
                layout.FitToArea = newFitToArea;
                EditorUtility.SetDirty(levelConfig);
            }
            
            // ScaleFactor
            EditorGUI.BeginChangeCheck();
            float newScale = EditorGUILayout.Slider("缩放因子", layout.ScaleFactor, 0.1f, 3.0f);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Layout Scale");
                layout.ScaleFactor = newScale;
                EditorUtility.SetDirty(levelConfig);
            }
            
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(2);
        }
        
        /// <summary>
        /// 添加方向布局
        /// </summary>
        private void AddOrientationLayout(GridConfigEntry entry, ScreenOrientationType orientation)
        {
            Undo.RecordObject(levelConfig, "Add Orientation Layout");
            
            var list = entry.OrientationLayouts != null 
                ? new List<OrientationLayoutData>(entry.OrientationLayouts) 
                : new List<OrientationLayoutData>();
            
            // 使用当前默认值作为初始值
            list.Add(new OrientationLayoutData
            {
                Orientation = orientation,
                ScreenPosition = entry.ScreenPosition,
                FitToArea = entry.Config?.FitToArea ?? new Vector2(400, 400),
                ScaleFactor = 1.0f
            });
            
            entry.OrientationLayouts = list.ToArray();
            previewOrientation = orientation;
            EditorUtility.SetDirty(levelConfig);
        }
        
        /// <summary>
        /// 删除方向布局
        /// </summary>
        private void RemoveOrientationLayout(GridConfigEntry entry, int index)
        {
            Undo.RecordObject(levelConfig, "Remove Orientation Layout");
            
            var list = new List<OrientationLayoutData>(entry.OrientationLayouts);
            list.RemoveAt(index);
            entry.OrientationLayouts = list.Count > 0 ? list.ToArray() : null;
            
            EditorUtility.SetDirty(levelConfig);
        }
        
        /// <summary>
        /// 复制当前布局到另一方向
        /// </summary>
        private void CopyLayoutToOtherOrientation(GridConfigEntry entry)
        {
            ScreenOrientationType sourceOrientation = previewOrientation;
            ScreenOrientationType targetOrientation = sourceOrientation == ScreenOrientationType.Landscape 
                ? ScreenOrientationType.Portrait 
                : ScreenOrientationType.Landscape;
            
            // 获取源布局数据
            OrientationLayoutData sourceLayout = null;
            if (entry.HasLayoutForOrientation(sourceOrientation))
            {
                sourceLayout = entry.GetLayoutForOrientation(sourceOrientation);
            }
            else
            {
                // 使用默认值
                sourceLayout = new OrientationLayoutData
                {
                    Orientation = sourceOrientation,
                    ScreenPosition = entry.ScreenPosition,
                    FitToArea = entry.Config?.FitToArea ?? new Vector2(400, 400),
                    ScaleFactor = 1.0f
                };
            }
            
            // 检查目标方向是否已存在
            bool targetExists = entry.HasLayoutForOrientation(targetOrientation);
            
            string message = targetExists 
                ? $"确定要将 {sourceOrientation} 布局覆盖到 {targetOrientation} 吗？" 
                : $"确定要将 {sourceOrientation} 布局复制到 {targetOrientation} 吗？";
            
            if (EditorUtility.DisplayDialog("复制布局", message, "确定", "取消"))
            {
                Undo.RecordObject(levelConfig, "Copy Layout to Other Orientation");
                
                var list = entry.OrientationLayouts != null 
                    ? new List<OrientationLayoutData>(entry.OrientationLayouts) 
                    : new List<OrientationLayoutData>();
                
                if (targetExists)
                {
                    // 更新现有布局
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (list[i].Orientation == targetOrientation)
                        {
                            list[i].ScreenPosition = sourceLayout.ScreenPosition;
                            list[i].FitToArea = sourceLayout.FitToArea;
                            list[i].ScaleFactor = sourceLayout.ScaleFactor;
                            break;
                        }
                    }
                }
                else
                {
                    // 添加新布局
                    list.Add(new OrientationLayoutData
                    {
                        Orientation = targetOrientation,
                        ScreenPosition = sourceLayout.ScreenPosition,
                        FitToArea = sourceLayout.FitToArea,
                        ScaleFactor = sourceLayout.ScaleFactor
                    });
                }
                
                entry.OrientationLayouts = list.ToArray();
                EditorUtility.SetDirty(levelConfig);
            }
        }

        private void DrawBrushToolbar()
        {
            EditorGUILayout.LabelField("笔刷工具", EditorStyles.miniBoldLabel);
            EditorGUILayout.BeginHorizontal();

            GUI.backgroundColor = currentBrushMode == BrushMode.PlaceBlock ? Color.green : Color.white;
            if (GUILayout.Button("🖌️ 固定色", GUILayout.Height(25)))
            {
                currentBrushMode = BrushMode.PlaceBlock;
            }
            
            GUI.backgroundColor = currentBrushMode == BrushMode.PlaceRandom ? new Color(1f, 0.5f, 0f) : Color.white;
            if (GUILayout.Button("🎲 随机色", GUILayout.Height(25)))
            {
                currentBrushMode = BrushMode.PlaceRandom;
            }

            GUI.backgroundColor = currentBrushMode == BrushMode.EraseBlock ? Color.yellow : Color.white;
            if (GUILayout.Button("🧹 擦除", GUILayout.Height(25)))
            {
                currentBrushMode = BrushMode.EraseBlock;
            }

            GUI.backgroundColor = currentBrushMode == BrushMode.SetUnavailable ? Color.red : Color.white;
            if (GUILayout.Button("⬛ 空洞", GUILayout.Height(25)))
            {
                currentBrushMode = BrushMode.SetUnavailable;
            }

            GUI.backgroundColor = currentBrushMode == BrushMode.SetAvailable ? Color.cyan : Color.white;
            if (GUILayout.Button("⬜ 可用", GUILayout.Height(25)))
            {
                currentBrushMode = BrushMode.SetAvailable;
            }
            
            GUI.backgroundColor = currentBrushMode == BrushMode.SetGroup ? Color.magenta : Color.white;
            if (GUILayout.Button("🔢 分组", GUILayout.Height(25)))
            {
                currentBrushMode = BrushMode.SetGroup;
            }

            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();
            
            // 笔刷大小选择
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("笔刷大小:", GUILayout.Width(60));
            
            GUI.backgroundColor = brushSize == 1 ? Color.cyan : Color.white;
            if (GUILayout.Button("1x1", GUILayout.Width(40), GUILayout.Height(20)))
                brushSize = 1;
            
            GUI.backgroundColor = brushSize == 2 ? Color.cyan : Color.white;
            if (GUILayout.Button("2x2", GUILayout.Width(40), GUILayout.Height(20)))
                brushSize = 2;
            
            GUI.backgroundColor = brushSize == 3 ? Color.cyan : Color.white;
            if (GUILayout.Button("3x3", GUILayout.Width(40), GUILayout.Height(20)))
                brushSize = 3;
            
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            // 显示当前模式提示
            string modeHint = currentBrushMode switch
            {
                BrushMode.PlaceBlock => $"左键拖动放置固定颜色方块 (笔刷: {brushSize}x{brushSize})",
                BrushMode.PlaceRandom => $"左键拖动放置随机颜色方块 (笔刷: {brushSize}x{brushSize})",
                BrushMode.EraseBlock => $"左键拖动擦除方块 (笔刷: {brushSize}x{brushSize})",
                BrushMode.SetUnavailable => $"左键拖动设置空洞 (笔刷: {brushSize}x{brushSize})",
                BrushMode.SetAvailable => $"左键拖动恢复为可用格子 (笔刷: {brushSize}x{brushSize})",
                BrushMode.SetGroup => $"左键拖动设置分组（当前分组: {selectedGroupId}, 笔刷: {brushSize}x{brushSize}）",
                _ => ""
            };
            EditorGUILayout.HelpBox(modeHint, MessageType.None);
            
            // 分组ID选择器
            if (currentBrushMode == BrushMode.SetGroup)
            {
                DrawGroupIdSelector();
            }
            
            // 随机颜色池选择器
            if (currentBrushMode == BrushMode.PlaceRandom)
            {
                DrawRandomColorPoolSelector();
            }
        }
        
        private void DrawRandomColorPoolSelector()
        {
            EditorGUILayout.LabelField("随机颜色池（不选则全部随机）", EditorStyles.miniBoldLabel);
            
            if (availableBlockTypes == null || availableBlockTypes.Length == 0)
            {
                EditorGUILayout.HelpBox("未找到方块类型配置", MessageType.Warning);
                return;
            }
            
            EditorGUILayout.BeginHorizontal();
            
            // 全选/全不选按钮
            if (GUILayout.Button("全选", GUILayout.Width(40)))
            {
                selectedRandomColors.Clear();
                foreach (var bt in availableBlockTypes)
                    selectedRandomColors.Add(bt.TypeId);
            }
            if (GUILayout.Button("清空", GUILayout.Width(40)))
            {
                selectedRandomColors.Clear();
            }
            
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.BeginHorizontal();
            
            foreach (var blockType in availableBlockTypes)
            {
                bool isSelected = selectedRandomColors.Contains(blockType.TypeId);
                
                Rect btnRect = GUILayoutUtility.GetRect(35, 35);
                
                // 选中边框
                if (isSelected)
                {
                    EditorGUI.DrawRect(new Rect(btnRect.x - 2, btnRect.y - 2, btnRect.width + 4, btnRect.height + 4), Color.yellow);
                }
                
                // 颜色块
                EditorGUI.DrawRect(btnRect, blockType.Color);
                
                // 显示类型名称
                GUI.Label(btnRect, blockType.TypeId, new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = GetContrastColor(blockType.Color) }
                });
                
                // 点击切换选中状态
                if (GUI.Button(btnRect, GUIContent.none, GUIStyle.none))
                {
                    if (isSelected)
                        selectedRandomColors.Remove(blockType.TypeId);
                    else
                        selectedRandomColors.Add(blockType.TypeId);
                }
            }
            
            EditorGUILayout.EndHorizontal();
            
            // 显示当前选择状态
            int count = selectedRandomColors.Count;
            string status = count == 0 ? "全部颜色随机" : $"已选 {count} 种颜色";
            EditorGUILayout.LabelField(status, EditorStyles.centeredGreyMiniLabel);
        }
        
        private void DrawGroupIdSelector()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("分组ID:", GUILayout.Width(50));
            
            // 快捷按钮 0-9
            for (int i = 0; i <= 9; i++)
            {
                GUI.backgroundColor = selectedGroupId == i ? Color.yellow : Color.white;
                if (GUILayout.Button(i.ToString(), GUILayout.Width(22), GUILayout.Height(22)))
                {
                    selectedGroupId = i;
                }
            }
            GUI.backgroundColor = Color.white;
            
            EditorGUILayout.EndHorizontal();
            
            // 自定义输入（单独一行，更明显）
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("自定义ID:", GUILayout.Width(60));
            selectedGroupId = EditorGUILayout.IntField(selectedGroupId, GUILayout.Width(60));
            selectedGroupId = Mathf.Max(0, selectedGroupId);
            EditorGUILayout.LabelField($"(当前: {selectedGroupId})", EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.HelpBox("分组ID为0表示单独方块，相同ID的方块会作为一个整体被拾取。可输入任意正整数。", MessageType.Info);
        }

        private void DrawBlockTypeSelector()
        {
            if (currentBrushMode != BrushMode.PlaceBlock) return;

            EditorGUILayout.LabelField("方块类型", EditorStyles.miniBoldLabel);

            if (availableBlockTypes == null || availableBlockTypes.Length == 0)
            {
                EditorGUILayout.HelpBox("未找到方块类型配置", MessageType.Warning);
                return;
            }

            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < availableBlockTypes.Length; i++)
            {
                var blockType = availableBlockTypes[i];
                bool isSelected = selectedBlockType == blockType;

                // 绘制选择按钮
                Rect btnRect = GUILayoutUtility.GetRect(35, 35);
                
                if (isSelected)
                {
                    EditorGUI.DrawRect(new Rect(btnRect.x - 2, btnRect.y - 2, btnRect.width + 4, btnRect.height + 4), Color.yellow);
                }
                
                EditorGUI.DrawRect(btnRect, blockType.Color);

                // 显示类型名称
                GUI.Label(btnRect, blockType.TypeId, new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = GetContrastColor(blockType.Color) }
                });

                if (GUI.Button(btnRect, GUIContent.none, GUIStyle.none))
                {
                    selectedBlockType = blockType;
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        private Color GetContrastColor(Color color)
        {
            float luminance = 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
            return luminance > 0.5f ? Color.black : Color.white;
        }
        
        private Color GetGroupColor(int groupId)
        {
            // 使用HSV生成不同分组的颜色
            float hue = (groupId * 0.618033988749895f) % 1f;  // 黄金比例分布
            return Color.HSVToRGB(hue, 0.8f, 1f);
        }

        private void DrawBoardGrid(GridConfigEntry entry)
        {
            int width = entry.Config.Width;
            int height = entry.Config.Height;

            float totalWidth = width * (CellSize + Spacing);
            float totalHeight = height * (CellSize + Spacing);

            Rect gridRect = GUILayoutUtility.GetRect(totalWidth, totalHeight);
            gridRect.x += (EditorGUIUtility.currentViewWidth - totalWidth) / 2 - 20;

            // 背景
            EditorGUI.DrawRect(new Rect(gridRect.x - 2, gridRect.y - 2, totalWidth + 4, totalHeight + 4), new Color(0.15f, 0.15f, 0.15f));

            // 创建查找表
            Dictionary<Vector2Int, InitialBlockData> blockLookup = new Dictionary<Vector2Int, InitialBlockData>();
            if (entry.InitialBlocks != null)
            {
                foreach (var block in entry.InitialBlocks)
                {
                    blockLookup[block.Position] = block;
                }
            }

            Dictionary<Vector2Int, CellStateType> stateLookup = new Dictionary<Vector2Int, CellStateType>();
            if (entry.CellStates != null)
            {
                foreach (var state in entry.CellStates)
                {
                    stateLookup[state.Position] = state.State;
                }
            }
            
            // 为每个分组生成颜色
            Dictionary<int, Color> groupColors = new Dictionary<int, Color>();
            groupColors[0] = Color.clear;  // 0表示无分组

            // 处理鼠标事件
            Event e = Event.current;
            
            // 左键绘制
            if (e.type == EventType.MouseDown && e.button == 0 && gridRect.Contains(e.mousePosition))
            {
                isPainting = true;
                paintedThisStroke.Clear();
                e.Use();
            }
            
            if (e.type == EventType.MouseUp && e.button == 0)
            {
                isPainting = false;
                paintedThisStroke.Clear();
            }
            
            // 右键擦除
            if (e.type == EventType.MouseDown && e.button == 1 && gridRect.Contains(e.mousePosition))
            {
                isErasing = true;
                paintedThisStroke.Clear();
                e.Use();
            }
            
            if (e.type == EventType.MouseUp && e.button == 1)
            {
                isErasing = false;
                paintedThisStroke.Clear();
            }
            
            // 禁用右键菜单
            if (e.type == EventType.ContextClick && gridRect.Contains(e.mousePosition))
            {
                e.Use();
            }

            // 绘制格子
            for (int y = height - 1; y >= 0; y--)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2Int pos = new Vector2Int(x, y);
                    int displayY = height - 1 - y;

                    Rect cellRect = new Rect(
                        gridRect.x + x * (CellSize + Spacing),
                        gridRect.y + displayY * (CellSize + Spacing),
                        CellSize,
                        CellSize
                    );

                    // 确定格子颜色
                    Color cellColor = new Color(0.4f, 0.4f, 0.4f); // 默认空格子
                    
                    // 检查格子状态
                    if (stateLookup.TryGetValue(pos, out CellStateType state))
                    {
                        if (state == CellStateType.Unavailable)
                        {
                            cellColor = new Color(0.1f, 0.1f, 0.1f); // 空洞
                        }
                        else if (state == CellStateType.Locked)
                        {
                            cellColor = new Color(0.5f, 0.5f, 0.5f); // 锁定
                        }
                    }

                    // 检查是否有方块
                    if (blockLookup.TryGetValue(pos, out InitialBlockData blockData) && !string.IsNullOrEmpty(blockData.BlockTypeId))
                    {
                        var blockType = GetBlockTypeByTypeId(blockData.BlockTypeId);
                        if (blockType != null)
                        {
                            cellColor = blockType.Color;
                        }
                    }

                    // 绘制格子
                    bool isHovered = cellRect.Contains(e.mousePosition);
                    EditorGUI.DrawRect(cellRect, cellColor);
                    
                    // 随机颜色标识 - 灰底问号
                    if (blockData != null && blockData.UseRandomColor)
                    {
                        // 灰色背景
                        EditorGUI.DrawRect(cellRect, new Color(0.5f, 0.5f, 0.5f));
                        
                        // 显示 ? 
                        GUIStyle randomStyle = new GUIStyle(EditorStyles.boldLabel)
                        {
                            alignment = TextAnchor.MiddleCenter,
                            fontSize = 14,
                            fontStyle = FontStyle.Bold,
                            normal = { textColor = Color.white }
                        };
                        GUI.Label(cellRect, "?", randomStyle);
                    }
                    
                    // 显示分组数字（随机颜色方块不显示分组数字，因为已经显示了🎲）
                    if (blockData != null && blockData.GroupId > 0 && !blockData.UseRandomColor)
                    {
                        // 获取分组颜色边框
                        if (!groupColors.TryGetValue(blockData.GroupId, out Color groupColor))
                        {
                            groupColor = GetGroupColor(blockData.GroupId);
                            groupColors[blockData.GroupId] = groupColor;
                        }
                        
                        // 绘制分组边框
                        float borderWidth = 2f;
                        EditorGUI.DrawRect(new Rect(cellRect.x, cellRect.y, cellRect.width, borderWidth), groupColor);
                        EditorGUI.DrawRect(new Rect(cellRect.x, cellRect.yMax - borderWidth, cellRect.width, borderWidth), groupColor);
                        EditorGUI.DrawRect(new Rect(cellRect.x, cellRect.y, borderWidth, cellRect.height), groupColor);
                        EditorGUI.DrawRect(new Rect(cellRect.xMax - borderWidth, cellRect.y, borderWidth, cellRect.height), groupColor);
                        
                        // 绘制分组数字
                        GUIStyle groupStyle = new GUIStyle(EditorStyles.boldLabel)
                        {
                            alignment = TextAnchor.MiddleCenter,
                            fontSize = 10,
                            normal = { textColor = GetContrastColor(cellColor) }
                        };
                        GUI.Label(cellRect, blockData.GroupId.ToString(), groupStyle);
                    }
                    // 随机颜色方块有分组时，在角落显示分组号
                    else if (blockData != null && blockData.GroupId > 0 && blockData.UseRandomColor)
                    {
                        if (!groupColors.TryGetValue(blockData.GroupId, out Color groupColor))
                        {
                            groupColor = GetGroupColor(blockData.GroupId);
                            groupColors[blockData.GroupId] = groupColor;
                        }
                        
                        // 在右下角显示小分组号
                        Rect cornerRect = new Rect(cellRect.xMax - 10, cellRect.yMax - 10, 10, 10);
                        EditorGUI.DrawRect(cornerRect, groupColor);
                        GUIStyle cornerStyle = new GUIStyle(EditorStyles.miniLabel)
                        {
                            alignment = TextAnchor.MiddleCenter,
                            fontSize = 8,
                            normal = { textColor = Color.white }
                        };
                        GUI.Label(cornerRect, blockData.GroupId.ToString(), cornerStyle);
                    }

                    // 笔刷绘制（左键）
                    if (isPainting && isHovered && !paintedThisStroke.Contains(pos))
                    {
                        ApplyBrushArea(entry, pos, width, height);
                        paintedThisStroke.Add(pos);
                        Repaint();
                    }
                    
                    // 右键擦除
                    if (isErasing && isHovered && !paintedThisStroke.Contains(pos))
                    {
                        EraseArea(entry, pos, width, height);
                        paintedThisStroke.Add(pos);
                        Repaint();
                    }
                }
            }
            
            // 绘制笔刷预览
            if (gridRect.Contains(e.mousePosition) && !isPainting && !isErasing)
            {
                DrawBrushPreview(gridRect, e.mousePosition, width, height);
            }

            // 持续重绘
            if (isPainting || isErasing)
            {
                Repaint();
            }

            // 状态显示
            string statusText = isPainting ? "绘制中..." : (isErasing ? "擦除中..." : "就绪");
            EditorGUILayout.LabelField($"状态: {statusText} | 左键绘制，右键擦除", EditorStyles.miniLabel);
        }

        private void ApplyBrush(GridConfigEntry entry, Vector2Int pos)
        {
            Undo.RecordObject(levelConfig, "Paint Board");

            switch (currentBrushMode)
            {
                case BrushMode.PlaceBlock:
                    PlaceBlockAt(entry, pos, selectedBlockType, 0);
                    // 同时确保格子是可用的
                    RemoveCellState(entry, pos);
                    break;

                case BrushMode.EraseBlock:
                    RemoveBlockAt(entry, pos);
                    break;

                case BrushMode.SetUnavailable:
                    SetCellState(entry, pos, CellStateType.Unavailable);
                    // 同时移除方块
                    RemoveBlockAt(entry, pos);
                    break;

                case BrushMode.SetAvailable:
                    RemoveCellState(entry, pos);
                    break;
                    
                case BrushMode.SetGroup:
                    SetBlockGroup(entry, pos, selectedGroupId);
                    break;
            }

            EditorUtility.SetDirty(levelConfig);
        }
        
        /// <summary>
        /// 应用笔刷到区域（支持多种笔刷大小）
        /// </summary>
        private void ApplyBrushArea(GridConfigEntry entry, Vector2Int centerPos, int gridWidth, int gridHeight)
        {
            Undo.RecordObject(levelConfig, "Paint Board");
            
            int halfSize = brushSize / 2;
            
            // centerPos.y 是实际Y坐标，需要转换显示坐标的偏移
            // 显示时 displayY = height - 1 - actualY
            // 所以笔刷在显示上的偏移需要反转Y方向
            for (int dx = -halfSize; dx < brushSize - halfSize; dx++)
            {
                for (int dy = -halfSize; dy < brushSize - halfSize; dy++)
                {
                    int x = centerPos.x + dx;
                    int y = centerPos.y - dy;  // Y方向反转，因为显示坐标和实际坐标相反
                    
                    // 边界检查
                    if (x < 0 || x >= gridWidth || y < 0 || y >= gridHeight)
                        continue;
                    
                    Vector2Int pos = new Vector2Int(x, y);
                    
                    switch (currentBrushMode)
                    {
                        case BrushMode.PlaceBlock:
                            PlaceBlockAt(entry, pos, selectedBlockType, 0);
                            RemoveCellState(entry, pos);
                            break;

                        case BrushMode.EraseBlock:
                            RemoveBlockAt(entry, pos);
                            break;

                        case BrushMode.SetUnavailable:
                            SetCellState(entry, pos, CellStateType.Unavailable);
                            RemoveBlockAt(entry, pos);
                            break;

                        case BrushMode.SetAvailable:
                            RemoveCellState(entry, pos);
                            break;
                            
                        case BrushMode.SetGroup:
                            SetBlockGroup(entry, pos, selectedGroupId);
                            break;
                            
                        case BrushMode.PlaceRandom:
                            PlaceRandomBlockAt(entry, pos);
                            RemoveCellState(entry, pos);
                            break;
                    }
                }
            }

            EditorUtility.SetDirty(levelConfig);
        }
        
        /// <summary>
        /// 右键擦除区域（支持多种笔刷大小）
        /// </summary>
        private void EraseArea(GridConfigEntry entry, Vector2Int centerPos, int gridWidth, int gridHeight)
        {
            Undo.RecordObject(levelConfig, "Erase Board");
            
            int halfSize = brushSize / 2;
            
            for (int dx = -halfSize; dx < brushSize - halfSize; dx++)
            {
                for (int dy = -halfSize; dy < brushSize - halfSize; dy++)
                {
                    int x = centerPos.x + dx;
                    int y = centerPos.y - dy;
                    
                    if (x < 0 || x >= gridWidth || y < 0 || y >= gridHeight)
                        continue;
                    
                    Vector2Int pos = new Vector2Int(x, y);
                    RemoveBlockAt(entry, pos);
                }
            }

            EditorUtility.SetDirty(levelConfig);
        }
        
        /// <summary>
        /// 绘制笔刷预览
        /// </summary>
        private void DrawBrushPreview(Rect gridRect, Vector2 mousePos, int gridWidth, int gridHeight)
        {
            // 计算鼠标所在的格子
            float localX = mousePos.x - gridRect.x;
            float localY = mousePos.y - gridRect.y;
            
            int cellX = Mathf.FloorToInt(localX / (CellSize + Spacing));
            int cellY = Mathf.FloorToInt(localY / (CellSize + Spacing));
            
            if (cellX < 0 || cellX >= gridWidth || cellY < 0 || cellY >= gridHeight)
                return;
            
            // 绘制笔刷范围预览
            Color previewColor = currentBrushMode switch
            {
                BrushMode.PlaceBlock => new Color(0.5f, 0.8f, 0.5f, 0.4f),
                BrushMode.PlaceRandom => new Color(1f, 0.5f, 0f, 0.4f),  // 橙色表示随机
                BrushMode.EraseBlock => new Color(0.8f, 0.8f, 0.5f, 0.4f),
                BrushMode.SetUnavailable => new Color(0.8f, 0.3f, 0.3f, 0.4f),
                BrushMode.SetAvailable => new Color(0.3f, 0.8f, 0.8f, 0.4f),
                BrushMode.SetGroup => new Color(0.8f, 0.3f, 0.8f, 0.4f),
                _ => Color.clear
            };
            
            int halfSize = brushSize / 2;
            
            for (int dx = -halfSize; dx < brushSize - halfSize; dx++)
            {
                for (int dy = -halfSize; dy < brushSize - halfSize; dy++)
                {
                    int x = cellX + dx;
                    int y = cellY + dy;
                    
                    if (x < 0 || x >= gridWidth || y < 0 || y >= gridHeight)
                        continue;
                    
                    Rect previewRect = new Rect(
                        gridRect.x + x * (CellSize + Spacing),
                        gridRect.y + y * (CellSize + Spacing),
                        CellSize,
                        CellSize
                    );
                    EditorGUI.DrawRect(previewRect, previewColor);
                }
            }
        }

        private void PlaceBlockAt(GridConfigEntry entry, Vector2Int pos, BlockTypeData blockType, int groupId)
        {
            if (blockType == null) return;

            List<InitialBlockData> blocks = entry.InitialBlocks != null
                ? new List<InitialBlockData>(entry.InitialBlocks)
                : new List<InitialBlockData>();

            // 查找是否已存在
            int existingIndex = blocks.FindIndex(b => b.Position == pos);
            if (existingIndex >= 0)
            {
                blocks[existingIndex].BlockTypeId = blockType.TypeId;
                blocks[existingIndex].UseRandomColor = false;
                blocks[existingIndex].RandomColorPool = null;
                // 保留原有分组，除非明确指定
                if (groupId > 0)
                {
                    blocks[existingIndex].GroupId = groupId;
                }
            }
            else
            {
                blocks.Add(new InitialBlockData { Position = pos, BlockTypeId = blockType.TypeId, GroupId = groupId, UseRandomColor = false });
            }

            entry.InitialBlocks = blocks.ToArray();
        }
        
        /// <summary>
        /// 放置随机颜色方块
        /// </summary>
        private void PlaceRandomBlockAt(GridConfigEntry entry, Vector2Int pos)
        {
            List<InitialBlockData> blocks = entry.InitialBlocks != null
                ? new List<InitialBlockData>(entry.InitialBlocks)
                : new List<InitialBlockData>();

            // 构建随机颜色池
            string[] colorPool = selectedRandomColors.Count > 0 
                ? new List<string>(selectedRandomColors).ToArray() 
                : null;
            
            // 默认使用第一个颜色作为编辑器显示（实际运行时会随机）
            string displayTypeId = colorPool != null && colorPool.Length > 0 
                ? colorPool[0] 
                : (availableBlockTypes != null && availableBlockTypes.Length > 0 ? availableBlockTypes[0].TypeId : "");

            // 查找是否已存在
            int existingIndex = blocks.FindIndex(b => b.Position == pos);
            if (existingIndex >= 0)
            {
                blocks[existingIndex].BlockTypeId = displayTypeId;
                blocks[existingIndex].UseRandomColor = true;
                blocks[existingIndex].RandomColorPool = colorPool;
            }
            else
            {
                blocks.Add(new InitialBlockData 
                { 
                    Position = pos, 
                    BlockTypeId = displayTypeId, 
                    GroupId = 0,
                    UseRandomColor = true,
                    RandomColorPool = colorPool
                });
            }

            entry.InitialBlocks = blocks.ToArray();
        }
        
        private void SetBlockGroup(GridConfigEntry entry, Vector2Int pos, int groupId)
        {
            if (entry.InitialBlocks == null) return;

            List<InitialBlockData> blocks = new List<InitialBlockData>(entry.InitialBlocks);
            int existingIndex = blocks.FindIndex(b => b.Position == pos);
            
            if (existingIndex >= 0)
            {
                blocks[existingIndex].GroupId = groupId;
                entry.InitialBlocks = blocks.ToArray();
            }
        }

        private void RemoveBlockAt(GridConfigEntry entry, Vector2Int pos)
        {
            if (entry.InitialBlocks == null) return;

            List<InitialBlockData> blocks = new List<InitialBlockData>(entry.InitialBlocks);
            blocks.RemoveAll(b => b.Position == pos);
            entry.InitialBlocks = blocks.ToArray();
        }

        private void SetCellState(GridConfigEntry entry, Vector2Int pos, CellStateType state)
        {
            List<CellStateData> states = entry.CellStates != null
                ? new List<CellStateData>(entry.CellStates)
                : new List<CellStateData>();

            int existingIndex = states.FindIndex(s => s.Position == pos);
            if (existingIndex >= 0)
            {
                states[existingIndex].State = state;
            }
            else
            {
                states.Add(new CellStateData { Position = pos, State = state });
            }

            entry.CellStates = states.ToArray();
        }

        private void RemoveCellState(GridConfigEntry entry, Vector2Int pos)
        {
            if (entry.CellStates == null) return;

            List<CellStateData> states = new List<CellStateData>(entry.CellStates);
            states.RemoveAll(s => s.Position == pos);
            entry.CellStates = states.ToArray();
        }

        private void DrawBoardActions(GridConfigEntry entry)
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("清空所有方块"))
            {
                Undo.RecordObject(levelConfig, "Clear Blocks");
                entry.InitialBlocks = null;
                EditorUtility.SetDirty(levelConfig);
            }

            if (GUILayout.Button("清空所有空洞"))
            {
                Undo.RecordObject(levelConfig, "Clear Cell States");
                entry.CellStates = null;
                EditorUtility.SetDirty(levelConfig);
            }

            if (GUILayout.Button("全部重置"))
            {
                Undo.RecordObject(levelConfig, "Reset Board");
                entry.InitialBlocks = null;
                entry.CellStates = null;
                EditorUtility.SetDirty(levelConfig);
            }

            EditorGUILayout.EndHorizontal();

            // 统计信息
            int blockCount = entry.InitialBlocks?.Length ?? 0;
            int randomColorCount = 0;
            int unavailableCount = 0;
            if (entry.CellStates != null)
            {
                foreach (var s in entry.CellStates)
                {
                    if (s.State == CellStateType.Unavailable) unavailableCount++;
                }
            }
            
            // 统计分组数量和随机颜色方块
            HashSet<int> groups = new HashSet<int>();
            if (entry.InitialBlocks != null)
            {
                foreach (var b in entry.InitialBlocks)
                {
                    if (b.GroupId > 0) groups.Add(b.GroupId);
                    if (b.UseRandomColor) randomColorCount++;
                }
            }
            EditorGUILayout.LabelField($"方块: {blockCount} | 随机色: {randomColorCount} | 空洞: {unavailableCount} | 分组: {groups.Count}", EditorStyles.miniLabel);
        }

        #endregion

        #region Shape Pool Editor

        private void DrawShapePoolEditor()
        {
            EditorGUILayout.BeginHorizontal();
            showShapePool = EditorGUILayout.Foldout(showShapePool, "形状配置", true, EditorStyles.foldoutHeader);
            int variantCount = levelConfig.ShapeVariants?.Length ?? 0;
            int roundCount = levelConfig.Rounds?.Length ?? 0;
            string summary = $"({variantCount}变体, {roundCount}轮次)";
            EditorGUILayout.LabelField(summary, EditorStyles.miniLabel, GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();

            if (!showShapePool) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            if (levelConfig.ShapeLibrary == null)
            {
                EditorGUILayout.HelpBox("请先设置形状模板库（ShapeLibrary）", MessageType.Warning);
                EditorGUILayout.EndVertical();
                return;
            }

            // 说明
            EditorGUILayout.HelpBox(
                "新架构说明：\n" +
                "• 形状变体：定义形状+颜色组合，可复用\n" +
                "• 轮次配置：引用变体ID，设置出现规则\n" +
                "• RoundNumber=0为随机池，>0为指定轮次", 
                MessageType.Info);

            // 形状变体编辑区
            DrawShapeVariantsSection();
            
            EditorGUILayout.Space(5);
            
            // 轮次配置编辑区
            DrawRoundsSection();

            EditorGUILayout.EndVertical();
        }
        
        private bool showVariants = true;
        private bool showRounds = true;
        private Vector2 variantsScrollPos;
        private Vector2 roundsScrollPos;
        
        // 全局特殊方块设置（用于批量应用）
        private bool showGlobalSpecialSettings = false;
        private List<SpecialBlockConfig> globalSpecialConfigs = new List<SpecialBlockConfig>();
        private bool globalSpecialConfigsLoaded;

        private void LoadGlobalSpecialConfigsFromVariants()
        {
            if (globalSpecialConfigsLoaded)
                return;

            globalSpecialConfigsLoaded = true;
            globalSpecialConfigs.Clear();
            if (levelConfig?.ShapeVariants == null)
                return;

            // The batch panel is an editor convenience, not a second serialized
            // source.  Seed it from the first authored variant so reopening the
            // inspector does not make existing settings look disabled.
            foreach (var variant in levelConfig.ShapeVariants)
            {
                if (variant?.SpecialBlocks == null || variant.SpecialBlocks.Length == 0)
                    continue;

                foreach (var config in variant.SpecialBlocks)
                {
                    if (config == null)
                        continue;
                    // ChallengeLevel used to store ordinary TargetBlock
                    // palette IDs (for example Red/Blue) in this field. They
                    // are not queue-special elements and would otherwise
                    // reappear as misleading legacy rows in the new gem
                    // picker. Leave the serialized data untouched until the
                    // user applies the new list, but do not seed the editor
                    // with entries the queue protocol cannot resolve.
                    if (IsLegacySpecialLevel() && !IsClientQueueSpecialType(config.BlockTypeId))
                        continue;
                    globalSpecialConfigs.Add(new SpecialBlockConfig
                    {
                        BlockTypeId = config.BlockTypeId,
                        Count = Mathf.Max(1, config.Count),
                        Chance = Mathf.Clamp01(config.Chance),
                        BlockGroupVariants = CopyBlockGroupVariants(config.BlockGroupVariants)
                    });
                }
                break;
            }
        }
        
        private void DrawShapeVariantsSection()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            EditorGUILayout.BeginHorizontal();
            showVariants = EditorGUILayout.Foldout(showVariants, "📦 形状变体库", true);
            int count = levelConfig.ShapeVariants?.Length ?? 0;
            EditorGUILayout.LabelField($"({count}个)", EditorStyles.miniLabel, GUILayout.Width(50));
            if (GUILayout.Button("+", GUILayout.Width(25)))
            {
                AddShapeVariant();
            }
            if (GUILayout.Button("批量生成", GUILayout.Width(60)))
            {
                ShowBatchGenerateMenu();
            }
            if (GUILayout.Button("批量改色", GUILayout.Width(60)))
            {
                ShowBatchChangeColorMenu();
            }
            if (GUILayout.Button("批量删除", GUILayout.Width(60)))
            {
                ShowBatchDeleteVariantsMenu();
            }
            EditorGUILayout.EndHorizontal();
            
            // 全局特殊方块设置面板
            DrawGlobalSpecialBlockSettings();
            
            if (showVariants && levelConfig.ShapeVariants != null && levelConfig.ShapeVariants.Length > 0)
            {
                variantsScrollPos = EditorGUILayout.BeginScrollView(variantsScrollPos, GUILayout.MaxHeight(200));
                for (int i = 0; i < levelConfig.ShapeVariants.Length; i++)
                {
                    DrawShapeVariantEntry(i);
                }
                EditorGUILayout.EndScrollView();
            }
            
            EditorGUILayout.EndVertical();
        }
        
        /// <summary>
        /// 绘制全局特殊方块设置面板
        /// </summary>
        private void DrawGlobalSpecialBlockSettings()
        {
            LoadGlobalSpecialConfigsFromVariants();
            EditorGUILayout.BeginHorizontal();
            showGlobalSpecialSettings = EditorGUILayout.Foldout(showGlobalSpecialSettings, "★ 批量特殊方块设置", true);
            EditorGUILayout.EndHorizontal();
            
            if (!showGlobalSpecialSettings) return;
            
            EditorGUILayout.BeginVertical(new GUIStyle(EditorStyles.helpBox) { padding = new RectOffset(8, 8, 6, 6) });
            EditorGUILayout.HelpBox(
                "应用后会写入每个形状变体的 SpecialBlocks；生成出块时按 Count 与 Chance 随机替换模板单元格。\n" +
                "轮次/随机池仍决定使用哪些形状变体，不会生成一个独立的第二套出块队列。\n" +
                (IsLegacySpecialLevel()
                    ? "这里显示客户端出块协议中的目标块和元素库六种宝石（带名称和图片）。企鹅、窗帘、晶柱等棋盘机制仍必须放在棋盘元素编辑器中。"
                    : "普通关卡沿用原有 BlockTypeCollection 特殊方块配置。"),
                MessageType.Info);
            
            // 特殊方块配置列表
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("特殊方块配置:", EditorStyles.miniBoldLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("+", GUILayout.Width(20)))
            {
                var specialOptions = GetSpecialBlockOptions();
                string defaultTypeId = specialOptions != null && specialOptions.Length > 0
                    ? specialOptions[0].TypeId
                    : "";
                globalSpecialConfigs.Add(new SpecialBlockConfig
                {
                    BlockTypeId = defaultTypeId,
                    Count = 1,
                    Chance = 1f
                });
            }
            EditorGUILayout.EndHorizontal();
            
            // 绘制每个配置
            for (int i = 0; i < globalSpecialConfigs.Count; i++)
            {
                DrawGlobalSpecialConfigEntry(i);
            }
            
            if (globalSpecialConfigs.Count == 0)
            {
                EditorGUILayout.LabelField("点击 + 添加特殊方块配置", EditorStyles.centeredGreyMiniLabel);
            }
            
            EditorGUILayout.Space(5);
            
            // 应用按钮
            EditorGUILayout.BeginHorizontal();
            
            GUI.backgroundColor = new Color(0.4f, 0.8f, 0.4f);
            if (GUILayout.Button("✓ 应用到全部变体", GUILayout.Height(22)))
            {
                ApplyGlobalSpecialSettings(false);
            }
            GUI.backgroundColor = Color.white;
            
            if (GUILayout.Button("追加到全部变体", GUILayout.Height(22)))
            {
                ApplyGlobalSpecialSettings(true);
            }
            
            GUI.backgroundColor = new Color(1f, 0.6f, 0.6f);
            if (GUILayout.Button("清空全部", GUILayout.Width(60), GUILayout.Height(22)))
            {
                ClearAllSpecialBlocks();
            }
            GUI.backgroundColor = Color.white;
            
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.EndVertical();
        }
        
        /// <summary>
        /// 绘制全局特殊方块配置条目
        /// </summary>
        private void DrawGlobalSpecialConfigEntry(int index)
        {
            var config = globalSpecialConfigs[index];
            
            EditorGUILayout.BeginHorizontal();
            
            // 类型选择
            var specialOptions = GetSpecialBlockOptions();
            if (specialOptions != null && specialOptions.Length > 0)
            {
                var blockType = GetSpecialBlockTypeByTypeId(config.BlockTypeId);
                DrawSpecialBlockIcon(blockType);
                GUIContent[] labels = BuildClientQueueSpecialLabels(specialOptions, config.BlockTypeId, out int currentIndex);
                int newIndex = EditorGUILayout.Popup(currentIndex, labels, GUILayout.Width(112));
                int optionOffset = GetSpecialOptionOffset(config.BlockTypeId);
                int optionIndex = newIndex - optionOffset;
                if (optionIndex >= 0 && optionIndex < specialOptions.Length)
                    config.BlockTypeId = specialOptions[optionIndex].TypeId;
            }
            else
            {
                EditorGUILayout.HelpBox(
                    IsLegacySpecialLevel()
                        ? "当前没有可用的目标块或宝石队列元素。请确认 TargetBlock_* 配置和 Config/Mechanic/MechanicVisualRegistry.asset 存在。"
                        : "当前没有可用的方块类型集合。",
                    MessageType.Warning);
            }
            
            // 数量
            EditorGUILayout.LabelField("×", GUILayout.Width(10));
            config.Count = Mathf.Max(1, EditorGUILayout.IntField(config.Count, GUILayout.Width(25)));
            
            // 概率
            config.Chance = Mathf.Clamp01(EditorGUILayout.FloatField(config.Chance, GUILayout.Width(40)));
            EditorGUILayout.LabelField($"({(int)(config.Chance * 100)}%)", EditorStyles.miniLabel, GUILayout.Width(35));
            
            // 删除按钮
            if (GUILayout.Button("×", GUILayout.Width(18)))
            {
                globalSpecialConfigs.RemoveAt(index);
            }
            
            EditorGUILayout.EndHorizontal();
            DrawBlockGroupColors(config, false);
        }
        
        /// <summary>
        /// 应用全局特殊方块设置
        /// </summary>
        private void ApplyGlobalSpecialSettings(bool append)
        {
            if (levelConfig.ShapeVariants == null || levelConfig.ShapeVariants.Length == 0)
            {
                EditorUtility.DisplayDialog("提示", "没有形状变体可应用", "确定");
                return;
            }
            
            Undo.RecordObject(levelConfig, append ? "Append Special Blocks" : "Apply Special Blocks");
            
            foreach (var variant in levelConfig.ShapeVariants)
            {
                if (variant == null) continue;
                
                if (append)
                {
                    // 追加模式：保留现有配置，添加新的
                    var existingList = variant.SpecialBlocks != null 
                        ? new List<SpecialBlockConfig>(variant.SpecialBlocks) 
                        : new List<SpecialBlockConfig>();
                    
                    foreach (var config in globalSpecialConfigs)
                    {
                        existingList.Add(new SpecialBlockConfig
                        {
                            BlockTypeId = config.BlockTypeId,
                            Count = config.Count,
                            Chance = config.Chance,
                            BlockGroupVariants = CopyBlockGroupVariants(config.BlockGroupVariants)
                        });
                    }
                    variant.SpecialBlocks = existingList.Count > 0 ? existingList.ToArray() : null;
                }
                else
                {
                    // 替换模式：清空现有配置，使用新的
                    if (globalSpecialConfigs.Count > 0)
                    {
                        variant.SpecialBlocks = new SpecialBlockConfig[globalSpecialConfigs.Count];
                        for (int i = 0; i < globalSpecialConfigs.Count; i++)
                        {
                            variant.SpecialBlocks[i] = new SpecialBlockConfig
                            {
                                BlockTypeId = globalSpecialConfigs[i].BlockTypeId,
                                Count = globalSpecialConfigs[i].Count,
                                Chance = globalSpecialConfigs[i].Chance,
                                BlockGroupVariants = CopyBlockGroupVariants(globalSpecialConfigs[i].BlockGroupVariants)
                            };
                        }
                    }
                    else
                    {
                        variant.SpecialBlocks = null;
                    }
                }
            }
            
            EditorUtility.SetDirty(levelConfig);
            AssetDatabase.SaveAssets();
            Debug.Log($"[LevelConfigEditor] 已{(append ? "追加" : "应用")}特殊方块配置到 {levelConfig.ShapeVariants.Length} 个变体");
        }
        
        /// <summary>
        /// 清空所有变体的特殊方块
        /// </summary>
        private void ClearAllSpecialBlocks()
        {
            if (levelConfig.ShapeVariants == null || levelConfig.ShapeVariants.Length == 0) return;
            
            Undo.RecordObject(levelConfig, "Clear All Special Blocks");
            foreach (var variant in levelConfig.ShapeVariants)
            {
                if (variant != null)
                    variant.SpecialBlocks = null;
            }
            EditorUtility.SetDirty(levelConfig);
            AssetDatabase.SaveAssets();
        }
        
        private void ShowBatchDeleteVariantsMenu()
        {
            if (levelConfig.ShapeVariants == null || levelConfig.ShapeVariants.Length == 0)
            {
                EditorUtility.DisplayDialog("提示", "没有可删除的形状变体", "确定");
                return;
            }
            
            GenericMenu menu = new GenericMenu();
            
            // 清空全部
            menu.AddItem(new GUIContent("🗑️ 清空全部变体"), false, () =>
            {
                if (EditorUtility.DisplayDialog("确认", $"确定要删除全部 {levelConfig.ShapeVariants.Length} 个形状变体吗？", "确定", "取消"))
                {
                    Undo.RecordObject(levelConfig, "Clear All Shape Variants");
                    levelConfig.ShapeVariants = null;
                    EditorUtility.SetDirty(levelConfig);
                }
            });
            
            menu.AddSeparator("");
            
            // 按颜色模式删除
            menu.AddItem(new GUIContent("按颜色模式删除/删除所有单色变体"), false, () => BatchDeleteVariantsByColorMode(ShapeColorMode.SingleColor));
            menu.AddItem(new GUIContent("按颜色模式删除/删除所有随机单色变体"), false, () => BatchDeleteVariantsByColorMode(ShapeColorMode.RandomSingleColor));
            menu.AddItem(new GUIContent("按颜色模式删除/删除所有随机多色变体"), false, () => BatchDeleteVariantsByColorMode(ShapeColorMode.RandomPerBlock));
            menu.AddItem(new GUIContent("按颜色模式删除/删除所有使用模板颜色变体"), false, () => BatchDeleteVariantsByColorMode(ShapeColorMode.UseTemplateColors));
            
            menu.AddSeparator("");
            
            // 按颜色删除（单色模式）
            if (availableBlockTypes != null && availableBlockTypes.Length > 0)
            {
                foreach (var blockType in availableBlockTypes)
                {
                    string colorId = blockType.TypeId;
                    menu.AddItem(new GUIContent($"按颜色删除/{colorId}"), false, () => BatchDeleteVariantsByColor(colorId));
                }
            }
            
            menu.AddSeparator("");
            
            // 按形状模板删除
            if (levelConfig.ShapeLibrary != null && levelConfig.ShapeLibrary.Templates != null)
            {
                foreach (var template in levelConfig.ShapeLibrary.Templates)
                {
                    if (template == null || string.IsNullOrEmpty(template.TemplateId)) continue;
                    string templateId = template.TemplateId;
                    menu.AddItem(new GUIContent($"按形状模板删除/{templateId}"), false, () => BatchDeleteVariantsByTemplate(templateId));
                }
            }
            
            menu.AddSeparator("");
            
            // 删除未被轮次引用的变体
            menu.AddItem(new GUIContent("🧹 删除未被轮次引用的变体"), false, BatchDeleteUnreferencedVariants);
            
            menu.ShowAsContext();
        }
        
        private void BatchDeleteVariantsByColorMode(ShapeColorMode mode)
        {
            if (levelConfig.ShapeVariants == null || levelConfig.ShapeVariants.Length == 0) return;
            
            var toDelete = new List<ShapeVariant>();
            foreach (var variant in levelConfig.ShapeVariants)
            {
                if (variant != null && variant.ColorMode == mode)
                    toDelete.Add(variant);
            }
            
            if (toDelete.Count == 0)
            {
                EditorUtility.DisplayDialog("提示", $"没有找到颜色模式为 {mode} 的变体", "确定");
                return;
            }
            
            if (!EditorUtility.DisplayDialog("确认", $"确定要删除 {toDelete.Count} 个颜色模式为 {mode} 的变体吗？", "确定", "取消"))
                return;
            
            Undo.RecordObject(levelConfig, "Batch Delete Variants By Color Mode");
            var list = new List<ShapeVariant>(levelConfig.ShapeVariants);
            foreach (var v in toDelete)
                list.Remove(v);
            levelConfig.ShapeVariants = list.Count > 0 ? list.ToArray() : null;
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void BatchDeleteVariantsByColor(string colorId)
        {
            if (levelConfig.ShapeVariants == null || levelConfig.ShapeVariants.Length == 0) return;
            
            var toDelete = new List<ShapeVariant>();
            foreach (var variant in levelConfig.ShapeVariants)
            {
                if (variant != null && variant.ColorMode == ShapeColorMode.SingleColor && variant.BlockTypeId == colorId)
                    toDelete.Add(variant);
            }
            
            if (toDelete.Count == 0)
            {
                EditorUtility.DisplayDialog("提示", $"没有找到颜色为 {colorId} 的单色变体", "确定");
                return;
            }
            
            if (!EditorUtility.DisplayDialog("确认", $"确定要删除 {toDelete.Count} 个颜色为 {colorId} 的变体吗？", "确定", "取消"))
                return;
            
            Undo.RecordObject(levelConfig, "Batch Delete Variants By Color");
            var list = new List<ShapeVariant>(levelConfig.ShapeVariants);
            foreach (var v in toDelete)
                list.Remove(v);
            levelConfig.ShapeVariants = list.Count > 0 ? list.ToArray() : null;
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void BatchDeleteVariantsByTemplate(string templateId)
        {
            if (levelConfig.ShapeVariants == null || levelConfig.ShapeVariants.Length == 0) return;
            
            var toDelete = new List<ShapeVariant>();
            foreach (var variant in levelConfig.ShapeVariants)
            {
                if (variant != null && variant.TemplateId == templateId)
                    toDelete.Add(variant);
            }
            
            if (toDelete.Count == 0)
            {
                EditorUtility.DisplayDialog("提示", $"没有找到使用模板 {templateId} 的变体", "确定");
                return;
            }
            
            if (!EditorUtility.DisplayDialog("确认", $"确定要删除 {toDelete.Count} 个使用模板 {templateId} 的变体吗？", "确定", "取消"))
                return;
            
            Undo.RecordObject(levelConfig, "Batch Delete Variants By Template");
            var list = new List<ShapeVariant>(levelConfig.ShapeVariants);
            foreach (var v in toDelete)
                list.Remove(v);
            levelConfig.ShapeVariants = list.Count > 0 ? list.ToArray() : null;
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void BatchDeleteUnreferencedVariants()
        {
            if (levelConfig.ShapeVariants == null || levelConfig.ShapeVariants.Length == 0) return;
            
            // 收集所有被轮次引用的变体ID
            var referencedIds = new HashSet<string>();
            if (levelConfig.Rounds != null)
            {
                foreach (var round in levelConfig.Rounds)
                {
                    if (round?.SpawnRules == null) continue;
                    foreach (var rule in round.SpawnRules)
                    {
                        if (rule != null && !string.IsNullOrEmpty(rule.VariantId))
                            referencedIds.Add(rule.VariantId);
                    }
                }
            }
            
            // 找出未被引用的变体
            var toDelete = new List<ShapeVariant>();
            foreach (var variant in levelConfig.ShapeVariants)
            {
                if (variant != null && !string.IsNullOrEmpty(variant.VariantId) && !referencedIds.Contains(variant.VariantId))
                    toDelete.Add(variant);
            }
            
            if (toDelete.Count == 0)
            {
                EditorUtility.DisplayDialog("提示", "所有变体都被轮次引用，没有可删除的变体", "确定");
                return;
            }
            
            string variantNames = string.Join(", ", toDelete.ConvertAll(v => v.VariantId));
            if (variantNames.Length > 100) variantNames = variantNames.Substring(0, 100) + "...";
            
            if (!EditorUtility.DisplayDialog("确认", $"确定要删除 {toDelete.Count} 个未被轮次引用的变体吗？\n\n{variantNames}", "确定", "取消"))
                return;
            
            Undo.RecordObject(levelConfig, "Batch Delete Unreferenced Variants");
            var list = new List<ShapeVariant>(levelConfig.ShapeVariants);
            foreach (var v in toDelete)
                list.Remove(v);
            levelConfig.ShapeVariants = list.Count > 0 ? list.ToArray() : null;
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void ShowBatchChangeColorMenu()
        {
            GenericMenu menu = new GenericMenu();
            
            // 批量修改颜色模式
            menu.AddItem(new GUIContent("修改颜色模式/全部改为单色"), false, () => BatchChangeColorMode(ShapeColorMode.SingleColor));
            menu.AddItem(new GUIContent("修改颜色模式/全部改为随机单色"), false, () => BatchChangeColorMode(ShapeColorMode.RandomSingleColor));
            menu.AddItem(new GUIContent("修改颜色模式/全部改为随机多色"), false, () => BatchChangeColorMode(ShapeColorMode.RandomPerBlock));
            
            menu.AddSeparator("");
            
            // 特殊方块快捷操作
            menu.AddItem(new GUIContent("特殊方块/清空全部特殊方块"), false, () => ClearAllSpecialBlocks());
            
            menu.AddSeparator("");
            
            // 批量修改单色颜色
            if (availableBlockTypes != null && availableBlockTypes.Length > 0)
            {
                foreach (var blockType in availableBlockTypes)
                {
                    string colorId = blockType.TypeId;
                    Color color = blockType.Color;
                    menu.AddItem(new GUIContent($"全部改为单色/{colorId}"), false, () => BatchChangeSingleColor(colorId));
                }
                
                menu.AddSeparator("");
                
                // 批量设置随机颜色池
                menu.AddItem(new GUIContent("设置随机颜色池/清空（使用全部颜色）"), false, () => BatchSetRandomColorPool(null));
                menu.AddSeparator("设置随机颜色池/");
                
                foreach (var blockType in availableBlockTypes)
                {
                    string colorId = blockType.TypeId;
                    menu.AddItem(new GUIContent($"设置随机颜色池/添加 {colorId}"), false, () => BatchAddToRandomColorPool(colorId));
                    menu.AddItem(new GUIContent($"设置随机颜色池/移除 {colorId}"), false, () => BatchRemoveFromRandomColorPool(colorId));
                }
            }
            
            menu.ShowAsContext();
        }
        
        private void BatchChangeColorMode(ShapeColorMode newMode)
        {
            if (levelConfig.ShapeVariants == null || levelConfig.ShapeVariants.Length == 0) return;
            
            Undo.RecordObject(levelConfig, "Batch Change Color Mode");
            foreach (var variant in levelConfig.ShapeVariants)
            {
                if (variant != null)
                {
                    variant.ColorMode = newMode;
                }
            }
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void BatchChangeSingleColor(string colorId)
        {
            if (levelConfig.ShapeVariants == null || levelConfig.ShapeVariants.Length == 0) return;
            
            Undo.RecordObject(levelConfig, "Batch Change Single Color");
            foreach (var variant in levelConfig.ShapeVariants)
            {
                if (variant != null)
                {
                    variant.ColorMode = ShapeColorMode.SingleColor;
                    variant.BlockTypeId = colorId;
                }
            }
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void BatchSetRandomColorPool(string[] colorPool)
        {
            if (levelConfig.ShapeVariants == null || levelConfig.ShapeVariants.Length == 0) return;
            
            Undo.RecordObject(levelConfig, "Batch Set Random Color Pool");
            foreach (var variant in levelConfig.ShapeVariants)
            {
                if (variant != null)
                {
                    variant.RandomColorPool = colorPool;
                }
            }
            EditorUtility.SetDirty(levelConfig);
        }
        

        private void BatchAddToRandomColorPool(string colorId)
        {
            if (levelConfig.ShapeVariants == null || levelConfig.ShapeVariants.Length == 0) return;
            
            Undo.RecordObject(levelConfig, "Batch Add To Random Color Pool");
            foreach (var variant in levelConfig.ShapeVariants)
            {
                if (variant != null)
                {
                    var pool = variant.RandomColorPool != null ? new List<string>(variant.RandomColorPool) : new List<string>();
                    if (!pool.Contains(colorId))
                    {
                        pool.Add(colorId);
                        variant.RandomColorPool = pool.ToArray();
                    }
                }
            }
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void BatchRemoveFromRandomColorPool(string colorId)
        {
            if (levelConfig.ShapeVariants == null || levelConfig.ShapeVariants.Length == 0) return;
            
            Undo.RecordObject(levelConfig, "Batch Remove From Random Color Pool");
            foreach (var variant in levelConfig.ShapeVariants)
            {
                if (variant != null && variant.RandomColorPool != null)
                {
                    var pool = new List<string>(variant.RandomColorPool);
                    if (pool.Remove(colorId))
                    {
                        variant.RandomColorPool = pool.Count > 0 ? pool.ToArray() : null;
                    }
                }
            }
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void DrawShapeVariantEntry(int index)
        {
            var variant = levelConfig.ShapeVariants[index];
            if (variant == null) return;
            
            EditorGUILayout.BeginHorizontal();
            
            // 形状预览（左侧小图）
            DrawVariantShapePreview(variant);
            
            // 变体ID
            EditorGUI.BeginChangeCheck();
            string newId = EditorGUILayout.TextField(variant.VariantId, GUILayout.Width(70));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Variant ID");
                variant.VariantId = newId;
                EditorUtility.SetDirty(levelConfig);
            }
            
            // 模板选择
            string[] templateIds = levelConfig.ShapeLibrary.GetAllTemplateIds();
            int currentTemplateIndex = System.Array.IndexOf(templateIds, variant.TemplateId);
            if (currentTemplateIndex < 0) currentTemplateIndex = 0;

            EditorGUI.BeginChangeCheck();
            int newTemplateIndex = EditorGUILayout.Popup(currentTemplateIndex, templateIds, GUILayout.Width(70));
            if (EditorGUI.EndChangeCheck() && templateIds.Length > 0)
            {
                Undo.RecordObject(levelConfig, "Change Template");
                variant.TemplateId = templateIds[newTemplateIndex];
                EditorUtility.SetDirty(levelConfig);
            }

            // 颜色模式选择（颜色在Level中配置，不再支持模板色）
            string[] modeNames = new string[] { "单色", "随机单色", "随机多色" };
            ShapeColorMode[] modeValues = new ShapeColorMode[] { ShapeColorMode.SingleColor, ShapeColorMode.RandomSingleColor, ShapeColorMode.RandomPerBlock };
            
            int currentModeIndex = System.Array.IndexOf(modeValues, variant.ColorMode);
            if (currentModeIndex < 0) currentModeIndex = 0;
            
            EditorGUI.BeginChangeCheck();
            int newModeIndex = EditorGUILayout.Popup(currentModeIndex, modeNames, GUILayout.Width(60));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Color Mode");
                variant.ColorMode = modeValues[newModeIndex];
                EditorUtility.SetDirty(levelConfig);
            }
            
            // 单色时显示颜色选择
            if (variant.ColorMode == ShapeColorMode.SingleColor)
            {
                DrawVariantBlockTypeSelectorWithColor(variant);
            }
            else if (variant.ColorMode == ShapeColorMode.RandomSingleColor || variant.ColorMode == ShapeColorMode.RandomPerBlock)
            {
                // 显示随机颜色池按钮（带颜色预览）
                DrawRandomColorPoolButton(variant);
            }
            
            // 特殊方块开关（独立于颜色模式）
            int specialCount = variant.SpecialBlocks?.Length ?? 0;
            string specialLabel = specialCount > 0 ? $"★{specialCount}" : "★";
            Color specialBtnColor = specialCount > 0 ? new Color(1f, 0.9f, 0.5f) : Color.white;
            GUI.backgroundColor = specialBtnColor;
            if (GUILayout.Button(specialLabel, EditorStyles.miniButton, GUILayout.Width(30)))
            {
                // 展开/折叠特殊方块设置
                toggleSpecialBlockExpand(variant);
            }
            GUI.backgroundColor = Color.white;
            
            // 删除按钮
            if (GUILayout.Button("X", GUILayout.Width(22)))
            {
                RemoveShapeVariant(index);
                EditorGUILayout.EndHorizontal();
                return;
            }
            
            EditorGUILayout.EndHorizontal();
            
            // 特殊方块设置（单独一行，更方便编辑）
            if (isSpecialBlockExpanded(variant))
            {
                DrawSpecialBlocksSettings(variant);
            }
        }
        
        // 记录哪些变体的特殊方块设置是展开的
        private HashSet<string> expandedSpecialBlocks = new HashSet<string>();
        
        private bool isSpecialBlockExpanded(ShapeVariant variant)
        {
            return expandedSpecialBlocks.Contains(variant.VariantId);
        }
        
        private void toggleSpecialBlockExpand(ShapeVariant variant)
        {
            if (expandedSpecialBlocks.Contains(variant.VariantId))
                expandedSpecialBlocks.Remove(variant.VariantId);
            else
                expandedSpecialBlocks.Add(variant.VariantId);
        }
        
        /// <summary>
        /// 绘制变体的形状预览（左侧小图）
        /// </summary>
        private void DrawVariantShapePreview(ShapeVariant variant)
        {
            // 获取模板
            ShapeTemplate template = null;
            if (levelConfig.ShapeLibrary != null && !string.IsNullOrEmpty(variant.TemplateId))
            {
                template = levelConfig.ShapeLibrary.GetTemplate(variant.TemplateId);
            }
            
            // 预览区域
            Rect previewRect = GUILayoutUtility.GetRect(30, 22, GUILayout.Width(30));
            EditorGUI.DrawRect(previewRect, new Color(0.2f, 0.2f, 0.2f));
            
            if (template?.Offsets == null || template.Offsets.Length == 0)
            {
                // 无形状时显示问号
                GUI.Label(previewRect, "?", new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.gray }
                });
                return;
            }
            
            // 计算形状边界
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var offset in template.Offsets)
            {
                minX = Mathf.Min(minX, offset.x);
                minY = Mathf.Min(minY, offset.y);
                maxX = Mathf.Max(maxX, offset.x);
                maxY = Mathf.Max(maxY, offset.y);
            }
            
            int width = maxX - minX + 1;
            int height = maxY - minY + 1;
            
            // 计算单元格大小（自适应）
            float cellSize = Mathf.Min(previewRect.width / width, previewRect.height / height, 8f);
            float startX = previewRect.x + (previewRect.width - width * cellSize) / 2;
            float startY = previewRect.y + (previewRect.height - height * cellSize) / 2;
            
            // 获取颜色
            Color blockColor = Color.white;
            if (variant.ColorMode == ShapeColorMode.SingleColor)
            {
                var blockType = GetBlockTypeByTypeId(variant.BlockTypeId);
                if (blockType != null) blockColor = blockType.Color;
            }
            
            // 绘制每个方块
            for (int i = 0; i < template.Offsets.Length; i++)
            {
                var offset = template.Offsets[i];
                int displayX = offset.x - minX;
                int displayY = maxY - offset.y;  // Y轴翻转
                
                Rect cellRect = new Rect(
                    startX + displayX * cellSize,
                    startY + displayY * cellSize,
                    cellSize - 1,
                    cellSize - 1
                );
                
                EditorGUI.DrawRect(cellRect, blockColor);
            }
            
            // 边框
            Handles.DrawSolidRectangleWithOutline(previewRect, Color.clear, new Color(0.3f, 0.3f, 0.3f));
        }
        
        /// <summary>
        /// 绘制变体的颜色预览（左侧小方块）- 保留用于其他地方
        /// </summary>
        private void DrawVariantColorPreview(ShapeVariant variant)
        {
            Rect previewRect = GUILayoutUtility.GetRect(18, 18, GUILayout.Width(18));
            
            if (variant.ColorMode == ShapeColorMode.SingleColor)
            {
                // 单色：显示单个颜色
                var blockType = GetBlockTypeByTypeId(variant.BlockTypeId);
                Color color = blockType?.Color ?? Color.gray;
                EditorGUI.DrawRect(previewRect, color);
            }
            else
            {
                // 随机色：显示多色渐变或彩虹图标
                var pool = variant.RandomColorPool;
                if (pool != null && pool.Length > 0)
                {
                    // 显示颜色池中的颜色（分割显示）
                    float segmentWidth = previewRect.width / Mathf.Min(pool.Length, 4);
                    for (int i = 0; i < Mathf.Min(pool.Length, 4); i++)
                    {
                        var blockType = GetBlockTypeByTypeId(pool[i]);
                        Color color = blockType?.Color ?? Color.gray;
                        Rect segmentRect = new Rect(previewRect.x + i * segmentWidth, previewRect.y, segmentWidth, previewRect.height);
                        EditorGUI.DrawRect(segmentRect, color);
                    }
                }
                else
                {
                    // 全部颜色：显示彩虹渐变
                    DrawRainbowRect(previewRect);
                }
            }
            
            // 边框
            Handles.DrawSolidRectangleWithOutline(previewRect, Color.clear, new Color(0.3f, 0.3f, 0.3f));
        }
        
        /// <summary>
        /// 绘制彩虹渐变矩形
        /// </summary>
        private void DrawRainbowRect(Rect rect)
        {
            if (availableBlockTypes != null && availableBlockTypes.Length > 0)
            {
                int count = Mathf.Min(availableBlockTypes.Length, 6);
                float segmentWidth = rect.width / count;
                for (int i = 0; i < count; i++)
                {
                    Color color = availableBlockTypes[i].Color;
                    Rect segmentRect = new Rect(rect.x + i * segmentWidth, rect.y, segmentWidth, rect.height);
                    EditorGUI.DrawRect(segmentRect, color);
                }
            }
            else
            {
                // 默认彩虹色
                Color[] rainbow = { Color.red, Color.yellow, Color.green, Color.cyan, Color.blue, Color.magenta };
                float segmentWidth = rect.width / rainbow.Length;
                for (int i = 0; i < rainbow.Length; i++)
                {
                    Rect segmentRect = new Rect(rect.x + i * segmentWidth, rect.y, segmentWidth, rect.height);
                    EditorGUI.DrawRect(segmentRect, rainbow[i]);
                }
            }
        }
        
        /// <summary>
        /// 绘制带颜色预览的方块类型选择器
        /// </summary>
        private void DrawVariantBlockTypeSelectorWithColor(ShapeVariant variant)
        {
            if (availableBlockTypes == null || availableBlockTypes.Length == 0) return;
            
            // 颜色方块按钮
            var currentBlockType = GetBlockTypeByTypeId(variant.BlockTypeId);
            Color currentColor = currentBlockType?.Color ?? Color.gray;
            
            // 使用按钮显示当前颜色，点击弹出选择菜单
            GUIStyle colorButtonStyle = new GUIStyle(EditorStyles.miniButton);
            colorButtonStyle.padding = new RectOffset(2, 2, 2, 2);
            
            EditorGUILayout.BeginHorizontal(GUILayout.Width(75));
            
            // 颜色方块
            Rect colorRect = GUILayoutUtility.GetRect(16, 16, GUILayout.Width(16));
            EditorGUI.DrawRect(colorRect, currentColor);
            Handles.DrawSolidRectangleWithOutline(colorRect, Color.clear, new Color(0.3f, 0.3f, 0.3f));
            
            // 下拉选择
            string[] typeIds = new string[availableBlockTypes.Length];
            int currentTypeIndex = 0;
            for (int i = 0; i < availableBlockTypes.Length; i++)
            {
                typeIds[i] = availableBlockTypes[i].TypeId;
                if (typeIds[i] == variant.BlockTypeId) currentTypeIndex = i;
            }

            EditorGUI.BeginChangeCheck();
            int newTypeIndex = EditorGUILayout.Popup(currentTypeIndex, typeIds, GUILayout.Width(55));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Block Type");
                variant.BlockTypeId = typeIds[newTypeIndex];
                EditorUtility.SetDirty(levelConfig);
            }
            
            EditorGUILayout.EndHorizontal();
        }

        private static int[] CopyBlockGroupVariants(int[] source)
        {
            var result = new int[4];
            if (source != null)
                Array.Copy(source, result, Math.Min(4, source.Length));
            return result;
        }

        private void DrawBlockGroupColors(SpecialBlockConfig config, bool saveAsset)
        {
            if (config?.BlockTypeId != $"{MechanicBlockTypes.BlockGroup}_1") return;

            int[] current = CopyBlockGroupVariants(config.BlockGroupVariants);
            string[] labels = { "默认随机（全部颜色）", "黄", "绿", "紫", "天蓝", "蓝", "橙", "红" };
            int[] values = { 0, 1, 2, 3, 4, 5, 6, 7 };
            EditorGUI.indentLevel++;
            for (int i = 0; i < 4; i++)
            {
                int next = EditorGUILayout.IntPopup($"第 {i + 1} 块", current[i], labels, values);
                if (next == current[i]) continue;
                if (saveAsset) Undo.RecordObject(levelConfig, "Change BlockGroup Scatter Color");
                current[i] = next;
                config.BlockGroupVariants = current;
                if (saveAsset) EditorUtility.SetDirty(levelConfig);
            }
            EditorGUI.indentLevel--;
        }
        
        /// <summary>
        /// 绘制随机颜色池按钮（带颜色预览）
        /// </summary>
        private void DrawRandomColorPoolButton(ShapeVariant variant)
        {
            EditorGUILayout.BeginHorizontal(GUILayout.Width(75));
            
            // 颜色预览
            Rect previewRect = GUILayoutUtility.GetRect(30, 16, GUILayout.Width(30));
            var pool = variant.RandomColorPool;
            
            if (pool != null && pool.Length > 0)
            {
                // 显示选中的颜色
                float segmentWidth = previewRect.width / Mathf.Min(pool.Length, 3);
                for (int i = 0; i < Mathf.Min(pool.Length, 3); i++)
                {
                    var blockType = GetBlockTypeByTypeId(pool[i]);
                    Color color = blockType?.Color ?? Color.gray;
                    Rect segmentRect = new Rect(previewRect.x + i * segmentWidth, previewRect.y, segmentWidth, previewRect.height);
                    EditorGUI.DrawRect(segmentRect, color);
                }
                if (pool.Length > 3)
                {
                    // 显示省略号
                    GUI.Label(new Rect(previewRect.xMax - 8, previewRect.y, 10, previewRect.height), "…", EditorStyles.miniLabel);
                }
            }
            else
            {
                // 全部颜色
                DrawRainbowRect(previewRect);
            }
            Handles.DrawSolidRectangleWithOutline(previewRect, Color.clear, new Color(0.3f, 0.3f, 0.3f));
            
            // 按钮
            int colorCount = pool?.Length ?? 0;
            string colorLabel = colorCount == 0 ? "全部" : $"{colorCount}色";
            if (GUILayout.Button(colorLabel, EditorStyles.miniButton, GUILayout.Width(40)))
            {
                ShowVariantRandomColorPoolMenu(variant);
            }
            
            EditorGUILayout.EndHorizontal();
        }
        
        private void ShowVariantRandomColorPoolMenu(ShapeVariant variant)
        {
            GenericMenu menu = new GenericMenu();
            
            menu.AddItem(new GUIContent("全部颜色（清空选择）"), variant.RandomColorPool == null || variant.RandomColorPool.Length == 0, () => {
                Undo.RecordObject(levelConfig, "Clear Random Color Pool");
                variant.RandomColorPool = null;
                EditorUtility.SetDirty(levelConfig);
            });
            
            menu.AddSeparator("");
            
            if (availableBlockTypes != null)
            {
                foreach (var blockType in availableBlockTypes)
                {
                    bool isSelected = variant.RandomColorPool != null && System.Array.IndexOf(variant.RandomColorPool, blockType.TypeId) >= 0;
                    string typeId = blockType.TypeId;
                    menu.AddItem(new GUIContent(typeId), isSelected, () => {
                        Undo.RecordObject(levelConfig, "Toggle Random Color");
                        ToggleVariantRandomColor(variant, typeId);
                        EditorUtility.SetDirty(levelConfig);
                    });
                }
            }
            
            menu.ShowAsContext();
        }
        
        private void ToggleVariantRandomColor(ShapeVariant variant, string typeId)
        {
            var pool = variant.RandomColorPool != null ? new List<string>(variant.RandomColorPool) : new List<string>();
            if (pool.Contains(typeId))
                pool.Remove(typeId);
            else
                pool.Add(typeId);
            variant.RandomColorPool = pool.Count > 0 ? pool.ToArray() : null;
        }
        
        /// <summary>
        /// 绘制特殊方块设置按钮
        /// </summary>
        private void DrawSpecialBlockButton(ShapeVariant variant)
        {
            // 已移除，使用新的展开式设计
        }
        
        /// <summary>
        /// 绘制特殊方块列表设置
        /// </summary>
        private void DrawSpecialBlocksSettings(ShapeVariant variant)
        {
            EditorGUILayout.BeginVertical(new GUIStyle(EditorStyles.helpBox) { margin = new RectOffset(35, 5, 2, 2) });
            
            // 标题行
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("★ 特殊方块配置", EditorStyles.miniBoldLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("+", GUILayout.Width(20)))
            {
                AddSpecialBlockConfig(variant);
            }
            EditorGUILayout.EndHorizontal();
            
            // 绘制每个特殊方块配置
            if (variant.SpecialBlocks != null)
            {
                for (int i = 0; i < variant.SpecialBlocks.Length; i++)
                {
                    DrawSpecialBlockConfigEntry(variant, i);
                }
            }
            
            if (variant.SpecialBlocks == null || variant.SpecialBlocks.Length == 0)
            {
                EditorGUILayout.LabelField("点击 + 添加特殊方块", EditorStyles.centeredGreyMiniLabel);
            }
            
            EditorGUILayout.EndVertical();
        }
        
        /// <summary>
        /// 绘制单个特殊方块配置
        /// </summary>
        private void DrawSpecialBlockConfigEntry(ShapeVariant variant, int index)
        {
            var config = variant.SpecialBlocks[index];
            if (config == null) return;
            
            EditorGUILayout.BeginHorizontal();
            
            // 类型选择
            var specialOptions = GetSpecialBlockOptions();
            if (specialOptions != null && specialOptions.Length > 0)
            {
                var blockType = GetSpecialBlockTypeByTypeId(config.BlockTypeId);
                DrawSpecialBlockIcon(blockType);
                GUIContent[] labels = BuildClientQueueSpecialLabels(specialOptions, config.BlockTypeId, out int currentIndex);
                EditorGUI.BeginChangeCheck();
                int newIndex = EditorGUILayout.Popup(currentIndex, labels, GUILayout.Width(112));
                if (EditorGUI.EndChangeCheck())
                {
                    int optionOffset = GetSpecialOptionOffset(config.BlockTypeId);
                    int optionIndex = newIndex - optionOffset;
                    if (optionIndex >= 0 && optionIndex < specialOptions.Length)
                    {
                        Undo.RecordObject(levelConfig, "Change Special Block Type");
                        config.BlockTypeId = specialOptions[optionIndex].TypeId;
                        EditorUtility.SetDirty(levelConfig);
                    }
                }
            }
            else
            {
                EditorGUILayout.LabelField("无客户端可出块的目标块", EditorStyles.miniLabel);
            }
            
            // 数量
            EditorGUILayout.LabelField("×", GUILayout.Width(10));
            EditorGUI.BeginChangeCheck();
            int newCount = EditorGUILayout.IntField(config.Count, GUILayout.Width(25));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Special Block Count");
                config.Count = Mathf.Max(1, newCount);
                EditorUtility.SetDirty(levelConfig);
            }
            
            // 概率
            EditorGUI.BeginChangeCheck();
            float newChance = EditorGUILayout.FloatField(config.Chance, GUILayout.Width(40));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(levelConfig, "Change Special Block Chance");
                config.Chance = Mathf.Clamp01(newChance);
                EditorUtility.SetDirty(levelConfig);
            }
            EditorGUILayout.LabelField($"({(int)(config.Chance * 100)}%)", EditorStyles.miniLabel, GUILayout.Width(35));
            
            // 删除按钮
            if (GUILayout.Button("×", GUILayout.Width(18)))
            {
                RemoveSpecialBlockConfig(variant, index);
            }
            
            EditorGUILayout.EndHorizontal();
            DrawBlockGroupColors(config, true);
        }
        
        private void AddSpecialBlockConfig(ShapeVariant variant)
        {
            Undo.RecordObject(levelConfig, "Add Special Block Config");
            var list = variant.SpecialBlocks != null 
                ? new List<SpecialBlockConfig>(variant.SpecialBlocks) 
                : new List<SpecialBlockConfig>();
            
            var specialOptions = GetSpecialBlockOptions();
            string defaultTypeId = specialOptions != null && specialOptions.Length > 0
                ? specialOptions[0].TypeId
                : "";
            
            list.Add(new SpecialBlockConfig
            {
                BlockTypeId = defaultTypeId,
                Count = 1,
                Chance = 1f
            });
            
            variant.SpecialBlocks = list.ToArray();
            EditorUtility.SetDirty(levelConfig);
        }

        private void DrawSpecialBlockIcon(BlockTypeData blockType)
        {
            Rect iconRect = GUILayoutUtility.GetRect(22, 22, GUILayout.Width(22));
            var sprite = blockType?.Sprite;
            if (sprite?.texture != null)
            {
                Texture texture = sprite.texture;
                Rect uv = new Rect(
                    sprite.textureRect.x / texture.width,
                    sprite.textureRect.y / texture.height,
                    sprite.textureRect.width / texture.width,
                    sprite.textureRect.height / texture.height);
                GUI.DrawTextureWithTexCoords(iconRect, texture, uv, true);
            }
            else
            {
                EditorGUI.DrawRect(iconRect, blockType?.Color ?? Color.gray);
            }
        }
        
        private void RemoveSpecialBlockConfig(ShapeVariant variant, int index)
        {
            Undo.RecordObject(levelConfig, "Remove Special Block Config");
            var list = new List<SpecialBlockConfig>(variant.SpecialBlocks);
            list.RemoveAt(index);
            variant.SpecialBlocks = list.Count > 0 ? list.ToArray() : null;
            EditorUtility.SetDirty(levelConfig);
        }
        
        /// <summary>
        /// 绘制特殊方块设置（单独一行，直接编辑）- 旧版，已废弃
        /// </summary>
        private void DrawSpecialBlockSettings(ShapeVariant variant)
        {
            // 已被 DrawSpecialBlocksSettings 替代
        }
        
        private void AddShapeVariant()
        {
            Undo.RecordObject(levelConfig, "Add Shape Variant");
            var list = levelConfig.ShapeVariants != null ? new List<ShapeVariant>(levelConfig.ShapeVariants) : new List<ShapeVariant>();
            
            string defaultTemplateId = "";
            string defaultBlockTypeId = "";
            
            if (levelConfig.ShapeLibrary?.Templates != null && levelConfig.ShapeLibrary.Templates.Length > 0)
                defaultTemplateId = levelConfig.ShapeLibrary.Templates[0].TemplateId;
            if (availableBlockTypes != null && availableBlockTypes.Length > 0)
                defaultBlockTypeId = availableBlockTypes[0].TypeId;
            
            int nextIndex = list.Count + 1;
            list.Add(new ShapeVariant
            {
                VariantId = $"Variant_{nextIndex}",
                TemplateId = defaultTemplateId,
                BlockTypeId = defaultBlockTypeId,
                ColorMode = ShapeColorMode.SingleColor
            });
            levelConfig.ShapeVariants = list.ToArray();
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void RemoveShapeVariant(int index)
        {
            Undo.RecordObject(levelConfig, "Remove Shape Variant");
            var list = new List<ShapeVariant>(levelConfig.ShapeVariants);
            list.RemoveAt(index);
            levelConfig.ShapeVariants = list.Count > 0 ? list.ToArray() : null;
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void ShowBatchGenerateMenu()
        {
            GenericMenu menu = new GenericMenu();
            
            menu.AddItem(new GUIContent("为每个模板生成随机单色变体"), false, () => BatchGenerateVariants(ShapeColorMode.RandomSingleColor));
            menu.AddItem(new GUIContent("为每个模板生成随机多色变体"), false, () => BatchGenerateVariants(ShapeColorMode.RandomPerBlock));
            menu.AddSeparator("");
            
            // 为每个颜色生成
            if (availableBlockTypes != null && availableBlockTypes.Length > 0)
            {
                menu.AddItem(new GUIContent("为每个模板×每个颜色生成变体"), false, BatchGenerateAllCombinations);
                menu.AddSeparator("");
                
                foreach (var blockType in availableBlockTypes)
                {
                    string colorId = blockType.TypeId;
                    menu.AddItem(new GUIContent($"为每个模板生成 {colorId} 色变体"), false, () => BatchGenerateVariantsWithColor(colorId));
                }
            }
            
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("清空所有变体"), false, ClearAllVariants);
            
            menu.ShowAsContext();
        }
        
        private void BatchGenerateVariants(ShapeColorMode colorMode)
        {
            if (levelConfig.ShapeLibrary?.Templates == null) return;
            
            Undo.RecordObject(levelConfig, "Batch Generate Variants");
            var list = levelConfig.ShapeVariants != null ? new List<ShapeVariant>(levelConfig.ShapeVariants) : new List<ShapeVariant>();
            
            foreach (var template in levelConfig.ShapeLibrary.Templates)
            {
                if (template == null) continue;
                
                string variantId = $"{template.TemplateId}_Random";
                
                // 检查是否已存在
                if (list.Exists(v => v.VariantId == variantId)) continue;
                
                list.Add(new ShapeVariant
                {
                    VariantId = variantId,
                    TemplateId = template.TemplateId,
                    ColorMode = colorMode,
                    BlockTypeId = availableBlockTypes?.Length > 0 ? availableBlockTypes[0].TypeId : ""
                });
            }
            
            levelConfig.ShapeVariants = list.ToArray();
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void BatchGenerateVariantsWithColor(string colorId)
        {
            if (levelConfig.ShapeLibrary?.Templates == null) return;
            
            Undo.RecordObject(levelConfig, "Batch Generate Variants");
            var list = levelConfig.ShapeVariants != null ? new List<ShapeVariant>(levelConfig.ShapeVariants) : new List<ShapeVariant>();
            
            foreach (var template in levelConfig.ShapeLibrary.Templates)
            {
                if (template == null) continue;
                
                string variantId = $"{template.TemplateId}_{colorId}";
                
                // 检查是否已存在
                if (list.Exists(v => v.VariantId == variantId)) continue;
                
                list.Add(new ShapeVariant
                {
                    VariantId = variantId,
                    TemplateId = template.TemplateId,
                    ColorMode = ShapeColorMode.SingleColor,
                    BlockTypeId = colorId
                });
            }
            
            levelConfig.ShapeVariants = list.ToArray();
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void BatchGenerateAllCombinations()
        {
            if (levelConfig.ShapeLibrary?.Templates == null || availableBlockTypes == null) return;
            
            Undo.RecordObject(levelConfig, "Batch Generate All Combinations");
            var list = levelConfig.ShapeVariants != null ? new List<ShapeVariant>(levelConfig.ShapeVariants) : new List<ShapeVariant>();
            
            foreach (var template in levelConfig.ShapeLibrary.Templates)
            {
                if (template == null) continue;
                
                foreach (var blockType in availableBlockTypes)
                {
                    string variantId = $"{template.TemplateId}_{blockType.TypeId}";
                    
                    // 检查是否已存在
                    if (list.Exists(v => v.VariantId == variantId)) continue;
                    
                    list.Add(new ShapeVariant
                    {
                        VariantId = variantId,
                        TemplateId = template.TemplateId,
                        ColorMode = ShapeColorMode.SingleColor,
                        BlockTypeId = blockType.TypeId
                    });
                }
            }
            
            levelConfig.ShapeVariants = list.ToArray();
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void ClearAllVariants()
        {
            if (EditorUtility.DisplayDialog("确认", "确定要清空所有形状变体吗？", "确定", "取消"))
            {
                Undo.RecordObject(levelConfig, "Clear All Variants");
                levelConfig.ShapeVariants = null;
                EditorUtility.SetDirty(levelConfig);
            }
        }

        private void DrawRoundsSection()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            EditorGUILayout.BeginHorizontal();
            showRounds = EditorGUILayout.Foldout(showRounds, "📋 轮次配置", true);
            int count = levelConfig.Rounds?.Length ?? 0;
            EditorGUILayout.LabelField($"({count}个)", EditorStyles.miniLabel, GUILayout.Width(50));
            if (GUILayout.Button("+ 随机池", GUILayout.Width(60)))
            {
                AddRound(0);
            }
            if (GUILayout.Button("+ 新轮次", GUILayout.Width(60)))
            {
                int nextRound = levelConfig.MaxRoundNumber + 1;
                AddRound(nextRound);
            }
            if (GUILayout.Button("快捷", GUILayout.Width(40)))
            {
                ShowRoundsQuickMenu();
            }
            EditorGUILayout.EndHorizontal();
            
            if (showRounds && levelConfig.Rounds != null && levelConfig.Rounds.Length > 0)
            {
                roundsScrollPos = EditorGUILayout.BeginScrollView(roundsScrollPos, GUILayout.MaxHeight(250));
                
                // 排序：先显示轮次(1,2,3...)，最后显示随机池(0)
                var sortedIndices = new List<int>();
                for (int i = 0; i < levelConfig.Rounds.Length; i++)
                    sortedIndices.Add(i);
                sortedIndices.Sort((a, b) => {
                    int ra = levelConfig.Rounds[a].RoundNumber;
                    int rb = levelConfig.Rounds[b].RoundNumber;
                    if (ra == 0) return 1;
                    if (rb == 0) return -1;
                    return ra.CompareTo(rb);
                });
                
                foreach (int i in sortedIndices)
                {
                    DrawRoundEntry(i);
                }
                EditorGUILayout.EndScrollView();
            }
            
            EditorGUILayout.EndVertical();
        }
        
        private void DrawRoundEntry(int roundIndex)
        {
            var round = levelConfig.Rounds[roundIndex];
            if (round == null) return;
            
            string title = round.RoundNumber == 0 ? "🎲 随机池" : $"📋 第 {round.RoundNumber} 轮";
            Color bgColor = round.RoundNumber == 0 ? new Color(0.3f, 0.5f, 0.7f, 0.3f) : new Color(0.3f, 0.7f, 0.3f, 0.3f);
            
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            // 标题行
            Rect headerRect = EditorGUILayout.BeginHorizontal();
            EditorGUI.DrawRect(new Rect(headerRect.x, headerRect.y, headerRect.width, 20), bgColor);
            
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel, GUILayout.Height(18));
            
            int ruleCount = round.SpawnRules?.Length ?? 0;
            EditorGUILayout.LabelField($"({ruleCount}个)", EditorStyles.miniLabel, GUILayout.Width(40));
            int specialRuleCount = CountSpecialSpawnRules(round);
            EditorGUILayout.LabelField(
                new GUIContent($"★特殊 {specialRuleCount}", "统计本轮 SpawnRules 引用的、已配置 SpecialBlocks 的形状变体数量"),
                EditorStyles.miniLabel,
                GUILayout.Width(70));
            
            if (GUILayout.Button("+", GUILayout.Width(22), GUILayout.Height(18)))
            {
                AddSpawnRule(roundIndex);
            }
            if (GUILayout.Button("X", GUILayout.Width(22), GUILayout.Height(18)))
            {
                RemoveRound(roundIndex);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                return;
            }
            EditorGUILayout.EndHorizontal();
            
            // 绘制规则
            if (round.SpawnRules != null)
            {
                for (int i = 0; i < round.SpawnRules.Length; i++)
                {
                    DrawSpawnRuleEntry(roundIndex, i, round.RoundNumber == 0);
                }
            }
            
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(2);
        }
        
        private void DrawSpawnRuleEntry(int roundIndex, int ruleIndex, bool showWeight)
        {
            var round = levelConfig.Rounds[roundIndex];
            var rule = round.SpawnRules[ruleIndex];
            if (rule == null) return;
            
            EditorGUILayout.BeginHorizontal();
            
            // 形状预览
                var variant = levelConfig.GetVariant(rule.VariantId);
                if (variant != null)
                {
                    DrawVariantShapePreview(variant);
                    int specialCount = variant.SpecialBlocks?.Length ?? 0;
                    string specialTooltip = specialCount > 0
                    ? string.Join(", ", Array.ConvertAll(variant.SpecialBlocks,
                        config => GetSpecialBlockDisplayName(config?.BlockTypeId)))
                    : "此变体未配置 SpecialBlocks；生成时只会出现普通方块";
                EditorGUILayout.LabelField(
                    new GUIContent(specialCount > 0 ? $"★{specialCount}" : "普通", specialTooltip),
                    EditorStyles.miniLabel,
                    GUILayout.Width(42));
            }
            else
            {
                // 无效变体时显示占位
                Rect placeholderRect = GUILayoutUtility.GetRect(30, 22, GUILayout.Width(30));
                EditorGUI.DrawRect(placeholderRect, new Color(0.3f, 0.2f, 0.2f));
                GUI.Label(placeholderRect, "?", new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.red }
                });
            }
            
            // 变体选择
            string[] variantIds = levelConfig.GetAllVariantIds();
            if (variantIds.Length == 0)
            {
                EditorGUILayout.LabelField("请先添加形状变体", EditorStyles.miniLabel);
            }
            else
            {
                int currentIndex = System.Array.IndexOf(variantIds, rule.VariantId);
                if (currentIndex < 0) currentIndex = 0;
                
                EditorGUI.BeginChangeCheck();
                int newIndex = EditorGUILayout.Popup(currentIndex, variantIds, GUILayout.Width(100));
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(levelConfig, "Change Variant");
                    rule.VariantId = variantIds[newIndex];
                    EditorUtility.SetDirty(levelConfig);
                }
            }
            
            // 权重（仅随机池显示）
            if (showWeight)
            {
                EditorGUILayout.LabelField("W:", GUILayout.Width(18));
                EditorGUI.BeginChangeCheck();
                int newWeight = EditorGUILayout.IntField(rule.Weight, GUILayout.Width(30));
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(levelConfig, "Change Weight");
                    rule.Weight = Mathf.Max(1, newWeight);
                    EditorUtility.SetDirty(levelConfig);
                }
            }
            
            // 删除按钮
            if (GUILayout.Button("X", GUILayout.Width(22)))
            {
                RemoveSpawnRule(roundIndex, ruleIndex);
                EditorGUILayout.EndHorizontal();
                return;
            }
            
            EditorGUILayout.EndHorizontal();
        }

        private int CountSpecialSpawnRules(RoundConfig round)
        {
            if (round?.SpawnRules == null)
                return 0;

            int count = 0;
            foreach (var rule in round.SpawnRules)
            {
                var variant = rule == null ? null : levelConfig.GetVariant(rule.VariantId);
                if (variant?.SpecialBlocks != null && variant.SpecialBlocks.Length > 0)
                    count++;
            }
            return count;
        }
        
        private void AddRound(int roundNumber)
        {
            // 检查是否已存在
            if (levelConfig.Rounds != null)
            {
                foreach (var r in levelConfig.Rounds)
                {
                    if (r.RoundNumber == roundNumber)
                    {
                        EditorUtility.DisplayDialog("提示", $"轮次 {roundNumber} 已存在", "确定");
                        return;
                    }
                }
            }
            
            Undo.RecordObject(levelConfig, "Add Round");
            var list = levelConfig.Rounds != null ? new List<RoundConfig>(levelConfig.Rounds) : new List<RoundConfig>();
            list.Add(new RoundConfig
            {
                RoundNumber = roundNumber,
                SpawnRules = new SpawnRule[0]
            });
            levelConfig.Rounds = list.ToArray();
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void RemoveRound(int index)
        {
            Undo.RecordObject(levelConfig, "Remove Round");
            var list = new List<RoundConfig>(levelConfig.Rounds);
            list.RemoveAt(index);
            levelConfig.Rounds = list.Count > 0 ? list.ToArray() : null;
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void AddSpawnRule(int roundIndex)
        {
            Undo.RecordObject(levelConfig, "Add Spawn Rule");
            var round = levelConfig.Rounds[roundIndex];
            var list = round.SpawnRules != null ? new List<SpawnRule>(round.SpawnRules) : new List<SpawnRule>();
            
            string defaultVariantId = "";
            if (levelConfig.ShapeVariants != null && levelConfig.ShapeVariants.Length > 0)
                defaultVariantId = levelConfig.ShapeVariants[0].VariantId;
            
            list.Add(new SpawnRule
            {
                VariantId = defaultVariantId,
                Weight = 1
            });
            round.SpawnRules = list.ToArray();
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void RemoveSpawnRule(int roundIndex, int ruleIndex)
        {
            Undo.RecordObject(levelConfig, "Remove Spawn Rule");
            var round = levelConfig.Rounds[roundIndex];
            var list = new List<SpawnRule>(round.SpawnRules);
            list.RemoveAt(ruleIndex);
            round.SpawnRules = list.Count > 0 ? list.ToArray() : null;
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void ShowRoundsQuickMenu()
        {
            GenericMenu menu = new GenericMenu();
            
            menu.AddItem(new GUIContent("将所有变体添加到随机池"), false, AddAllVariantsToRandomPool);
            menu.AddItem(new GUIContent("将所有变体添加到新轮次"), false, AddAllVariantsToNewRound);
            menu.AddSeparator("");
            
            // 批量删除选项
            menu.AddItem(new GUIContent("🗑️ 批量删除/清空所有轮次配置"), false, ClearAllRounds);
            menu.AddItem(new GUIContent("🗑️ 批量删除/只保留随机池"), false, KeepOnlyRandomPool);
            menu.AddItem(new GUIContent("🗑️ 批量删除/删除随机池"), false, DeleteRandomPool);
            menu.AddItem(new GUIContent("🗑️ 批量删除/删除所有指定轮次（保留随机池）"), false, DeleteAllSpecificRounds);
            
            // 按轮次删除
            if (levelConfig.Rounds != null && levelConfig.Rounds.Length > 0)
            {
                menu.AddSeparator("🗑️ 批量删除/");
                foreach (var round in levelConfig.Rounds)
                {
                    if (round == null) continue;
                    int roundNum = round.RoundNumber;
                    string label = roundNum == 0 ? "删除随机池" : $"删除第 {roundNum} 轮";
                    menu.AddItem(new GUIContent($"🗑️ 批量删除/{label}"), false, () => DeleteSpecificRound(roundNum));
                }
            }
            
            menu.AddSeparator("");
            
            // 清理无效引用
            menu.AddItem(new GUIContent("🧹 清理无效的变体引用"), false, CleanInvalidVariantReferences);
            
            menu.ShowAsContext();
        }
        
        private void KeepOnlyRandomPool()
        {
            if (levelConfig.Rounds == null || levelConfig.Rounds.Length == 0) return;
            
            var randomPool = System.Array.Find(levelConfig.Rounds, r => r != null && r.RoundNumber == 0);
            if (randomPool == null)
            {
                EditorUtility.DisplayDialog("提示", "没有随机池配置", "确定");
                return;
            }
            
            int deleteCount = levelConfig.Rounds.Length - 1;
            if (deleteCount == 0)
            {
                EditorUtility.DisplayDialog("提示", "只有随机池，无需删除", "确定");
                return;
            }
            
            if (!EditorUtility.DisplayDialog("确认", $"确定要删除 {deleteCount} 个指定轮次，只保留随机池吗？", "确定", "取消"))
                return;
            
            Undo.RecordObject(levelConfig, "Keep Only Random Pool");
            levelConfig.Rounds = new RoundConfig[] { randomPool };
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void DeleteRandomPool()
        {
            if (levelConfig.Rounds == null || levelConfig.Rounds.Length == 0) return;
            
            var list = new List<RoundConfig>(levelConfig.Rounds);
            int removed = list.RemoveAll(r => r != null && r.RoundNumber == 0);
            
            if (removed == 0)
            {
                EditorUtility.DisplayDialog("提示", "没有随机池配置", "确定");
                return;
            }
            
            Undo.RecordObject(levelConfig, "Delete Random Pool");
            levelConfig.Rounds = list.Count > 0 ? list.ToArray() : null;
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void DeleteAllSpecificRounds()
        {
            if (levelConfig.Rounds == null || levelConfig.Rounds.Length == 0) return;
            
            var list = new List<RoundConfig>(levelConfig.Rounds);
            int removed = list.RemoveAll(r => r != null && r.RoundNumber > 0);
            
            if (removed == 0)
            {
                EditorUtility.DisplayDialog("提示", "没有指定轮次配置", "确定");
                return;
            }
            
            if (!EditorUtility.DisplayDialog("确认", $"确定要删除 {removed} 个指定轮次吗？", "确定", "取消"))
                return;
            
            Undo.RecordObject(levelConfig, "Delete All Specific Rounds");
            levelConfig.Rounds = list.Count > 0 ? list.ToArray() : null;
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void DeleteSpecificRound(int roundNumber)
        {
            if (levelConfig.Rounds == null || levelConfig.Rounds.Length == 0) return;
            
            var list = new List<RoundConfig>(levelConfig.Rounds);
            int removed = list.RemoveAll(r => r != null && r.RoundNumber == roundNumber);
            
            if (removed == 0)
            {
                EditorUtility.DisplayDialog("提示", $"没有找到轮次 {roundNumber}", "确定");
                return;
            }
            
            Undo.RecordObject(levelConfig, $"Delete Round {roundNumber}");
            levelConfig.Rounds = list.Count > 0 ? list.ToArray() : null;
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void CleanInvalidVariantReferences()
        {
            if (levelConfig.Rounds == null || levelConfig.Rounds.Length == 0)
            {
                EditorUtility.DisplayDialog("提示", "没有轮次配置", "确定");
                return;
            }
            
            // 收集所有有效的变体ID
            var validIds = new HashSet<string>();
            if (levelConfig.ShapeVariants != null)
            {
                foreach (var v in levelConfig.ShapeVariants)
                {
                    if (v != null && !string.IsNullOrEmpty(v.VariantId))
                        validIds.Add(v.VariantId);
                }
            }
            
            int totalRemoved = 0;
            Undo.RecordObject(levelConfig, "Clean Invalid Variant References");
            
            foreach (var round in levelConfig.Rounds)
            {
                if (round?.SpawnRules == null) continue;
                
                var rules = new List<SpawnRule>(round.SpawnRules);
                int removed = rules.RemoveAll(r => r == null || string.IsNullOrEmpty(r.VariantId) || !validIds.Contains(r.VariantId));
                totalRemoved += removed;
                round.SpawnRules = rules.ToArray();
            }
            
            if (totalRemoved == 0)
            {
                EditorUtility.DisplayDialog("提示", "没有发现无效的变体引用", "确定");
                return;
            }
            
            EditorUtility.SetDirty(levelConfig);
            EditorUtility.DisplayDialog("完成", $"已清理 {totalRemoved} 个无效的变体引用", "确定");
        }
        
        private void AddAllVariantsToRandomPool()
        {
            if (levelConfig.ShapeVariants == null || levelConfig.ShapeVariants.Length == 0)
            {
                EditorUtility.DisplayDialog("提示", "请先添加形状变体", "确定");
                return;
            }
            
            Undo.RecordObject(levelConfig, "Add All Variants to Random Pool");
            
            // 确保随机池存在
            var rounds = levelConfig.Rounds != null ? new List<RoundConfig>(levelConfig.Rounds) : new List<RoundConfig>();
            var randomPool = rounds.Find(r => r.RoundNumber == 0);
            
            if (randomPool == null)
            {
                randomPool = new RoundConfig { RoundNumber = 0, SpawnRules = new SpawnRule[0] };
                rounds.Add(randomPool);
            }
            
            var rules = randomPool.SpawnRules != null ? new List<SpawnRule>(randomPool.SpawnRules) : new List<SpawnRule>();
            
            foreach (var variant in levelConfig.ShapeVariants)
            {
                if (variant == null) continue;
                
                // 检查是否已存在
                if (rules.Exists(r => r.VariantId == variant.VariantId)) continue;
                
                rules.Add(new SpawnRule
                {
                    VariantId = variant.VariantId,
                    Weight = 1
                });
            }
            
            randomPool.SpawnRules = rules.ToArray();
            levelConfig.Rounds = rounds.ToArray();
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void AddAllVariantsToNewRound()
        {
            if (levelConfig.ShapeVariants == null || levelConfig.ShapeVariants.Length == 0)
            {
                EditorUtility.DisplayDialog("提示", "请先添加形状变体", "确定");
                return;
            }
            
            Undo.RecordObject(levelConfig, "Add All Variants to New Round");
            
            int nextRound = levelConfig.MaxRoundNumber + 1;
            var rounds = levelConfig.Rounds != null ? new List<RoundConfig>(levelConfig.Rounds) : new List<RoundConfig>();
            
            var rules = new List<SpawnRule>();
            foreach (var variant in levelConfig.ShapeVariants)
            {
                if (variant == null) continue;
                rules.Add(new SpawnRule
                {
                    VariantId = variant.VariantId,
                    Weight = 1
                });
            }
            
            rounds.Add(new RoundConfig
            {
                RoundNumber = nextRound,
                SpawnRules = rules.ToArray()
            });
            
            levelConfig.Rounds = rounds.ToArray();
            EditorUtility.SetDirty(levelConfig);
        }
        
        private void ClearAllRounds()
        {
            if (EditorUtility.DisplayDialog("确认", "确定要清空所有轮次配置吗？", "确定", "取消"))
            {
                Undo.RecordObject(levelConfig, "Clear All Rounds");
                levelConfig.Rounds = null;
                EditorUtility.SetDirty(levelConfig);
            }
        }

        #endregion
    }
}

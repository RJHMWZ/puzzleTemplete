using UnityEngine;
using System.Collections.Generic;

namespace BlockPuzzle.Configs
{
    /// <summary>
    /// 形状获取模式
    /// </summary>
    public enum ShapeFetchMode
    {
        /// <summary>
        /// 流式：放一个取一个，指定轮次不足时从随机池补充
        /// </summary>
        Stream,
        
        /// <summary>
        /// 批次：每次取固定数量（=自动填充Grid数），当前批次全部放置后再取下一批
        /// </summary>
        Batch
    }
    
    [CreateAssetMenu(fileName = "Level", menuName = "BlockPuzzle/Level")]
    public class LevelConfig : ScriptableObject
    {
        public string LevelId;
        public string LevelName;

        [Header("特殊关卡 JSON")]
        [HideInInspector]
        [TextArea(8, 40)]
        [Tooltip("可粘贴/导出的完整特殊关卡 JSON。编辑器只修改已知字段，并保留 rounds、isCheckDie 及未知字段。")]
        public string SpecialMechanicJson;

        [HideInInspector] public bool EnableSpecialMechanics;

        [Header("方块类型集合")]
        public BlockTypeCollection BlockTypeCollection;

        // External JSON may add display-only block types to the runtime collection. Random
        // shapes must still use only the block types that were authored in this Level.
        [System.NonSerialized] public string[] RuntimeRandomBlockTypeIds;

        [Header("棋盘配置")]
        public GridConfigEntry[] GridConfigs;

        [Header("形状模板库")]
        public ShapeLibrary ShapeLibrary;
        
        [Header("形状变体库")]
        [Tooltip("定义形状+颜色的组合，可被轮次配置复用")]
        public ShapeVariant[] ShapeVariants;
        
        [Header("轮次配置")]
        [Tooltip("RoundNumber=0为随机池，RoundNumber>0为指定轮次")]
        public RoundConfig[] Rounds;
        
        [Header("布局切换")]
        [Tooltip("启用后，全消时切换到下一个棋盘布局")]
        public bool EnableLayoutProgression = false;
        
        [Header("形状获取模式")]
        [Tooltip("流式：放一个取一个，不足时从随机池补充\n批次：每次取固定数量，当前批次全部放置后再取下一批")]
        public ShapeFetchMode ShapeFetchMode = ShapeFetchMode.Stream;
        
        [Tooltip("批次模式下，是否在指定轮次不足时从随机池补充（仅批次模式有效）")]
        public bool FillBatchFromRandomPool = false;
        
        [Header("游戏失败检测")]
        [Tooltip("是否启用游戏失败检测（检测无方块可放置）。多Grid交互等特殊玩法可关闭")]
        public bool EnableGameOverCheck = true;
        
        [Header("步数限制")]
        [Tooltip("是否启用步数限制玩法")]
        public bool EnableStepLimit = false;
        
        [Tooltip("关卡步数限制（仅当启用步数限制时有效）")]
        public int StepLimit = 0;

        [Header("试玩提前结束")]
        [Tooltip("是否在达到独立试玩步数后提前进入尾卡；不会改变关卡总步数显示")]
        public bool EnableEarlyEndStepLimit = false;

        [Tooltip("成功放置多少步后提前进入尾卡（仅当启用试玩提前结束时有效）")]
        public int EarlyEndStepLimit = 0;
        
        [Header("收集目标")]
        [Tooltip("收集目标列表，全部完成即通关。为空则无通关条件")]
        public CollectionGoal[] CollectionGoals;
        
        [Header("主题配置")]
        [Tooltip("主题色配置，为空则不启用主题色切换")]
        public ThemeConfig ThemeConfig;
        
        // 缓存，避免每次查询都遍历
        private Dictionary<string, ShapeVariant> _variantCache;
        private Dictionary<int, RoundConfig> _roundCache;
        
        /// <summary>
        /// 构建缓存索引
        /// </summary>
        public void BuildCache()
        {
            _variantCache = new Dictionary<string, ShapeVariant>();
            if (ShapeVariants != null)
            {
                foreach (var variant in ShapeVariants)
                {
                    if (variant != null && !string.IsNullOrEmpty(variant.VariantId))
                        _variantCache[variant.VariantId] = variant;
                }
            }
            
            _roundCache = new Dictionary<int, RoundConfig>();
            if (Rounds != null)
            {
                foreach (var round in Rounds)
                {
                    if (round != null)
                        _roundCache[round.RoundNumber] = round;
                }
            }
        }
        
        /// <summary>
        /// 获取形状变体
        /// </summary>
        public ShapeVariant GetVariant(string variantId)
        {
            if (string.IsNullOrEmpty(variantId)) return null;
            
            // 优先使用缓存
            if (_variantCache != null && _variantCache.TryGetValue(variantId, out var cached))
                return cached;
            
            // 回退到遍历
            if (ShapeVariants != null)
            {
                foreach (var variant in ShapeVariants)
                {
                    if (variant != null && variant.VariantId == variantId)
                        return variant;
                }
            }
            return null;
        }
        
        /// <summary>
        /// 获取指定轮次配置
        /// </summary>
        public RoundConfig GetRoundConfig(int roundNumber)
        {
            // 优先使用缓存
            if (_roundCache != null && _roundCache.TryGetValue(roundNumber, out var cached))
                return cached;
            
            // 回退到遍历
            if (Rounds != null)
            {
                foreach (var round in Rounds)
                {
                    if (round != null && round.RoundNumber == roundNumber)
                        return round;
                }
            }
            return null;
        }
        
        /// <summary>
        /// 获取随机池配置（RoundNumber=0）
        /// </summary>
        public RoundConfig GetRandomPoolConfig()
        {
            return GetRoundConfig(0);
        }
        
        /// <summary>
        /// 获取最大轮次编号
        /// </summary>
        public int MaxRoundNumber
        {
            get
            {
                if (Rounds == null) return 0;
                int max = 0;
                foreach (var round in Rounds)
                {
                    if (round != null && round.RoundNumber > max)
                        max = round.RoundNumber;
                }
                return max;
            }
        }
        
        /// <summary>
        /// 是否有收集目标
        /// </summary>
        public bool HasCollectionGoals => CollectionGoals != null && CollectionGoals.Length > 0;
        
        /// <summary>
        /// 检查指定轮次是否有形状
        /// </summary>
        public bool HasRoundShapes(int roundNumber)
        {
            var round = GetRoundConfig(roundNumber);
            return round != null && round.SpawnRules != null && round.SpawnRules.Length > 0;
        }
        
        /// <summary>
        /// 获取所有变体ID
        /// </summary>
        public string[] GetAllVariantIds()
        {
            if (ShapeVariants == null) return new string[0];
            var ids = new List<string>();
            foreach (var v in ShapeVariants)
            {
                if (v != null && !string.IsNullOrEmpty(v.VariantId))
                    ids.Add(v.VariantId);
            }
            return ids.ToArray();
        }

        
        #region Layout Methods
        
        /// <summary>
        /// 获取所有槽位ID
        /// </summary>
        public List<string> GetAllSlotIds()
        {
            // Preserve the serialized GridConfigs order.  The candidate queue
            // is bound to the same order when SceneInitializer creates boards;
            // HashSet enumeration is not a stable contract across Editor,
            // Mono/WebGL and IL2CPP, so using it here can swap B/C/D slots and
            // make the rendered queue disagree with the configured queue.
            var result = new List<string>();
            var seen = new HashSet<string>();
            if (GridConfigs != null)
            {
                foreach (var grid in GridConfigs)
                {
                    if (!string.IsNullOrEmpty(grid.SlotId) && seen.Add(grid.SlotId))
                        result.Add(grid.SlotId);
                }
            }
            return result;
        }
        
        /// <summary>
        /// 获取指定槽位的指定布局序号的棋盘
        /// </summary>
        public GridConfigEntry GetGridForSlot(string slotId, int layoutIndex)
        {
            if (GridConfigs == null) return null;
            
            foreach (var grid in GridConfigs)
            {
                if (grid.SlotId == slotId && grid.LayoutIndex == layoutIndex)
                    return grid;
            }
            return null;
        }
        
        /// <summary>
        /// 获取指定槽位的初始棋盘（LayoutIndex=0）
        /// </summary>
        public GridConfigEntry GetInitialGridForSlot(string slotId)
        {
            return GetGridForSlot(slotId, 0);
        }
        
        /// <summary>
        /// 获取所有初始棋盘（每个槽位的LayoutIndex=0）
        /// </summary>
        public List<GridConfigEntry> GetAllInitialGrids()
        {
            var result = new List<GridConfigEntry>();
            var slotIds = GetAllSlotIds();
            
            foreach (var slotId in slotIds)
            {
                var grid = GetInitialGridForSlot(slotId);
                if (grid != null)
                    result.Add(grid);
            }
            return result;
        }
        
        /// <summary>
        /// 获取指定槽位的最大布局序号
        /// </summary>
        public int GetMaxLayoutIndexForSlot(string slotId)
        {
            if (GridConfigs == null) return 0;
            int max = 0;
            foreach (var grid in GridConfigs)
            {
                if (grid.SlotId == slotId && grid.LayoutIndex > max)
                    max = grid.LayoutIndex;
            }
            return max;
        }
        
        /// <summary>
        /// 获取指定槽位的所有布局（按LayoutIndex排序）
        /// </summary>
        public List<GridConfigEntry> GetAllLayoutsForSlot(string slotId)
        {
            var result = new List<GridConfigEntry>();
            if (GridConfigs == null) return result;
            
            foreach (var grid in GridConfigs)
            {
                if (grid.SlotId == slotId)
                    result.Add(grid);
            }
            
            result.Sort((a, b) => a.LayoutIndex.CompareTo(b.LayoutIndex));
            return result;
        }
        
        #endregion
    }

    
    #region 新的分层结构
    
    /// <summary>
    /// 形状颜色模式
    /// </summary>
    public enum ShapeColorMode
    {
        UseTemplateColors,  // 使用模板自带颜色
        SingleColor,        // 单色（指定颜色）
        RandomSingleColor,  // 随机单色（运行时随机选一个颜色，所有方块同色）
        RandomPerBlock      // 每个方块随机颜色
    }
    
    /// <summary>
    /// 特殊方块配置 - 定义单个特殊方块的类型、数量和概率
    /// </summary>
    [System.Serializable]
    public class SpecialBlockConfig
    {
        [Tooltip("特殊方块的类型ID")]
        public string BlockTypeId;
        
        [Tooltip("该类型特殊方块的数量")]
        public int Count = 1;
        
        [Tooltip("出现概率（0-1）")]
        [Range(0f, 1f)]
        public float Chance = 1f;

        [Tooltip("BlockGroup 飞出的四个普通方块颜色，0 为随机，1-7 对应关卡编辑器的颜色顺序")]
        public int[] BlockGroupVariants = { 0, 0, 0, 0 };
    }
    
    /// <summary>
    /// 形状变体 - 形状模板 + 颜色配置的组合，可复用
    /// </summary>
    [System.Serializable]
    public class ShapeVariant
    {
        [Tooltip("变体ID，如 L_Red, T_Rainbow")]
        public string VariantId;
        
        [Tooltip("显示名称")]
        public string DisplayName;
        
        [Tooltip("形状模板ID（来自ShapeLibrary）")]
        public string TemplateId;
        
        [Tooltip("颜色模式")]
        public ShapeColorMode ColorMode = ShapeColorMode.SingleColor;
        
        [Tooltip("方块类型ID（SingleColor模式使用）")]
        public string BlockTypeId;
        
        [Tooltip("随机颜色池（Random模式使用，为空则从所有颜色中随机）")]
        public string[] RandomColorPool;
        
        [Header("特殊方块设置")]
        [Tooltip("特殊方块配置列表（支持多种特殊方块）")]
        public SpecialBlockConfig[] SpecialBlocks;
        
        /// <summary>
        /// 是否启用特殊方块
        /// </summary>
        public bool HasSpecialBlocks => SpecialBlocks != null && SpecialBlocks.Length > 0;
    }
    
    /// <summary>
    /// 出现规则 - 控制形状变体的出现方式
    /// </summary>
    [System.Serializable]
    public class SpawnRule
    {
        [Tooltip("引用的形状变体ID")]
        public string VariantId;
        
        [Tooltip("随机权重（越大越容易被选中，仅对随机池有效）")]
        public int Weight = 1;
    }
    
    /// <summary>
    /// 轮次配置 - 管理一个轮次内的形状出现规则
    /// </summary>
    [System.Serializable]
    public class RoundConfig
    {
        [Tooltip("轮次编号：0=随机池，1/2/3...=第N轮")]
        public int RoundNumber;
        
        [Tooltip("该轮次的形状出现规则")]
        public SpawnRule[] SpawnRules;
        
        /// <summary>
        /// 获取总权重
        /// </summary>
        public int TotalWeight
        {
            get
            {
                if (SpawnRules == null) return 0;
                int total = 0;
                foreach (var rule in SpawnRules)
                    total += Mathf.Max(1, rule.Weight);
                return total;
            }
        }
    }
    
    /// <summary>
    /// 收集目标 - 定义需要收集的方块类型及数量
    /// </summary>
    [System.Serializable]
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
            get => GoalIconSprite != null ? GoalIconSprite : (FlyIconSprite != null ? FlyIconSprite : CustomGoalIcon);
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
            Sprite icon = GoalIconSprite != null ? GoalIconSprite : (CustomGoalIcon != null ? CustomGoalIcon : null);
            if (icon != null)
                return icon;

            if (collection == null || string.IsNullOrEmpty(BlockTypeId))
                return null;

            return collection.GetType(BlockTypeId)?.Sprite;
        }

        public Sprite GetFlyIconSprite(BlockTypeCollection collection)
        {
            Sprite icon = FlyIconSprite != null ? FlyIconSprite : GetGoalIconSprite(null);
            if (icon != null)
                return icon;

            if (collection == null || string.IsNullOrEmpty(BlockTypeId))
                return null;

            return collection.GetType(BlockTypeId)?.Sprite;
        }
    }
    
    #endregion

    [System.Serializable]
    public class GridConfigEntry
    {
        [Tooltip("棋盘槽位ID：标识这个棋盘属于哪个位置（如 A, B, Main 等）")]
        public string SlotId = "Main";
        
        [Tooltip("布局序号：同一SlotId内的切换顺序，0=初始，1=第1次全消后...")]
        public int LayoutIndex = 0;
        
        public GridConfig Config;
        public Vector2 ScreenPosition;      // 在屏幕上的位置
        public string GridName;             // 棋盘名称（用于标识）

        [Header("背景设置")]
        [Tooltip("棋盘背景图（用于SpriteRenderer）")]
        public Sprite BackgroundSprite;
        
        [Tooltip("棋盘背景图片独立缩放（不影响棋盘本身大小，仅改变背景图）")]
        public Vector2 BoardImageScale = Vector2.one;

        [Header("初始方块布局")]
        public InitialBlockData[] InitialBlocks;  // 初始方块数据

        [Header("格子状态")]
        public CellStateData[] CellStates;        // 格子状态（可用/不可用/锁定）

        [Header("响应式布局")]
        [Tooltip("多方向布局数据，为空时使用ScreenPosition作为默认")]
        public OrientationLayoutData[] OrientationLayouts;

        /// <summary>
        /// 获取指定方向的布局数据
        /// </summary>
        /// <param name="orientation">目标屏幕方向</param>
        /// <returns>对应方向的布局数据，无配置时返回使用ScreenPosition的默认布局</returns>
        public OrientationLayoutData GetLayoutForOrientation(BlockPuzzle.Systems.ScreenOrientationType orientation)
        {
            // 优先查找指定方向的布局
            if (OrientationLayouts != null)
            {
                foreach (var layout in OrientationLayouts)
                {
                    if (layout != null && layout.Orientation == orientation)
                        return layout;
                }
            }

            // 回退：使用现有ScreenPosition创建默认布局
            return new OrientationLayoutData
            {
                Orientation = orientation,
                ScreenPosition = ScreenPosition,
                FitToArea = Config?.FitToArea ?? new Vector2(400, 400),
                ScaleFactor = 1.0f
            };
        }

        /// <summary>
        /// 检查是否有指定方向的布局配置
        /// </summary>
        /// <param name="orientation">目标屏幕方向</param>
        /// <returns>是否存在指定方向的布局配置</returns>
        public bool HasLayoutForOrientation(BlockPuzzle.Systems.ScreenOrientationType orientation)
        {
            if (OrientationLayouts == null) return false;
            foreach (var layout in OrientationLayouts)
            {
                if (layout != null && layout.Orientation == orientation)
                    return true;
            }
            return false;
        }
    }

    /// <summary>
    /// 初始方块数据 - 用于在关卡编辑器中预设方块
    /// </summary>
    [System.Serializable]
    public class InitialBlockData
    {
        public Vector2Int Position;           // 格子位置
        public string BlockTypeId;            // 方块类型ID（使用ID引用）
        public int GroupId;                   // 分组ID（0表示单独方块，相同ID的方块属于同一组）
        
        [Tooltip("是否使用随机颜色")]
        public bool UseRandomColor = false;   // 是否随机颜色
        
        [Tooltip("随机颜色池（为空则从所有颜色中随机）")]
        public string[] RandomColorPool;      // 随机颜色池
        
        /// <summary>
        /// 获取方块类型（运行时解析）
        /// </summary>
        public BlockTypeData GetBlockType(BlockTypeCollection collection)
        {
            if (collection != null && !string.IsNullOrEmpty(BlockTypeId))
                return collection.GetType(BlockTypeId);
            return null;
        }
        
        /// <summary>
        /// 获取实际使用的颜色ID（处理随机逻辑）
        /// </summary>
        public string GetActualBlockTypeId(BlockTypeCollection collection, System.Random random = null)
        {
            if (!UseRandomColor)
                return BlockTypeId;
            
            if (collection == null)
                return BlockTypeId;
            
            random = random ?? new System.Random();
            
            if (RandomColorPool != null && RandomColorPool.Length > 0)
                return RandomColorPool[random.Next(RandomColorPool.Length)];
            
            var allTypes = collection.GetAllTypes();
            if (allTypes != null && allTypes.Length > 0)
                return allTypes[random.Next(allTypes.Length)].TypeId;
            
            return BlockTypeId;
        }
    }

    /// <summary>
    /// 格子状态数据 - 用于设置不可用或锁定的格子
    /// </summary>
    [System.Serializable]
    public class CellStateData
    {
        public Vector2Int Position;           // 格子位置
        public CellStateType State;           // 格子状态
    }

    /// <summary>
    /// 格子状态类型
    /// </summary>
    public enum CellStateType
    {
        Available = 0,      // 可用
        Unavailable = 1,    // 不可用（空洞）
        Locked = 2          // 锁定
    }
}

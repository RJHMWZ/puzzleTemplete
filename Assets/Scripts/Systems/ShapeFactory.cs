using UnityEngine;
using System.Collections.Generic;
using BlockPuzzle.Core;
using BlockPuzzle.Configs;
using BlockPuzzle.Infrastructure;
using MechanicPuzzle.Shared;
using MechanicPuzzle.Preview;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 形状工厂 - 负责从形状变体创建形状实例
    /// </summary>
    public class ShapeFactory
    {
        private readonly LevelConfig levelConfig;
        private readonly IEventBus eventBus;
        private readonly Dictionary<string, BlockTypeData> resolvedSpecialTypes = new Dictionary<string, BlockTypeData>();
        // This is a monotonic budget for the current level: it counts every
        // goal-backed gem that has appeared (initial board, visible queue, or
        // a newly generated candidate).  Collection must not release this
        // budget; otherwise collecting a gem would incorrectly make room for
        // another gem and the total number shown could exceed the goal.
        private readonly Dictionary<string, int> generatedGemCounts = new Dictionary<string, int>();
        private CollectionTracker collectionTracker;

        public ShapeFactory(LevelConfig config, IEventBus eventBus)
        {
            this.levelConfig = config;
            this.eventBus = eventBus;
            config?.BuildCache();
        }

        /// <summary>
        /// Installs the live collection tracker. ChallengeLevel goals are
        /// applied by the mechanic bridge after the base session is created.
        /// </summary>
        public void SetCollectionTracker(CollectionTracker tracker)
        {
            collectionTracker = tracker;
            generatedGemCounts.Clear();
        }

        /// <summary>
        /// Rebuilds the generated-gem budget from cells that are already
        /// visible on the native queue/board. ChallengeLevel applies its
        /// authoritative JSON goals after GameSession has initialized and
        /// prefilled those candidate boards, so the first visible queue must
        /// be included in the same one-way goal budget as later refills.
        /// </summary>
        public void ReconcileGemReservations(IEnumerable<Chessboard> boards)
        {
            generatedGemCounts.Clear();

            if (collectionTracker == null || !collectionTracker.IsInitialized || boards == null)
            {
                return;
            }

            foreach (var board in boards)
            {
                if (board?.Cells == null)
                {
                    continue;
                }

                int width = board.Config != null ? board.Config.Width : board.Cells.GetLength(0);
                int height = board.Config != null ? board.Config.Height : board.Cells.GetLength(1);
                for (int x = 0; x < width; x++)
                {
                    for (int y = 0; y < height; y++)
                    {
                        var cell = board.Cells[x, y];
                        if (cell == null || !cell.CurrentBlock.HasValue || cell.CurrentBlock.Value.Type == null)
                        {
                            continue;
                        }

                        string typeId = cell.CurrentBlock.Value.Type.TypeId;
                        if (!TryParseGemQueueType(typeId, out _))
                        {
                            continue;
                        }

                        var progress = collectionTracker.GetProgress(typeId);
                        if (progress.required <= 0)
                        {
                            continue;
                        }

                        CountGeneratedGem(typeId, 1);
                    }
                }
            }

            if (generatedGemCounts.Count > 0)
            {
                var generatedText = new List<string>();
                foreach (var generated in generatedGemCounts)
                {
                    generatedText.Add(generated.Key + "=" + generated.Value);
                }
                Debug.Log("[ShapeFactory] Reconciled generated gem budget: " +
                    string.Join(", ", generatedText));
            }
        }

        /// <summary>
        /// Removes only candidate-slot gem cells that are already beyond the
        /// authoritative target budget. This repairs a queue that was
        /// serialized or filled before the external ChallengeLevel goals were
        /// installed, while preserving the authored main-board gems.
        /// </summary>
        public int TrimExcessGemQueue(IEnumerable<Chessboard> boards)
        {
            if (collectionTracker == null || !collectionTracker.IsInitialized || boards == null)
            {
                return 0;
            }

            var collection = levelConfig?.BlockTypeCollection;

            var budgetTypes = new List<string>(generatedGemCounts.Keys);
            int replaced = 0;
            foreach (string typeId in budgetTypes)
            {
                if (!TryParseGemQueueType(typeId, out _))
                {
                    continue;
                }

                var progress = collectionTracker.GetProgress(typeId);
                int excess = Mathf.Max(0, generatedGemCounts[typeId] - progress.required);
                if (excess <= 0)
                {
                    continue;
                }

                foreach (var board in boards)
                {
                    if (!IsChallengeCandidateBoard(board) || excess <= 0)
                    {
                        continue;
                    }

                    for (int x = 0; x < board.Config.Width && excess > 0; x++)
                    {
                        for (int y = 0; y < board.Config.Height && excess > 0; y++)
                        {
                            var cell = board.Cells[x, y];
                            if (cell == null || !cell.CurrentBlock.HasValue || cell.CurrentBlock.Value.Type == null
                                || !string.Equals(cell.CurrentBlock.Value.Type.TypeId, typeId, System.StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }

                            BlockTypeData fallback = ResolveQueueFallbackType(collection, board, cell.ShapeId);
                            if (fallback == null || !board.ReplaceBlockBySystem(new Vector2Int(x, y), new Block(fallback)))
                            {
                                continue;
                            }

                            excess--;
                            replaced++;
                        }
                    }
                }
            }

            if (replaced > 0)
            {
                Debug.Log($"[ShapeFactory] Trimmed {replaced} excess ChallengeLevel gem cells from candidate queues.");
            }

            return replaced;
        }

        /// <summary>
        /// Once a gem goal is complete, no matching gem should remain visible
        /// in a candidate queue. The generated budget remains monotonic, so
        /// this cleanup cannot reopen a spawn slot on a later refill.
        /// </summary>
        public int ClearCompletedGemQueue(IEnumerable<Chessboard> boards, string typeId)
        {
            if (collectionTracker == null || !collectionTracker.IsInitialized
                || boards == null || !TryParseGemQueueType(typeId, out _))
            {
                return 0;
            }

            var collection = levelConfig?.BlockTypeCollection;

            var progress = collectionTracker.GetProgress(typeId);
            if (progress.required <= 0 || progress.current < progress.required)
            {
                return 0;
            }

            int replaced = 0;
            foreach (var board in boards)
            {
                if (!IsChallengeCandidateBoard(board))
                {
                    continue;
                }

                for (int x = 0; x < board.Config.Width; x++)
                {
                    for (int y = 0; y < board.Config.Height; y++)
                    {
                        var cell = board.Cells[x, y];
                        if (cell == null || !cell.CurrentBlock.HasValue || cell.CurrentBlock.Value.Type == null
                            || !string.Equals(cell.CurrentBlock.Value.Type.TypeId, typeId, System.StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        BlockTypeData fallback = ResolveQueueFallbackType(collection, board, cell.ShapeId);
                        if (fallback != null && board.ReplaceBlockBySystem(new Vector2Int(x, y), new Block(fallback)))
                        {
                            replaced++;
                        }
                    }
                }
            }

            if (replaced > 0)
            {
                Debug.Log($"[ShapeFactory] Cleared {replaced} completed ChallengeLevel gem cells from candidate queues: {typeId}.");
            }

            return replaced;
        }

        private static bool IsChallengeCandidateBoard(Chessboard board)
        {
            return board != null && board.Config != null
                && board.Config.AutoRefillWhenEmpty
                && board.Config.AllowRemoveShape
                && !board.Config.AllowPlaceShape;
        }

        private BlockTypeData ResolveQueueFallbackType(
            BlockTypeCollection collection,
            Chessboard board,
            int shapeId)
        {
            if (collection == null)
            {
                return null;
            }

            // Keep the slot's existing normal colour where possible. This
            // avoids turning a same-colour candidate into a mixed-colour one
            // merely because its completed gem cell was sanitized.
            if (board?.Cells != null && shapeId != 0)
            {
                for (int x = 0; x < board.Config.Width; x++)
                {
                    for (int y = 0; y < board.Config.Height; y++)
                    {
                        var cell = board.Cells[x, y];
                        if (cell == null || cell.ShapeId != shapeId
                            || !cell.CurrentBlock.HasValue || !cell.CurrentBlock.Value.IsValid)
                        {
                            continue;
                        }

                        string existingTypeId = cell.CurrentBlock.Value.Type.TypeId;
                        if (!TryParseGemQueueType(existingTypeId, out _))
                        {
                            var existing = cell.CurrentBlock.Value.Type;
                            if (existing != null)
                            {
                                return existing;
                            }
                        }
                    }
                }
            }

            return collection.GetType("Green") ?? collection.GetType("Orange");
        }

        /// <summary>
        /// 从形状变体创建形状实例
        /// </summary>
        public Shape CreateFromVariant(ShapeVariant variant, Chessboard sourceChessboard = null)
        {
            if (variant == null)
            {
                Debug.LogWarning("ShapeFactory: Variant is null!");
                return null;
            }

            if (levelConfig?.ShapeLibrary == null)
            {
                Debug.LogWarning("ShapeFactory: ShapeLibrary is null!");
                return null;
            }

            if (levelConfig.BlockTypeCollection == null)
            {
                Debug.LogWarning("ShapeFactory: BlockTypeCollection is null!");
                return null;
            }

            var template = levelConfig.ShapeLibrary.GetTemplate(variant.TemplateId);
            if (template == null)
            {
                Debug.LogWarning($"ShapeFactory: Template '{variant.TemplateId}' not found!");
                return null;
            }

            var shape = CreateWithColorMode(template, variant);

            if (shape != null)
            {
                eventBus?.Publish(new ShapeCreatedEvent(shape, sourceChessboard));
            }

            return shape;
        }
        
        /// <summary>
        /// 通过变体ID创建形状
        /// </summary>
        public Shape CreateFromVariantId(string variantId, Chessboard sourceChessboard = null)
        {
            var variant = levelConfig?.GetVariant(variantId);
            return CreateFromVariant(variant, sourceChessboard);
        }

        /// <summary>
        /// 根据颜色模式创建形状
        /// </summary>
        private Shape CreateWithColorMode(ShapeTemplate template, ShapeVariant variant)
        {
            var collection = levelConfig.BlockTypeCollection;
            int blockCount = template.Offsets?.Length ?? 0;
            if (blockCount == 0) return null;

            BlockTypeData[] colors = null;
            int[][] blockGroupVariantsByIndex = new int[blockCount][];

            // 检查是否有生效的主题，如果有则覆盖颜色
            var themeManager = SceneInitializer.Instance != null ? SceneInitializer.Instance.ThemeManager : null;
            if (themeManager != null && themeManager.CurrentTheme != null && !string.IsNullOrEmpty(themeManager.CurrentTheme.BlockTypeId))
            {
                var themeColor = collection.GetType(themeManager.CurrentTheme.BlockTypeId);
                if (themeColor != null)
                {
                    colors = new BlockTypeData[blockCount];
                    for (int i = 0; i < blockCount; i++)
                        colors[i] = themeColor;

                    if (variant.SpecialBlocks == null || variant.SpecialBlocks.Length == 0)
                        return new Shape(template, colors);
                }
            }

            // A theme supplies the base colour; configured special blocks are
            // still applied below.
            if (colors == null)
            {
                switch (variant.ColorMode)
                {
                    case ShapeColorMode.UseTemplateColors:
                        // 模板颜色已移除，使用单色模式
                        goto case ShapeColorMode.SingleColor;

                    case ShapeColorMode.SingleColor:
                        var singleColor = collection.GetType(variant.BlockTypeId);
                        if (singleColor == null)
                        {
                            Debug.LogWarning($"ShapeFactory: BlockType '{variant.BlockTypeId}' not found!");
                            return null;
                        }
                        colors = new BlockTypeData[blockCount];
                        for (int i = 0; i < blockCount; i++)
                            colors[i] = singleColor;
                        break;

                    case ShapeColorMode.RandomSingleColor:
                        var randomColor = GetRandomBlockType(variant.RandomColorPool);
                        if (randomColor == null)
                        {
                            Debug.LogWarning("ShapeFactory: No valid block type for random color!");
                            return null;
                        }
                        colors = new BlockTypeData[blockCount];
                        for (int i = 0; i < blockCount; i++)
                            colors[i] = randomColor;
                        break;

                    case ShapeColorMode.RandomPerBlock:
                        colors = new BlockTypeData[blockCount];
                        for (int i = 0; i < blockCount; i++)
                            colors[i] = GetRandomBlockType(variant.RandomColorPool);
                        break;

                    default:
                        return null;
                }
            }

            // 处理特殊方块（独立于颜色模式，支持多种特殊方块）。
            // SpecialBlocks are authored on ShapeVariant by the LevelConfig
            // editor's batch-special-block panel.  They must also be honoured
            // by ChallengeLevel; otherwise the data is saved successfully but
            // silently disappears at runtime.
            if (variant.SpecialBlocks != null && variant.SpecialBlocks.Length > 0)
            {
                // 收集所有可用的位置索引
                var availableIndices = new List<int>();
                for (int i = 0; i < blockCount; i++)
                    availableIndices.Add(i);
                
                // 按顺序处理每种特殊方块
                foreach (var specialConfig in variant.SpecialBlocks)
                {
                    if (specialConfig == null || string.IsNullOrEmpty(specialConfig.BlockTypeId))
                        continue;
                    
                    var specialType = ResolveSpecialBlockType(collection, specialConfig.BlockTypeId);
                    if (specialType == null)
                    {
                        Debug.LogWarning($"ShapeFactory: Special block type '{specialConfig.BlockTypeId}' could not be resolved; keeping the normal cell.");
                        continue;
                    }
                    
                    // 最多生成 Count 个，每个位置独立判断概率
                    int generatedCount = 0;
                    int maxCount = Mathf.Min(specialConfig.Count, availableIndices.Count);
                    bool isGoalBackedChallengeGem = TryParseGemQueueType(specialConfig.BlockTypeId, out _);
                    if (isGoalBackedChallengeGem)
                    {
                        // A gem is a goal-backed queue item. Do not create
                        // new gems after its matching 2_n goal is complete;
                        // also cap one candidate by the remaining target.
                        maxCount = LimitGemSpawnToRemainingGoal(
                            specialConfig.BlockTypeId,
                            maxCount);
                    }

                    if (maxCount <= 0)
                    {
                        continue;
                    }
                    
                    // 随机打乱可用位置，然后依次尝试
                    var shuffledIndices = new List<int>(availableIndices);
                    ShuffleList(shuffledIndices);
                    
                    foreach (int idx in shuffledIndices)
                    {
                        if (generatedCount >= maxCount)
                            break;
                        
                        // 每个位置独立判断概率
                        if (Random.value <= specialConfig.Chance)
                        {
                            colors[idx] = specialType;
                            if (specialConfig.BlockTypeId == $"{MechanicBlockTypes.BlockGroup}_1")
                                blockGroupVariantsByIndex[idx] = (int[])specialConfig.BlockGroupVariants?.Clone();
                            availableIndices.Remove(idx);
                            generatedCount++;
                        }
                    }

                    if (generatedCount > 0)
                    {
                        if (isGoalBackedChallengeGem)
                        {
                            CountGeneratedGem(specialConfig.BlockTypeId, generatedCount);
                        }
                        Debug.Log($"[ShapeFactory] Applied queue special type '{specialConfig.BlockTypeId}' count={generatedCount}/{specialConfig.Count} chance={specialConfig.Chance:0.##}");
                    }
                }
            }

            var shape = new Shape(template, colors);
            for (int i = 0; i < blockCount; i++)
            {
                if (blockGroupVariantsByIndex[i] == null) continue;
                Block block = shape.Blocks[i];
                block.BlockGroupVariants = blockGroupVariantsByIndex[i];
                shape.Blocks[i] = block;
            }
            return shape;
        }

        private int LimitGemSpawnToRemainingGoal(string typeId, int requestedCount)
        {
            if (requestedCount <= 0 || collectionTracker == null || !collectionTracker.IsInitialized)
            {
                return requestedCount;
            }

            var progress = collectionTracker.GetProgress(typeId);
            if (progress.required <= 0)
            {
                // A ChallengeLevel gem is only meaningful when the same
                // 2_n type exists in the authoritative collection goals. Do
                // not let a stale/partial queue configuration generate an
                // unbounded stream of gems with no goal budget.
                return 0;
            }

            int generated = generatedGemCounts.TryGetValue(typeId, out int totalGenerated)
                ? Mathf.Max(0, totalGenerated)
                : 0;
            int remaining = Mathf.Max(0, progress.required - generated);
            int allowed = Mathf.Min(requestedCount, remaining);
            if (allowed != requestedCount)
            {
                Debug.Log(
                    $"[ShapeFactory] Gem budget {typeId}: goal={progress.required}, " +
                    $"generated={generated}, remaining={remaining}, requested={requestedCount}, allowed={allowed}");
            }
            return allowed;
        }

        private void CountGeneratedGem(string typeId, int count)
        {
            if (count <= 0 || string.IsNullOrEmpty(typeId))
            {
                return;
            }

            generatedGemCounts[typeId] = generatedGemCounts.TryGetValue(typeId, out int current)
                ? current + count
                : count;
        }

        /// <summary>
        /// Removes budget for a candidate that was never shown in a queue slot
        /// because its generated shape was rejected before placement. Once a
        /// candidate is visible, this method is never called for it.
        /// </summary>
        public void ReleaseGemReservations(Shape shape)
        {
            if (shape?.Blocks == null)
            {
                return;
            }

            foreach (var block in shape.Blocks)
            {
                string typeId = block.Type?.TypeId;
                if (!TryParseGemQueueType(typeId, out _)
                    || !generatedGemCounts.TryGetValue(typeId, out int generated))
                {
                    continue;
                }

                generated--;
                if (generated > 0)
                {
                    generatedGemCounts[typeId] = generated;
                }
                else
                {
                    generatedGemCounts.Remove(typeId);
                }
            }
        }

        private BlockTypeData ResolveSpecialBlockType(
            BlockTypeCollection collection,
            string typeId)
        {
            if (string.IsNullOrEmpty(typeId))
                return null;

            if (!IsClientQueueSpecialType(typeId))
                return collection.GetType(typeId);

            // ChallengeLevel queue specials are limited to the client-supported
            // TargetBlock_* entries, Gem variants and BlockGroup. Other
            // MechanicVisualRegistry IDs describe board-only mechanisms and are
            // intentionally rejected here.
            if (!IsClientQueueSpecialType(typeId))
            {
                Debug.LogWarning(
                    $"ShapeFactory: '{typeId}' is not a client queue element. " +
                    "Use TargetBlock_*, 2_1..2_6 (Gem), or 15_1 (BlockGroup); place other mechanisms in the Challenge board editor.");
                return null;
            }

            if (resolvedSpecialTypes.TryGetValue(typeId, out var cached))
                return cached;

            BlockTypeData resolved = null;

            // Gem visuals live in MechanicVisualRegistry rather than the
            // ordinary BlockTypeCollection. Resolve them from the same asset
            // used by the ChallengeLevel element editor so the queue displays
            // the exact board/collection sprite and keeps the canonical 2_n ID.
            if (TryParseGemQueueType(typeId, out int gemVariant)
                || typeId == $"{MechanicBlockTypes.BlockGroup}_1")
            {
                var registry = Resources.Load<MechanicVisualRegistry>(
                    "Config/Mechanic/MechanicVisualRegistry");
                var gemBlock = typeId == $"{MechanicBlockTypes.BlockGroup}_1"
                    ? MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.BlockGroup, 1)
                    : MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Gem, gemVariant);
                resolved = MechanicVisualResolver.CreateBlockTypeData(
                    registry,
                    levelConfig,
                    gemBlock,
                    typeId);
                if (resolved != null)
                {
                    resolved.TypeId = typeId;
                }
            }

            if (resolved == null)
            {
                resolved = collection?.GetType(typeId);
            }

            // The target collection is intentionally supplemental and may not
            // be merged when a scene starts through the native LevelConfig path.
            // Resolve it directly so TargetBlock_* settings cannot silently
            // become ordinary cells.
            if (resolved == null)
            {
                var targetCollection = Resources.Load<BlockTypeCollection>(
                    "Config/Block/TargetBlockTypeCollection");
                resolved = targetCollection?.GetType(typeId);
            }

            if (resolved != null)
                resolvedSpecialTypes[typeId] = resolved;
            return resolved;
        }

        private static bool IsClientQueueSpecialType(string typeId)
        {
            return !string.IsNullOrEmpty(typeId)
                && (typeId.StartsWith("TargetBlock_", System.StringComparison.OrdinalIgnoreCase)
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
        
        /// <summary>
        /// Fisher-Yates 洗牌算法
        /// </summary>
        private void ShuffleList<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }
        
        /// <summary>
        /// 获取随机不重复的索引数组
        /// </summary>
        private int[] GetRandomIndices(int total, int count)
        {
            if (count >= total)
            {
                var all = new int[total];
                for (int i = 0; i < total; i++)
                    all[i] = i;
                return all;
            }
            
            // Fisher-Yates 洗牌算法选取前 count 个
            var indices = new int[total];
            for (int i = 0; i < total; i++)
                indices[i] = i;
            
            for (int i = 0; i < count; i++)
            {
                int j = Random.Range(i, total);
                // 交换
                int temp = indices[i];
                indices[i] = indices[j];
                indices[j] = temp;
            }
            
            var result = new int[count];
            System.Array.Copy(indices, result, count);
            return result;
        }

        private BlockTypeData GetRandomBlockType(string[] colorPool)
        {
            var collection = levelConfig?.BlockTypeCollection;
            if (collection == null) return null;

            if (colorPool != null && colorPool.Length > 0)
            {
                string randomId = colorPool[Random.Range(0, colorPool.Length)];
                return collection.GetType(randomId);
            }

            var runtimePool = levelConfig.RuntimeRandomBlockTypeIds;
            if (runtimePool != null && runtimePool.Length > 0)
            {
                string randomId = runtimePool[Random.Range(0, runtimePool.Length)];
                return collection.GetType(randomId);
            }

            var allTypes = collection.GetAllTypes();
            if (allTypes == null || allTypes.Length == 0) return null;

            return allTypes[Random.Range(0, allTypes.Length)];
        }

    }
}

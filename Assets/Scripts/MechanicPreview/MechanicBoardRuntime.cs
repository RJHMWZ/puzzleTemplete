using System;
using System.Collections.Generic;
using BlockPuzzle.Core;
using MechanicPuzzle.Shared;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
    public class MechanicBoardRuntime
    {
        public struct PenguinGravityResult
        {
            public int fromX;
            public int fromY;
            public int toX;
            public int toY;
            public int type;
            public int variant;
            public bool collected;
        }

        public class BirdNestScatterRequest
        {
            public int sourceX;
            public int sourceY;
            public int sourceWidth;
            public int sourceHeight;
            public int requestedCount;
            public readonly List<Vector2Int> targetCells = new List<Vector2Int>();
        }

        public class BlockGroupScatterRequest
        {
            public int sourceX;
            public int sourceY;
            public int sourceWidth;
            public int sourceHeight;
            public readonly List<int> blockVariants = new List<int>();
            public readonly List<Vector2Int> targetCells = new List<Vector2Int>();
            public bool clockwise;
        }

        private class GopherRelocationReservation
        {
            public int ownerId;
            public MechanicBlock block;
            public Vector2Int source;
            public Vector2Int target;
        }

        public MechanicCell[,] cells;
        public MechanicLevelConfig Config { get; private set; }
        public MechanicTargetCounter Targets { get; private set; }
        public MechanicCandidateQueue CandidateQueue { get; private set; }
        public int RemainingSteps { get; private set; }
        public IEnumerable<MechanicMultiCellEntity> MultiCellEntities => multiCellEntities.Values;
        public IEnumerable<MechanicCrystalPathEntity> CrystalPathEntities => crystalPathEntities.Values;
        public IEnumerable<MechanicPipePathEntity> PipePathEntities => pipePathEntities.Values;
        public IEnumerable<MechanicCurtainRuntimeEntity> CurtainEntities => curtainEntities.Values;

        /// <summary>
        /// Raised at the exact moment a CupHolder bulb is removed from the
        /// runtime state. Visual feedback can subscribe to this instead of
        /// depending on the later animation queue, whose delivery may occur
        /// after Luna has already refreshed and removed the bulb visual.
        /// </summary>
        public event Action<Vector2Int, int> CupHolderLightRemoved;

        private readonly MechanicVisualRegistry visualRegistry;
        private readonly List<MechanicAnimationRequest> pendingAnimationRequests = new List<MechanicAnimationRequest>();
        private readonly List<BirdNestScatterRequest> pendingBirdNestScatterRequests = new List<BirdNestScatterRequest>();
        private readonly List<BlockGroupScatterRequest> pendingBlockGroupScatterRequests = new List<BlockGroupScatterRequest>();
        private readonly HashSet<Vector2Int> reservedBlockGroupScatterTargets = new HashSet<Vector2Int>();
        private readonly Dictionary<int, MechanicMultiCellEntity> multiCellEntities = new Dictionary<int, MechanicMultiCellEntity>();
        private readonly Dictionary<int, MechanicCrystalPathEntity> crystalPathEntities = new Dictionary<int, MechanicCrystalPathEntity>();
        private readonly Dictionary<int, MechanicPipePathEntity> pipePathEntities = new Dictionary<int, MechanicPipePathEntity>();
        private readonly Dictionary<int, MechanicCurtainRuntimeEntity> curtainEntities = new Dictionary<int, MechanicCurtainRuntimeEntity>();
        private readonly Dictionary<int, GopherRelocationReservation> gopherRelocationReservations = new Dictionary<int, GopherRelocationReservation>();
        private readonly HashSet<Vector2Int> reservedGopherTargets = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> pendingNativeClearSuppression = new HashSet<Vector2Int>();
        private int nextMultiCellEntityId = 1;
        private int nextCrystalPathEntityId = 1;
        private int nextPipePathEntityId = 1;
        private int nextCurtainEntityId = 1;
        private int nextRuntimeAnimationOwnerId = 1;
        private int pendingGopherRelocationPasses;

        public MechanicBoardRuntime(MechanicLevelConfig config, MechanicVisualRegistry visualRegistry = null)
        {
            Config = config ?? new MechanicLevelConfig();
            this.visualRegistry = visualRegistry;
            Targets = new MechanicTargetCounter(Config.target);
            CandidateQueue = new MechanicCandidateQueue(Config.blockQueue);
            RemainingSteps = Config.stepCount;
            BuildCells();
        }

        public void TriggerCell(int x, int y)
        {
            if (!IsInside(x, y))
            {
                return;
            }

            var cell = cells[x, y];
            if (cell.HasCurtain)
            {
                return;
            }

            if (cell.HasOverlay)
            {
                bool stopBase = MechanicResolver.TriggerOverlay(new MechanicTriggerContext
                {
                    board = this,
                    cell = cell,
                    block = cell.overlayBlock,
                    isOverlay = true
                });

                if (stopBase)
                {
                    SpendStep();
                    return;
                }
            }

            if (IsBaseInteractionBlocked(x, y))
            {
                return;
            }

            if (cell.HasMultiCell)
            {
                if (TryConsumeMultiCellClear(x, y, out _))
                {
                    SpendStep();
                }
                return;
            }

            if (cell.HasCrystalPath)
            {
                if (TryConsumeCrystalClear(x, y, out _))
                {
                    SpendStep();
                }

                return;
            }

            if (cell.HasPipePath)
            {
                if (TryConsumePipeClear(x, y, out _))
                {
                    SpendStep();
                }

                return;
            }

            if (cell.HasBase)
            {
                MechanicResolver.TriggerBase(new MechanicTriggerContext
                {
                    board = this,
                    cell = cell,
                    block = cell.baseBlock,
                    isOverlay = false
                });
                SpendStep();
            }
        }

        public bool TryPlaceCandidate(int slotIndex, int anchorX, int anchorY)
        {
            var queueCells = CandidateQueue.GetSlot(slotIndex);
            if (queueCells == null || queueCells.Count == 0)
            {
                return false;
            }

            foreach (var queueCell in queueCells)
            {
                int x = anchorX + queueCell.x;
                int y = anchorY + queueCell.y;
                if (!IsInside(x, y) || IsBaseOccupied(x, y) || cells[x, y].HasOverlay || cells[x, y].HasCurtain)
                {
                    return false;
                }
            }

            int fallbackColorVariant = CandidateQueue.GetSlotColorVariant(slotIndex);
            foreach (var queueCell in queueCells)
            {
                int x = anchorX + queueCell.x;
                int y = anchorY + queueCell.y;
                // Legacy blockQueue cells describe the footprint. The client
                // assigns one colour to the entire candidate, so do not decode
                // historical per-cell colour values here.
                int variant = Mathf.Clamp(fallbackColorVariant, 1, 7);
                cells[x, y].baseBlock = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Normal, variant);
            }

            CandidateQueue.RefillSlot(slotIndex);
            SpendStep();
            return true;
        }

        public void ApplyCandidateFootprint(int slotIndex, int anchorX, int anchorY)
        {
            var queueCells = CandidateQueue.GetSlot(slotIndex);
            if (queueCells == null)
            {
                return;
            }

            int fallbackColorVariant = CandidateQueue.GetSlotColorVariant(slotIndex);
            foreach (var queueCell in queueCells)
            {
                int x = anchorX + queueCell.x;
                int y = anchorY + queueCell.y;
                if (IsInside(x, y))
                {
                    int variant = Mathf.Clamp(fallbackColorVariant, 1, 7);
                    cells[x, y].baseBlock = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Normal, variant);
                }
            }
        }

        public void ApplyPlacedShapeFootprint(Shape shape, Vector2Int anchor)
        {
            if (shape == null)
            {
                return;
            }

            Vector2Int[] offsets = shape.GetRotatedOffsets();
            int blockCount = System.Math.Min(offsets?.Length ?? 0, shape.Blocks?.Length ?? 0);
            for (int i = 0; i < blockCount; i++)
            {
                Vector2Int pos = anchor + offsets[i];
                if (!IsInside(pos.x, pos.y))
                {
                    continue;
                }

                string projectBlockTypeId = shape.Blocks[i].IsValid && shape.Blocks[i].Type != null
                    ? shape.Blocks[i].Type.TypeId
                    : null;
                MechanicBlock mechanicBlock;
                if (TryResolveQueueMechanicType(projectBlockTypeId, out int mechanicType, out int mechanicVariant))
                {
                    // A queue Gem is a real mechanic base, not only a sprite.
                    // Keeping its 2_n identity here makes line-clear handling
                    // update the corresponding Gem collection goal.
                    mechanicBlock = MechanicBlockDefs.CreateRuntimeBlock(mechanicType, mechanicVariant);
                }
                else
                {
                    int variant = ResolveNormalVariant(shape.Blocks[i]);
                    mechanicBlock = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Normal, variant);
                }
                mechanicBlock.projectBlockTypeId = projectBlockTypeId;
                if (mechanicType == MechanicBlockTypes.BlockGroup)
                    mechanicBlock.blockGroupVariants = shape.Blocks[i].BlockGroupVariants;
                cells[pos.x, pos.y].baseBlock = mechanicBlock;
            }
        }

        public bool TriggerBaseFromClearEvent(int x, int y)
        {
            if (!IsInside(x, y) || IsBaseInteractionBlocked(x, y))
            {
                return false;
            }

            if (TryConsumeMultiCellClear(x, y, out _))
            {
                return true;
            }

            if (TryConsumeCrystalClear(x, y, out _))
            {
                return true;
            }

            if (TryConsumePipeClear(x, y, out _))
            {
                return true;
            }

            var cell = cells[x, y];
            if (!cell.HasBase)
            {
                return false;
            }

            return MechanicResolver.TriggerBaseFromClearEvent(new MechanicTriggerContext
            {
                board = this,
                cell = cell,
                block = cell.baseBlock,
                isOverlay = false
            });
        }

        public bool TriggerBaseFromLineClearEvent(int x, int y, bool rowCleared, bool columnCleared)
        {
            if (!IsInside(x, y) || IsBaseInteractionBlocked(x, y))
            {
                return false;
            }

            int damage = (rowCleared ? 1 : 0) + (columnCleared ? 1 : 0);
            if (TryConsumeMultiCellClear(x, y, out _, damage))
            {
                return true;
            }

            if (TryConsumeCrystalClear(x, y, out _))
            {
                return true;
            }

            if (TryConsumePipeClear(x, y, out _))
            {
                return true;
            }

            var cell = cells[x, y];
            if (!cell.HasBase)
            {
                return false;
            }

            return MechanicResolver.TriggerBaseFromLineClearEvent(new MechanicTriggerContext
            {
                board = this,
                cell = cell,
                block = cell.baseBlock,
                isOverlay = false,
                damage = damage
            }, rowCleared, columnCleared);
        }

        public bool TryCreateClickAnimationRequest(int x, int y, out MechanicAnimationRequest request)
        {
            request = default;
            if (!IsInside(x, y))
            {
                return false;
            }

            var cell = cells[x, y];
            if (cell == null)
            {
                return false;
            }

            MechanicCurtainRuntimeEntity curtain = GetCurtainOwnerAt(x, y);
            if (curtain?.block != null)
            {
                if (TryCreateClickAnimationRequest(curtain.block, curtain.anchorX, curtain.anchorY, curtain.width, curtain.height, out request))
                {
                    request.ownerId = curtain.id;
                    request.position = new Vector2Int(x, y);
                    return true;
                }

                return false;
            }

            if (cell.HasCurtain)
            {
                return false;
            }

            if (cell.HasOverlay)
            {
                return TryCreateClickAnimationRequest(cell.overlayBlock, x, y, 1, 1, out request);
            }

            if (IsBaseInteractionBlocked(x, y))
            {
                return false;
            }

            MechanicMultiCellEntity entity = GetMultiCellOwnerAt(x, y);
            if (entity?.block != null && TryCreateClickAnimationRequest(entity.block, entity.anchorX, entity.anchorY, entity.width, entity.height, out request))
            {
                request.ownerId = entity.id;
                request.position = new Vector2Int(x, y);
                return true;
            }

            return cell.HasBase && TryCreateClickAnimationRequest(cell.baseBlock, x, y, 1, 1, out request);
        }

        private bool TryCreateClickAnimationRequest(
            MechanicBlock block,
            int x,
            int y,
            int width,
            int height,
            out MechanicAnimationRequest request)
        {
            request = default;
            if (block == null)
            {
                return false;
            }

            int currentVariant = block.visualVariant > 0 ? block.visualVariant : block.variant;
            var visual = MechanicVisualResolver.Resolve(visualRegistry, block, MechanicVisualPurpose.Board);
            bool hasClickAnimation = !string.IsNullOrEmpty(MechanicVisualResolver.GetAnimationName(visual, MechanicAnimationAction.Click))
                || block.type == MechanicBlockTypes.CupHolder;
            if (visual.spinePrefab == null || !hasClickAnimation)
            {
                return false;
            }

            request = new MechanicAnimationRequest
            {
                type = block.type,
                variant = currentVariant,
                fromVariant = currentVariant,
                toVariant = currentVariant,
                hp = block.hp,
                toHp = block.hp,
                state = block.state,
                toState = block.state,
                color = block.color,
                x = x,
                y = y,
                position = new Vector2Int(x, y),
                width = Mathf.Max(1, width),
                height = Mathf.Max(1, height),
                action = MechanicAnimationAction.Click
            };
            return true;
        }

        public bool ToggleJewelryBoxes(ISet<Vector2Int> excludedPositions = null)
        {
            return ToggleJewelryBoxesInternal(null, excludedPositions);
        }

        public bool ToggleJewelryBoxesAt(ISet<Vector2Int> positions)
        {
            return ToggleJewelryBoxesInternal(positions, null);
        }

        private bool ToggleJewelryBoxesInternal(
            ISet<Vector2Int> includedPositions,
            ISet<Vector2Int> excludedPositions)
        {
            bool changed = false;
            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    var position = new Vector2Int(x, y);
                    if ((includedPositions != null && !includedPositions.Contains(position))
                        || (excludedPositions != null && excludedPositions.Contains(position)))
                    {
                        continue;
                    }

                    var block = cells[x, y].baseBlock;
                    if (block == null || block.type != MechanicBlockTypes.JewelryBox
                        || IsBaseInteractionBlocked(x, y))
                    {
                        continue;
                    }

                    int fromVariant = block.variant;
                    int toVariant = block.variant == 2 ? 1 : 2;
                    block.variant = toVariant;
                    block.visualVariant = block.variant;
                    block.state = block.variant;
                    EnqueueAnimation(
                        block,
                        x,
                        y,
                        MechanicAnimationAction.StateChanged,
                        fromVariant,
                        toVariant);
                    changed = true;
                }
            }

            return changed;
        }

        public void EnqueueAnimation(
            MechanicBlock block,
            int x,
            int y,
            MechanicAnimationAction action,
            int fromVariant = 0,
            int toVariant = 0,
            bool removeAfterAnimation = false,
            int fromHp = 0,
            int toHp = 0,
            int fromState = 0,
            int toState = 0,
            int width = 1,
            int height = 1,
            int fromDirection = 0,
            int toDirection = 0,
            int ownerId = 0,
            Vector2Int? wavePosition = null)
        {
            if (block == null || !IsInside(x, y))
            {
                return;
            }

            int currentVariant = block.visualVariant > 0 ? block.visualVariant : block.variant;
            int resolvedFromVariant = fromVariant > 0 ? fromVariant : currentVariant;
            int resolvedToVariant = toVariant > 0 ? toVariant : currentVariant;
            int resolvedFromHp = fromHp > 0 ? fromHp : block.hp;
            bool removesBlock = action == MechanicAnimationAction.Die && removeAfterAnimation;
            int resolvedToHp = toHp > 0 ? toHp : (removesBlock ? 0 : block.hp);
            int resolvedFromState = fromState > 0 ? fromState : block.state;
            int resolvedToState = toState > 0 ? toState : (removesBlock ? 0 : block.state);
            int resolvedOwnerId = ownerId;
            if (resolvedOwnerId <= 0 && block.type == MechanicBlockTypes.Gopher)
            {
                resolvedOwnerId = EnsureRuntimeAnimationOwnerId(block);
            }

            pendingAnimationRequests.Add(new MechanicAnimationRequest
            {
                type = block.type,
                variant = resolvedToVariant,
                fromVariant = resolvedFromVariant,
                toVariant = resolvedToVariant,
                hp = resolvedFromHp,
                toHp = resolvedToHp,
                state = resolvedFromState,
                toState = resolvedToState,
                color = block.color,
                x = x,
                y = y,
                fromDirection = fromDirection,
                toDirection = toDirection,
                ownerId = resolvedOwnerId,
                position = new Vector2Int(x, y),
                width = Mathf.Max(1, width),
                height = Mathf.Max(1, height),
                removeAfterAnimation = removeAfterAnimation,
                hasWavePosition = wavePosition.HasValue,
                wavePosition = wavePosition ?? new Vector2Int(x, y),
                action = action
            });
        }

        public void EnqueueHpAnimation(
            MechanicBlock block,
            int x,
            int y,
            int fromHp,
            int toHp,
            int fromVariant = 0,
            int toVariant = 0,
            bool removeAfterAnimation = false)
        {
            if (block == null || !IsInside(x, y))
            {
                return;
            }

            MechanicAnimationAction action = toHp <= 0
                ? MechanicAnimationAction.Die
                : MechanicAnimationAction.StateChanged;
            EnqueueAnimation(
                block,
                x,
                y,
                action,
                fromVariant,
                toVariant,
                removeAfterAnimation,
                fromHp,
                Mathf.Max(0, toHp),
                fromHp,
                Mathf.Max(0, toHp));
        }

        public bool HasPendingAnimationRequest(int type, int x, int y)
        {
            foreach (var request in pendingAnimationRequests)
            {
                if (request.type == type && request.x == x && request.y == y)
                {
                    return true;
                }
            }

            return false;
        }

        public IReadOnlyList<MechanicAnimationRequest> PeekAnimationRequests()
        {
            return pendingAnimationRequests;
        }

        public List<MechanicAnimationRequest> ConsumeAnimationRequests()
        {
            var requests = new List<MechanicAnimationRequest>(pendingAnimationRequests);
            pendingAnimationRequests.Clear();
            return requests;
        }

        public List<PenguinGravityResult> ApplyPenguinGravity()
        {
            var results = new List<PenguinGravityResult>();
            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    var block = cells[x, y].baseBlock;
                    if (block == null || block.type != MechanicBlockTypes.Penguin
                        || IsBaseInteractionBlocked(x, y))
                    {
                        continue;
                    }

                    int targetY = y;
                    while (targetY - 1 >= 0 && !IsBlockedForGravity(x, targetY - 1))
                    {
                        targetY--;
                    }

                    if (targetY == y && y > 0)
                    {
                        continue;
                    }

                    cells[x, y].baseBlock = null;
                    if (targetY <= 0)
                    {
                        Targets.Collect(block.type, block.variant);
                        results.Add(new PenguinGravityResult
                        {
                            fromX = x,
                            fromY = y,
                            toX = x,
                            toY = targetY,
                            type = block.type,
                            variant = block.variant,
                            collected = true
                        });
                    }
                    else
                    {
                        cells[x, targetY].baseBlock = block;
                        results.Add(new PenguinGravityResult
                        {
                            fromX = x,
                            fromY = y,
                            toX = x,
                            toY = targetY,
                            type = block.type,
                            variant = block.variant,
                            collected = false
                        });
                    }
                }
            }

            return results;
        }

        public List<PenguinGravityResult> ApplyRabbitGravity()
        {
            var results = new List<PenguinGravityResult>();
            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    var block = cells[x, y].baseBlock;
                    if (block == null || block.type != MechanicBlockTypes.Rabbit
                        || IsBaseInteractionBlocked(x, y))
                    {
                        continue;
                    }

                    int targetY = y;
                    while (targetY - 1 >= 0 && !IsBlockedForGravity(x, targetY - 1))
                    {
                        targetY--;
                    }

                    if (targetY == y)
                    {
                        continue;
                    }

                    cells[x, y].baseBlock = null;
                    cells[x, targetY].baseBlock = block;
                    results.Add(new PenguinGravityResult
                    {
                        fromX = x,
                        fromY = y,
                        toX = x,
                        toY = targetY,
                        type = block.type,
                        variant = block.variant,
                        collected = false
                    });
                }
            }

            return results;
        }

        public int SpawnRandomNormalBlocksInEmptyCells(int count)
        {
            if (count <= 0)
            {
                return 0;
            }

            var emptyCells = new List<Vector2Int>();
            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    var cell = cells[x, y];
                    if (cell != null && !IsBaseOccupied(x, y) && !cell.HasOverlay && !cell.HasCurtain)
                    {
                        emptyCells.Add(new Vector2Int(x, y));
                    }
                }
            }

            int spawnCount = UnityEngine.Mathf.Min(count, emptyCells.Count);
            for (int i = 0; i < spawnCount; i++)
            {
                int pickIndex = UnityEngine.Random.Range(i, emptyCells.Count);
                Vector2Int picked = emptyCells[pickIndex];
                emptyCells[pickIndex] = emptyCells[i];
                emptyCells[i] = picked;

                int colorVariant = MechanicBlockDefs.ResolveRandomNormalVariant(
                    UnityEngine.Random.Range(0, 2));
                cells[picked.x, picked.y].baseBlock = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Normal, colorVariant);
            }

            return spawnCount;
        }

        public int SpawnBirdNestChildren(int count)
        {
            if (count <= 0)
            {
                return 0;
            }

            var emptyCells = new List<Vector2Int>();
            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    var cell = cells[x, y];
                    if (cell != null && !IsBaseOccupied(x, y) && !cell.HasOverlay && !cell.HasCurtain)
                    {
                        emptyCells.Add(new Vector2Int(x, y));
                    }
                }
            }

            int spawnCount = UnityEngine.Mathf.Min(count, emptyCells.Count);
            for (int i = 0; i < spawnCount; i++)
            {
                int pickIndex = UnityEngine.Random.Range(i, emptyCells.Count);
                Vector2Int picked = emptyCells[pickIndex];
                emptyCells[pickIndex] = emptyCells[i];
                emptyCells[i] = picked;

                cells[picked.x, picked.y].baseBlock = CreateBirdNestChildBlock();
            }

            return spawnCount;
        }

        public BirdNestScatterRequest QueueBirdNestScatter(int sourceX, int sourceY, int sourceWidth, int sourceHeight, int count)
        {
            if (count <= 0)
            {
                return null;
            }

            var request = new BirdNestScatterRequest
            {
                sourceX = sourceX,
                sourceY = sourceY,
                sourceWidth = Mathf.Max(1, sourceWidth),
                sourceHeight = Mathf.Max(1, sourceHeight),
                requestedCount = count
            };

            pendingBirdNestScatterRequests.Add(request);
            return request;
        }

        public BlockGroupScatterRequest QueueBlockGroupScatter(int sourceX, int sourceY, int sourceWidth, int sourceHeight, int[] instanceVariants = null)
        {
            var request = new BlockGroupScatterRequest
            {
                sourceX = sourceX,
                sourceY = sourceY,
                sourceWidth = Mathf.Max(1, sourceWidth),
                sourceHeight = Mathf.Max(1, sourceHeight),
                clockwise = UnityEngine.Random.value >= 0.5f
            };

            // Each unspecified child chooses independently from all seven
            // Normal colours. Candidate shapes use their own colour rule.
            MechanicBlockGroupScatterConfig scatterConfig = Config.blockGroupScatters?.Find(
                entry => entry != null && entry.x == sourceX && entry.y == BoardYToJsonY(sourceY));
            for (int i = 0; i < 4; i++)
            {
                int configured = instanceVariants != null && i < instanceVariants.Length
                    ? instanceVariants[i]
                    : scatterConfig?.variants != null && i < scatterConfig.variants.Count
                        ? scatterConfig.variants[i]
                        : 0;
                request.blockVariants.Add(configured >= 1 && configured <= 7
                    ? configured
                    : UnityEngine.Random.Range(1, 8));
            }
            pendingBlockGroupScatterRequests.Add(request);
            return request;
        }

        public void ResolveBirdNestScatterTargets(BirdNestScatterRequest request)
        {
            if (request == null || request.targetCells.Count > 0 || request.requestedCount <= 0)
            {
                return;
            }

            var emptyCells = new List<Vector2Int>();
            AddBirdNestScatterTargetCandidates(request, emptyCells, onlyEmpty: true);

            if (emptyCells.Count == 0)
            {
                AddBirdNestScatterSourceCells(request, emptyCells);
            }

            if (emptyCells.Count == 0)
            {
                AddBirdNestScatterTargetCandidates(request, emptyCells, onlyEmpty: false);
            }

            int spawnCount = UnityEngine.Mathf.Min(request.requestedCount, emptyCells.Count);
            for (int i = 0; i < spawnCount; i++)
            {
                int pickIndex = UnityEngine.Random.Range(i, emptyCells.Count);
                Vector2Int picked = emptyCells[pickIndex];
                emptyCells[pickIndex] = emptyCells[i];
                emptyCells[i] = picked;
                request.targetCells.Add(picked);
            }
        }

        public void ResolveBlockGroupScatterTargets(BlockGroupScatterRequest request)
        {
            if (request == null || request.targetCells.Count > 0 || request.blockVariants.Count == 0)
            {
                return;
            }

            var emptyCells = new List<Vector2Int>();
            AddBlockGroupScatterTargetCandidates(emptyCells, onlyEmpty: true);

            if (emptyCells.Count == 0)
            {
                AddBlockGroupScatterSourceCells(request, emptyCells);
            }

            if (emptyCells.Count == 0)
            {
                AddBlockGroupScatterTargetCandidates(emptyCells, onlyEmpty: false);
            }

            int spawnCount = UnityEngine.Mathf.Min(request.blockVariants.Count, emptyCells.Count);
            for (int i = 0; i < spawnCount; i++)
            {
                int pickIndex = UnityEngine.Random.Range(i, emptyCells.Count);
                Vector2Int picked = emptyCells[pickIndex];
                emptyCells[pickIndex] = emptyCells[i];
                emptyCells[i] = picked;
                request.targetCells.Add(picked);
                reservedBlockGroupScatterTargets.Add(picked);
            }
        }

        public IReadOnlyList<BlockGroupScatterRequest> PendingBlockGroupScatterRequests => pendingBlockGroupScatterRequests;

        public void ReleaseBlockGroupScatterTargets(BlockGroupScatterRequest request)
        {
            if (request == null) return;
            foreach (Vector2Int target in request.targetCells)
                reservedBlockGroupScatterTargets.Remove(target);
        }

        private void AddBirdNestScatterTargetCandidates(BirdNestScatterRequest request, List<Vector2Int> candidates, bool onlyEmpty)
        {
            if (request == null || candidates == null)
            {
                return;
            }

            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    var cell = cells[x, y];
                    if (cell == null || cell.HasOverlay || cell.HasCurtain)
                    {
                        continue;
                    }

                    if (onlyEmpty && IsBaseOccupied(x, y))
                    {
                        continue;
                    }

                    Vector2Int candidate = new Vector2Int(x, y);
                    if (!candidates.Contains(candidate))
                    {
                        candidates.Add(candidate);
                    }
                }
            }
        }

        private void AddBirdNestScatterSourceCells(BirdNestScatterRequest request, List<Vector2Int> candidates)
        {
            if (request == null || candidates == null)
            {
                return;
            }

            for (int y = 0; y < request.sourceHeight; y++)
            {
                for (int x = 0; x < request.sourceWidth; x++)
                {
                    Vector2Int candidate = new Vector2Int(request.sourceX + x, request.sourceY + y);
                    if (IsInside(candidate.x, candidate.y) && !candidates.Contains(candidate))
                    {
                        candidates.Add(candidate);
                    }
                }
            }
        }

        private void AddBlockGroupScatterTargetCandidates(List<Vector2Int> candidates, bool onlyEmpty)
        {
            if (candidates == null)
            {
                return;
            }

            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    var cell = cells[x, y];
                    if (cell == null || cell.HasOverlay || cell.HasCurtain
                        || reservedBlockGroupScatterTargets.Contains(new Vector2Int(x, y)))
                    {
                        continue;
                    }

                    if (onlyEmpty && IsBaseOccupied(x, y))
                    {
                        continue;
                    }

                    Vector2Int candidate = new Vector2Int(x, y);
                    if (!candidates.Contains(candidate))
                    {
                        candidates.Add(candidate);
                    }
                }
            }
        }

        private void AddBlockGroupScatterSourceCells(BlockGroupScatterRequest request, List<Vector2Int> candidates)
        {
            if (request == null || candidates == null)
            {
                return;
            }

            for (int y = 0; y < request.sourceHeight; y++)
            {
                for (int x = 0; x < request.sourceWidth; x++)
                {
                    Vector2Int candidate = new Vector2Int(request.sourceX + x, request.sourceY + y);
                    if (IsInside(candidate.x, candidate.y)
                        && !reservedBlockGroupScatterTargets.Contains(candidate)
                        && !candidates.Contains(candidate))
                    {
                        candidates.Add(candidate);
                    }
                }
            }
        }

        public BirdNestScatterRequest TakeBirdNestScatterRequest(int sourceX, int sourceY)
        {
            for (int i = 0; i < pendingBirdNestScatterRequests.Count; i++)
            {
                BirdNestScatterRequest request = pendingBirdNestScatterRequests[i];
                if (request == null || request.sourceX != sourceX || request.sourceY != sourceY)
                {
                    continue;
                }

                pendingBirdNestScatterRequests.RemoveAt(i);
                return request;
            }

            return null;
        }

        public BlockGroupScatterRequest TakeBlockGroupScatterRequest(int sourceX, int sourceY)
        {
            for (int i = 0; i < pendingBlockGroupScatterRequests.Count; i++)
            {
                BlockGroupScatterRequest request = pendingBlockGroupScatterRequests[i];
                if (request == null || request.sourceX != sourceX || request.sourceY != sourceY)
                {
                    continue;
                }

                pendingBlockGroupScatterRequests.RemoveAt(i);
                return request;
            }

            return null;
        }

        public void PlaceBirdNestChildren(IReadOnlyList<Vector2Int> positions)
        {
            if (positions == null)
            {
                return;
            }

            for (int i = 0; i < positions.Count; i++)
            {
                Vector2Int position = positions[i];
                if (!IsInside(position.x, position.y))
                {
                    continue;
                }

                var cell = cells[position.x, position.y];
                if (cell == null || IsBaseOccupied(position.x, position.y) || cell.HasOverlay || cell.HasCurtain)
                {
                    continue;
                }

                cells[position.x, position.y].baseBlock = CreateBirdNestChildBlock();
            }
        }

        public void PlaceBlockGroupChildren(IReadOnlyList<Vector2Int> positions, IReadOnlyList<int> variants)
        {
            if (positions == null || variants == null)
            {
                return;
            }

            int count = Mathf.Min(positions.Count, variants.Count);
            for (int i = 0; i < count; i++)
            {
                Vector2Int position = positions[i];
                if (!IsInside(position.x, position.y))
                {
                    continue;
                }

                var cell = cells[position.x, position.y];
                if (cell == null || IsBaseOccupied(position.x, position.y) || cell.HasOverlay || cell.HasCurtain)
                {
                    continue;
                }

                cells[position.x, position.y].baseBlock = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Normal, variants[i]);
            }
        }

        public bool HasCupHolderCupAt(int x, int y)
        {
            MechanicMultiCellEntity entity = GetMultiCellOwnerAt(x, y);
            if (entity?.block == null || entity.block.type != MechanicBlockTypes.CupHolder || entity.cupHolderCups == null)
            {
                return false;
            }

            int localX = x - entity.anchorX;
            int localY = y - entity.anchorY;
            return localX >= 0 && localX < entity.width
                && localY >= 0 && localY < entity.height
                && entity.cupHolderCups[localX, localY];
        }

        public int ConsumeCupHolderCupsOnLine(bool isRow, int lineIndex, IReadOnlyList<Vector2Int> origins)
        {
            if (origins == null || origins.Count == 0)
            {
                return 0;
            }

            int collected = 0;
            var processedOwners = new HashSet<int>();
            foreach (Vector2Int origin in origins)
            {
                if ((isRow && origin.y != lineIndex) || (!isRow && origin.x != lineIndex))
                {
                    continue;
                }

                collected += ScanCupHolderLineFromOrigin(isRow, lineIndex, origin, -1, processedOwners);
                collected += ScanCupHolderLineFromOrigin(isRow, lineIndex, origin, 1, processedOwners);
            }

            return collected;
        }

        private int ScanCupHolderLineFromOrigin(bool isRow, int lineIndex, Vector2Int origin, int direction, HashSet<int> processedOwners)
        {
            int collected = 0;
            int start = direction < 0 ? 0 : 1;
            for (int step = start; step < MechanicBoardFactory.BoardWidth || step < MechanicBoardFactory.BoardHeight; step++)
            {
                int x = isRow ? origin.x + step * direction : lineIndex;
                int y = isRow ? lineIndex : origin.y + step * direction;
                if (!IsInside(x, y))
                {
                    break;
                }

                MechanicMultiCellEntity entity = GetMultiCellOwnerAt(x, y);
                if (entity?.block == null || entity.block.type != MechanicBlockTypes.CupHolder || processedOwners.Contains(entity.id))
                {
                    continue;
                }

                if (IsBaseInteractionBlocked(x, y))
                {
                    continue;
                }

                if (!HasCupHolderCupAt(x, y))
                {
                    continue;
                }

                RemoveCupHolderCup(entity, x, y);
                processedOwners.Add(entity.id);
                Targets.Collect(MechanicBlockTypes.CupHolder, 1);
                collected++;
            }

            return collected;
        }

        private void RemoveCupHolderCup(MechanicMultiCellEntity entity, int x, int y)
        {
            if (entity?.cupHolderCups == null)
            {
                return;
            }

            int localX = x - entity.anchorX;
            int localY = y - entity.anchorY;
            if (localX < 0 || localX >= entity.width || localY < 0 || localY >= entity.height)
            {
                return;
            }

            int variant = entity.block.visualVariant > 0
                ? entity.block.visualVariant
                : entity.block.variant;
            pendingAnimationRequests.Add(new MechanicAnimationRequest
            {
                type = MechanicBlockTypes.CupHolder,
                variant = variant,
                fromVariant = variant,
                toVariant = variant,
                hp = entity.block.hp,
                toHp = entity.block.hp,
                state = entity.block.state,
                toState = entity.block.state,
                x = x,
                y = y,
                ownerId = entity.id,
                position = new Vector2Int(x, y),
                width = 1,
                height = 1,
                isSubItem = true,
                hasWavePosition = true,
                wavePosition = new Vector2Int(x, y),
                action = MechanicAnimationAction.DieNoDestroy
            });

            entity.cupHolderCups[localX, localY] = false;
            CupHolderLightRemoved?.Invoke(new Vector2Int(x, y), variant);
            if (!HasAnyCupHolderCups(entity))
            {
                EnqueueAnimation(
                    entity.block,
                    entity.anchorX,
                    entity.anchorY,
                    MechanicAnimationAction.Die,
                    entity.block.visualVariant > 0 ? entity.block.visualVariant : entity.block.variant,
                    entity.block.visualVariant > 0 ? entity.block.visualVariant : entity.block.variant,
                    true,
                    entity.block.hp,
                    0,
                    entity.block.state,
                    0,
                    entity.width,
                    entity.height,
                    ownerId: entity.id,
                    wavePosition: new Vector2Int(x, y));
                RemoveMultiCellEntity(entity.id);
            }
        }

        private static bool HasAnyCupHolderCups(MechanicMultiCellEntity entity)
        {
            if (entity?.cupHolderCups == null)
            {
                return false;
            }

            for (int y = 0; y < entity.height; y++)
            {
                for (int x = 0; x < entity.width; x++)
                {
                    if (entity.cupHolderCups[x, y])
                    {
                        return true;
                    }
                }
            }

            return false;
        }
        public void RemoveBase(int x, int y)
        {
            if (IsInside(x, y))
            {
                if (cells[x, y].HasCrystalPath)
                {
                    RemoveCrystalCell(new Vector2Int(x, y), collect: false, out _);
                    return;
                }

                if (cells[x, y].HasPipePath)
                {
                    RemovePipeCell(new Vector2Int(x, y), collect: false, out _);
                    return;
                }

                if (cells[x, y].HasMultiCell)
                {
                    RemoveMultiCellEntity(cells[x, y].multiCellOwnerId);
                    return;
                }

                MechanicBlock removedBlock = cells[x, y].baseBlock;
                if (removedBlock != null
                    && removedBlock.type == MechanicBlockTypes.CupHolder
                    && removedBlock.hp == 0)
                {
                    int removedVariant = removedBlock.visualVariant > 0
                        ? removedBlock.visualVariant
                        : removedBlock.variant;
                    CupHolderLightRemoved?.Invoke(
                        new Vector2Int(x, y),
                        Mathf.Max(1, removedVariant));
                }

                cells[x, y].baseBlock = null;
            }
        }

        public void RemoveOverlay(int x, int y)
        {
            if (IsInside(x, y))
            {
                cells[x, y].overlayBlock = null;
            }
        }

        public MechanicBlock RemoveOverlayIfType(int x, int y, int type)
        {
            if (!IsInside(x, y))
            {
                return null;
            }

            var overlay = cells[x, y].overlayBlock;
            if (overlay == null || overlay.type != type)
            {
                return null;
            }

            cells[x, y].overlayBlock = null;
            return overlay;
        }

        public MechanicCurtainRuntimeEntity GetCurtainOwnerAt(int x, int y)
        {
            if (!IsInside(x, y))
            {
                return null;
            }

            int ownerId = cells[x, y].curtainOwnerId;
            return ownerId > 0 && curtainEntities.TryGetValue(ownerId, out var entity) ? entity : null;
        }

        public bool DamageCurtainAt(int x, int y, int color, int amount = 1)
        {
            var entity = GetCurtainOwnerAt(x, y);
            if (entity == null)
            {
                return false;
            }

            if (amount <= 0 || entity.isDying || color != entity.color)
            {
                return true;
            }

            DamageCurtainEntity(entity, amount);
            return true;
        }

        public bool DamageCurtainsByColor(int color, int amount = 1)
        {
            if (amount <= 0)
            {
                return false;
            }

            bool damaged = false;
            var matchedEntities = new List<MechanicCurtainRuntimeEntity>();
            foreach (var entity in curtainEntities.Values)
            {
                if (entity != null && !entity.isDying && entity.color == color)
                {
                    matchedEntities.Add(entity);
                }
            }

            foreach (var entity in matchedEntities)
            {
                damaged = true;
                DamageCurtainEntity(entity, amount);
            }

            return damaged;
        }

        public bool DamageCurtainByOwner(int ownerId, int color, int amount = 1)
        {
            if (ownerId <= 0 || color <= 0 || amount <= 0 || !curtainEntities.TryGetValue(ownerId, out var entity))
            {
                return false;
            }

            if (entity == null || entity.isDying || entity.color != color)
            {
                return false;
            }

            DamageCurtainEntity(entity, amount);
            return true;
        }

        private void DamageCurtainEntity(MechanicCurtainRuntimeEntity entity, int amount)
        {
            if (entity?.block == null || amount <= 0)
            {
                return;
            }

            if (entity.isDying)
            {
                return;
            }

            int fromHp = Mathf.Max(1, entity.remainingLayer);
            int toHp = Mathf.Max(0, fromHp - amount);
            entity.remainingLayer = toHp;
            entity.block.hp = toHp;
            if (toHp <= 0)
            {
                entity.isDying = true;
            }

            EnqueueAnimation(
                entity.block,
                entity.anchorX,
                entity.anchorY,
                toHp <= 0 ? MechanicAnimationAction.Die : MechanicAnimationAction.Hit,
                entity.variant,
                entity.variant,
                toHp <= 0,
                fromHp,
                toHp,
                fromHp,
                toHp,
                entity.width,
                entity.height,
                ownerId: entity.id);
        }

        public bool FinalizeCurtainRemoval(int ownerId)
        {
            return RemoveCurtainEntity(ownerId);
        }

        private bool RemoveCurtainEntity(int ownerId)
        {
            if (ownerId <= 0 || !curtainEntities.Remove(ownerId))
            {
                return false;
            }

            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    if (cells[x, y].curtainOwnerId == ownerId)
                    {
                        cells[x, y].curtainOwnerId = 0;
                    }
                }
            }

            return true;
        }

        public MechanicMultiCellEntity GetMultiCellOwnerAt(int x, int y)
        {
            if (!IsInside(x, y))
            {
                return null;
            }

            int ownerId = cells[x, y].multiCellOwnerId;
            return ownerId > 0 && multiCellEntities.TryGetValue(ownerId, out var entity) ? entity : null;
        }

        public bool IsMultiCellAnchor(int x, int y)
        {
            return IsInside(x, y) && cells[x, y].isMultiCellAnchor;
        }

        public IEnumerable<Vector2Int> GetOccupiedCells(int ownerId)
        {
            if (ownerId <= 0)
            {
                yield break;
            }

            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    if (cells[x, y].multiCellOwnerId == ownerId)
                    {
                        yield return new Vector2Int(x, y);
                    }
                }
            }
        }

        public bool TryGetLocalPosition(int x, int y, out int localX, out int localY)
        {
            localX = 0;
            localY = 0;

            MechanicMultiCellEntity entity = GetMultiCellOwnerAt(x, y);
            if (entity == null)
            {
                return false;
            }

            localX = x - entity.anchorX;
            localY = y - entity.anchorY;
            return true;
        }

        public bool RemoveMultiCellEntity(int ownerId)
        {
            if (ownerId <= 0 || !multiCellEntities.Remove(ownerId))
            {
                return false;
            }

            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    if (cells[x, y].multiCellOwnerId != ownerId)
                    {
                        continue;
                    }

                    pendingNativeClearSuppression.Add(new Vector2Int(x, y));
                    cells[x, y].multiCellOwnerId = 0;
                    cells[x, y].isMultiCellAnchor = false;
                    cells[x, y].baseBlock = null;
                }
            }

            return true;
        }

        public void ClearPendingNativeClearSuppression()
        {
            pendingNativeClearSuppression.Clear();
        }

        public MechanicBlock GetBaseBlockForBoardPosition(int x, int y)
        {
            if (!IsInside(x, y))
            {
                return null;
            }

            MechanicMultiCellEntity entity = GetMultiCellOwnerAt(x, y);
            if (entity != null && !entity.isOverlay)
            {
                return entity.block;
            }

            return cells[x, y].baseBlock;
        }

        public bool TryConsumeMultiCellClear(int x, int y, out MechanicMultiCellClearResult result, int damage = 1)
        {
            result = default;
            Vector2Int position = new Vector2Int(x, y);
            if (pendingNativeClearSuppression.Remove(position))
            {
                result = new MechanicMultiCellClearResult { consumed = true };
                return true;
            }

            MechanicMultiCellEntity entity = GetMultiCellOwnerAt(x, y);
            if (entity == null || entity.isOverlay || IsBaseInteractionBlocked(x, y))
            {
                return false;
            }

            int ownerId = entity.id;
            bool handled = MechanicMultiCellHandlers.TryConsumeClear(this, entity, position, damage, out result);
            if (handled && result.consumed && result.suppressRemainingEntityCells && multiCellEntities.ContainsKey(ownerId))
            {
                SuppressEntityNativeClearPositions(ownerId);
            }

            return handled;
        }

        public bool TryConsumeCrystalClear(int x, int y, out MechanicCrystalClearResult result)
        {
            result = default;
            Vector2Int position = new Vector2Int(x, y);
            if (pendingNativeClearSuppression.Remove(position))
            {
                result = new MechanicCrystalClearResult { consumed = true, collectionPosition = position };
                return true;
            }

            if (!IsInside(x, y) || !cells[x, y].HasCrystalPath || IsBaseInteractionBlocked(x, y))
            {
                return false;
            }

            int ownerId = cells[x, y].crystalPathOwnerId;
            if (!crystalPathEntities.TryGetValue(ownerId, out var entity) || entity.cells.Count == 0)
            {
                ClearCrystalPathCell(x, y);
                return false;
            }

            Vector2Int cutPosition = entity.cells[entity.cells.Count - 1];
            return RemoveCrystalCell(cutPosition, collect: true, out result);
        }

        public int GetPipePathOwnerId(int x, int y)
        {
            return IsInside(x, y) ? cells[x, y].pipePathOwnerId : 0;
        }

        public bool TryGetPipeVisualContext(
            int x,
            int y,
            out int pathIndex,
            out int pathLength,
            out int fromDirection,
            out int toDirection)
        {
            pathIndex = 0;
            pathLength = 0;
            fromDirection = 0;
            toDirection = 0;

            if (!IsInside(x, y))
            {
                return false;
            }

            int ownerId = cells[x, y].pipePathOwnerId;
            if (ownerId <= 0 || !pipePathEntities.TryGetValue(ownerId, out var entity) || entity.cells == null)
            {
                return false;
            }

            Vector2Int position = new Vector2Int(x, y);
            pathIndex = entity.cells.IndexOf(position);
            pathLength = entity.cells.Count;
            if (pathIndex < 0)
            {
                return false;
            }

            if (pathIndex > 0)
            {
                fromDirection = DirectionBetween(entity.cells[pathIndex - 1], position);
            }

            if (pathIndex + 1 < entity.cells.Count)
            {
                toDirection = DirectionBetween(position, entity.cells[pathIndex + 1]);
            }
            else
            {
                var block = cells[x, y].baseBlock;
                if (block != null)
                {
                    TryGetPipeExitDirection(block.variant, fromDirection, out toDirection);
                }
            }

            return true;
        }

        public bool TryConsumePipeClear(int x, int y, out MechanicPipeClearResult result)
        {
            result = default;
            Vector2Int position = new Vector2Int(x, y);
            if (pendingNativeClearSuppression.Remove(position))
            {
                result = new MechanicPipeClearResult { consumed = true, collectionPosition = position };
                return true;
            }

            if (!IsInside(x, y) || !cells[x, y].HasPipePath || IsBaseInteractionBlocked(x, y))
            {
                return false;
            }

            int ownerId = cells[x, y].pipePathOwnerId;
            if (!pipePathEntities.TryGetValue(ownerId, out var entity) || entity.cells.Count == 0)
            {
                ClearPipePathCell(x, y);
                return false;
            }

            Vector2Int tail = entity.cells[entity.cells.Count - 1];
            return RemovePipeCell(tail, collect: true, out result);
        }

        private void SuppressEntityNativeClearPositions(int ownerId)
        {
            foreach (Vector2Int occupied in GetOccupiedCells(ownerId))
            {
                pendingNativeClearSuppression.Add(occupied);
            }
        }

        private bool RemoveCrystalCell(Vector2Int position, bool collect, out MechanicCrystalClearResult result)
        {
            result = new MechanicCrystalClearResult
            {
                consumed = true,
                collectionPosition = position
            };

            if (!IsInside(position.x, position.y))
            {
                return false;
            }

            var cell = cells[position.x, position.y];
            int ownerId = cell.crystalPathOwnerId;
            MechanicBlock removedBlock = cell.baseBlock;
            // One crystal path is one collectible mechanic. Extension cells
            // are health/visual segments; collect only when the final base
            // segment is removed.
            bool completesPath = ownerId <= 0;
            if (ownerId > 0 && crystalPathEntities.TryGetValue(ownerId, out var crystalEntity))
            {
                result.blockedColumns = CollectColumns(crystalEntity.cells);
                completesPath = crystalEntity.cells.Count <= 2;
            }
            else
            {
                result.blockedColumns = new List<int> { position.x };
            }

            ClearCrystalPathCell(position.x, position.y);
            pendingNativeClearSuppression.Add(position);

            if (ownerId > 0 && crystalPathEntities.TryGetValue(ownerId, out var entity))
            {
                entity.cells.Remove(position);
                if (entity.cells.Count == 1)
                {
                    Vector2Int basePosition = entity.cells[0];
                    ClearCrystalPathCell(basePosition.x, basePosition.y);
                    pendingNativeClearSuppression.Add(basePosition);
                    entity.cells.Clear();
                    crystalPathEntities.Remove(ownerId);
                }

                for (int i = 0; i < entity.cells.Count; i++)
                {
                    Vector2Int p = entity.cells[i];
                    if (IsInside(p.x, p.y))
                    {
                        cells[p.x, p.y].crystalPathIndex = i;
                    }
                }

                if (entity.cells.Count == 0)
                {
                    crystalPathEntities.Remove(ownerId);
                }
            }

            if (collect && completesPath && removedBlock != null && MechanicBlockTypes.IsCrystal(removedBlock.type))
            {
                var collected = removedBlock.Clone();
                collected.variant = 1;
                collected.visualVariant = 1;
                result.collectedBlock = collected;
                Targets.Collect(collected.type, collected.variant);
            }

            return true;
        }

        private void ClearCrystalPathCell(int x, int y)
        {
            if (!IsInside(x, y))
            {
                return;
            }

            cells[x, y].crystalPathOwnerId = 0;
            cells[x, y].crystalPathIndex = 0;
            cells[x, y].baseBlock = null;
        }

        private static List<int> CollectColumns(IReadOnlyList<Vector2Int> positions)
        {
            var columns = new List<int>();
            if (positions == null)
            {
                return columns;
            }

            for (int i = 0; i < positions.Count; i++)
            {
                int column = positions[i].x;
                if (!columns.Contains(column))
                {
                    columns.Add(column);
                }
            }

            return columns;
        }

        private bool RemovePipeCell(Vector2Int position, bool collect, out MechanicPipeClearResult result)
        {
            result = new MechanicPipeClearResult
            {
                consumed = true,
                collectionPosition = position
            };

            if (!IsInside(position.x, position.y))
            {
                return false;
            }

            var cell = cells[position.x, position.y];
            int ownerId = cell.pipePathOwnerId;
            MechanicBlock removedBlock = cell.baseBlock;
            int removedFromDirection = 0;
            int removedToDirection = 0;
            bool collectStartAfterLastSegment = false;
            Vector2Int startPosition = default;
            MechanicBlock startBlock = null;

            if (ownerId > 0 && pipePathEntities.TryGetValue(ownerId, out var ownerEntity))
            {
                TryResolvePipeClearDirections(ownerEntity, position, removedBlock, out removedFromDirection, out removedToDirection);
                if (ownerEntity.cells.Count > 2)
                {
                    Vector2Int pipeStart = ownerEntity.cells[0];
                    MechanicBlock pipeStartBlock = IsInside(pipeStart.x, pipeStart.y) ? cells[pipeStart.x, pipeStart.y].baseBlock : null;
                    if (pipeStartBlock != null && IsPipeStart(pipeStartBlock.variant))
                    {
                        EnqueueAnimation(
                            pipeStartBlock,
                            pipeStart.x,
                            pipeStart.y,
                            MechanicAnimationAction.Hit,
                            pipeStartBlock.visualVariant > 0 ? pipeStartBlock.visualVariant : pipeStartBlock.variant,
                            pipeStartBlock.visualVariant > 0 ? pipeStartBlock.visualVariant : pipeStartBlock.variant,
                            false);
                    }
                }

                if (collect && ownerEntity.cells.Count == 2 && ownerEntity.cells[1] == position)
                {
                    startPosition = ownerEntity.cells[0];
                    startBlock = IsInside(startPosition.x, startPosition.y) ? cells[startPosition.x, startPosition.y].baseBlock : null;
                    collectStartAfterLastSegment = startBlock != null && IsPipeStart(startBlock.variant);
                }
            }

            if (removedBlock != null)
            {
                EnqueueAnimation(
                    removedBlock,
                    position.x,
                    position.y,
                    MechanicAnimationAction.Die,
                    removedBlock.visualVariant > 0 ? removedBlock.visualVariant : removedBlock.variant,
                    removedBlock.visualVariant > 0 ? removedBlock.visualVariant : removedBlock.variant,
                    true,
                    removedBlock.hp,
                    0,
                    removedBlock.state,
                    0,
                    1,
                    1,
                    removedFromDirection,
                    removedToDirection,
                    collectStartAfterLastSegment ? ownerId : 0);
            }

            if (collectStartAfterLastSegment && startBlock != null)
            {
                EnqueueAnimation(
                    startBlock,
                    startPosition.x,
                    startPosition.y,
                    MechanicAnimationAction.Die,
                    startBlock.visualVariant > 0 ? startBlock.visualVariant : startBlock.variant,
                    startBlock.visualVariant > 0 ? startBlock.visualVariant : startBlock.variant,
                    true,
                    ownerId: ownerId,
                    wavePosition: position);
            }

            ClearPipePathCell(position.x, position.y);
            pendingNativeClearSuppression.Add(position);

            if (ownerId > 0 && pipePathEntities.TryGetValue(ownerId, out var entity))
            {
                entity.cells.Remove(position);
                if (collectStartAfterLastSegment)
                {
                    ClearPipePathCell(startPosition.x, startPosition.y);
                    pendingNativeClearSuppression.Add(startPosition);
                    entity.cells.Clear();
                    pipePathEntities.Remove(ownerId);
                }
                else
                {
                    for (int i = 0; i < entity.cells.Count; i++)
                    {
                        Vector2Int p = entity.cells[i];
                        if (IsInside(p.x, p.y))
                        {
                            cells[p.x, p.y].pipePathIndex = i;
                        }
                    }

                    if (entity.cells.Count == 0)
                    {
                        pipePathEntities.Remove(ownerId);
                    }
                }
            }

            if (collectStartAfterLastSegment)
            {
                var collected = startBlock.Clone();
                collected.variant = 1;
                collected.visualVariant = 1;
                result.collectionPosition = startPosition;
                result.collectedBlock = collected;
                Targets.Collect(collected.type, collected.variant);
            }
            else if (collect && removedBlock != null && IsPipeStart(removedBlock.variant))
            {
                var collected = removedBlock.Clone();
                collected.variant = 1;
                collected.visualVariant = 1;
                result.collectedBlock = collected;
                Targets.Collect(collected.type, collected.variant);
            }

            return true;
        }

        private bool TryResolvePipeClearDirections(
            MechanicPipePathEntity entity,
            Vector2Int position,
            MechanicBlock block,
            out int fromDirection,
            out int toDirection)
        {
            fromDirection = 0;
            toDirection = 0;
            if (entity == null || block == null || entity.cells == null)
            {
                return false;
            }

            int index = entity.cells.IndexOf(position);
            if (index <= 0)
            {
                return false;
            }

            fromDirection = DirectionBetween(entity.cells[index - 1], position);
            if (fromDirection <= 0)
            {
                return false;
            }

            return TryGetPipeExitDirection(block.variant, fromDirection, out toDirection);
        }

        private static int DirectionBetween(Vector2Int from, Vector2Int to)
        {
            Vector2Int delta = to - from;
            if (delta == Vector2Int.up)
            {
                return 1;
            }

            if (delta == Vector2Int.right)
            {
                return 2;
            }

            if (delta == Vector2Int.down)
            {
                return 3;
            }

            if (delta == Vector2Int.left)
            {
                return 4;
            }

            return 0;
        }

        private void ClearPipePathCell(int x, int y)
        {
            if (!IsInside(x, y))
            {
                return;
            }

            cells[x, y].pipePathOwnerId = 0;
            cells[x, y].pipePathIndex = 0;
            cells[x, y].baseBlock = null;
        }

        public bool MoveGophersRandomly()
        {
            if (gopherRelocationReservations.Count > 0)
            {
                pendingGopherRelocationPasses++;
                return true;
            }

            var gophers = new List<MechanicBlock>();
            var originalPositions = new List<Vector2Int>();
            var candidates = new List<Vector2Int>();

            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    var cell = cells[x, y];
                    if (cell == null)
                    {
                        continue;
                    }

                    if (cell.overlayBlock != null && cell.overlayBlock.type == MechanicBlockTypes.Gopher
                        && !cell.HasCurtain)
                    {
                        EnsureRuntimeAnimationOwnerId(cell.overlayBlock);
                        gophers.Add(cell.overlayBlock);
                        originalPositions.Add(new Vector2Int(x, y));
                        cell.overlayBlock = null;
                    }
                    else if (cell.HasBase
                        && !IsBaseInteractionBlocked(x, y)
                        && !reservedGopherTargets.Contains(new Vector2Int(x, y)))
                    {
                        candidates.Add(new Vector2Int(x, y));
                    }
                }
            }

            bool moved = false;
            for (int i = 0; i < gophers.Count; i++)
            {
                var gopher = gophers[i];
                if (candidates.Count == 0)
                {
                    Vector2Int original = originalPositions[i];
                    cells[original.x, original.y].overlayBlock = gopher;
                    continue;
                }

                int index = UnityEngine.Random.Range(0, candidates.Count);
                Vector2Int target = candidates[index];
                candidates.RemoveAt(index);
                int ownerId = EnsureRuntimeAnimationOwnerId(gopher);
                gopherRelocationReservations[ownerId] = new GopherRelocationReservation
                {
                    ownerId = ownerId,
                    block = gopher,
                    source = originalPositions[i],
                    target = target
                };
                reservedGopherTargets.Add(target);
                EnqueueRelocateAnimation(gopher, originalPositions[i], target);
                moved = true;
            }

            return moved;
        }

        public bool CommitGopherRelocation(
            int ownerId,
            Vector2Int requestedTarget,
            out Vector2Int committedTarget)
        {
            committedTarget = requestedTarget;
            if (ownerId <= 0
                || !gopherRelocationReservations.TryGetValue(
                    ownerId,
                    out GopherRelocationReservation reservation)
                || reservation?.block == null)
            {
                return false;
            }

            gopherRelocationReservations.Remove(ownerId);
            reservedGopherTargets.Remove(reservation.target);

            Vector2Int target = reservation.target;
            if (!CanCommitGopherAt(target))
            {
                var candidates = new List<Vector2Int>();
                for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
                {
                    for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                    {
                        var candidate = new Vector2Int(x, y);
                        if (CanCommitGopherAt(candidate)
                            && !reservedGopherTargets.Contains(candidate))
                        {
                            candidates.Add(candidate);
                        }
                    }
                }

                if (candidates.Count > 0)
                {
                    target = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                }
                else
                {
                    target = reservation.source;
                }
            }

            if (!IsInside(target.x, target.y))
            {
                return false;
            }

            cells[target.x, target.y].overlayBlock = reservation.block;
            committedTarget = target;

            if (gopherRelocationReservations.Count == 0
                && pendingGopherRelocationPasses > 0)
            {
                pendingGopherRelocationPasses--;
                MoveGophersRandomly();
            }

            return true;
        }

        private bool CanCommitGopherAt(Vector2Int position)
        {
            return IsInside(position.x, position.y)
                && cells[position.x, position.y].HasBase
                && !IsBaseInteractionBlocked(position.x, position.y);
        }

        private void EnqueueRelocateAnimation(MechanicBlock block, Vector2Int from, Vector2Int to)
        {
            if (block == null || !IsInside(from.x, from.y) || !IsInside(to.x, to.y))
            {
                return;
            }

            int currentVariant = block.visualVariant > 0 ? block.visualVariant : block.variant;
            int ownerId = EnsureRuntimeAnimationOwnerId(block);
            pendingAnimationRequests.Add(new MechanicAnimationRequest
            {
                type = block.type,
                variant = currentVariant,
                fromVariant = currentVariant,
                toVariant = currentVariant,
                hp = block.hp,
                toHp = block.hp,
                state = block.state,
                toState = block.state,
                x = from.x,
                y = from.y,
                targetX = to.x,
                targetY = to.y,
                ownerId = ownerId,
                position = from,
                width = 1,
                height = 1,
                action = MechanicAnimationAction.Relocate
            });
        }

        private int EnsureRuntimeAnimationOwnerId(MechanicBlock block)
        {
            if (block == null)
            {
                return 0;
            }

            if (block.runtimeId <= 0)
            {
                block.runtimeId = nextRuntimeAnimationOwnerId++;
            }

            return block.runtimeId;
        }

        public MechanicCurtainConfig FindCurtain(int x, int y)
        {
            if (Config.curtains == null)
            {
                return null;
            }

            foreach (var curtain in Config.curtains)
            {
                var def = MechanicBlockDefs.Get(MechanicBlockTypes.Curtain, curtain.variant);
                int height = Mathf.Max(1, def.height);
                int anchorY = JsonTopYToMultiCellAnchorY(curtain.y, height);
                if (x >= curtain.x && x < curtain.x + def.width && y >= anchorY && y < anchorY + def.height)
                {
                    return curtain;
                }
            }

            return null;
        }

        public bool IsInside(int x, int y)
        {
            return x >= 0 && x < MechanicBoardFactory.BoardWidth && y >= 0 && y < MechanicBoardFactory.BoardHeight;
        }

        public bool IsBaseInteractionBlocked(int x, int y)
        {
            if (!IsInside(x, y))
            {
                return false;
            }

            if (cells[x, y].HasCurtain || cells[x, y].HasOverlay)
            {
                return true;
            }

            int crystalOwnerId = cells[x, y].crystalPathOwnerId;
            if (crystalOwnerId > 0 && crystalPathEntities.TryGetValue(crystalOwnerId, out MechanicCrystalPathEntity crystal))
            {
                foreach (Vector2Int member in crystal.cells)
                {
                    if (cells[member.x, member.y].HasCurtain || cells[member.x, member.y].HasOverlay)
                    {
                        return true;
                    }
                }
            }

            int pipeOwnerId = cells[x, y].pipePathOwnerId;
            if (pipeOwnerId > 0 && pipePathEntities.TryGetValue(pipeOwnerId, out MechanicPipePathEntity pipe))
            {
                foreach (Vector2Int member in pipe.cells)
                {
                    if (cells[member.x, member.y].HasCurtain || cells[member.x, member.y].HasOverlay)
                    {
                        return true;
                    }
                }
            }

            // Multi-cell bases act as one element: covering any occupied cell
            // pauses the entire entity, including clicks on its exposed cells.
            int ownerId = cells[x, y].multiCellOwnerId;
            if (ownerId <= 0 || !multiCellEntities.TryGetValue(ownerId, out MechanicMultiCellEntity entity)
                || entity.isOverlay)
            {
                return false;
            }

            foreach (Vector2Int occupied in GetOccupiedCells(ownerId))
            {
                MechanicCell member = cells[occupied.x, occupied.y];
                if (member.HasCurtain || member.HasOverlay)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsBaseOccupied(int x, int y)
        {
            return IsInside(x, y) && (cells[x, y].HasBase || cells[x, y].HasMultiCell);
        }

        private bool IsBlockedForGravity(int x, int y)
        {
            if (!IsInside(x, y))
            {
                return true;
            }

            var cell = cells[x, y];
            return IsBaseOccupied(x, y) || cell.HasOverlay || cell.HasCurtain;
        }

        private static int ResolveNormalVariant(Block block)
        {
            string typeId = block.IsValid && block.Type != null ? block.Type.TypeId : null;
            if (int.TryParse(typeId, out int numericVariant) && numericVariant >= 1 && numericVariant <= 7)
            {
                return numericVariant;
            }

            if (!string.IsNullOrEmpty(typeId)
                && typeId.StartsWith(MechanicBlockTypes.Normal + "_", System.StringComparison.Ordinal)
                && int.TryParse(typeId.Substring(typeId.IndexOf('_') + 1), out int mechanicVariant)
                && mechanicVariant >= 1
                && mechanicVariant <= 7)
            {
                return mechanicVariant;
            }

            // MechanicVisualRegistry uses the legacy client IDs `1_1`...
            // `1_7` for ordinary colours. Treat that prefix exactly like the
            // explicit Normal_ form so a replaced green/orange Shape does not
            // become the default red block when mirrored to the mechanic board.
            if (!string.IsNullOrEmpty(typeId)
                && typeId.StartsWith("1_", System.StringComparison.Ordinal)
                && int.TryParse(typeId.Substring(2), out int registryVariant)
                && registryVariant >= 1
                && registryVariant <= 7)
            {
                return registryVariant;
            }

            // LevelConfig/ChallengeLevel uses the same normal palette order as
            // MechanicBlockDefs and MechanicProjectBlockMapper. Keep authored
            // ordinary colours stable when mirroring a placed project Shape
            // into the mechanic runtime board.
            switch (typeId?.ToLowerInvariant())
            {
                case "yellow":
                    return 1;
                case "green":
                    return 2;
                case "purpel":
                case "purple":
                    return 3;
                case "skyblue":
                case "cyan":
                    return 4;
                case "blue":
                    return 5;
                case "orange":
                    return 6;
                case "red":
                    return 7;
                default:
                    return 1;
            }
        }

        private static bool TryResolveQueueMechanicType(string typeId, out int type, out int variant)
        {
            type = 0;
            variant = 0;
            if (string.IsNullOrEmpty(typeId))
            {
                return false;
            }

            string[] parts = typeId.Split('_');
            if (parts.Length != 2
                || !int.TryParse(parts[0], out type)
                || !int.TryParse(parts[1], out variant))
            {
                type = 0;
                variant = 0;
                return false;
            }

            return (type == MechanicBlockTypes.Gem && variant >= 1 && variant <= 6)
                || (type == MechanicBlockTypes.BlockGroup && variant == 1);
        }

        private void BuildCells()
        {
            cells = new MechanicCell[MechanicBoardFactory.BoardWidth, MechanicBoardFactory.BoardHeight];
            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    cells[x, y] = new MechanicCell { x = x, y = y };
                }
            }

            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    ApplyConfigCell(x, y);
                }
            }

            BuildCrystalPaths();
            BuildPipePaths();
            BuildCurtains();
        }

        private void BuildCurtains()
        {
            curtainEntities.Clear();
            nextCurtainEntityId = 1;
            if (Config.curtains == null)
            {
                return;
            }

            foreach (var curtain in Config.curtains)
            {
                if (curtain == null)
                {
                    continue;
                }

                var block = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Curtain, curtain.variant, true);
                var def = MechanicBlockDefs.Get(MechanicBlockTypes.Curtain, curtain.variant);
                int width = Mathf.Max(1, def.width);
                int height = Mathf.Max(1, def.height);
                int anchorX = curtain.x;
                int anchorY = JsonTopYToMultiCellAnchorY(curtain.y, height);
                if (!IsInside(anchorX, anchorY) || anchorX + width > MechanicBoardFactory.BoardWidth || anchorY + height > MechanicBoardFactory.BoardHeight)
                {
                    Debug.LogWarning($"[MechanicBoardRuntime] Curtain variant={curtain.variant} at ({anchorX},{anchorY}) overflows board.");
                    continue;
                }

                int id = nextCurtainEntityId++;
                block.color = curtain.color;
                block.hp = Mathf.Max(1, curtain.requiredClearCount);
                var entity = new MechanicCurtainRuntimeEntity
                {
                    id = id,
                    anchorX = anchorX,
                    anchorY = anchorY,
                    width = width,
                    height = height,
                    variant = curtain.variant,
                    color = curtain.color,
                    remainingLayer = block.hp,
                    block = block
                };

                bool overlaps = false;
                for (int dy = 0; dy < height; dy++)
                {
                    for (int dx = 0; dx < width; dx++)
                    {
                        if (cells[anchorX + dx, anchorY + dy].curtainOwnerId > 0)
                        {
                            overlaps = true;
                        }
                    }
                }

                if (overlaps)
                {
                    Debug.LogWarning($"[MechanicBoardRuntime] Curtain variant={curtain.variant} at ({anchorX},{anchorY}) overlaps another curtain.");
                    continue;
                }

                curtainEntities.Add(id, entity);
                for (int dy = 0; dy < height; dy++)
                {
                    for (int dx = 0; dx < width; dx++)
                    {
                        cells[anchorX + dx, anchorY + dy].curtainOwnerId = id;
                    }
                }
            }
        }

        private void BuildCrystalPaths()
        {
            crystalPathEntities.Clear();
            nextCrystalPathEntityId = 1;

            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    var block = cells[x, y].baseBlock;
                    if (block == null || !MechanicBlockTypes.IsCrystal(block.type) || !IsCrystalBase(block.variant))
                    {
                        continue;
                    }

                    TryCreateCrystalPath(x, y, block.type, block.direction);
                }
            }
        }

        private bool TryCreateCrystalPath(int baseX, int baseY, int type, int direction)
        {
            if (direction < 1 || direction > 4 || cells[baseX, baseY].HasCrystalPath)
            {
                return false;
            }

            Vector2Int step = DirectionToVector(direction);
            var path = new List<Vector2Int> { new Vector2Int(baseX, baseY) };
            int x = baseX + step.x;
            int y = baseY + step.y;

            while (IsInside(x, y))
            {
                var block = cells[x, y].baseBlock;
                if (block == null || block.type != type || !IsCrystalExtensionForDirection(block.variant, direction))
                {
                    break;
                }

                path.Add(new Vector2Int(x, y));
                x += step.x;
                y += step.y;
            }

            if (path.Count < 2)
            {
                return false;
            }

            int id = nextCrystalPathEntityId++;
            var entity = new MechanicCrystalPathEntity
            {
                id = id,
                direction = direction
            };
            entity.cells.AddRange(path);
            crystalPathEntities.Add(id, entity);

            for (int i = 0; i < path.Count; i++)
            {
                Vector2Int p = path[i];
                cells[p.x, p.y].crystalPathOwnerId = id;
                cells[p.x, p.y].crystalPathIndex = i;
            }

            return true;
        }

        private static bool IsCrystalBase(int variant)
        {
            return variant >= 1 && variant <= 4;
        }

        private static bool IsCrystalExtensionForDirection(int variant, int direction)
        {
            return variant == direction + 4;
        }

        private static Vector2Int DirectionToVector(int direction)
        {
            switch (direction)
            {
                case 1:
                    return Vector2Int.up;
                case 2:
                    return Vector2Int.right;
                case 3:
                    return Vector2Int.down;
                case 4:
                    return Vector2Int.left;
                default:
                    return Vector2Int.zero;
            }
        }

        private void BuildPipePaths()
        {
            pipePathEntities.Clear();
            nextPipePathEntityId = 1;

            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    var block = cells[x, y].baseBlock;
                    if (block == null || block.type != MechanicBlockTypes.Pipe || !IsPipeStart(block.variant))
                    {
                        continue;
                    }

                    TryCreatePipePath(x, y, block.direction);
                }
            }
        }

        private bool TryCreatePipePath(int startX, int startY, int startDirection)
        {
            if (startDirection < 1 || startDirection > 4 || cells[startX, startY].HasPipePath)
            {
                return false;
            }

            var path = new List<Vector2Int> { new Vector2Int(startX, startY) };
            var visited = new HashSet<Vector2Int> { new Vector2Int(startX, startY) };
            int moveDirection = startDirection;
            Vector2Int step = DirectionToVector(moveDirection);
            int x = startX + step.x;
            int y = startY + step.y;

            while (IsInside(x, y))
            {
                Vector2Int position = new Vector2Int(x, y);
                if (!visited.Add(position))
                {
                    Debug.LogWarning($"[MechanicBoardRuntime] Pipe path at ({startX},{startY}) loops at ({x},{y}).");
                    return false;
                }

                var block = cells[x, y].baseBlock;
                if (block == null || block.type != MechanicBlockTypes.Pipe || IsPipeStart(block.variant))
                {
                    break;
                }

                if (!TryGetPipeExitDirection(block.variant, moveDirection, out int exitDirection))
                {
                    Debug.LogWarning($"[MechanicBoardRuntime] Pipe path at ({startX},{startY}) cannot move through variant {block.variant} at ({x},{y}) from direction {moveDirection}.");
                    break;
                }

                path.Add(position);
                if (exitDirection == 0)
                {
                    break;
                }

                moveDirection = exitDirection;
                step = DirectionToVector(moveDirection);
                x += step.x;
                y += step.y;
            }

            if (path.Count < 2)
            {
                return false;
            }

            int id = nextPipePathEntityId++;
            var entity = new MechanicPipePathEntity
            {
                id = id,
                startDirection = startDirection
            };
            entity.cells.AddRange(path);
            pipePathEntities.Add(id, entity);

            for (int i = 0; i < path.Count; i++)
            {
                Vector2Int p = path[i];
                cells[p.x, p.y].pipePathOwnerId = id;
                cells[p.x, p.y].pipePathIndex = i;
            }

            return true;
        }

        private static bool IsPipeStart(int variant)
        {
            return variant >= 1 && variant <= 4;
        }

        private static bool TryGetPipeExitDirection(int variant, int moveDirection, out int exitDirection)
        {
            exitDirection = 0;
            switch (variant)
            {
                case 5:
                    return TryResolvePipeCorner(moveDirection, 2, 3, out exitDirection);
                case 6:
                    return TryResolvePipeCorner(moveDirection, 4, 3, out exitDirection);
                case 7:
                    return TryResolvePipeCorner(moveDirection, 4, 1, out exitDirection);
                case 8:
                    return TryResolvePipeCorner(moveDirection, 2, 1, out exitDirection);
                case 9:
                case 11:
                    if (moveDirection == 1 || moveDirection == 3)
                    {
                        exitDirection = moveDirection;
                        return true;
                    }

                    return false;
                case 10:
                case 12:
                    if (moveDirection == 2 || moveDirection == 4)
                    {
                        exitDirection = moveDirection;
                        return true;
                    }

                    return false;
                default:
                    return false;
            }
        }

        private static bool TryResolvePipeCorner(int moveDirection, int sideA, int sideB, out int exitDirection)
        {
            if (moveDirection == OppositeDirection(sideA))
            {
                exitDirection = sideB;
                return true;
            }

            if (moveDirection == OppositeDirection(sideB))
            {
                exitDirection = sideA;
                return true;
            }

            exitDirection = 0;
            return false;
        }

        private static int OppositeDirection(int direction)
        {
            switch (direction)
            {
                case 1:
                    return 3;
                case 2:
                    return 4;
                case 3:
                    return 1;
                case 4:
                    return 2;
                default:
                    return 0;
            }
        }

        private void ApplyConfigCell(int x, int y)
        {
            List<int> data = null;
            int jsonY = BoardYToJsonY(y);
            if (Config.board != null && jsonY >= 0 && jsonY < Config.board.Count && Config.board[jsonY] != null && x < Config.board[jsonY].Count)
            {
                data = Config.board[jsonY][x];
            }

            if (data == null || data.Count < 2)
            {
                return;
            }

            if (cells[x, y].HasMultiCell && !cells[x, y].isMultiCellAnchor)
            {
                Debug.LogWarning($"[MechanicBoardRuntime] Ignored board cell ({x},{y}) because it is covered by multi-cell entity {cells[x, y].multiCellOwnerId}.");
                return;
            }

            MechanicBlock baseBlock = MechanicBlockDefs.CreateRuntimeBlock(data[0], data[1]);
            MechanicBlockDef baseDef = MechanicBlockDefs.Get(baseBlock.type, baseBlock.variant);
            if (ShouldCreateMultiCellEntity(baseBlock, baseDef))
            {
                ResolveMultiCellSize(baseBlock, baseDef, out _, out int multiCellHeight);
                int anchorY = JsonTopYToMultiCellAnchorY(jsonY, multiCellHeight);
                TryCreateMultiCellEntity(x, anchorY, baseBlock, baseDef, false);
            }
            else
            {
                cells[x, y].baseBlock = baseBlock;
            }

            if (data.Count >= 4)
            {
                cells[x, y].overlayBlock = MechanicBlockDefs.CreateRuntimeBlock(data[2], data[3], true);
                ApplyCurtainRuntimeData(x, y);
            }
        }

        private bool TryCreateMultiCellEntity(int anchorX, int anchorY, MechanicBlock block, MechanicBlockDef def, bool isOverlay)
        {
            ResolveMultiCellSize(block, def, out int width, out int height);

            for (int dy = 0; dy < height; dy++)
            {
                for (int dx = 0; dx < width; dx++)
                {
                    int x = anchorX + dx;
                    int y = anchorY + dy;
                    if (!IsInside(x, y))
                    {
                        Debug.LogWarning($"[MechanicBoardRuntime] Multi-cell block type={block.type}, variant={block.variant} at ({anchorX},{anchorY}) overflows board.");
                        return false;
                    }

                    var cell = cells[x, y];
                    if (cell.HasBase || cell.HasOverlay || cell.HasMultiCell)
                    {
                        Debug.LogWarning($"[MechanicBoardRuntime] Multi-cell block type={block.type}, variant={block.variant} at ({anchorX},{anchorY}) overlaps occupied cell ({x},{y}).");
                        return false;
                    }
                }
            }

            int id = nextMultiCellEntityId++;
            if (block.type == MechanicBlockTypes.CupHolder)
            {
                block.hp = 0;
                block.state = 0;
            }
            else if (block.type == MechanicBlockTypes.TargetBox)
            {
                block.hp = 2;
                block.state = 2;
                block.variant = 1;
                block.visualVariant = 1;
            }

            var entity = new MechanicMultiCellEntity
            {
                id = id,
                block = block,
                anchorX = anchorX,
                anchorY = anchorY,
                width = width,
                height = height,
                isOverlay = isOverlay
            };

            if (block.type == MechanicBlockTypes.CupHolder)
            {
                entity.cupHolderCups = new bool[width, height];
                for (int cupY = 0; cupY < height; cupY++)
                {
                    for (int cupX = 0; cupX < width; cupX++)
                    {
                        entity.cupHolderCups[cupX, cupY] = true;
                    }
                }
            }
            else if (block.type == MechanicBlockTypes.TargetBox)
            {
                entity.targetBoxItems = new bool[width, height];
                for (int itemY = 0; itemY < height; itemY++)
                {
                    for (int itemX = 0; itemX < width; itemX++)
                    {
                        entity.targetBoxItems[itemX, itemY] = true;
                    }
                }
            }

            multiCellEntities.Add(id, entity);

            for (int dy = 0; dy < height; dy++)
            {
                for (int dx = 0; dx < width; dx++)
                {
                    int x = anchorX + dx;
                    int y = anchorY + dy;
                    cells[x, y].multiCellOwnerId = id;
                    cells[x, y].isMultiCellAnchor = dx == 0 && dy == 0;
                }
            }

            cells[anchorX, anchorY].baseBlock = block;
            return true;
        }

        private bool ShouldCreateMultiCellEntity(MechanicBlock block, MechanicBlockDef def)
        {
            if (block == null || def == null || def.isOverlay || block.isOverlay)
            {
                return false;
            }

            if (block.type != MechanicBlockTypes.GiftBox
                && block.type != MechanicBlockTypes.BirdNest
                && block.type != MechanicBlockTypes.CupHolder
                && block.type != MechanicBlockTypes.TargetBox)
            {
                return false;
            }

            var visual = MechanicVisualResolver.Resolve(visualRegistry, block, MechanicVisualPurpose.Board);
            return visual.isMultiCell || def.isMultiCellVisual;
        }

        private void ResolveMultiCellSize(MechanicBlock block, MechanicBlockDef def, out int width, out int height)
        {
            var visual = MechanicVisualResolver.Resolve(visualRegistry, block, MechanicVisualPurpose.Board);
            width = visual.isMultiCell && visual.width > 0 ? visual.width : def.width;
            height = visual.isMultiCell && visual.height > 0 ? visual.height : def.height;
            width = Mathf.Max(1, width);
            height = Mathf.Max(1, height);
        }

        private static MechanicBlock CreateBirdNestChildBlock()
        {
            var child = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.BirdNest, 1);
            child.hp = 0;
            child.state = 0;
            child.variant = 1;
            child.visualVariant = 1;
            return child;
        }

        private void ApplyCurtainRuntimeData(int x, int y)
        {
            var overlay = cells[x, y].overlayBlock;
            if (overlay == null || overlay.type != MechanicBlockTypes.Curtain)
            {
                return;
            }

            var curtain = FindCurtain(x, y);
            if (curtain == null)
            {
                return;
            }

            overlay.color = curtain.color;
            overlay.hp = System.Math.Max(1, curtain.requiredClearCount);
        }

        private void SpendStep()
        {
            if (RemainingSteps > 0)
            {
                RemainingSteps--;
            }
        }

        private static int BoardYToJsonY(int boardY)
        {
            return MechanicBoardFactory.BoardHeight - 1 - boardY;
        }

        private static int JsonYToBoardY(int jsonY)
        {
            return MechanicBoardFactory.BoardHeight - 1 - jsonY;
        }

        private static int JsonTopYToMultiCellAnchorY(int jsonY, int height)
        {
            return JsonYToBoardY(jsonY) - Mathf.Max(1, height) + 1;
        }
    }
}

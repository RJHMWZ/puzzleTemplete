using System;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using MechanicPuzzle.Preview;
using MechanicPuzzle.Shared;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public class ShapeFactory
	{
		private readonly LevelConfig levelConfig;

		private readonly IEventBus eventBus;

		private readonly Dictionary<string, BlockTypeData> resolvedSpecialTypes = new Dictionary<string, BlockTypeData>();

		private readonly Dictionary<string, int> generatedGemCounts = new Dictionary<string, int>();

		private CollectionTracker collectionTracker;

		public ShapeFactory(LevelConfig config, IEventBus eventBus)
		{
			levelConfig = config;
			this.eventBus = eventBus;
			config?.BuildCache();
		}

		public void SetCollectionTracker(CollectionTracker tracker)
		{
			collectionTracker = tracker;
			generatedGemCounts.Clear();
		}

		public void ReconcileGemReservations(IEnumerable<Chessboard> boards)
		{
			generatedGemCounts.Clear();
			if (collectionTracker == null || !collectionTracker.IsInitialized || boards == null)
			{
				return;
			}
			foreach (Chessboard board in boards)
			{
				if (board?.Cells == null)
				{
					continue;
				}
				int width = ((board.Config != null) ? board.Config.Width : board.Cells.GetLength(0));
				int height = ((board.Config != null) ? board.Config.Height : board.Cells.GetLength(1));
				for (int x = 0; x < width; x++)
				{
					for (int y = 0; y < height; y++)
					{
						Cell cell = board.Cells[x, y];
						if (cell != null && cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.Type != null)
						{
							string typeId = cell.CurrentBlock.Value.Type.TypeId;
							if (TryParseGemQueueType(typeId, out var _) && collectionTracker.GetProgress(typeId).required > 0)
							{
								CountGeneratedGem(typeId, 1);
							}
						}
					}
				}
			}
			if (generatedGemCounts.Count <= 0)
			{
				return;
			}
			List<string> generatedText = new List<string>();
			foreach (KeyValuePair<string, int> generated in generatedGemCounts)
			{
				generatedText.Add(generated.Key + "=" + generated.Value);
			}
			Debug.Log("[ShapeFactory] Reconciled generated gem budget: " + string.Join(", ", generatedText));
		}

		public int TrimExcessGemQueue(IEnumerable<Chessboard> boards)
		{
			if (collectionTracker == null || !collectionTracker.IsInitialized || boards == null)
			{
				return 0;
			}
			BlockTypeCollection collection = levelConfig?.BlockTypeCollection;
			List<string> budgetTypes = new List<string>(generatedGemCounts.Keys);
			int replaced = 0;
			foreach (string typeId in budgetTypes)
			{
				if (!TryParseGemQueueType(typeId, out var _))
				{
					continue;
				}
				(int, int) progress = collectionTracker.GetProgress(typeId);
				int excess = Mathf.Max(0, generatedGemCounts[typeId] - progress.Item2);
				if (excess <= 0)
				{
					continue;
				}
				foreach (Chessboard board in boards)
				{
					if (!IsChallengeCandidateBoard(board) || excess <= 0)
					{
						continue;
					}
					for (int x = 0; x < board.Config.Width; x++)
					{
						if (excess <= 0)
						{
							break;
						}
						for (int y = 0; y < board.Config.Height; y++)
						{
							if (excess <= 0)
							{
								break;
							}
							Cell cell = board.Cells[x, y];
							if (cell != null && cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.Type != null && string.Equals(cell.CurrentBlock.Value.Type.TypeId, typeId, StringComparison.OrdinalIgnoreCase))
							{
								BlockTypeData fallback = ResolveQueueFallbackType(collection, board, cell.ShapeId);
								if (fallback != null && board.ReplaceBlockBySystem(new Vector2Int(x, y), new Block(fallback)))
								{
									excess--;
									replaced++;
								}
							}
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

		public int ClearCompletedGemQueue(IEnumerable<Chessboard> boards, string typeId)
		{
			if (collectionTracker == null || !collectionTracker.IsInitialized || boards == null || !TryParseGemQueueType(typeId, out var _))
			{
				return 0;
			}
			BlockTypeCollection collection = levelConfig?.BlockTypeCollection;
			(int, int) progress = collectionTracker.GetProgress(typeId);
			if (progress.Item2 <= 0 || progress.Item1 < progress.Item2)
			{
				return 0;
			}
			int replaced = 0;
			foreach (Chessboard board in boards)
			{
				if (!IsChallengeCandidateBoard(board))
				{
					continue;
				}
				for (int x = 0; x < board.Config.Width; x++)
				{
					for (int y = 0; y < board.Config.Height; y++)
					{
						Cell cell = board.Cells[x, y];
						if (cell != null && cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.Type != null && string.Equals(cell.CurrentBlock.Value.Type.TypeId, typeId, StringComparison.OrdinalIgnoreCase))
						{
							BlockTypeData fallback = ResolveQueueFallbackType(collection, board, cell.ShapeId);
							if (fallback != null && board.ReplaceBlockBySystem(new Vector2Int(x, y), new Block(fallback)))
							{
								replaced++;
							}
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
			return board != null && board.Config != null && board.Config.AutoRefillWhenEmpty && board.Config.AllowRemoveShape && !board.Config.AllowPlaceShape;
		}

		private BlockTypeData ResolveQueueFallbackType(BlockTypeCollection collection, Chessboard board, int shapeId)
		{
			if (collection == null)
			{
				return null;
			}
			if (board?.Cells != null && shapeId != 0)
			{
				for (int x = 0; x < board.Config.Width; x++)
				{
					for (int y = 0; y < board.Config.Height; y++)
					{
						Cell cell = board.Cells[x, y];
						if (cell == null || cell.ShapeId != shapeId || !cell.CurrentBlock.HasValue || !cell.CurrentBlock.Value.IsValid)
						{
							continue;
						}
						string existingTypeId = cell.CurrentBlock.Value.Type.TypeId;
						if (!TryParseGemQueueType(existingTypeId, out var _))
						{
							BlockTypeData existing = cell.CurrentBlock.Value.Type;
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
			ShapeTemplate template = levelConfig.ShapeLibrary.GetTemplate(variant.TemplateId);
			if (template == null)
			{
				Debug.LogWarning("ShapeFactory: Template '" + variant.TemplateId + "' not found!");
				return null;
			}
			Shape shape = CreateWithColorMode(template, variant);
			if (shape != null)
			{
				eventBus?.Publish(new ShapeCreatedEvent(shape, sourceChessboard));
			}
			return shape;
		}

		public Shape CreateFromVariantId(string variantId, Chessboard sourceChessboard = null)
		{
			ShapeVariant variant = levelConfig?.GetVariant(variantId);
			return CreateFromVariant(variant, sourceChessboard);
		}

		private Shape CreateWithColorMode(ShapeTemplate template, ShapeVariant variant)
		{
			BlockTypeCollection collection = levelConfig.BlockTypeCollection;
			Vector2Int[] offsets = template.Offsets;
			int blockCount = ((offsets != null) ? offsets.Length : 0);
			if (blockCount == 0)
			{
				return null;
			}
			BlockTypeData[] colors = null;
			int[][] blockGroupVariantsByIndex = new int[blockCount][];
			ThemeManager themeManager = ((SceneInitializer.Instance != null) ? SceneInitializer.Instance.ThemeManager : null);
			if (themeManager != null && themeManager.CurrentTheme != null && !string.IsNullOrEmpty(themeManager.CurrentTheme.BlockTypeId))
			{
				BlockTypeData themeColor = collection.GetType(themeManager.CurrentTheme.BlockTypeId);
				if (themeColor != null)
				{
					colors = new BlockTypeData[blockCount];
					for (int j = 0; j < blockCount; j++)
					{
						colors[j] = themeColor;
					}
					if (variant.SpecialBlocks == null || variant.SpecialBlocks.Length == 0)
					{
						return new Shape(template, colors);
					}
				}
			}
			if (colors == null)
			{
				switch (variant.ColorMode)
				{
				case ShapeColorMode.UseTemplateColors:
				case ShapeColorMode.SingleColor:
				{
					BlockTypeData singleColor = collection.GetType(variant.BlockTypeId);
					if (singleColor == null)
					{
						Debug.LogWarning("ShapeFactory: BlockType '" + variant.BlockTypeId + "' not found!");
						return null;
					}
					colors = new BlockTypeData[blockCount];
					for (int n = 0; n < blockCount; n++)
					{
						colors[n] = singleColor;
					}
					break;
				}
				case ShapeColorMode.RandomSingleColor:
				{
					BlockTypeData randomColor = GetRandomBlockType(variant.RandomColorPool);
					if (randomColor == null)
					{
						Debug.LogWarning("ShapeFactory: No valid block type for random color!");
						return null;
					}
					colors = new BlockTypeData[blockCount];
					for (int m = 0; m < blockCount; m++)
					{
						colors[m] = randomColor;
					}
					break;
				}
				case ShapeColorMode.RandomPerBlock:
				{
					colors = new BlockTypeData[blockCount];
					for (int k = 0; k < blockCount; k++)
					{
						colors[k] = GetRandomBlockType(variant.RandomColorPool);
					}
					break;
				}
				default:
					return null;
				}
			}
			if (variant.SpecialBlocks != null && variant.SpecialBlocks.Length != 0)
			{
				List<int> availableIndices = new List<int>();
				for (int l = 0; l < blockCount; l++)
				{
					availableIndices.Add(l);
				}
				SpecialBlockConfig[] specialBlocks = variant.SpecialBlocks;
				foreach (SpecialBlockConfig specialConfig in specialBlocks)
				{
					if (specialConfig == null || string.IsNullOrEmpty(specialConfig.BlockTypeId))
					{
						continue;
					}
					BlockTypeData specialType = ResolveSpecialBlockType(collection, specialConfig.BlockTypeId);
					if (specialType == null)
					{
						Debug.LogWarning("ShapeFactory: Special block type '" + specialConfig.BlockTypeId + "' could not be resolved; keeping the normal cell.");
						continue;
					}
					int generatedCount = 0;
					int maxCount = Mathf.Min(specialConfig.Count, availableIndices.Count);
					int variant2;
					bool isGoalBackedChallengeGem = TryParseGemQueueType(specialConfig.BlockTypeId, out variant2);
					if (isGoalBackedChallengeGem)
					{
						maxCount = LimitGemSpawnToRemainingGoal(specialConfig.BlockTypeId, maxCount);
					}
					if (maxCount <= 0)
					{
						continue;
					}
					List<int> shuffledIndices = new List<int>(availableIndices);
					ShuffleList(shuffledIndices);
					foreach (int idx in shuffledIndices)
					{
						if (generatedCount >= maxCount)
						{
							break;
						}
						if (UnityEngine.Random.value <= specialConfig.Chance)
						{
							colors[idx] = specialType;
							if (specialConfig.BlockTypeId == $"{15}_1")
							{
								blockGroupVariantsByIndex[idx] = (int[])specialConfig.BlockGroupVariants?.Clone();
							}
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
			Shape shape = new Shape(template, colors);
			for (int i = 0; i < blockCount; i++)
			{
				if (blockGroupVariantsByIndex[i] != null)
				{
					Block block = shape.Blocks[i];
					block.BlockGroupVariants = blockGroupVariantsByIndex[i];
					shape.Blocks[i] = block;
				}
			}
			return shape;
		}

		private int LimitGemSpawnToRemainingGoal(string typeId, int requestedCount)
		{
			if (requestedCount <= 0 || collectionTracker == null || !collectionTracker.IsInitialized)
			{
				return requestedCount;
			}
			(int, int) progress = collectionTracker.GetProgress(typeId);
			if (progress.Item2 <= 0)
			{
				return 0;
			}
			int totalGenerated;
			int generated = (generatedGemCounts.TryGetValue(typeId, out totalGenerated) ? Mathf.Max(0, totalGenerated) : 0);
			int remaining = Mathf.Max(0, progress.Item2 - generated);
			int allowed = Mathf.Min(requestedCount, remaining);
			if (allowed != requestedCount)
			{
				Debug.Log($"[ShapeFactory] Gem budget {typeId}: goal={progress.Item2}, " + $"generated={generated}, remaining={remaining}, requested={requestedCount}, allowed={allowed}");
			}
			return allowed;
		}

		private void CountGeneratedGem(string typeId, int count)
		{
			if (count > 0 && !string.IsNullOrEmpty(typeId))
			{
				generatedGemCounts[typeId] = (generatedGemCounts.TryGetValue(typeId, out var current) ? (current + count) : count);
			}
		}

		public void ReleaseGemReservations(Shape shape)
		{
			if (shape?.Blocks == null)
			{
				return;
			}
			Block[] blocks = shape.Blocks;
			for (int i = 0; i < blocks.Length; i++)
			{
				Block block = blocks[i];
				string typeId = block.Type?.TypeId;
				if (TryParseGemQueueType(typeId, out var _) && generatedGemCounts.TryGetValue(typeId, out var generated))
				{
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
		}

		private BlockTypeData ResolveSpecialBlockType(BlockTypeCollection collection, string typeId)
		{
			if (string.IsNullOrEmpty(typeId))
			{
				return null;
			}
			if (!IsClientQueueSpecialType(typeId))
			{
				return collection.GetType(typeId);
			}
			if (!IsClientQueueSpecialType(typeId))
			{
				Debug.LogWarning("ShapeFactory: '" + typeId + "' is not a client queue element. Use TargetBlock_*, 2_1..2_6 (Gem), or 15_1 (BlockGroup); place other mechanisms in the Challenge board editor.");
				return null;
			}
			if (resolvedSpecialTypes.TryGetValue(typeId, out var cached))
			{
				return cached;
			}
			BlockTypeData resolved = null;
			if (TryParseGemQueueType(typeId, out var gemVariant) || typeId == $"{15}_1")
			{
				MechanicVisualRegistry registry = Resources.Load<MechanicVisualRegistry>("Config/Mechanic/MechanicVisualRegistry");
				MechanicBlock gemBlock = ((typeId == $"{15}_1") ? MechanicBlockDefs.CreateRuntimeBlock(15, 1) : MechanicBlockDefs.CreateRuntimeBlock(2, gemVariant));
				resolved = MechanicVisualResolver.CreateBlockTypeData(registry, levelConfig, gemBlock, typeId);
				if (resolved != null)
				{
					resolved.TypeId = typeId;
				}
			}
			if (resolved == null)
			{
				resolved = collection?.GetType(typeId);
			}
			if (resolved == null)
			{
				resolved = Resources.Load<BlockTypeCollection>("Config/Block/TargetBlockTypeCollection")?.GetType(typeId);
			}
			if (resolved != null)
			{
				resolvedSpecialTypes[typeId] = resolved;
			}
			return resolved;
		}

		private static bool IsClientQueueSpecialType(string typeId)
		{
			int variant;
			return !string.IsNullOrEmpty(typeId) && (typeId.StartsWith("TargetBlock_", StringComparison.OrdinalIgnoreCase) || TryParseGemQueueType(typeId, out variant) || typeId == $"{15}_1");
		}

		private static bool TryParseGemQueueType(string typeId, out int variant)
		{
			variant = 0;
			if (string.IsNullOrEmpty(typeId))
			{
				return false;
			}
			string[] parts = typeId.Split('_');
			int type;
			return parts.Length == 2 && int.TryParse(parts[0], out type) && type == 2 && int.TryParse(parts[1], out variant) && variant >= 1 && variant <= 6;
		}

		private void ShuffleList<T>(List<T> list)
		{
			for (int i = list.Count - 1; i > 0; i--)
			{
				int j = UnityEngine.Random.Range(0, i + 1);
				T temp = list[i];
				list[i] = list[j];
				list[j] = temp;
			}
		}

		private int[] GetRandomIndices(int total, int count)
		{
			if (count >= total)
			{
				int[] all = new int[total];
				for (int k = 0; k < total; k++)
				{
					all[k] = k;
				}
				return all;
			}
			int[] indices = new int[total];
			for (int j = 0; j < total; j++)
			{
				indices[j] = j;
			}
			for (int i = 0; i < count; i++)
			{
				int l = UnityEngine.Random.Range(i, total);
				int temp = indices[i];
				indices[i] = indices[l];
				indices[l] = temp;
			}
			int[] result = new int[count];
			Array.Copy(indices, result, count);
			return result;
		}

		private BlockTypeData GetRandomBlockType(string[] colorPool)
		{
			BlockTypeCollection collection = levelConfig?.BlockTypeCollection;
			if (collection == null)
			{
				return null;
			}
			if (colorPool != null && colorPool.Length != 0)
			{
				string randomId = colorPool[UnityEngine.Random.Range(0, colorPool.Length)];
				return collection.GetType(randomId);
			}
			string[] runtimePool = levelConfig.RuntimeRandomBlockTypeIds;
			if (runtimePool != null && runtimePool.Length != 0)
			{
				string randomId2 = runtimePool[UnityEngine.Random.Range(0, runtimePool.Length)];
				return collection.GetType(randomId2);
			}
			BlockTypeData[] allTypes = collection.GetAllTypes();
			if (allTypes == null || allTypes.Length == 0)
			{
				return null;
			}
			return allTypes[UnityEngine.Random.Range(0, allTypes.Length)];
		}
	}
}

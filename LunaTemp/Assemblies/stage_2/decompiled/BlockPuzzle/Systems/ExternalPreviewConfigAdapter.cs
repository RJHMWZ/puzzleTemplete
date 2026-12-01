using System;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using Manager;
using Newtonsoft.Json;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public static class ExternalPreviewConfigAdapter
	{
		private const int MaxBoardSize = 20;

		public static LevelConfig Build(LevelConfig source, string previewJson, ConfigManager manager, out ExternalShapeRoundQueue externalQueue)
		{
			externalQueue = null;
			if (source == null)
			{
				return null;
			}
			string[] authoredBlockTypeIds = GetBlockTypeIds(source.BlockTypeCollection);
			bool restrictChallengeQueueColors = string.Equals(source.name, "ChallengeLevel", StringComparison.OrdinalIgnoreCase);
			source.GridConfigs = CloneGridEntries(source.GridConfigs);
			ConfigManager effectiveManager = (string.Equals(source.name, "ChallengeLevel", StringComparison.OrdinalIgnoreCase) ? manager : null);
			source.BlockTypeCollection = ExternalBlockTypeResolver.CloneAndCompleteCollection(source.BlockTypeCollection, effectiveManager);
			source.RuntimeRandomBlockTypeIds = authoredBlockTypeIds;
			Dictionary<string, BlockTypeData> dynamicMappings = new Dictionary<string, BlockTypeData>(StringComparer.OrdinalIgnoreCase);
			HashSet<string> usedTypeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			bool boardApplied;
			try
			{
				boardApplied = TryApplyBoard(source, previewJson, dynamicMappings, usedTypeIds);
				externalQueue = TryBuildRounds(source.BlockTypeCollection, previewJson, dynamicMappings, usedTypeIds, restrictChallengeQueueColors);
				ApplyCollectionGoals(source, previewJson);
			}
			catch
			{
				CleanupFailedRuntime(source, source);
				externalQueue = null;
				throw;
			}
			if (boardApplied || (externalQueue != null && externalQueue.IsActive))
			{
				Debug.Log($"[ExternalPreview] Applied configuration. board={boardApplied}, rounds={externalQueue != null && externalQueue.IsActive}");
			}
			return source;
		}

		private static string[] GetBlockTypeIds(BlockTypeCollection collection)
		{
			if (collection == null || collection.BlockTypes == null)
			{
				return null;
			}
			List<string> ids = new List<string>();
			foreach (BlockTypeData type in collection.BlockTypes)
			{
				if (type != null && !string.IsNullOrEmpty(type.TypeId))
				{
					ids.Add(type.TypeId);
				}
			}
			return ids.ToArray();
		}

		private static bool TryApplyBoard(LevelConfig runtime, string json, Dictionary<string, BlockTypeData> dynamicMappings, HashSet<string> usedTypeIds)
		{
			if (string.IsNullOrWhiteSpace(json))
			{
				return false;
			}
			ExternalBoardEnvelope envelope;
			try
			{
				envelope = JsonConvert.DeserializeObject<ExternalBoardEnvelope>(json);
			}
			catch (Exception ex)
			{
				Debug.LogWarning("[ExternalPreview] BoardJson parse failed; using template board. " + ex.Message);
				return false;
			}
			if (envelope == null || envelope.board == null || envelope.board.rows < 1 || envelope.board.rows > 20 || envelope.board.cols < 1 || envelope.board.cols > 20)
			{
				Debug.LogWarning("[ExternalPreview] BoardJson envelope/size is invalid; using template board.");
				return false;
			}
			int mainIndex = FindMainGridIndex(runtime.GridConfigs);
			if (mainIndex < 0)
			{
				Debug.LogWarning("[ExternalPreview] No initial placeable main grid was found; using template board.");
				return false;
			}
			GridConfigEntry entry = runtime.GridConfigs[mainIndex];
			entry.Config.Width = envelope.board.cols;
			entry.Config.Height = envelope.board.rows;
			List<InitialBlockData> initialBlocks = new List<InitialBlockData>();
			HashSet<string> used = new HashSet<string>();
			BlockTypeData fallback = GetFallback(runtime.BlockTypeCollection);
			if (envelope.board.blocks != null)
			{
				foreach (ExternalBlock data in envelope.board.blocks)
				{
					EnsureSupportedKind(data, $"board {data?.row}:{data?.col}");
					if (!IsValidBlock(data, envelope.board.rows, envelope.board.cols))
					{
						continue;
					}
					string key = data.row + ":" + data.col;
					if (!used.Add(key))
					{
						Debug.LogWarning("[ExternalPreview] Duplicate board coordinate skipped: " + key);
						continue;
					}
					BlockTypeData type = ResolveBlockType(runtime.BlockTypeCollection, data, fallback, dynamicMappings, usedTypeIds, "board " + key);
					if (type != null)
					{
						initialBlocks.Add(new InitialBlockData
						{
							Position = new Vector2Int(data.col, envelope.board.rows - 1 - data.row),
							BlockTypeId = type.TypeId,
							GroupId = 0
						});
					}
				}
			}
			entry.InitialBlocks = initialBlocks.ToArray();
			entry.CellStates = null;
			runtime.GridConfigs[mainIndex] = entry;
			return true;
		}

		private static ExternalShapeRoundQueue TryBuildRounds(BlockTypeCollection collection, string json, Dictionary<string, BlockTypeData> dynamicMappings, HashSet<string> usedTypeIds, bool restrictChallengeQueueColors)
		{
			if (string.IsNullOrWhiteSpace(json) || collection == null)
			{
				return null;
			}
			ExternalRoundsEnvelope envelope;
			try
			{
				envelope = JsonConvert.DeserializeObject<ExternalRoundsEnvelope>(json);
			}
			catch (Exception ex)
			{
				Debug.LogWarning("[ExternalPreview] OutputRoundsJson parse failed; using template output. " + ex.Message);
				return null;
			}
			if (envelope == null || envelope.rounds == null)
			{
				Debug.LogWarning("[ExternalPreview] OutputRoundsJson envelope is invalid; using template output.");
				return null;
			}
			List<ExternalRuntimeShapeDefinition[]> result = new List<ExternalRuntimeShapeDefinition[]>();
			BlockTypeData fallback = GetFallback(collection);
			int validShapeCount = 0;
			for (int roundIndex = 0; roundIndex < envelope.rounds.Count; roundIndex++)
			{
				ExternalRuntimeShapeDefinition[] slots = new ExternalRuntimeShapeDefinition[3];
				List<ExternalGroup> groups = envelope.rounds[roundIndex]?.groups;
				if (groups == null)
				{
					groups = new List<ExternalGroup>();
				}
				if (groups.Count != 3)
				{
					Debug.LogWarning($"[ExternalPreview] Round {roundIndex + 1} has {groups.Count} groups; normalized to 3.");
				}
				for (int slot = 0; slot < 3 && slot < groups.Count; slot++)
				{
					slots[slot] = BuildShape(groups[slot], collection, fallback, roundIndex, slot, dynamicMappings, usedTypeIds, restrictChallengeQueueColors);
					if (slots[slot] != null)
					{
						validShapeCount++;
					}
				}
				if (slots[0] != null || slots[1] != null || slots[2] != null)
				{
					result.Add(slots);
				}
				else
				{
					Debug.LogWarning($"[ExternalPreview] Round {roundIndex + 1} is empty and was skipped.");
				}
			}
			return (validShapeCount > 0) ? new ExternalShapeRoundQueue(result) : null;
		}

		private static ExternalRuntimeShapeDefinition BuildShape(ExternalGroup group, BlockTypeCollection collection, BlockTypeData fallback, int round, int slot, Dictionary<string, BlockTypeData> dynamicMappings, HashSet<string> usedTypeIds, bool restrictChallengeQueueColors)
		{
			if (group == null || group.blocks == null || group.blocks.Count == 0)
			{
				return null;
			}
			if (group.rows < 1 || group.rows > 20 || group.cols < 1 || group.cols > 20)
			{
				return null;
			}
			List<ExternalBlock> valid = new List<ExternalBlock>();
			HashSet<string> used = new HashSet<string>();
			foreach (ExternalBlock data in group.blocks)
			{
				EnsureSupportedKind(data, $"round {round + 1}, slot {slot + 1}");
				if (IsValidBlock(data, group.rows, group.cols))
				{
					string key = data.row + ":" + data.col;
					if (!used.Add(key))
					{
						Debug.LogWarning($"[ExternalPreview] Duplicate shape coordinate skipped at round {round + 1}, slot {slot + 1}: {key}");
					}
					else
					{
						valid.Add(data);
					}
				}
			}
			if (valid.Count == 0)
			{
				return null;
			}
			int minCol = int.MaxValue;
			int maxRow = int.MinValue;
			foreach (ExternalBlock data2 in valid)
			{
				minCol = Mathf.Min(minCol, data2.col);
				maxRow = Mathf.Max(maxRow, data2.row);
			}
			Vector2Int[] offsets = new Vector2Int[valid.Count];
			BlockTypeData[] types = new BlockTypeData[valid.Count];
			BlockTypeData challengeQueueNormalType = (restrictChallengeQueueColors ? ChooseChallengeQueueNormalType(collection) : null);
			for (int i = 0; i < valid.Count; i++)
			{
				offsets[i] = new Vector2Int(valid[i].col - minCol, maxRow - valid[i].row);
				types[i] = ResolveBlockType(collection, valid[i], fallback, dynamicMappings, usedTypeIds, $"round {round + 1}, slot {slot + 1}", challengeQueueNormalType);
				if (types[i] == null)
				{
					return null;
				}
			}
			return new ExternalRuntimeShapeDefinition
			{
				Offsets = offsets,
				BlockTypes = types
			};
		}

		private static BlockTypeData ChooseChallengeQueueNormalType(BlockTypeCollection collection)
		{
			if (collection == null)
			{
				return null;
			}
			BlockTypeData green = FindBlockType(collection, "Green");
			BlockTypeData orange = FindBlockType(collection, "Orange");
			if (green == null || orange == null)
			{
				Debug.LogWarning("[ExternalPreview] ChallengeLevel queue colour restriction requires Green and Orange; preserving authored colours because one binding is missing.");
				return null;
			}
			return (UnityEngine.Random.Range(0, 2) == 0) ? green : orange;
		}

		private static bool IsValidBlock(ExternalBlock data, int rows, int cols)
		{
			if (data == null || data.row < 0 || data.row >= rows || data.col < 0 || data.col >= cols)
			{
				return false;
			}
			if (!IsSupportedKind(data))
			{
				return false;
			}
			return data.colorIndex >= 0;
		}

		private static void EnsureSupportedKind(ExternalBlock data, string context)
		{
			if (data == null || string.IsNullOrWhiteSpace(data.kind) || IsSupportedKind(data))
			{
				return;
			}
			throw new InvalidOperationException("[ExternalPreview] Unsupported block kind '" + data.kind + "' at " + context + ". The payload was not converted to Normal; this mechanism must be implemented and registered before use.");
		}

		private static bool IsSupportedKind(ExternalBlock data)
		{
			return data != null && (string.Equals(data.kind, "Normal", StringComparison.OrdinalIgnoreCase) || string.Equals(data.kind, "Jewel", StringComparison.OrdinalIgnoreCase) || IsTargetBlock(data));
		}

		private static bool IsTargetBlock(ExternalBlock data)
		{
			return data != null && string.Equals(data.kind, "TargetBlock", StringComparison.OrdinalIgnoreCase);
		}

		private static BlockTypeData ResolveBlockType(BlockTypeCollection collection, ExternalBlock data, BlockTypeData fallback, Dictionary<string, BlockTypeData> dynamicMappings, HashSet<string> usedTypeIds, string context, BlockTypeData forcedNormalType = null)
		{
			if (forcedNormalType != null && string.Equals(data?.kind, "Normal", StringComparison.OrdinalIgnoreCase))
			{
				if (usedTypeIds != null && !string.IsNullOrEmpty(forcedNormalType.TypeId))
				{
					usedTypeIds.Add(forcedNormalType.TypeId);
				}
				return forcedNormalType;
			}
			if (!IsTargetBlock(data))
			{
				return ExternalBlockTypeResolver.Resolve(collection, data, fallback, dynamicMappings, usedTypeIds);
			}
			BlockTypeData type = ExternalBlockTypeResolver.ResolveExact(collection, data, usedTypeIds);
			if (type == null || !type.TypeId.StartsWith("TargetBlock_", StringComparison.OrdinalIgnoreCase))
			{
				throw new InvalidOperationException("[ExternalPreview] Unsupported TargetBlock at " + context + ": '" + data?.resourceId + "'. TargetBlock must resolve to an existing TargetBlock_* runtime type; Normal fallback is forbidden.");
			}
			return type;
		}

		private static void ApplyCollectionGoals(LevelConfig runtime, string json)
		{
			if (runtime == null || string.IsNullOrWhiteSpace(json))
			{
				return;
			}
			ExternalCollectionGoalsEnvelope envelope;
			try
			{
				envelope = JsonConvert.DeserializeObject<ExternalCollectionGoalsEnvelope>(json);
			}
			catch (Exception ex)
			{
				if (HasCollectionGoalsProperty(json))
				{
					throw new InvalidOperationException("[ExternalPreview] CollectionGoals payload is malformed; refusing to use template goals.", ex);
				}
				Debug.LogWarning("[ExternalPreview] CollectionGoals parse skipped; using template goals. " + ex.Message);
				return;
			}
			if (envelope == null || envelope.collectionGoals == null)
			{
				return;
			}
			List<CollectionGoal> goals = new List<CollectionGoal>();
			foreach (ExternalCollectionGoal externalGoal in envelope.collectionGoals)
			{
				if (externalGoal == null || string.IsNullOrWhiteSpace(externalGoal.blockTypeId))
				{
					throw new InvalidOperationException("[ExternalPreview] CollectionGoal requires blockTypeId.");
				}
				if (externalGoal.requiredCount <= 0)
				{
					throw new InvalidOperationException("[ExternalPreview] CollectionGoal '" + externalGoal.blockTypeId + "' requires a positive requiredCount.");
				}
				BlockTypeData type = FindBlockType(runtime.BlockTypeCollection, externalGoal.blockTypeId);
				if (type == null)
				{
					throw new InvalidOperationException("[ExternalPreview] CollectionGoal references unsupported block type '" + externalGoal.blockTypeId + "'.");
				}
				goals.Add(new CollectionGoal
				{
					BlockTypeId = type.TypeId,
					RequiredCount = externalGoal.requiredCount
				});
			}
			runtime.CollectionGoals = goals.ToArray();
		}

		private static bool HasCollectionGoalsProperty(string json)
		{
			try
			{
				Dictionary<string, object> root = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
				if (root == null)
				{
					return false;
				}
				foreach (KeyValuePair<string, object> item in root)
				{
					if (string.Equals(item.Key, "collectionGoals", StringComparison.OrdinalIgnoreCase))
					{
						return true;
					}
				}
			}
			catch
			{
			}
			return false;
		}

		private static BlockTypeData FindBlockType(BlockTypeCollection collection, string typeId)
		{
			if (collection == null || collection.BlockTypes == null || string.IsNullOrWhiteSpace(typeId))
			{
				return null;
			}
			foreach (BlockTypeData type in collection.BlockTypes)
			{
				if (type != null && string.Equals(type.TypeId, typeId, StringComparison.OrdinalIgnoreCase))
				{
					return type;
				}
			}
			return null;
		}

		private static void CleanupFailedRuntime(LevelConfig source, LevelConfig runtime)
		{
			if (!(runtime == null) && (object)source != runtime)
			{
			}
		}

		private static int FindMainGridIndex(GridConfigEntry[] entries)
		{
			if (entries == null)
			{
				return -1;
			}
			int fallback = -1;
			for (int i = 0; i < entries.Length; i++)
			{
				GridConfigEntry entry = entries[i];
				if (!(entry?.Config == null) && entry.LayoutIndex == 0 && entry.Config.AllowPlaceShape && !entry.Config.AllowRemoveShape)
				{
					if (string.Equals(entry.SlotId, "Main", StringComparison.OrdinalIgnoreCase))
					{
						return i;
					}
					if (fallback < 0)
					{
						fallback = i;
					}
				}
			}
			return fallback;
		}

		private static GridConfigEntry[] CloneGridEntries(GridConfigEntry[] source)
		{
			if (source == null)
			{
				return null;
			}
			GridConfigEntry[] result = new GridConfigEntry[source.Length];
			for (int i = 0; i < source.Length; i++)
			{
				GridConfigEntry item = source[i];
				if (item != null)
				{
					result[i] = new GridConfigEntry
					{
						SlotId = item.SlotId,
						LayoutIndex = item.LayoutIndex,
						Config = item.Config,
						ScreenPosition = item.ScreenPosition,
						GridName = item.GridName,
						BackgroundSprite = item.BackgroundSprite,
						BoardImageScale = item.BoardImageScale,
						InitialBlocks = item.InitialBlocks,
						CellStates = item.CellStates,
						OrientationLayouts = item.OrientationLayouts
					};
				}
			}
			return result;
		}

		private static BlockTypeData GetFallback(BlockTypeCollection collection)
		{
			BlockTypeData blue = collection?.GetType("Blue");
			if (blue != null)
			{
				return blue;
			}
			BlockTypeData[] all = collection?.GetAllTypes();
			return (all != null && all.Length != 0) ? all[0] : null;
		}
	}
}

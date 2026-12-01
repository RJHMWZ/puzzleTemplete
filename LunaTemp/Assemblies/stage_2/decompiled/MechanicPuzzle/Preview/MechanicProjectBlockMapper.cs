using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using MechanicPuzzle.Shared;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public static class MechanicProjectBlockMapper
	{
		private static readonly BlockTypeData InvisibleOccupancyBlockType = new BlockTypeData
		{
			TypeId = "mechanic_invisible_occupancy",
			Color = Color.clear,
			Sprite = null,
			BackgroundSprite = null
		};

		private static readonly string[] NormalVariantIds = new string[7] { "yellow", "green", "purpel", "skyblue", "blue", "orange", "red" };

		public static Block CreateProjectBlock(LevelConfig levelConfig, int type, int variant)
		{
			BlockTypeData blockType = ResolveProjectBlockType(levelConfig, type, variant);
			return new Block(blockType);
		}

		public static Block CreateProjectBlock(LevelConfig levelConfig, MechanicVisualRegistry registry, int type, int variant)
		{
			BlockTypeData blockType = ResolveProjectBlockType(levelConfig, registry, type, variant);
			return new Block(blockType);
		}

		public static Block CreateProjectBoardBlock(LevelConfig levelConfig, int type, int variant)
		{
			BlockTypeData blockType = ResolveProjectBoardBlockType(levelConfig, type, variant);
			return new Block(blockType);
		}

		public static Block CreateProjectBoardBlock(LevelConfig levelConfig, MechanicBlock mechanicBlock)
		{
			BlockTypeData blockType = ResolveProjectBoardBlockType(levelConfig, mechanicBlock);
			return new Block(blockType);
		}

		public static Block CreateProjectBoardBlock(LevelConfig levelConfig, MechanicVisualRegistry registry, MechanicBlock mechanicBlock)
		{
			BlockTypeData blockType = ResolveProjectBoardBlockType(levelConfig, registry, mechanicBlock);
			return new Block(blockType);
		}

		public static Block CreateInvisibleOccupancyBlock()
		{
			return new Block(InvisibleOccupancyBlockType);
		}

		public static BlockTypeData ResolveProjectBoardBlockType(LevelConfig levelConfig, int type, int variant)
		{
			BlockTypeData blockType = ResolveProjectBlockType(levelConfig, type, variant);
			return ShouldUseBoardOnlyType(type) ? CloneAsBoardOnlyType(blockType, type, variant) : blockType;
		}

		public static BlockTypeData ResolveProjectBoardBlockType(LevelConfig levelConfig, MechanicBlock mechanicBlock)
		{
			return ResolveProjectBoardBlockType(levelConfig, null, mechanicBlock);
		}

		public static BlockTypeData ResolveProjectBoardBlockType(LevelConfig levelConfig, MechanicVisualRegistry registry, MechanicBlock mechanicBlock)
		{
			if (mechanicBlock == null)
			{
				return null;
			}
			BlockTypeData blockType = MechanicVisualResolver.CreateBlockTypeData(registry, levelConfig, mechanicBlock) ?? ResolveStageBlockType(levelConfig, mechanicBlock) ?? ResolveProjectBlockType(levelConfig, mechanicBlock.type, mechanicBlock.variant);
			return ShouldUseBoardOnlyBlock(mechanicBlock) ? CloneAsBoardOnlyType(blockType, mechanicBlock) : blockType;
		}

		public static BlockTypeData ResolveProjectBlockType(LevelConfig levelConfig, int type, int variant)
		{
			return ResolveProjectBlockType(levelConfig, null, type, variant);
		}

		public static BlockTypeData ResolveProjectBlockType(LevelConfig levelConfig, MechanicVisualRegistry registry, int type, int variant)
		{
			BlockTypeData registryBlock = MechanicVisualResolver.CreateBlockTypeData(registry, levelConfig, MechanicBlockDefs.CreateRuntimeBlock(type, variant));
			if (registryBlock != null)
			{
				return registryBlock;
			}
			BlockTypeCollection collection = levelConfig?.BlockTypeCollection;
			if (collection == null)
			{
				Debug.LogWarning("[MechanicProjectBlockMapper] LevelConfig.BlockTypeCollection is null.");
				return null;
			}
			BlockTypeData blockType = null;
			if (type == 1)
			{
				blockType = TryGet(collection, variant.ToString());
				if (blockType == null && variant >= 1 && variant <= NormalVariantIds.Length)
				{
					blockType = TryGet(collection, NormalVariantIds[variant - 1]);
				}
				if (blockType == null)
				{
					blockType = collection.GetTypeByIndex(Mathf.Clamp(variant - 1, 0, Mathf.Max(0, collection.Count - 1)));
				}
			}
			else
			{
				blockType = TryGet(collection, $"{type}_{variant}") ?? TryGet(collection, type.ToString()) ?? TryGet(collection, MechanicBlockDefs.Get(type, variant).name.Replace(" ", string.Empty));
			}
			if (blockType == null)
			{
				blockType = collection.GetTypeByIndex(0);
				Debug.LogWarning($"[MechanicProjectBlockMapper] Missing project BlockType for mechanic type={type}, variant={variant}. Fallback to first BlockType.");
			}
			return blockType;
		}

		private static BlockTypeData TryGet(BlockTypeCollection collection, string typeId)
		{
			return string.IsNullOrEmpty(typeId) ? null : collection.GetType(typeId);
		}

		private static bool ShouldUseBoardOnlyType(int type)
		{
			return type == 12 || type == 11 || type == 3 || type == 5 || type == 6 || type == 8 || type == 7 || type == 15 || type == 10 || type == 14 || type == 23 || type == 13;
		}

		private static bool ShouldUseBoardOnlyBlock(MechanicBlock block)
		{
			if (block == null)
			{
				return false;
			}
			return ShouldUseBoardOnlyType(block.type) || (block.type == 9 && block.hp > 0);
		}

		private static BlockTypeData CloneAsBoardOnlyType(BlockTypeData source, int type, int variant)
		{
			if (source == null)
			{
				return null;
			}
			return new BlockTypeData
			{
				TypeId = $"mechanic_board_{type}_{variant}",
				Color = source.Color,
				Sprite = source.Sprite,
				BackgroundSprite = source.BackgroundSprite
			};
		}

		private static BlockTypeData CloneAsBoardOnlyType(BlockTypeData source, MechanicBlock mechanicBlock)
		{
			if (source == null || mechanicBlock == null)
			{
				return null;
			}
			return new BlockTypeData
			{
				TypeId = $"mechanic_board_{mechanicBlock.type}_{mechanicBlock.variant}_hp_{mechanicBlock.hp}",
				Color = source.Color,
				Sprite = source.Sprite,
				BackgroundSprite = source.BackgroundSprite
			};
		}

		private static BlockTypeData ResolveStageBlockType(LevelConfig levelConfig, MechanicBlock mechanicBlock)
		{
			if (mechanicBlock.type != 3)
			{
				return null;
			}
			BlockTypeCollection collection = levelConfig?.BlockTypeCollection;
			if (collection == null)
			{
				return null;
			}
			int hp = Mathf.Clamp(mechanicBlock.hp, 1, 3);
			int stage = hp;
			return TryGet(collection, $"{mechanicBlock.type}_{mechanicBlock.variant}") ?? TryGet(collection, $"{mechanicBlock.type}_{mechanicBlock.variant}_hp_{hp}") ?? TryGet(collection, $"{mechanicBlock.type}_{mechanicBlock.variant}_stage_{stage}") ?? TryGet(collection, $"fruit_basket_hp_{hp}") ?? TryGet(collection, $"fruit_basket_stage_{stage}") ?? TryGet(collection, $"FruitBasket_{hp}") ?? TryGet(collection, $"3_{hp}");
		}
	}
}

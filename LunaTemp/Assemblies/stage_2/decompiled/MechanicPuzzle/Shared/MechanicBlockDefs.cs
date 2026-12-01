using System.Collections.Generic;

namespace MechanicPuzzle.Shared
{
	public static class MechanicBlockDefs
	{
		public const int ExplicitFirstNormalColorQueueValue = 8;

		private static readonly Dictionary<int, string> NormalSpriteKeys = new Dictionary<int, string>
		{
			{ 1, "1192/block1/yellow" },
			{ 2, "1192/block1/green" },
			{ 3, "1192/block1/purpel" },
			{ 4, "1192/block1/skyblue" },
			{ 5, "1192/block1/blue" },
			{ 6, "1192/block1/orange" },
			{ 7, "1192/block1/red" }
		};

		public static int ResolveRandomNormalVariant(int randomBit)
		{
			return ((randomBit & 1) == 0) ? 2 : 6;
		}

		public static MechanicBlockDef Get(int type, int variant)
		{
			switch (type)
			{
			case 1:
				return Normal(variant);
			case 2:
				return Single(type, variant, "Gem", "1192/target");
			case 3:
				return HpSingle(type, variant, "Fruit Basket", "Journey/block/中层/果篮", ResolveFruitBasketHp(variant));
			case 4:
				return Single(type, variant, "Mail Box", "Journey/block/\ufffdв\ufffd/\ufffdʼ\ufffd\ufffd\ufffd/\ufffd\ufffd\ufffd\ufffd\ufffd");
			case 5:
				return GiftBox(variant);
			case 6:
				return TargetBox(variant);
			case 7:
				return JewelryBox(variant);
			case 8:
				return CupHolder(variant);
			case 9:
				return BirdNest(variant);
			case 10:
				return Directional(type, variant, "Pointer", "1192/Choose");
			case 11:
				return Rabbit(variant);
			case 12:
				return Single(type, variant, "Penguin", "Journey/block/中层/企鹅/target_penguin");
			case 13:
				return Directional(type, variant, "Pipe", "1192/other");
			case 14:
			case 23:
				return Crystal(type, variant);
			case 15:
				return Single(type, variant, "Block Group", "Journey/block/中层/块组/18-1");
			case 20:
				return Curtain(variant);
			case 21:
				return Gopher(variant);
			case 22:
				return Ice(variant);
			default:
				return Single(type, variant, "Unknown", string.Empty);
			}
		}

		public static MechanicBlock CreateRuntimeBlock(int type, int variant, bool forceOverlay = false)
		{
			MechanicBlockDef def = Get(type, variant);
			return new MechanicBlock
			{
				type = type,
				variant = variant,
				hp = def.defaultHp,
				visualVariant = variant,
				direction = def.direction,
				isOverlay = (forceOverlay || def.isOverlay)
			};
		}

		private static MechanicBlockDef Normal(int variant)
		{
			if (!NormalSpriteKeys.TryGetValue(variant, out var spriteKey))
			{
				spriteKey = NormalSpriteKeys[1];
			}
			return new MechanicBlockDef
			{
				type = 1,
				variant = variant,
				name = "Normal",
				spriteKey = spriteKey
			};
		}

		private static MechanicBlockDef Single(int type, int variant, string name, string spriteKey)
		{
			return new MechanicBlockDef
			{
				type = type,
				variant = variant,
				name = name,
				spriteKey = spriteKey
			};
		}

		private static MechanicBlockDef HpSingle(int type, int variant, string name, string spriteKey, int hp)
		{
			MechanicBlockDef def = Single(type, variant, name, spriteKey);
			def.defaultHp = hp;
			return def;
		}

		private static int ResolveFruitBasketHp(int variant)
		{
			switch (variant)
			{
			case 1:
				return 1;
			case 2:
				return 2;
			case 3:
				return 3;
			default:
				return 3;
			}
		}

		private static MechanicBlockDef JewelryBox(int variant)
		{
			string spriteKey = ((variant == 2) ? "Journey/block/中层/首饰盒/7-2" : "Journey/block/中层/首饰盒/7-1");
			return Single(7, variant, "Jewelry Box", spriteKey);
		}

		private static MechanicBlockDef Rabbit(int variant)
		{
			int hp = ResolveRabbitHp(variant);
			string spriteKey;
			switch (hp)
			{
			case 3:
				spriteKey = "Journey/block/中层/兔子/15-3";
				break;
			case 2:
				spriteKey = "Journey/block/中层/兔子/15-2";
				break;
			default:
				spriteKey = "Journey/block/中层/兔子/target_rabbit";
				break;
			}
			return HpSingle(11, hp, "Rabbit", spriteKey, hp);
		}

		private static int ResolveRabbitHp(int variant)
		{
			switch (variant)
			{
			case 1:
				return 1;
			case 2:
				return 2;
			case 3:
				return 3;
			default:
				return 1;
			}
		}

		private static MechanicBlockDef Ice(int variant)
		{
			int hp = ((variant != 2) ? 1 : 2);
			string spriteKey = ((hp == 2) ? "Journey/block/上层/冰块/22_2" : "Journey/block/上层/冰块/22_1");
			return Overlay(22, hp, "Ice", spriteKey, true, hp);
		}

		private static MechanicBlockDef Gopher(int variant)
		{
			int safeVariant = ((variant < 1 || variant > 3) ? 1 : variant);
			return Overlay(21, safeVariant, "Gopher", $"Journey/block/上层/地鼠/21_{safeVariant}", true, safeVariant);
		}

		private static MechanicBlockDef Overlay(int type, int variant, string name, string spriteKey, bool blocksBase, int hp)
		{
			return new MechanicBlockDef
			{
				type = type,
				variant = variant,
				name = name,
				spriteKey = spriteKey,
				isOverlay = true,
				blocksBase = blocksBase,
				defaultHp = hp
			};
		}

		private static MechanicBlockDef MultiCell(int type, int variant, string name, string spriteKey, int width, int height)
		{
			return new MechanicBlockDef
			{
				type = type,
				variant = variant,
				name = name,
				spriteKey = spriteKey,
				isMultiCellVisual = true,
				width = width,
				height = height
			};
		}

		private static MechanicBlockDef GiftBox(int variant)
		{
			MechanicBlockDef def = MultiCell(5, variant, "Gift Box", "1192/other", 2, 2);
			def.defaultHp = ((variant <= 0) ? 1 : variant);
			return def;
		}

		private static MechanicBlockDef BirdNest(int variant)
		{
			if (variant == 5)
			{
				return HpSingle(9, variant, "Bird Nest", "1192/other", 0);
			}
			MechanicBlockDef def = MultiCell(9, variant, "Bird Nest", "1192/other", 2, 2);
			def.defaultHp = ((variant <= 0) ? 1 : variant);
			return def;
		}

		private static MechanicBlockDef TargetBox(int variant)
		{
			MechanicBlockDef def = MultiCell(6, 1, "Target Box", "1192/target", 2, 2);
			def.defaultHp = 2;
			return def;
		}

		private static MechanicBlockDef CupHolder(int variant)
		{
			GetCupHolderSize(variant, out var width, out var height);
			MechanicBlockDef def = MultiCell(8, variant, "Cup Holder", "1192/other", width, height);
			def.defaultHp = 0;
			return def;
		}

		private static void GetCupHolderSize(int variant, out int width, out int height)
		{
			switch (variant)
			{
			case 1:
				width = 8;
				height = 1;
				break;
			case 2:
				width = 4;
				height = 1;
				break;
			case 3:
				width = 1;
				height = 8;
				break;
			case 4:
				width = 1;
				height = 4;
				break;
			case 5:
				width = 7;
				height = 1;
				break;
			case 6:
				width = 6;
				height = 1;
				break;
			case 7:
				width = 1;
				height = 7;
				break;
			case 8:
				width = 1;
				height = 6;
				break;
			case 9:
				width = 5;
				height = 1;
				break;
			case 10:
				width = 3;
				height = 1;
				break;
			case 11:
				width = 1;
				height = 5;
				break;
			case 12:
				width = 1;
				height = 3;
				break;
			default:
				width = 1;
				height = 1;
				break;
			}
		}

		private static MechanicBlockDef Directional(int type, int variant, string name, string spriteKey)
		{
			MechanicBlockDef def = Single(type, variant, name, spriteKey);
			def.direction = variant;
			return def;
		}

		private static MechanicBlockDef Crystal(int type, int variant)
		{
			int safeVariant = ((variant < 1 || variant > 8) ? 1 : variant);
			MechanicBlockDef def = Single(type, safeVariant, (type == 23) ? "Crystal Blue" : "Crystal", string.Empty);
			def.direction = (safeVariant - 1) % 4 + 1;
			return def;
		}

		private static MechanicBlockDef Curtain(int variant)
		{
			GetCurtainSize(variant, out var width, out var height);
			return new MechanicBlockDef
			{
				type = 20,
				variant = variant,
				name = "Curtain",
				spriteKey = "1192/Choose",
				isOverlay = true,
				blocksBase = true,
				isMultiCellVisual = true,
				width = width,
				height = height,
				defaultHp = 1
			};
		}

		private static void GetCurtainSize(int variant, out int width, out int height)
		{
			switch (variant)
			{
			case 1:
				width = 4;
				height = 8;
				break;
			case 2:
				width = 8;
				height = 4;
				break;
			case 3:
				width = 4;
				height = 4;
				break;
			case 4:
				width = 2;
				height = 4;
				break;
			case 5:
				width = 4;
				height = 2;
				break;
			case 6:
				width = 2;
				height = 2;
				break;
			case 7:
				width = 8;
				height = 3;
				break;
			case 8:
				width = 3;
				height = 8;
				break;
			case 9:
				width = 6;
				height = 3;
				break;
			case 10:
				width = 3;
				height = 6;
				break;
			case 11:
				width = 5;
				height = 3;
				break;
			case 12:
				width = 3;
				height = 5;
				break;
			case 13:
				width = 4;
				height = 3;
				break;
			case 14:
				width = 3;
				height = 4;
				break;
			case 15:
				width = 3;
				height = 3;
				break;
			case 16:
				width = 3;
				height = 2;
				break;
			case 17:
				width = 2;
				height = 3;
				break;
			case 18:
				width = 8;
				height = 2;
				break;
			case 19:
				width = 2;
				height = 8;
				break;
			case 20:
				width = 6;
				height = 2;
				break;
			case 21:
				width = 2;
				height = 6;
				break;
			case 22:
				width = 5;
				height = 2;
				break;
			case 23:
				width = 2;
				height = 5;
				break;
			default:
				width = 2;
				height = 2;
				break;
			}
		}
	}
}

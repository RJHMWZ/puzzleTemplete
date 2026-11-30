using System.Collections.Generic;

namespace MechanicPuzzle.Shared
{
    public static class MechanicBlockDefs
    {
        // Queue value 1 remains the original client's random-color occupancy
        // marker. This explicit value is emitted by the editor when a queue
        // cell must be the first Normal color (yellow), and is decoded by the
        // runtime adapter back to Normal variant 1.
        public const int ExplicitFirstNormalColorQueueValue = 8;

        // Special-level random candidates intentionally use only the two
        // client-approved colours: green (2) and orange (6). The caller
        // supplies a random bit so this shared rule stays independent of the
        // JSON/editor representation.
        public static int ResolveRandomNormalVariant(int randomBit)
        {
            return (randomBit & 1) == 0 ? 2 : 6;
        }

        private static readonly Dictionary<int, string> NormalSpriteKeys = new Dictionary<int, string>
        {
            // The registry/editor/client order is yellow, green, purple,
            // skyblue, blue, orange, red. Keep this table authoritative for
            // mechanic JSON variants and generated runtime blocks.
            { 1, "1192/block1/yellow" },
            { 2, "1192/block1/green" },
            { 3, "1192/block1/purpel" },
            { 4, "1192/block1/skyblue" },
            { 5, "1192/block1/blue" },
            { 6, "1192/block1/orange" },
            { 7, "1192/block1/red" }
        };

        public static MechanicBlockDef Get(int type, int variant)
        {
            switch (type)
            {
                case MechanicBlockTypes.Normal:
                    return Normal(variant);
                case MechanicBlockTypes.Gem:
                    return Single(type, variant, "Gem", "1192/target");
                case MechanicBlockTypes.FruitBasket:
                    return HpSingle(type, variant, "Fruit Basket", "Journey/block/中层/果篮", ResolveFruitBasketHp(variant));
                case MechanicBlockTypes.MailBox:
                    return Single(type, variant, "Mail Box", "Journey/block/�в�/�ʼ���/�����");
                case MechanicBlockTypes.GiftBox:
                    return GiftBox(variant);
                case MechanicBlockTypes.TargetBox:
                    return TargetBox(variant);
                case MechanicBlockTypes.JewelryBox:
                    return JewelryBox(variant);
                case MechanicBlockTypes.CupHolder:
                    return CupHolder(variant);
                case MechanicBlockTypes.BirdNest:
                    return BirdNest(variant);
                case MechanicBlockTypes.Pointer:
                    return Directional(type, variant, "Pointer", "1192/Choose");
                case MechanicBlockTypes.Rabbit:
                    return Rabbit(variant);
                case MechanicBlockTypes.Penguin:
                    return Single(type, variant, "Penguin", "Journey/block/中层/企鹅/target_penguin");
                case MechanicBlockTypes.Pipe:
                    return Directional(type, variant, "Pipe", "1192/other");
                case MechanicBlockTypes.Crystal:
                case MechanicBlockTypes.CrystalBlue:
                    return Crystal(type, variant);
                case MechanicBlockTypes.BlockGroup:
                    return Single(type, variant, "Block Group", "Journey/block/\u4e2d\u5c42/\u5757\u7ec4/18-1");
                case MechanicBlockTypes.Curtain:
                    return Curtain(variant);
                case MechanicBlockTypes.Gopher:
                    return Gopher(variant);
                case MechanicBlockTypes.Ice:
                    return Ice(variant);
                default:
                    return Single(type, variant, "Unknown", string.Empty);
            }
        }

        public static MechanicBlock CreateRuntimeBlock(int type, int variant, bool forceOverlay = false)
        {
            var def = Get(type, variant);
            return new MechanicBlock
            {
                type = type,
                variant = variant,
                hp = def.defaultHp,
                visualVariant = variant,
                direction = def.direction,
                isOverlay = forceOverlay || def.isOverlay
            };
        }

        private static MechanicBlockDef Normal(int variant)
        {
            if (!NormalSpriteKeys.TryGetValue(variant, out string spriteKey))
            {
                spriteKey = NormalSpriteKeys[1];
            }

            return new MechanicBlockDef
            {
                type = MechanicBlockTypes.Normal,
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
            var def = Single(type, variant, name, spriteKey);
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
            string spriteKey = variant == 2
                ? "Journey/block/\u4e2d\u5c42/\u9996\u9970\u76d2/7-2"
                : "Journey/block/\u4e2d\u5c42/\u9996\u9970\u76d2/7-1";

            return Single(MechanicBlockTypes.JewelryBox, variant, "Jewelry Box", spriteKey);
        }

        private static MechanicBlockDef Rabbit(int variant)
        {
            int hp = ResolveRabbitHp(variant);
            string spriteKey;
            switch (hp)
            {
                case 3:
                    spriteKey = "Journey/block/\u4e2d\u5c42/\u5154\u5b50/15-3";
                    break;
                case 2:
                    spriteKey = "Journey/block/\u4e2d\u5c42/\u5154\u5b50/15-2";
                    break;
                default:
                    spriteKey = "Journey/block/\u4e2d\u5c42/\u5154\u5b50/target_rabbit";
                    break;
            }

            return HpSingle(MechanicBlockTypes.Rabbit, hp, "Rabbit", spriteKey, hp);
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
            int hp = variant == 2 ? 2 : 1;
            string spriteKey = hp == 2
                ? "Journey/block/\u4e0a\u5c42/\u51b0\u5757/22_2"
                : "Journey/block/\u4e0a\u5c42/\u51b0\u5757/22_1";

            return Overlay(MechanicBlockTypes.Ice, hp, "Ice", spriteKey, true, hp);
        }

        private static MechanicBlockDef Gopher(int variant)
        {
            int safeVariant = variant >= 1 && variant <= 3 ? variant : 1;
            return Overlay(
                MechanicBlockTypes.Gopher,
                safeVariant,
                "Gopher",
                $"Journey/block/\u4e0a\u5c42/\u5730\u9f20/21_{safeVariant}",
                true,
                safeVariant);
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
            var def = MultiCell(MechanicBlockTypes.GiftBox, variant, "Gift Box", "1192/other", 2, 2);
            def.defaultHp = variant > 0 ? variant : 1;
            return def;
        }

        private static MechanicBlockDef BirdNest(int variant)
        {
            // The client registry exposes 9-5 as the already-hatched cat:
            // it is a one-cell, zero-HP collectable rather than another 2x2
            // nest stage. Keep the four nest stages below on the legacy 2x2
            // definition used by the client.
            if (variant == 5)
            {
                return HpSingle(MechanicBlockTypes.BirdNest, variant, "Bird Nest", "1192/other", 0);
            }

            var def = MultiCell(MechanicBlockTypes.BirdNest, variant, "Bird Nest", "1192/other", 2, 2);
            def.defaultHp = variant > 0 ? variant : 1;
            return def;
        }

        private static MechanicBlockDef TargetBox(int variant)
        {
            var def = MultiCell(MechanicBlockTypes.TargetBox, 1, "Target Box", "1192/target", 2, 2);
            def.defaultHp = 2;
            return def;
        }
        private static MechanicBlockDef CupHolder(int variant)
        {
            GetCupHolderSize(variant, out int width, out int height);
            var def = MultiCell(MechanicBlockTypes.CupHolder, variant, "Cup Holder", "1192/other", width, height);
            def.defaultHp = 0;
            return def;
        }

        private static void GetCupHolderSize(int variant, out int width, out int height)
        {
            switch (variant)
            {
                case 1:
                    width = 8; height = 1; return;
                case 2:
                    width = 4; height = 1; return;
                case 3:
                    width = 1; height = 8; return;
                case 4:
                    width = 1; height = 4; return;
                case 5:
                    width = 7; height = 1; return;
                case 6:
                    width = 6; height = 1; return;
                case 7:
                    width = 1; height = 7; return;
                case 8:
                    width = 1; height = 6; return;
                case 9:
                    width = 5; height = 1; return;
                case 10:
                    width = 3; height = 1; return;
                case 11:
                    width = 1; height = 5; return;
                case 12:
                    width = 1; height = 3; return;
                default:
                    width = 1; height = 1; return;
            }
        }

        private static MechanicBlockDef Directional(int type, int variant, string name, string spriteKey)
        {
            var def = Single(type, variant, name, spriteKey);
            def.direction = variant;
            return def;
        }

        private static MechanicBlockDef Crystal(int type, int variant)
        {
            int safeVariant = variant >= 1 && variant <= 8 ? variant : 1;
            var def = Single(type, safeVariant, type == MechanicBlockTypes.CrystalBlue ? "Crystal Blue" : "Crystal", string.Empty);
            def.direction = ((safeVariant - 1) % 4) + 1;
            return def;
        }

        private static MechanicBlockDef Curtain(int variant)
        {
            int width;
            int height;
            GetCurtainSize(variant, out width, out height);
            return new MechanicBlockDef
            {
                type = MechanicBlockTypes.Curtain,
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
                case 1: width = 4; height = 8; return;
                case 2: width = 8; height = 4; return;
                case 3: width = 4; height = 4; return;
                case 4: width = 2; height = 4; return;
                case 5: width = 4; height = 2; return;
                case 6: width = 2; height = 2; return;
                case 7: width = 8; height = 3; return;
                case 8: width = 3; height = 8; return;
                case 9: width = 6; height = 3; return;
                case 10: width = 3; height = 6; return;
                case 11: width = 5; height = 3; return;
                case 12: width = 3; height = 5; return;
                case 13: width = 4; height = 3; return;
                case 14: width = 3; height = 4; return;
                case 15: width = 3; height = 3; return;
                case 16: width = 3; height = 2; return;
                case 17: width = 2; height = 3; return;
                case 18: width = 8; height = 2; return;
                case 19: width = 2; height = 8; return;
                case 20: width = 6; height = 2; return;
                case 21: width = 2; height = 6; return;
                case 22: width = 5; height = 2; return;
                case 23: width = 2; height = 5; return;
                default: width = 2; height = 2; return;
            }
        }
    }
}

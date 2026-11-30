using MechanicPuzzle.Shared;

namespace MechanicPuzzle.Preview
{
    public struct MechanicTriggerContext
    {
        public MechanicBoardRuntime board;
        public MechanicCell cell;
        public MechanicBlock block;
        public bool isOverlay;
        public int damage;
    }

    public static class MechanicResolver
    {
        public static bool TriggerOverlay(MechanicTriggerContext ctx)
        {
            switch (ctx.block.type)
            {
                case MechanicBlockTypes.Curtain:
                    return HandleCurtain(ctx);
                case MechanicBlockTypes.Ice:
                    return HandleIce(ctx);
                case MechanicBlockTypes.Gopher:
                    return HandleGopher(ctx);
                default:
                    return HandleHpOverlay(ctx);
            }
        }

        public static void TriggerBase(MechanicTriggerContext ctx)
        {
            switch (ctx.block.type)
            {
                case MechanicBlockTypes.Normal:
                case MechanicBlockTypes.Gem:
                case MechanicBlockTypes.TargetBox:
                    RemoveAndCollect(ctx);
                    break;
                case MechanicBlockTypes.FruitBasket:
                    HandleFruitBasket(ctx);
                    break;
                case MechanicBlockTypes.Rabbit:
                    HandleRabbit(ctx);
                    break;
                case MechanicBlockTypes.GiftBox:
                    HandleGiftBox(ctx);
                    break;
                case MechanicBlockTypes.JewelryBox:
                    HandleJewelryBox(ctx);
                    break;
                case MechanicBlockTypes.BlockGroup:
                    HandleBlockGroup(ctx);
                    break;
                case MechanicBlockTypes.BirdNest:
                    if (ctx.block.hp <= 0)
                    {
                        RemoveBirdNestCatAndCollect(ctx);
                    }
                    break;
                case MechanicBlockTypes.MailBox:
                    HandleMailBox(ctx);
                    break;
                case MechanicBlockTypes.Crystal:
                case MechanicBlockTypes.CrystalBlue:
                    if (!ctx.board.TryConsumeCrystalClear(ctx.cell.x, ctx.cell.y, out _))
                    {
                        RemoveAndCollectAsCrystalTarget(ctx);
                    }
                    break;
                case MechanicBlockTypes.Pipe:
                    if (!ctx.board.TryConsumePipeClear(ctx.cell.x, ctx.cell.y, out _))
                    {
                        RemoveAndCollectAsPipeTarget(ctx);
                    }
                    break;
                case MechanicBlockTypes.Pointer:
                    break;
                default:
                    RemoveAndCollect(ctx);
                    break;
            }
        }

        public static bool TriggerBaseFromClearEvent(MechanicTriggerContext ctx)
        {
            switch (ctx.block.type)
            {
                case MechanicBlockTypes.Gem:
                    // Gems placed from the native queue are mirrored into the
                    // mechanic runtime as real Gem bases. They collect when
                    // their line is cleared, just like a board-authored gem.
                    RemoveAndCollect(ctx);
                    return true;
                case MechanicBlockTypes.FruitBasket:
                    HandleFruitBasket(ctx);
                    return true;
                case MechanicBlockTypes.MailBox:
                    HandleMailBox(ctx);
                    return true;
                case MechanicBlockTypes.Rabbit:
                    HandleRabbit(ctx);
                    return true;
                case MechanicBlockTypes.GiftBox:
                    HandleGiftBox(ctx);
                    return true;
                case MechanicBlockTypes.BlockGroup:
                    HandleBlockGroup(ctx);
                    return true;
                case MechanicBlockTypes.Penguin:
                    HandlePenguinClearEvent(ctx);
                    return true;
                case MechanicBlockTypes.BirdNest:
                    if (ctx.block.hp <= 0)
                    {
                        RemoveBirdNestCatAndCollect(ctx);
                        return true;
                    }

                    return false;
                case MechanicBlockTypes.Crystal:
                case MechanicBlockTypes.CrystalBlue:
                    return ctx.board.TryConsumeCrystalClear(ctx.cell.x, ctx.cell.y, out _);
                case MechanicBlockTypes.Pipe:
                    return ctx.board.TryConsumePipeClear(ctx.cell.x, ctx.cell.y, out _);
                default:
                    return false;
            }
        }

        public static bool TriggerBaseFromLineClearEvent(MechanicTriggerContext ctx, bool rowCleared, bool columnCleared)
        {
            if (ctx.block.type == MechanicBlockTypes.Pointer)
            {
                bool canClear = IsPointerClearDirection(ctx.block.variant, rowCleared, columnCleared);
                if (canClear)
                {
                    ctx.board.EnqueueAnimation(
                        ctx.block,
                        ctx.cell.x,
                        ctx.cell.y,
                        MechanicAnimationAction.Die,
                        ctx.block.variant,
                        ctx.block.variant,
                        true);
                    RemovePointerAndCollectAsVertical(ctx);
                }
                else if (rowCleared || columnCleared)
                {
                    ctx.board.EnqueueAnimation(ctx.block, ctx.cell.x, ctx.cell.y, MechanicAnimationAction.Hit);
                }

                return true;
            }

            if (ctx.block.type == MechanicBlockTypes.JewelryBox)
            {
                HandleJewelryBox(ctx);
                return true;
            }

            return TriggerBaseFromClearEvent(ctx);
        }

        public static System.Collections.Generic.List<MechanicBoardRuntime.PenguinGravityResult> ApplyPenguinGravity(MechanicBoardRuntime board)
        {
            return board != null ? board.ApplyPenguinGravity() : new System.Collections.Generic.List<MechanicBoardRuntime.PenguinGravityResult>();
        }

        public static System.Collections.Generic.List<MechanicBoardRuntime.PenguinGravityResult> ApplyRabbitGravity(MechanicBoardRuntime board)
        {
            return board != null ? board.ApplyRabbitGravity() : new System.Collections.Generic.List<MechanicBoardRuntime.PenguinGravityResult>();
        }

        private static bool HandleCurtain(MechanicTriggerContext ctx)
        {
            var curtain = ctx.board.FindCurtain(ctx.cell.x, ctx.cell.y);
            if (curtain != null)
            {
                curtain.requiredClearCount--;
                if (curtain.requiredClearCount <= 0)
                {
                    ctx.board.RemoveOverlay(ctx.cell.x, ctx.cell.y);
                }
            }
            else
            {
                DamageOverlay(ctx);
            }

            return true;
        }

        private static bool HandleHpOverlay(MechanicTriggerContext ctx)
        {
            DamageOverlay(ctx);
            return true;
        }

        private static bool HandleIce(MechanicTriggerContext ctx)
        {
            int fromHp = ctx.block.hp;
            int toHp = fromHp - 1;
            int fromVariant = ctx.block.visualVariant > 0 ? ctx.block.visualVariant : ctx.block.variant;
            int toVariant = toHp > 0 ? toHp : fromVariant;

            if (toHp <= 0)
            {
                ctx.board.EnqueueHpAnimation(
                    ctx.block,
                    ctx.cell.x,
                    ctx.cell.y,
                    fromHp,
                    0,
                    fromVariant,
                    fromVariant,
                    true);
                ctx.board.RemoveOverlay(ctx.cell.x, ctx.cell.y);
                return true;
            }

            ctx.block.hp = toHp;
            ctx.block.variant = toVariant;
            ctx.block.visualVariant = toVariant;
            ctx.block.state = toHp;
            ctx.board.EnqueueHpAnimation(
                ctx.block,
                ctx.cell.x,
                ctx.cell.y,
                fromHp,
                toHp,
                fromVariant,
                toVariant);
            return true;
        }

        private static bool HandleGopher(MechanicTriggerContext ctx)
        {
            int fromHp = ctx.block.hp;
            int toHp = fromHp - 1;
            int fromVariant = ctx.block.visualVariant > 0 ? ctx.block.visualVariant : ctx.block.variant;
            int toVariant = toHp > 0 ? toHp : fromVariant;

            if (toHp <= 0)
            {
                ctx.board.EnqueueHpAnimation(
                    ctx.block,
                    ctx.cell.x,
                    ctx.cell.y,
                    fromHp,
                    0,
                    fromVariant,
                    fromVariant,
                    true);
                ctx.board.RemoveOverlay(ctx.cell.x, ctx.cell.y);
                return true;
            }

            ctx.block.hp = toHp;
            ctx.block.variant = toVariant;
            ctx.block.visualVariant = toVariant;
            ctx.block.state = toHp;
            ctx.board.EnqueueHpAnimation(
                ctx.block,
                ctx.cell.x,
                ctx.cell.y,
                fromHp,
                toHp,
                fromVariant,
                toVariant);
            return true;
        }

        private static void DamageOverlay(MechanicTriggerContext ctx)
        {
            ctx.block.hp--;
            if (ctx.block.hp <= 0)
            {
                ctx.board.RemoveOverlay(ctx.cell.x, ctx.cell.y);
                ctx.board.Targets.Collect(ctx.block.type, ctx.block.variant);
            }
        }

        private static void DamageOrRemove(MechanicTriggerContext ctx)
        {
            ctx.block.hp--;
            if (ctx.block.hp <= 0)
            {
                RemoveAndCollect(ctx);
            }
        }

        private static void HandleGiftBox(MechanicTriggerContext ctx)
        {
            int fromHp = ctx.block.hp;
            int damage = ResolveGiftBoxDamage(fromHp, ctx.damage);
            int toHp = System.Math.Max(0, fromHp - damage);
            int fromVariant = ctx.block.visualVariant > 0 ? ctx.block.visualVariant : ctx.block.variant;
            int toVariant = toHp > 0 ? toHp : fromVariant;

            if (toHp <= 0)
            {
                ctx.board.EnqueueHpAnimation(
                    ctx.block,
                    ctx.cell.x,
                    ctx.cell.y,
                    fromHp,
                    0,
                    fromVariant,
                    fromVariant,
                    true);
                ctx.board.RemoveBase(ctx.cell.x, ctx.cell.y);
                ctx.board.Targets.Collect(ctx.block.type, 1);
                return;
            }

            ctx.block.hp = toHp;
            ctx.block.variant = toVariant;
            ctx.block.visualVariant = toVariant;
            ctx.block.state = toHp;
            ctx.board.EnqueueHpAnimation(
                ctx.block,
                ctx.cell.x,
                ctx.cell.y,
                fromHp,
                toHp,
                fromVariant,
                toVariant);
        }

        public static int ResolveGiftBoxDamage(int fromHp, int requestedDamage)
        {
            int damage = requestedDamage > 0 ? requestedDamage : 1;
            if (fromHp >= 5)
            {
                return 1;
            }

            return System.Math.Max(1, System.Math.Min(damage, fromHp));
        }

        private static void HandleFruitBasket(MechanicTriggerContext ctx)
        {
            int fromHp = ctx.block.hp;
            int toHp = fromHp - 1;
            int fromVariant = ctx.block.visualVariant > 0 ? ctx.block.visualVariant : ctx.block.variant;
            int toVariant = toHp > 0 ? ResolveFruitBasketVariant(toHp) : fromVariant;

            if (toHp <= 0)
            {
                ctx.board.EnqueueHpAnimation(
                    ctx.block,
                    ctx.cell.x,
                    ctx.cell.y,
                    fromHp,
                    0,
                    fromVariant,
                    fromVariant,
                    true);
                ctx.board.RemoveBase(ctx.cell.x, ctx.cell.y);
                ctx.board.Targets.Collect(ctx.block.type, fromVariant);
                return;
            }

            ctx.block.hp = toHp;
            ctx.block.variant = toVariant;
            ctx.block.visualVariant = toVariant;
            ctx.block.state = toHp;
            ctx.board.EnqueueHpAnimation(
                ctx.block,
                ctx.cell.x,
                ctx.cell.y,
                fromHp,
                toHp,
                fromVariant,
                toVariant);
        }

        private static int ResolveFruitBasketVariant(int hp)
        {
            switch (hp)
            {
                case 3:
                    return 3;
                case 2:
                    return 2;
                case 1:
                    return 1;
                default:
                    return 3;
            }
        }

        private static void HandleMailBox(MechanicTriggerContext ctx)
        {
            if (ctx.block.visualVariant == 2)
            {
                return;
            }

            ctx.board.Targets.Collect(ctx.block.type, ctx.block.variant);
        }

        private static void HandleJewelryBox(MechanicTriggerContext ctx)
        {
            if (ctx.block.variant == 1)
            {
                ctx.board.EnqueueAnimation(
                    ctx.block,
                    ctx.cell.x,
                    ctx.cell.y,
                    MechanicAnimationAction.Die,
                    ctx.block.variant,
                    ctx.block.variant,
                    true);
                RemoveAndCollect(ctx);
                return;
            }

            ctx.board.EnqueueAnimation(ctx.block, ctx.cell.x, ctx.cell.y, MechanicAnimationAction.Hit);
        }

        private static void HandleRabbit(MechanicTriggerContext ctx)
        {
            int fromHp = ctx.block.hp;
            int toHp = fromHp - 1;
            int fromVariant = ctx.block.visualVariant > 0 ? ctx.block.visualVariant : ctx.block.variant;
            int toVariant = toHp > 0 ? toHp : fromVariant;

            if (toHp <= 0)
            {
                ctx.board.EnqueueHpAnimation(
                    ctx.block,
                    ctx.cell.x,
                    ctx.cell.y,
                    fromHp,
                    0,
                    fromVariant,
                    fromVariant,
                    true);
                ctx.board.RemoveBase(ctx.cell.x, ctx.cell.y);
                ctx.board.Targets.Collect(ctx.block.type, ctx.block.variant);
                return;
            }

            ctx.block.hp = toHp;
            ctx.block.variant = toVariant;
            ctx.block.visualVariant = toVariant;
            ctx.block.state = toHp;
            ctx.board.EnqueueHpAnimation(
                ctx.block,
                ctx.cell.x,
                ctx.cell.y,
                fromHp,
                toHp,
                fromVariant,
                toVariant);
        }

        private static void HandleBlockGroup(MechanicTriggerContext ctx)
        {
            ctx.board.QueueBlockGroupScatter(ctx.cell.x, ctx.cell.y, 1, 1, ctx.block.blockGroupVariants);
            ctx.board.EnqueueAnimation(
                ctx.block,
                ctx.cell.x,
                ctx.cell.y,
                MechanicAnimationAction.Hit,
                ctx.block.visualVariant > 0 ? ctx.block.visualVariant : ctx.block.variant,
                ctx.block.visualVariant > 0 ? ctx.block.visualVariant : ctx.block.variant,
                true,
                ctx.block.hp,
                0,
                ctx.block.state,
                0);
            ctx.board.RemoveBase(ctx.cell.x, ctx.cell.y);
        }

        private static void HandlePenguinClearEvent(MechanicTriggerContext ctx)
        {
            // Penguin is collected only by falling out at the bottom; normal clears skip it.
        }

        private static void RemoveBirdNestCatAndCollect(MechanicTriggerContext ctx)
        {
            ctx.board.EnqueueAnimation(
                ctx.block,
                ctx.cell.x,
                ctx.cell.y,
                MechanicAnimationAction.Die,
                ctx.block.visualVariant > 0 ? ctx.block.visualVariant : ctx.block.variant,
                ctx.block.visualVariant > 0 ? ctx.block.visualVariant : ctx.block.variant,
                true,
                ctx.block.hp,
                0,
                ctx.block.state,
                0);
            ctx.board.RemoveBase(ctx.cell.x, ctx.cell.y);
            ctx.board.Targets.Collect(ctx.block.type, 1);
        }

        private static void RemoveAndCollect(MechanicTriggerContext ctx)
        {
            ctx.board.RemoveBase(ctx.cell.x, ctx.cell.y);
            ctx.board.Targets.Collect(ctx.block.type, ctx.block.variant);
        }

        private static void RemoveAndCollectAsCrystalTarget(MechanicTriggerContext ctx)
        {
            bool collectBase = ctx.block.variant >= 1 && ctx.block.variant <= 4;
            ctx.board.RemoveBase(ctx.cell.x, ctx.cell.y);
            if (collectBase)
            {
                ctx.board.Targets.Collect(ctx.block.type, 1);
            }
        }

        private static void RemoveAndCollectAsPipeTarget(MechanicTriggerContext ctx)
        {
            bool collectStart = ctx.block.variant >= 1 && ctx.block.variant <= 4;
            ctx.board.RemoveBase(ctx.cell.x, ctx.cell.y);
            if (collectStart)
            {
                ctx.board.Targets.Collect(ctx.block.type, 1);
            }
        }

        private static void RemovePointerAndCollectAsVertical(MechanicTriggerContext ctx)
        {
            ctx.board.RemoveBase(ctx.cell.x, ctx.cell.y);
            ctx.board.Targets.Collect(ctx.block.type, 1);
        }

        private static bool IsPointerClearDirection(int variant, bool rowCleared, bool columnCleared)
        {
            return (variant == 1 && columnCleared) || (variant == 2 && rowCleared);
        }
    }
}

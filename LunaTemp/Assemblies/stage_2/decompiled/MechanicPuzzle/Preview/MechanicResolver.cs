using System;
using System.Collections.Generic;
using MechanicPuzzle.Shared;

namespace MechanicPuzzle.Preview
{
	public static class MechanicResolver
	{
		public static bool TriggerOverlay(MechanicTriggerContext ctx)
		{
			switch (ctx.block.type)
			{
			case 20:
				return HandleCurtain(ctx);
			case 22:
				return HandleIce(ctx);
			case 21:
				return HandleGopher(ctx);
			default:
				return HandleHpOverlay(ctx);
			}
		}

		public static void TriggerBase(MechanicTriggerContext ctx)
		{
			switch (ctx.block.type)
			{
			case 1:
			case 2:
			case 6:
				RemoveAndCollect(ctx);
				break;
			case 3:
				HandleFruitBasket(ctx);
				break;
			case 11:
				HandleRabbit(ctx);
				break;
			case 5:
				HandleGiftBox(ctx);
				break;
			case 7:
				HandleJewelryBox(ctx);
				break;
			case 15:
				HandleBlockGroup(ctx);
				break;
			case 9:
				if (ctx.block.hp <= 0)
				{
					RemoveBirdNestCatAndCollect(ctx);
				}
				break;
			case 4:
				HandleMailBox(ctx);
				break;
			case 14:
			case 23:
			{
				if (!ctx.board.TryConsumeCrystalClear(ctx.cell.x, ctx.cell.y, out var _))
				{
					RemoveAndCollectAsCrystalTarget(ctx);
				}
				break;
			}
			case 13:
			{
				if (!ctx.board.TryConsumePipeClear(ctx.cell.x, ctx.cell.y, out var _))
				{
					RemoveAndCollectAsPipeTarget(ctx);
				}
				break;
			}
			case 10:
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
			case 2:
				RemoveAndCollect(ctx);
				return true;
			case 3:
				HandleFruitBasket(ctx);
				return true;
			case 4:
				HandleMailBox(ctx);
				return true;
			case 11:
				HandleRabbit(ctx);
				return true;
			case 5:
				HandleGiftBox(ctx);
				return true;
			case 15:
				HandleBlockGroup(ctx);
				return true;
			case 12:
				HandlePenguinClearEvent(ctx);
				return true;
			case 9:
				if (ctx.block.hp <= 0)
				{
					RemoveBirdNestCatAndCollect(ctx);
					return true;
				}
				return false;
			case 14:
			case 23:
			{
				MechanicCrystalClearResult result2;
				return ctx.board.TryConsumeCrystalClear(ctx.cell.x, ctx.cell.y, out result2);
			}
			case 13:
			{
				MechanicPipeClearResult result;
				return ctx.board.TryConsumePipeClear(ctx.cell.x, ctx.cell.y, out result);
			}
			default:
				return false;
			}
		}

		public static bool TriggerBaseFromLineClearEvent(MechanicTriggerContext ctx, bool rowCleared, bool columnCleared)
		{
			if (ctx.block.type == 10)
			{
				if (IsPointerClearDirection(ctx.block.variant, rowCleared, columnCleared))
				{
					ctx.board.EnqueueAnimation(ctx.block, ctx.cell.x, ctx.cell.y, MechanicAnimationAction.Die, ctx.block.variant, ctx.block.variant, true);
					RemovePointerAndCollectAsVertical(ctx);
				}
				else if (rowCleared || columnCleared)
				{
					ctx.board.EnqueueAnimation(ctx.block, ctx.cell.x, ctx.cell.y, MechanicAnimationAction.Hit);
				}
				return true;
			}
			if (ctx.block.type == 7)
			{
				HandleJewelryBox(ctx);
				return true;
			}
			return TriggerBaseFromClearEvent(ctx);
		}

		public static List<MechanicBoardRuntime.PenguinGravityResult> ApplyPenguinGravity(MechanicBoardRuntime board)
		{
			return (board != null) ? board.ApplyPenguinGravity() : new List<MechanicBoardRuntime.PenguinGravityResult>();
		}

		public static List<MechanicBoardRuntime.PenguinGravityResult> ApplyRabbitGravity(MechanicBoardRuntime board)
		{
			return (board != null) ? board.ApplyRabbitGravity() : new List<MechanicBoardRuntime.PenguinGravityResult>();
		}

		private static bool HandleCurtain(MechanicTriggerContext ctx)
		{
			MechanicCurtainConfig curtain = ctx.board.FindCurtain(ctx.cell.x, ctx.cell.y);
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
			int fromVariant = ((ctx.block.visualVariant > 0) ? ctx.block.visualVariant : ctx.block.variant);
			int toVariant = ((toHp > 0) ? toHp : fromVariant);
			if (toHp <= 0)
			{
				ctx.board.EnqueueHpAnimation(ctx.block, ctx.cell.x, ctx.cell.y, fromHp, 0, fromVariant, fromVariant, true);
				ctx.board.RemoveOverlay(ctx.cell.x, ctx.cell.y);
				return true;
			}
			ctx.block.hp = toHp;
			ctx.block.variant = toVariant;
			ctx.block.visualVariant = toVariant;
			ctx.block.state = toHp;
			ctx.board.EnqueueHpAnimation(ctx.block, ctx.cell.x, ctx.cell.y, fromHp, toHp, fromVariant, toVariant);
			return true;
		}

		private static bool HandleGopher(MechanicTriggerContext ctx)
		{
			int fromHp = ctx.block.hp;
			int toHp = fromHp - 1;
			int fromVariant = ((ctx.block.visualVariant > 0) ? ctx.block.visualVariant : ctx.block.variant);
			int toVariant = ((toHp > 0) ? toHp : fromVariant);
			if (toHp <= 0)
			{
				ctx.board.EnqueueHpAnimation(ctx.block, ctx.cell.x, ctx.cell.y, fromHp, 0, fromVariant, fromVariant, true);
				ctx.board.RemoveOverlay(ctx.cell.x, ctx.cell.y);
				return true;
			}
			ctx.block.hp = toHp;
			ctx.block.variant = toVariant;
			ctx.block.visualVariant = toVariant;
			ctx.block.state = toHp;
			ctx.board.EnqueueHpAnimation(ctx.block, ctx.cell.x, ctx.cell.y, fromHp, toHp, fromVariant, toVariant);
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
			int toHp = Math.Max(0, fromHp - damage);
			int fromVariant = ((ctx.block.visualVariant > 0) ? ctx.block.visualVariant : ctx.block.variant);
			int toVariant = ((toHp > 0) ? toHp : fromVariant);
			if (toHp <= 0)
			{
				ctx.board.EnqueueHpAnimation(ctx.block, ctx.cell.x, ctx.cell.y, fromHp, 0, fromVariant, fromVariant, true);
				ctx.board.RemoveBase(ctx.cell.x, ctx.cell.y);
				ctx.board.Targets.Collect(ctx.block.type, 1);
			}
			else
			{
				ctx.block.hp = toHp;
				ctx.block.variant = toVariant;
				ctx.block.visualVariant = toVariant;
				ctx.block.state = toHp;
				ctx.board.EnqueueHpAnimation(ctx.block, ctx.cell.x, ctx.cell.y, fromHp, toHp, fromVariant, toVariant);
			}
		}

		public static int ResolveGiftBoxDamage(int fromHp, int requestedDamage)
		{
			int damage = ((requestedDamage <= 0) ? 1 : requestedDamage);
			if (fromHp >= 5)
			{
				return 1;
			}
			return Math.Max(1, Math.Min(damage, fromHp));
		}

		private static void HandleFruitBasket(MechanicTriggerContext ctx)
		{
			int fromHp = ctx.block.hp;
			int toHp = fromHp - 1;
			int fromVariant = ((ctx.block.visualVariant > 0) ? ctx.block.visualVariant : ctx.block.variant);
			int toVariant = ((toHp > 0) ? ResolveFruitBasketVariant(toHp) : fromVariant);
			if (toHp <= 0)
			{
				ctx.board.EnqueueHpAnimation(ctx.block, ctx.cell.x, ctx.cell.y, fromHp, 0, fromVariant, fromVariant, true);
				ctx.board.RemoveBase(ctx.cell.x, ctx.cell.y);
				ctx.board.Targets.Collect(ctx.block.type, fromVariant);
			}
			else
			{
				ctx.block.hp = toHp;
				ctx.block.variant = toVariant;
				ctx.block.visualVariant = toVariant;
				ctx.block.state = toHp;
				ctx.board.EnqueueHpAnimation(ctx.block, ctx.cell.x, ctx.cell.y, fromHp, toHp, fromVariant, toVariant);
			}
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
			if (ctx.block.visualVariant != 2)
			{
				ctx.board.Targets.Collect(ctx.block.type, ctx.block.variant);
			}
		}

		private static void HandleJewelryBox(MechanicTriggerContext ctx)
		{
			if (ctx.block.variant == 1)
			{
				ctx.board.EnqueueAnimation(ctx.block, ctx.cell.x, ctx.cell.y, MechanicAnimationAction.Die, ctx.block.variant, ctx.block.variant, true);
				RemoveAndCollect(ctx);
			}
			else
			{
				ctx.board.EnqueueAnimation(ctx.block, ctx.cell.x, ctx.cell.y, MechanicAnimationAction.Hit);
			}
		}

		private static void HandleRabbit(MechanicTriggerContext ctx)
		{
			int fromHp = ctx.block.hp;
			int toHp = fromHp - 1;
			int fromVariant = ((ctx.block.visualVariant > 0) ? ctx.block.visualVariant : ctx.block.variant);
			int toVariant = ((toHp > 0) ? toHp : fromVariant);
			if (toHp <= 0)
			{
				ctx.board.EnqueueHpAnimation(ctx.block, ctx.cell.x, ctx.cell.y, fromHp, 0, fromVariant, fromVariant, true);
				ctx.board.RemoveBase(ctx.cell.x, ctx.cell.y);
				ctx.board.Targets.Collect(ctx.block.type, ctx.block.variant);
			}
			else
			{
				ctx.block.hp = toHp;
				ctx.block.variant = toVariant;
				ctx.block.visualVariant = toVariant;
				ctx.block.state = toHp;
				ctx.board.EnqueueHpAnimation(ctx.block, ctx.cell.x, ctx.cell.y, fromHp, toHp, fromVariant, toVariant);
			}
		}

		private static void HandleBlockGroup(MechanicTriggerContext ctx)
		{
			ctx.board.QueueBlockGroupScatter(ctx.cell.x, ctx.cell.y, 1, 1, ctx.block.blockGroupVariants);
			ctx.board.EnqueueAnimation(ctx.block, ctx.cell.x, ctx.cell.y, MechanicAnimationAction.Hit, (ctx.block.visualVariant > 0) ? ctx.block.visualVariant : ctx.block.variant, (ctx.block.visualVariant > 0) ? ctx.block.visualVariant : ctx.block.variant, true, ctx.block.hp, 0, ctx.block.state);
			ctx.board.RemoveBase(ctx.cell.x, ctx.cell.y);
		}

		private static void HandlePenguinClearEvent(MechanicTriggerContext ctx)
		{
		}

		private static void RemoveBirdNestCatAndCollect(MechanicTriggerContext ctx)
		{
			ctx.board.EnqueueAnimation(ctx.block, ctx.cell.x, ctx.cell.y, MechanicAnimationAction.Die, (ctx.block.visualVariant > 0) ? ctx.block.visualVariant : ctx.block.variant, (ctx.block.visualVariant > 0) ? ctx.block.visualVariant : ctx.block.variant, true, ctx.block.hp, 0, ctx.block.state);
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

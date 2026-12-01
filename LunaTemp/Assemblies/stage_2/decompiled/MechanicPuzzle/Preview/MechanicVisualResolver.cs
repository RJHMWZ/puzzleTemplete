using System;
using BlockPuzzle.Configs;
using BlockPuzzle.Systems;
using MechanicPuzzle.Shared;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public static class MechanicVisualResolver
	{
		private static readonly string[][] NormalPaletteTypeIds = new string[7][]
		{
			new string[3] { "Yellow", "yellow", "huang" },
			new string[3] { "Green", "green", "lv" },
			new string[6] { "Purple", "Purpel", "purple", "purpel", "zi", "pur" },
			new string[5] { "Skyblue", "skyblue", "Cyan", "cyan", "qing" },
			new string[3] { "Blue", "blue", "lan" },
			new string[3] { "Orange", "orange", "cheng" },
			new string[3] { "Red", "red", "hong" }
		};

		public static bool TryGetBinding(MechanicVisualRegistry registry, int type, int variant, out MechanicVisualBinding binding)
		{
			if (registry != null && registry.TryGetBinding(type, variant, out binding))
			{
				return true;
			}
			binding = null;
			return false;
		}

		public static MechanicResolvedVisual Resolve(MechanicVisualRegistry registry, MechanicBlock block, MechanicVisualPurpose purpose)
		{
			if (block == null)
			{
				return default(MechanicResolvedVisual);
			}
			int visualVariant = ((block.visualVariant > 0) ? block.visualVariant : block.variant);
			if (!TryGetBinding(registry, block.type, visualVariant, out var binding))
			{
				return default(MechanicResolvedVisual);
			}
			binding.TryGetHpState(block.hp, out var hpState);
			Sprite sprite = ResolveSpriteFromBinding(binding, block.hp, purpose);
			int width = Mathf.Max(1, binding.width);
			int height = Mathf.Max(1, binding.height);
			ResolveDefaultVisualSize(block, ref width, ref height);
			string idleAnimation = FirstNonEmpty(hpState?.idleAnimation, binding.idleAnimation);
			string dieAnimation = FirstNonEmpty(hpState?.dieAnimation, binding.dieAnimation);
			string clickAnimation = FirstNonEmpty(hpState?.clickAnimation, binding.clickAnimation);
			string flyAnimation = FirstNonEmpty(hpState?.flyAnimation, binding.flyAnimation);
			string landAnimation = FirstNonEmpty(hpState?.landAnimation, binding.landAnimation);
			ApplyCupHolderAnimationDefaults(block, width, height, ref idleAnimation, ref dieAnimation, ref clickAnimation);
			string blockedHitAnimation = FirstNonEmpty(hpState?.blockedHitAnimation, binding.blockedHitAnimation);
			MechanicResolvedVisual result = default(MechanicResolvedVisual);
			result.sprite = sprite;
			result.backgroundSprite = binding.backgroundSprite;
			result.contentSprite = hpState?.contentSprite ?? binding.contentSprite;
			result.spinePrefab = ((hpState?.spinePrefab != null) ? hpState.spinePrefab : binding.spinePrefab);
			result.preserveSpineAspect = ((hpState != null && hpState.overridePreserveSpineAspect) ? hpState.preserveSpineAspect : binding.preserveSpineAspect);
			result.spineScale = ResolveScale(hpState?.spineScale ?? Vector2.zero, binding.spineScale);
			result.spineOffset = ((hpState != null && hpState.spineOffset != Vector2.zero) ? hpState.spineOffset : binding.spineOffset);
			result.anchorBoneName = FirstNonEmpty(hpState?.anchorBoneName, binding.anchorBoneName);
			result.idleAnimation = idleAnimation;
			result.idleLayerAnimations = FirstNonEmpty(hpState?.idleLayerAnimations, binding.idleLayerAnimations);
			result.stateChangeAnimation = FirstNonEmpty(hpState?.stateChangeAnimation, binding.stateChangeAnimation);
			result.blockedHitAnimation = blockedHitAnimation;
			result.clickAnimation = clickAnimation;
			result.clickOverlayEffectAnimation = FirstNonEmpty(hpState?.clickOverlayEffectAnimation, binding.clickOverlayEffectAnimation);
			result.previewTipAnimation = FirstNonEmpty(hpState?.previewTipAnimation, binding.previewTipAnimation);
			result.flyAnimation = flyAnimation;
			result.collectionEffectSpinePrefab = ((hpState?.collectionEffectSpinePrefab != null) ? hpState.collectionEffectSpinePrefab : binding.collectionEffectSpinePrefab);
			result.collectionShowAnimation = FirstNonEmpty(hpState?.collectionShowAnimation, binding.collectionShowAnimation);
			result.collectionFlyAnimation = FirstNonEmpty(hpState?.collectionFlyAnimation, binding.collectionFlyAnimation);
			result.collectionGetAnimation = FirstNonEmpty(hpState?.collectionGetAnimation, binding.collectionGetAnimation);
			result.landAnimation = landAnimation;
			result.flyStartBoneName = FirstNonEmpty(hpState?.flyStartBoneName, binding.flyStartBoneName);
			result.fallStartAnimation = FirstNonEmpty(hpState?.fallStartAnimation, binding.fallStartAnimation);
			result.fallLoopAnimation = FirstNonEmpty(hpState?.fallLoopAnimation, binding.fallLoopAnimation);
			result.fallLandAnimation = FirstNonEmpty(hpState?.fallLandAnimation, binding.fallLandAnimation);
			result.relocateAnimation = FirstNonEmpty(hpState?.relocateAnimation, binding.relocateAnimation);
			result.relocateSwitchEvent = FirstNonEmpty(hpState?.relocateSwitchEvent, binding.relocateSwitchEvent);
			result.dieAnimation = dieAnimation;
			result.dieNoDestroyAnimation = FirstNonEmpty(hpState?.dieNoDestroyAnimation, binding.dieNoDestroyAnimation);
			result.stateChangeParticlePrefab = binding.stateChangeParticlePrefab;
			result.dieParticlePrefab = binding.dieParticlePrefab;
			result.itemDieParticlePrefab = binding.itemDieParticlePrefab;
			result.collectionGetParticlePrefab = binding.collectionGetParticlePrefab;
			result.deathEventParticlePrefab = binding.deathEventParticlePrefab;
			result.deathParticleEventName = binding.deathParticleEventName;
			result.particleAnchorBoneName = binding.particleAnchorBoneName;
			result.particleDuration = ((binding.particleDuration > 0f) ? binding.particleDuration : 2f);
			result.particleOffset = binding.particleOffset;
			result.particleScale = ((binding.particleScale > 0f) ? binding.particleScale : 1f);
			result.stateChangeAsOverlayEffect = binding.stateChangeAsOverlayEffect || (hpState?.stateChangeAsOverlayEffect ?? false);
			result.loopIdle = hpState?.loopIdle ?? binding.loopIdle;
			result.blockTypeId = binding.blockTypeId;
			result.width = width;
			result.height = height;
			result.isOverlay = binding.isOverlay;
			result.isMultiCell = binding.isMultiCell;
			return result;
		}

		public static Sprite GetSprite(MechanicVisualRegistry registry, MechanicBlock block, MechanicVisualPurpose purpose)
		{
			return Resolve(registry, block, purpose).sprite;
		}

		public static string GetBlockTypeId(MechanicVisualRegistry registry, int type, int variant)
		{
			MechanicVisualBinding binding;
			return TryGetBinding(registry, type, variant, out binding) ? binding.blockTypeId : null;
		}

		public static bool HasBoardSpineVisual(MechanicVisualRegistry registry, MechanicBlock block)
		{
			return Resolve(registry, block, MechanicVisualPurpose.Board).spinePrefab != null;
		}

		public static string GetAnimationName(MechanicResolvedVisual visual, MechanicAnimationAction action)
		{
			string animationName;
			switch (action)
			{
			case MechanicAnimationAction.Hit:
				animationName = FirstNonEmpty(visual.blockedHitAnimation, visual.idleAnimation);
				break;
			case MechanicAnimationAction.Die:
				animationName = FirstNonEmpty(visual.dieAnimation, visual.idleAnimation);
				break;
			case MechanicAnimationAction.DieNoDestroy:
				animationName = FirstNonEmpty(visual.dieNoDestroyAnimation, visual.dieAnimation, visual.idleAnimation);
				break;
			case MechanicAnimationAction.StateChanged:
				animationName = FirstNonEmpty(visual.stateChangeAnimation, visual.idleAnimation);
				break;
			case MechanicAnimationAction.Click:
				animationName = visual.clickAnimation;
				break;
			case MechanicAnimationAction.Fly:
				animationName = visual.flyAnimation;
				break;
			case MechanicAnimationAction.Land:
				animationName = visual.landAnimation;
				break;
			case MechanicAnimationAction.Relocate:
				animationName = visual.relocateAnimation;
				break;
			default:
				animationName = visual.idleAnimation;
				break;
			}
			return ChooseAnimationCandidate(animationName);
		}

		public static string GetAnimationName(MechanicResolvedVisual visual, MechanicAnimationRequest request)
		{
			if (request.type == 13 && request.action == MechanicAnimationAction.Die)
			{
				string pipeAnimation = ResolvePipeClearAnimation(visual.dieAnimation, request.fromDirection, request.toDirection);
				if (!string.IsNullOrEmpty(pipeAnimation))
				{
					return pipeAnimation;
				}
			}
			return GetAnimationName(visual, request.action);
		}

		public static string GetPipeIdleAnimation(MechanicResolvedVisual visual, int variant, int pathIndex, int pathLength, int fromDirection, int toDirection)
		{
			if (variant >= 1 && variant <= 4)
			{
				return FirstNonEmpty(visual.idleAnimation, "Tap_stand");
			}
			if (variant < 9 || variant > 12)
			{
				return visual.idleAnimation;
			}
			bool isStartAdjacent = pathIndex == 1;
			bool isTail = pathLength > 1 && pathIndex == pathLength - 1;
			if (isStartAdjacent)
			{
				switch (fromDirection)
				{
				case 1:
					return "Tap_stand1_2";
				case 2:
					return "Tap_stand2_1";
				case 3:
					return "Tap_stand1_1";
				case 4:
					return "Tap_stand2_2";
				}
			}
			if (isTail)
			{
				switch (variant)
				{
				case 9:
					return "stand1_2";
				case 10:
					return "stand2_3";
				case 11:
					return "stand1_3";
				case 12:
					return "stand2_2";
				}
			}
			switch (variant)
			{
			case 9:
			case 11:
				return "stand1_1";
			case 10:
			case 12:
				return "stand2_1";
			default:
				return visual.idleAnimation;
			}
		}

		public static float GetPipeRotationZ(int variant)
		{
			switch (variant)
			{
			case 1:
				return 90f;
			case 3:
				return -90f;
			case 4:
				return 180f;
			default:
				return 0f;
			}
		}

		private static string ResolvePipeClearAnimation(string configuredAnimation, int fromDirection, int toDirection)
		{
			if (string.IsNullOrWhiteSpace(configuredAnimation))
			{
				return null;
			}
			if (configuredAnimation.IndexOf(':') >= 0)
			{
				string key = $"{fromDirection}>{toDirection}";
				string[] entries = configuredAnimation.Split(';');
				string[] array = entries;
				foreach (string entry in array)
				{
					if (!string.IsNullOrWhiteSpace(entry))
					{
						string[] pair = entry.Split(':');
						if (pair.Length == 2 && string.Equals(pair[0].Trim(), key, StringComparison.Ordinal))
						{
							return ChooseAnimationCandidate(pair[1].Trim());
						}
					}
				}
				return null;
			}
			return ChooseAnimationCandidate(configuredAnimation);
		}

		public static BlockTypeData CreateBlockTypeData(MechanicVisualRegistry registry, LevelConfig levelConfig, MechanicBlock block, string fallbackTypeId = null)
		{
			if (block == null)
			{
				return null;
			}
			MechanicResolvedVisual visual = Resolve(registry, block, MechanicVisualPurpose.Board);
			if (visual.sprite == null && visual.backgroundSprite == null && string.IsNullOrEmpty(visual.blockTypeId))
			{
				return null;
			}
			string typeId = ((!string.IsNullOrEmpty(visual.blockTypeId)) ? visual.blockTypeId : ((!string.IsNullOrEmpty(fallbackTypeId)) ? fallbackTypeId : $"{block.type}_{block.variant}"));
			BlockTypeData configured = levelConfig?.BlockTypeCollection?.GetType(typeId);
			if (block.type == 1)
			{
				configured = FindConfiguredNormalPaletteType(levelConfig, block.variant) ?? configured;
			}
			Sprite resolvedSprite = ((block.type == 1 && configured?.Sprite != null) ? configured.Sprite : visual.sprite);
			return new BlockTypeData
			{
				TypeId = typeId,
				Color = (configured?.Color ?? Color.white),
				Sprite = ((resolvedSprite != null) ? resolvedSprite : configured?.Sprite),
				BackgroundSprite = ((visual.backgroundSprite != null) ? visual.backgroundSprite : configured?.BackgroundSprite)
			};
		}

		private static BlockTypeData FindConfiguredNormalPaletteType(LevelConfig levelConfig, int variant)
		{
			BlockTypeCollection collection = levelConfig?.BlockTypeCollection;
			int index = variant - 1;
			if (collection == null || index < 0 || index >= NormalPaletteTypeIds.Length)
			{
				collection = null;
			}
			BlockTypeData configured = FindNormalPaletteType(collection, index);
			if (configured != null && !IsUnspecifiedColor(configured.Color))
			{
				return configured;
			}
			string fallbackTypeId = NormalPaletteTypeIds[index][0];
			Color fallbackColor = ExternalBlockTypeResolver.GetDisplayColor(new BlockTypeData
			{
				TypeId = fallbackTypeId
			});
			return new BlockTypeData
			{
				TypeId = fallbackTypeId,
				Color = fallbackColor
			};
		}

		private static bool IsUnspecifiedColor(Color color)
		{
			return Mathf.Approximately(color.r, 1f) && Mathf.Approximately(color.g, 1f) && Mathf.Approximately(color.b, 1f) && Mathf.Approximately(color.a, 1f);
		}

		private static BlockTypeData FindNormalPaletteType(BlockTypeCollection collection, int index)
		{
			if (collection == null || index < 0 || index >= NormalPaletteTypeIds.Length)
			{
				return null;
			}
			string[] aliases = NormalPaletteTypeIds[index];
			for (int i = 0; i < aliases.Length; i++)
			{
				BlockTypeData type = collection.GetType(aliases[i]);
				if (type != null)
				{
					return type;
				}
			}
			return null;
		}

		private static Sprite ResolveSpriteFromBinding(MechanicVisualBinding binding, int hp, MechanicVisualPurpose purpose)
		{
			binding.TryGetHpState(hp, out var hpState);
			switch (purpose)
			{
			case MechanicVisualPurpose.Background:
				return binding.backgroundSprite;
			case MechanicVisualPurpose.Goal:
				return binding.goalSprite ?? hpState?.goalSprite ?? binding.boardSprite ?? hpState?.boardSprite;
			case MechanicVisualPurpose.Fly:
				return binding.flySprite ?? binding.goalSprite ?? hpState?.flySprite ?? hpState?.goalSprite ?? binding.boardSprite ?? hpState?.boardSprite;
			default:
				return hpState?.boardSprite ?? binding.boardSprite;
			}
		}

		private static string FirstNonEmpty(params string[] values)
		{
			if (values == null)
			{
				return null;
			}
			foreach (string value in values)
			{
				if (!string.IsNullOrEmpty(value))
				{
					return value;
				}
			}
			return null;
		}

		private static Vector2 ResolveScale(Vector2 hpScale, Vector2 bindingScale)
		{
			if (hpScale != Vector2.zero)
			{
				return hpScale;
			}
			if (bindingScale != Vector2.zero)
			{
				return bindingScale;
			}
			return Vector2.one;
		}

		private static void ResolveDefaultVisualSize(MechanicBlock block, ref int width, ref int height)
		{
			if (block == null)
			{
				return;
			}
			if (block.type == 9 && block.hp <= 0)
			{
				width = 1;
				height = 1;
			}
			else if (width <= 1 && height <= 1)
			{
				MechanicBlockDef def = MechanicBlockDefs.Get(block.type, (block.visualVariant > 0) ? block.visualVariant : block.variant);
				if (def != null && def.isMultiCellVisual)
				{
					width = Mathf.Max(1, def.width);
					height = Mathf.Max(1, def.height);
				}
			}
		}

		private static void ApplyCupHolderAnimationDefaults(MechanicBlock block, int width, int height, ref string idleAnimation, ref string dieAnimation, ref string clickAnimation)
		{
			if (block == null || block.type != 8)
			{
				return;
			}
			int length = Mathf.Max(width, height);
			if (length >= 3)
			{
				string direction = ((width >= height) ? "1" : "2");
				if (string.IsNullOrEmpty(idleAnimation))
				{
					idleAnimation = $"stand{length}_{direction}";
				}
				if (string.IsNullOrEmpty(dieAnimation))
				{
					dieAnimation = $"dead{length}_{direction}";
				}
			}
			if (string.IsNullOrEmpty(clickAnimation))
			{
				clickAnimation = "light_click";
			}
		}

		private static string ChooseAnimationCandidate(string animationName)
		{
			if (string.IsNullOrWhiteSpace(animationName))
			{
				return null;
			}
			if (animationName.IndexOf('/') < 0)
			{
				return NormalizeAnimationCandidate(animationName.Trim());
			}
			string[] parts = animationName.Split('/');
			int validCount = 0;
			for (int j = 0; j < parts.Length; j++)
			{
				if (!string.IsNullOrWhiteSpace(parts[j]))
				{
					validCount++;
				}
			}
			if (validCount == 0)
			{
				return null;
			}
			int selected = UnityEngine.Random.Range(0, validCount);
			for (int i = 0; i < parts.Length; i++)
			{
				if (!string.IsNullOrWhiteSpace(parts[i]))
				{
					if (selected == 0)
					{
						return NormalizeAnimationCandidate(parts[i].Trim());
					}
					selected--;
				}
			}
			return null;
		}

		private static string NormalizeAnimationCandidate(string candidate)
		{
			if (string.IsNullOrWhiteSpace(candidate))
			{
				return null;
			}
			string normalized = candidate.Trim();
			int hpSeparator = normalized.IndexOf(':');
			if (hpSeparator > 0 && int.TryParse(normalized.Substring(0, hpSeparator), out var _))
			{
				normalized = normalized.Substring(hpSeparator + 1).Trim();
			}
			int effectSeparator = normalized.IndexOf('|');
			if (effectSeparator >= 0)
			{
				normalized = normalized.Substring(0, effectSeparator).Trim();
			}
			int entrySeparator = normalized.IndexOf(';');
			if (entrySeparator >= 0)
			{
				normalized = normalized.Substring(0, entrySeparator).Trim();
			}
			return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
		}
	}
}

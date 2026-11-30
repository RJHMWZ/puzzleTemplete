using BlockPuzzle.Configs;
using MechanicPuzzle.Shared;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
    public enum MechanicVisualPurpose
    {
        Board,
        Background,
        Goal,
        Fly
    }

    public struct MechanicResolvedVisual
    {
        public Sprite sprite;
        public Sprite backgroundSprite;
        public Sprite contentSprite;
        public GameObject spinePrefab;
        public bool preserveSpineAspect;
        public Vector2 spineScale;
        public Vector2 spineOffset;
        public string anchorBoneName;
        public string idleAnimation;
        public string idleLayerAnimations;
        public string stateChangeAnimation;
        public string blockedHitAnimation;
        public string clickAnimation;
        public string clickOverlayEffectAnimation;
        public string previewTipAnimation;
        public string flyAnimation;
        public GameObject collectionEffectSpinePrefab;
        public string collectionShowAnimation;
        public string collectionFlyAnimation;
        public string collectionGetAnimation;
        public string landAnimation;
        public string flyStartBoneName;
        public string fallStartAnimation;
        public string fallLoopAnimation;
        public string fallLandAnimation;
        public string relocateAnimation;
        public string relocateSwitchEvent;
        public string dieAnimation;
        public string dieNoDestroyAnimation;
        public GameObject stateChangeParticlePrefab;
        public GameObject dieParticlePrefab;
        public GameObject itemDieParticlePrefab;
        public GameObject collectionGetParticlePrefab;
        public GameObject deathEventParticlePrefab;
        public string deathParticleEventName;
        public string particleAnchorBoneName;
        public float particleDuration;
        public Vector2 particleOffset;
        public float particleScale;
        public bool stateChangeAsOverlayEffect;
        public bool loopIdle;
        public string blockTypeId;
        public int width;
        public int height;
        public bool isOverlay;
        public bool isMultiCell;
    }

    public static class MechanicVisualResolver
    {
        // Legacy client Normal variants and MechanicVisualRegistry use the same
        // order as the ChallengeLevel editor: yellow, green, purple, skyblue,
        // blue, orange, red. Registry IDs such as 1_1 are visual IDs, while
        // the editable BlockTypeCollection stores the colour palette names.
        private static readonly string[][] NormalPaletteTypeIds =
        {
            new[] { "Yellow", "yellow", "huang" },
            new[] { "Green", "green", "lv" },
            new[] { "Purple", "Purpel", "purple", "purpel", "zi", "pur" },
            new[] { "Skyblue", "skyblue", "Cyan", "cyan", "qing" },
            new[] { "Blue", "blue", "lan" },
            new[] { "Orange", "orange", "cheng" },
            new[] { "Red", "red", "hong" }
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
                return default;
            }

            int visualVariant = block.visualVariant > 0 ? block.visualVariant : block.variant;
            if (!TryGetBinding(registry, block.type, visualVariant, out var binding))
            {
                return default;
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

            return new MechanicResolvedVisual
            {
                sprite = sprite,
                backgroundSprite = binding.backgroundSprite,
                contentSprite = hpState?.contentSprite ?? binding.contentSprite,
                spinePrefab = hpState?.spinePrefab != null ? hpState.spinePrefab : binding.spinePrefab,
                preserveSpineAspect = hpState != null && hpState.overridePreserveSpineAspect ? hpState.preserveSpineAspect : binding.preserveSpineAspect,
                spineScale = ResolveScale(hpState != null ? hpState.spineScale : Vector2.zero, binding.spineScale),
                spineOffset = hpState != null && hpState.spineOffset != Vector2.zero ? hpState.spineOffset : binding.spineOffset,
                anchorBoneName = FirstNonEmpty(hpState?.anchorBoneName, binding.anchorBoneName),
                idleAnimation = idleAnimation,
                idleLayerAnimations = FirstNonEmpty(hpState?.idleLayerAnimations, binding.idleLayerAnimations),
                stateChangeAnimation = FirstNonEmpty(hpState?.stateChangeAnimation, binding.stateChangeAnimation),
                blockedHitAnimation = blockedHitAnimation,
                clickAnimation = clickAnimation,
                clickOverlayEffectAnimation = FirstNonEmpty(hpState?.clickOverlayEffectAnimation, binding.clickOverlayEffectAnimation),
                previewTipAnimation = FirstNonEmpty(hpState?.previewTipAnimation, binding.previewTipAnimation),
                flyAnimation = flyAnimation,
                collectionEffectSpinePrefab = hpState?.collectionEffectSpinePrefab != null ? hpState.collectionEffectSpinePrefab : binding.collectionEffectSpinePrefab,
                collectionShowAnimation = FirstNonEmpty(hpState?.collectionShowAnimation, binding.collectionShowAnimation),
                collectionFlyAnimation = FirstNonEmpty(hpState?.collectionFlyAnimation, binding.collectionFlyAnimation),
                collectionGetAnimation = FirstNonEmpty(hpState?.collectionGetAnimation, binding.collectionGetAnimation),
                landAnimation = landAnimation,
                flyStartBoneName = FirstNonEmpty(hpState?.flyStartBoneName, binding.flyStartBoneName),
                fallStartAnimation = FirstNonEmpty(hpState?.fallStartAnimation, binding.fallStartAnimation),
                fallLoopAnimation = FirstNonEmpty(hpState?.fallLoopAnimation, binding.fallLoopAnimation),
                fallLandAnimation = FirstNonEmpty(hpState?.fallLandAnimation, binding.fallLandAnimation),
                relocateAnimation = FirstNonEmpty(hpState?.relocateAnimation, binding.relocateAnimation),
                relocateSwitchEvent = FirstNonEmpty(hpState?.relocateSwitchEvent, binding.relocateSwitchEvent),
                dieAnimation = dieAnimation,
                dieNoDestroyAnimation = FirstNonEmpty(hpState?.dieNoDestroyAnimation, binding.dieNoDestroyAnimation),
                stateChangeParticlePrefab = binding.stateChangeParticlePrefab,
                dieParticlePrefab = binding.dieParticlePrefab,
                itemDieParticlePrefab = binding.itemDieParticlePrefab,
                collectionGetParticlePrefab = binding.collectionGetParticlePrefab,
                deathEventParticlePrefab = binding.deathEventParticlePrefab,
                deathParticleEventName = binding.deathParticleEventName,
                particleAnchorBoneName = binding.particleAnchorBoneName,
                particleDuration = binding.particleDuration > 0f ? binding.particleDuration : 2f,
                particleOffset = binding.particleOffset,
                particleScale = binding.particleScale > 0f ? binding.particleScale : 1f,
                stateChangeAsOverlayEffect = binding.stateChangeAsOverlayEffect || (hpState != null && hpState.stateChangeAsOverlayEffect),
                loopIdle = hpState != null ? hpState.loopIdle : binding.loopIdle,
                blockTypeId = binding.blockTypeId,
                width = width,
                height = height,
                isOverlay = binding.isOverlay,
                isMultiCell = binding.isMultiCell
            };
        }

        public static Sprite GetSprite(MechanicVisualRegistry registry, MechanicBlock block, MechanicVisualPurpose purpose)
        {
            return Resolve(registry, block, purpose).sprite;
        }

        public static string GetBlockTypeId(MechanicVisualRegistry registry, int type, int variant)
        {
            return TryGetBinding(registry, type, variant, out var binding) ? binding.blockTypeId : null;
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
            if (request.type == MechanicBlockTypes.Pipe && request.action == MechanicAnimationAction.Die)
            {
                string pipeAnimation = ResolvePipeClearAnimation(visual.dieAnimation, request.fromDirection, request.toDirection);
                if (!string.IsNullOrEmpty(pipeAnimation))
                {
                    return pipeAnimation;
                }
            }

            return GetAnimationName(visual, request.action);
        }

        public static string GetPipeIdleAnimation(
            MechanicResolvedVisual visual,
            int variant,
            int pathIndex,
            int pathLength,
            int fromDirection,
            int toDirection)
        {
            if (variant >= 1 && variant <= 4)
            {
                return FirstNonEmpty(visual.idleAnimation, "Tap_stand");
            }

            // Corner pipe variants are configured directly in Registry.
            // Only straight pipes need topology-based idle variants.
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
                foreach (string entry in entries)
                {
                    if (string.IsNullOrWhiteSpace(entry))
                    {
                        continue;
                    }

                    string[] pair = entry.Split(':');
                    if (pair.Length != 2)
                    {
                        continue;
                    }

                    if (string.Equals(pair[0].Trim(), key, System.StringComparison.Ordinal))
                    {
                        return ChooseAnimationCandidate(pair[1].Trim());
                    }
                }

                return null;
            }

            return ChooseAnimationCandidate(configuredAnimation);
        }

        public static BlockTypeData CreateBlockTypeData(
            MechanicVisualRegistry registry,
            LevelConfig levelConfig,
            MechanicBlock block,
            string fallbackTypeId = null)
        {
            if (block == null)
            {
                return null;
            }

            var visual = Resolve(registry, block, MechanicVisualPurpose.Board);
            if (visual.sprite == null && visual.backgroundSprite == null && string.IsNullOrEmpty(visual.blockTypeId))
            {
                return null;
            }

            string typeId = !string.IsNullOrEmpty(visual.blockTypeId)
                ? visual.blockTypeId
                : (!string.IsNullOrEmpty(fallbackTypeId) ? fallbackTypeId : $"{block.type}_{block.variant}");

            BlockTypeData configured = levelConfig?.BlockTypeCollection?.GetType(typeId);
            if (block.type == MechanicBlockTypes.Normal)
            {
                // A registry binding (for example 1_1) identifies the imported
                // visual, not the editable ordinary colour. Resolve that colour from
                // the active LevelConfig/ChallengeLevel palette instead of leaving the
                // queue Shape white whenever the registry ID is not in the collection.
                configured = FindConfiguredNormalPaletteType(levelConfig, block.variant) ?? configured;
            }
            // Normal blocks are the one visual class that the special-level
            // resource-replacement script is allowed to override. The
            // registry contains the client fallback sprite, while the active
            // LevelConfig collection contains the ConfigManager replacement;
            // prefer the latter when it is present.
            Sprite resolvedSprite = block.type == MechanicBlockTypes.Normal
                && configured?.Sprite != null
                ? configured.Sprite
                : visual.sprite;

            return new BlockTypeData
            {
                TypeId = typeId,
                Color = configured?.Color ?? Color.white,
                Sprite = resolvedSprite != null ? resolvedSprite : configured?.Sprite,
                BackgroundSprite = visual.backgroundSprite != null ? visual.backgroundSprite : configured?.BackgroundSprite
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

            // ChallengeLevel uses TargetBlockTypeCollection. Keep the protocol
            // fallback local instead of loading the full ordinary collection;
            // this avoids reintroducing excluded assets if a future target
            // collection omits one of the editable palette entries.
            string fallbackTypeId = NormalPaletteTypeIds[index][0];
            Color fallbackColor = BlockPuzzle.Systems.ExternalBlockTypeResolver.GetDisplayColor(
                new BlockTypeData { TypeId = fallbackTypeId });
            return new BlockTypeData { TypeId = fallbackTypeId, Color = fallbackColor };
        }

        private static bool IsUnspecifiedColor(Color color)
        {
            return Mathf.Approximately(color.r, 1f)
                && Mathf.Approximately(color.g, 1f)
                && Mathf.Approximately(color.b, 1f)
                && Mathf.Approximately(color.a, 1f);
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
                    return binding.goalSprite
                        ?? hpState?.goalSprite
                        ?? binding.boardSprite
                        ?? hpState?.boardSprite;
                case MechanicVisualPurpose.Fly:
                    return binding.flySprite
                        ?? binding.goalSprite
                        ?? hpState?.flySprite
                        ?? hpState?.goalSprite
                        ?? binding.boardSprite
                        ?? hpState?.boardSprite;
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

            if (block.type == MechanicBlockTypes.BirdNest && block.hp <= 0)
            {
                width = 1;
                height = 1;
                return;
            }

            if (width > 1 || height > 1)
            {
                return;
            }

            var def = MechanicBlockDefs.Get(block.type, block.visualVariant > 0 ? block.visualVariant : block.variant);
            if (def != null && def.isMultiCellVisual)
            {
                width = Mathf.Max(1, def.width);
                height = Mathf.Max(1, def.height);
            }
        }

        private static void ApplyCupHolderAnimationDefaults(
            MechanicBlock block,
            int width,
            int height,
            ref string idleAnimation,
            ref string dieAnimation,
            ref string clickAnimation)
        {
            if (block == null || block.type != MechanicBlockTypes.CupHolder)
            {
                return;
            }

            int length = Mathf.Max(width, height);
            if (length >= 3)
            {
                string direction = width >= height ? "1" : "2";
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
            for (int i = 0; i < parts.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(parts[i]))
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
                if (string.IsNullOrWhiteSpace(parts[i]))
                {
                    continue;
                }

                if (selected == 0)
                {
                    return NormalizeAnimationCandidate(parts[i].Trim());
                }

                selected--;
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
            if (hpSeparator > 0 && int.TryParse(normalized.Substring(0, hpSeparator), out _))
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

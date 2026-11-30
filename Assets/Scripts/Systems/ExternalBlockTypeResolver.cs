using System;
using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Configs;

namespace BlockPuzzle.Systems
{
    public static class ExternalBlockTypeResolver
    {
        private static readonly string[] ColorTypeIds =
        {
            "Blue", "Purple", "Red", "Orange", "Cyan", "Green", "Yellow", "Pink"
        };

        private static readonly string[] ColorResourceAliases =
        {
            "lan", "zi", "hong", "cheng", "qing", "lv", "huang", "fen"
        };

        private static readonly Color[] FallbackColors =
        {
            new Color(0.20f, 0.48f, 1f), new Color(0.60f, 0.30f, 0.90f),
            new Color(0.95f, 0.22f, 0.22f), new Color(1f, 0.52f, 0.12f),
            new Color(0.10f, 0.82f, 0.88f), new Color(0.20f, 0.78f, 0.30f),
            new Color(1f, 0.82f, 0.12f), new Color(1f, 0.42f, 0.70f)
        };

        public static string GetColorTypeId(int colorIndex)
        {
            return colorIndex >= 0 && colorIndex < ColorTypeIds.Length
                ? ColorTypeIds[colorIndex]
                : null;
        }

        public static Color GetDisplayColor(BlockTypeData type)
        {
            if (type == null) return Color.white;

            // The collection is the source of truth for the colour edited in the
            // LevelConfig/ChallengeLevel inspector.  Do not replace an authored colour
            // with the built-in fallback just because the type uses a well-known ID:
            // LineClearPreviewFeedbackPlayer (and other feedback) must see the same
            // colour that the editor shows.
            if (!IsUnspecifiedColor(type.Color))
                return type.Color;

            // The special-level registry calls the fourth client normal
            // palette entry Skyblue, while the shared modern collection often
            // names the same visual Cyan. Treat both names as the same fallback
            // so an unconfigured 1_4 block never becomes white in feedback.
            if (string.Equals(type.TypeId, "Skyblue", StringComparison.OrdinalIgnoreCase))
                return GetFallbackColor(4);

            // Runtime block sprites are rendered with a white vertex tint, so a type
            // which has no authored colour still needs a semantic fallback for feedback
            // systems such as clear previews.
            for (int i = 0; i < ColorTypeIds.Length; i++)
            {
                if (string.Equals(type.TypeId, ColorTypeIds[i], StringComparison.OrdinalIgnoreCase))
                    return GetFallbackColor(i);
            }

            return type.Color;
        }

        public static BlockTypeData Resolve(
            BlockTypeCollection collection,
            ExternalBlock block,
            BlockTypeData fallback,
            Dictionary<string, BlockTypeData> dynamicMappings = null,
            HashSet<string> usedTypeIds = null)
        {
            if (collection == null || block == null) return fallback;

            string mappingKey = !string.IsNullOrEmpty(block.resourceId)
                ? block.resourceId
                : (block.colorIndex >= ColorTypeIds.Length ? "colorIndex:" + block.colorIndex : null);

            BlockTypeData result = FindIgnoreCase(collection, block.resourceId);
            if (result != null)
            {
                MarkUsed(result, usedTypeIds);
                return result;
            }

            if (!string.IsNullOrEmpty(mappingKey) && dynamicMappings != null &&
                dynamicMappings.TryGetValue(mappingKey, out result))
            {
                MarkUsed(result, usedTypeIds);
                return result;
            }

            if (!string.IsNullOrEmpty(block.resourceId) && block.resourceId.StartsWith("normal_", StringComparison.OrdinalIgnoreCase))
            {
                string suffix = block.resourceId.Substring(7);
                int baseColorIndex = GetBaseColorIndex(suffix);
                if (baseColorIndex >= 0)
                {
                    result = FindIgnoreCase(collection, GetColorTypeId(baseColorIndex));
                    if (result != null)
                    {
                        MarkUsed(result, usedTypeIds);
                        return result;
                    }
                }

                int resourceIndex;
                if (int.TryParse(suffix, out resourceIndex))
                {
                    result = FindIgnoreCase(collection, GetColorTypeId(resourceIndex));
                    if (result != null)
                    {
                        MarkUsed(result, usedTypeIds);
                        return result;
                    }
                }

                for (int i = 0; i < ColorResourceAliases.Length; i++)
                {
                    if (!string.Equals(suffix, ColorResourceAliases[i], StringComparison.OrdinalIgnoreCase)) continue;
                    result = FindIgnoreCase(collection, GetColorTypeId(i));
                    if (result != null)
                    {
                        MarkUsed(result, usedTypeIds);
                        return result;
                    }
                    break;
                }

                result = TryResolveBuiltInResource(collection, block.resourceId, suffix);
                if (result != null)
                {
                    if (dynamicMappings != null) dynamicMappings[block.resourceId] = result;
                    MarkUsed(result, usedTypeIds);
                    return result;
                }
            }

            result = FindIgnoreCase(collection, GetColorTypeId(block.colorIndex));
            if (result != null && (string.IsNullOrEmpty(block.resourceId) || usedTypeIds == null || !usedTypeIds.Contains(result.TypeId)))
            {
                MarkUsed(result, usedTypeIds);
                if (!string.IsNullOrEmpty(block.resourceId) && dynamicMappings != null)
                    dynamicMappings[block.resourceId] = result;
                return result;
            }

            if (!string.IsNullOrEmpty(block.resourceId) && dynamicMappings != null)
            {
                result = FindFirstUnusedColor(collection, usedTypeIds);
                if (result != null)
                {
                    dynamicMappings[block.resourceId] = result;
                    MarkUsed(result, usedTypeIds);
                    Debug.Log($"[ExternalPreview] Unknown resource '{block.resourceId}' mapped to unused BlockType '{result.TypeId}'.");
                    return result;
                }

            }

            if (!string.IsNullOrEmpty(mappingKey) && dynamicMappings != null)
            {
                result = CreateDynamicType(collection, mappingKey);
                dynamicMappings[mappingKey] = result;
                MarkUsed(result, usedTypeIds);
                Debug.LogWarning($"[ExternalPreview] More than {ColorTypeIds.Length} visual resources were supplied. " +
                                 $"'{mappingKey}' uses generated runtime type '{result.TypeId}'.");
                return result;
            }

            return result ?? fallback;
        }

        /// <summary>
        /// Resolve an externally-authored special block without applying the legacy
        /// color/unused-type fallbacks used by Normal blocks. A special block must
        /// identify an existing runtime type explicitly; otherwise the caller can
        /// fail closed instead of silently turning it into a Normal block.
        /// </summary>
        public static BlockTypeData ResolveExact(
            BlockTypeCollection collection,
            ExternalBlock block,
            HashSet<string> usedTypeIds = null)
        {
            if (collection == null || block == null || string.IsNullOrWhiteSpace(block.resourceId))
                return null;

            var result = FindIgnoreCase(collection, block.resourceId);
            if (result == null) return null;

            MarkUsed(result, usedTypeIds);
            return result;
        }

        private static BlockTypeData CreateDynamicType(BlockTypeCollection collection, string mappingKey)
        {
            uint hash = StableHash(mappingKey);
            string typeId = "External_" + hash.ToString("X8");
            var existing = FindIgnoreCase(collection, typeId);
            if (existing != null) return existing;

            float hue = (hash % 360u) / 360f;
            float saturation = 0.55f + ((hash >> 9) % 31u) / 100f;
            float value = 0.78f + ((hash >> 17) % 23u) / 100f;
            var type = new BlockTypeData
            {
                TypeId = typeId,
                Color = Color.HSVToRGB(hue, Mathf.Clamp01(saturation), Mathf.Clamp01(value))
            };
            collection.BlockTypes.Add(type);
            collection.ClearCache();
            return type;
        }

        private static uint StableHash(string value)
        {
            unchecked
            {
                uint hash = 2166136261u;
                for (int i = 0; i < value.Length; i++)
                {
                    char c = value[i];
                    if (c >= 'A' && c <= 'Z') c = (char)(c + ('a' - 'A'));
                    hash ^= c;
                    hash *= 16777619u;
                }
                return hash;
            }
        }

        private static BlockTypeData FindFirstUnusedColor(BlockTypeCollection collection, HashSet<string> usedTypeIds)
        {
            for (int i = 0; i < ColorTypeIds.Length; i++)
            {
                var candidate = FindIgnoreCase(collection, ColorTypeIds[i]);
                if (candidate != null && (usedTypeIds == null || !usedTypeIds.Contains(candidate.TypeId)))
                    return candidate;
            }
            return null;
        }

        private static void MarkUsed(BlockTypeData type, HashSet<string> usedTypeIds)
        {
            if (type != null && usedTypeIds != null && !string.IsNullOrEmpty(type.TypeId))
                usedTypeIds.Add(type.TypeId);
        }

        public static BlockTypeCollection CloneAndCompleteCollection(BlockTypeCollection source, Manager.ConfigManager manager)
        {
            if (source == null) return null;

            var originalTypes = source.BlockTypes;
#if UNITY_LUNA
            // Luna's JavaScript runtime does not implement Object.Instantiate for ScriptableObject.
            // A playable has a single startup lifecycle, so replacing the runtime list in place is safe.
            var clone = source;
#else
            var clone = UnityEngine.Object.Instantiate(source);
#endif
            clone.BlockTypes = new List<BlockTypeData>();
            if (originalTypes != null)
            {
                foreach (var item in originalTypes)
                {
                    if (item == null) continue;
                    clone.BlockTypes.Add(new BlockTypeData
                    {
                        TypeId = item.TypeId,
                        Color = item.Color,
                        Sprite = item.Sprite,
                        BackgroundSprite = item.BackgroundSprite
                    });
                }
            }

            for (int i = 0; i < ColorTypeIds.Length; i++)
            {
                var type = FindIgnoreCase(clone, ColorTypeIds[i]);
                if (type == null)
                {
                    type = new BlockTypeData { TypeId = ColorTypeIds[i], Color = GetFallbackColor(i) };
                    clone.BlockTypes.Add(type);
                }

                Texture2D texture = GetConfiguredTexture(manager, i);
                if (texture != null)
                {
                    type.Sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
                    // The manager supplies the runtime sprite, but must not erase a
                    // custom colour authored on the selected BlockTypeCollection.  Only
                    // synthesize a fallback when the source entry was left at its
                    // default white value.
                    if (IsUnspecifiedColor(type.Color))
                        type.Color = GetFallbackColor(i);
                }
            }

            // TargetBlock_* is shipped as a separate collection because it is only
            // needed by target/collection levels. Merge those stable runtime types
            // into the cloned external collection so a normal baseline level can
            // consume TargetBlock entries from ExternalPreview JSON as well.
            MergeSupplementalCollection(clone, "Config/Block/TargetBlockTypeCollection");

            clone.ClearCache();
            return clone;
        }

        private static void MergeSupplementalCollection(BlockTypeCollection target, string resourcesPath)
        {
            if (target == null || string.IsNullOrEmpty(resourcesPath)) return;

            var supplemental = Resources.Load<BlockTypeCollection>(resourcesPath);
            if (supplemental == null || supplemental.BlockTypes == null) return;

            foreach (var item in supplemental.BlockTypes)
            {
                if (item == null || string.IsNullOrEmpty(item.TypeId) || FindIgnoreCase(target, item.TypeId) != null)
                    continue;

                target.BlockTypes.Add(new BlockTypeData
                {
                    TypeId = item.TypeId,
                    Color = item.Color,
                    Sprite = item.Sprite,
                    BackgroundSprite = item.BackgroundSprite
                });
            }
        }

        private static BlockTypeData FindIgnoreCase(BlockTypeCollection collection, string typeId)
        {
            if (collection == null || collection.BlockTypes == null || string.IsNullOrEmpty(typeId)) return null;
            foreach (var item in collection.BlockTypes)
            {
                if (item != null && string.Equals(item.TypeId, typeId, StringComparison.OrdinalIgnoreCase))
                    return item;
            }
            return null;
        }

        private static Texture2D GetConfiguredTexture(Manager.ConfigManager manager, int colorIndex)
        {
            if (manager == null) return null;
            switch (colorIndex)
            {
                case 0: return manager.BlueBlockPic;
                case 1: return manager.PurpleBlockPic;
                case 2: return manager.RedBlockPic;
                case 3: return manager.OrangeBlockPic;
                case 4: return manager.CyanBlockPic;
                case 5: return manager.GreenBlockPic;
                case 6: return manager.YellowBlockPic;
                case 7: return manager.PinkBlockPic;
                default: return null;
            }
        }

        private static Color GetFallbackColor(int index)
        {
            if (index >= 0 && index < FallbackColors.Length) return FallbackColors[index];
            return Color.HSVToRGB(Mathf.Repeat(index * 0.61803398875f, 1f), 0.62f, 0.95f);
        }

        private static bool IsUnspecifiedColor(Color color)
        {
            return Mathf.Approximately(color.r, 1f)
                && Mathf.Approximately(color.g, 1f)
                && Mathf.Approximately(color.b, 1f)
                && Mathf.Approximately(color.a, 1f);
        }

        private static BlockTypeData TryResolveBuiltInResource(
            BlockTypeCollection collection,
            string resourceId,
            string imageName)
        {
            if (collection == null || string.IsNullOrEmpty(resourceId) || string.IsNullOrEmpty(imageName)) return null;
            int extensionIndex = imageName.LastIndexOf('.');
            if (extensionIndex > 0) imageName = imageName.Substring(0, extensionIndex);
            var existing = FindIgnoreCase(collection, resourceId);
            if (existing != null) return existing;

            Sprite sprite = Resources.Load<Sprite>("Art/Blocks/" + imageName);
            if (sprite == null)
            {
                Debug.LogWarning($"[ExternalPreview] Built-in block image not found: Resources/Art/Blocks/{imageName}");
                return null;
            }

            int colorIndex = GetBaseColorIndex(imageName);
            var type = new BlockTypeData
            {
                TypeId = resourceId,
                Sprite = sprite,
                Color = colorIndex >= 0 ? GetFallbackColor(colorIndex) : Color.white
            };
            collection.BlockTypes.Add(type);
            collection.ClearCache();
            return type;
        }

        private static int GetBaseColorIndex(string imageName)
        {
            if (string.IsNullOrEmpty(imageName)) return -1;
            if (EqualsIgnoreCase(imageName, "blue") || EqualsIgnoreCase(imageName, "lan")) return 0;
            if (EqualsIgnoreCase(imageName, "pur") || EqualsIgnoreCase(imageName, "purple") || EqualsIgnoreCase(imageName, "zi")) return 1;
            if (EqualsIgnoreCase(imageName, "red") || EqualsIgnoreCase(imageName, "hong")) return 2;
            if (EqualsIgnoreCase(imageName, "orange") || EqualsIgnoreCase(imageName, "cheng")) return 3;
            if (EqualsIgnoreCase(imageName, "cyan") || EqualsIgnoreCase(imageName, "qing")) return 4;
            if (EqualsIgnoreCase(imageName, "green") || EqualsIgnoreCase(imageName, "lv")) return 5;
            if (EqualsIgnoreCase(imageName, "yellow") || EqualsIgnoreCase(imageName, "huang")) return 6;
            if (EqualsIgnoreCase(imageName, "pink") || EqualsIgnoreCase(imageName, "fen")) return 7;
            return -1;
        }

        private static bool EqualsIgnoreCase(string left, string right)
        {
            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }
    }
}

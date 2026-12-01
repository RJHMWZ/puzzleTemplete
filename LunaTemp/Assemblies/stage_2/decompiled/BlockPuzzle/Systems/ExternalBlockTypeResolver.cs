using System;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using Manager;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public static class ExternalBlockTypeResolver
	{
		private static readonly string[] ColorTypeIds = new string[8] { "Blue", "Purple", "Red", "Orange", "Cyan", "Green", "Yellow", "Pink" };

		private static readonly string[] ColorResourceAliases = new string[8] { "lan", "zi", "hong", "cheng", "qing", "lv", "huang", "fen" };

		private static readonly Color[] FallbackColors = new Color[8]
		{
			new Color(0.2f, 0.48f, 1f),
			new Color(0.6f, 0.3f, 0.9f),
			new Color(0.95f, 0.22f, 0.22f),
			new Color(1f, 0.52f, 0.12f),
			new Color(0.1f, 0.82f, 0.88f),
			new Color(0.2f, 0.78f, 0.3f),
			new Color(1f, 0.82f, 0.12f),
			new Color(1f, 0.42f, 0.7f)
		};

		public static string GetColorTypeId(int colorIndex)
		{
			return (colorIndex >= 0 && colorIndex < ColorTypeIds.Length) ? ColorTypeIds[colorIndex] : null;
		}

		public static Color GetDisplayColor(BlockTypeData type)
		{
			if (type == null)
			{
				return Color.white;
			}
			if (!IsUnspecifiedColor(type.Color))
			{
				return type.Color;
			}
			if (string.Equals(type.TypeId, "Skyblue", StringComparison.OrdinalIgnoreCase))
			{
				return GetFallbackColor(4);
			}
			for (int i = 0; i < ColorTypeIds.Length; i++)
			{
				if (string.Equals(type.TypeId, ColorTypeIds[i], StringComparison.OrdinalIgnoreCase))
				{
					return GetFallbackColor(i);
				}
			}
			return type.Color;
		}

		public static BlockTypeData Resolve(BlockTypeCollection collection, ExternalBlock block, BlockTypeData fallback, Dictionary<string, BlockTypeData> dynamicMappings = null, HashSet<string> usedTypeIds = null)
		{
			if (collection == null || block == null)
			{
				return fallback;
			}
			string mappingKey = ((!string.IsNullOrEmpty(block.resourceId)) ? block.resourceId : ((block.colorIndex >= ColorTypeIds.Length) ? ("colorIndex:" + block.colorIndex) : null));
			BlockTypeData result = FindIgnoreCase(collection, block.resourceId);
			if (result != null)
			{
				MarkUsed(result, usedTypeIds);
				return result;
			}
			if (!string.IsNullOrEmpty(mappingKey) && dynamicMappings != null && dynamicMappings.TryGetValue(mappingKey, out result))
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
				if (int.TryParse(suffix, out var resourceIndex))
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
					if (string.Equals(suffix, ColorResourceAliases[i], StringComparison.OrdinalIgnoreCase))
					{
						result = FindIgnoreCase(collection, GetColorTypeId(i));
						if (result != null)
						{
							MarkUsed(result, usedTypeIds);
							return result;
						}
						break;
					}
				}
				result = TryResolveBuiltInResource(collection, block.resourceId, suffix);
				if (result != null)
				{
					if (dynamicMappings != null)
					{
						dynamicMappings[block.resourceId] = result;
					}
					MarkUsed(result, usedTypeIds);
					return result;
				}
			}
			result = FindIgnoreCase(collection, GetColorTypeId(block.colorIndex));
			if (result != null && (string.IsNullOrEmpty(block.resourceId) || usedTypeIds == null || !usedTypeIds.Contains(result.TypeId)))
			{
				MarkUsed(result, usedTypeIds);
				if (!string.IsNullOrEmpty(block.resourceId) && dynamicMappings != null)
				{
					dynamicMappings[block.resourceId] = result;
				}
				return result;
			}
			if (!string.IsNullOrEmpty(block.resourceId) && dynamicMappings != null)
			{
				result = FindFirstUnusedColor(collection, usedTypeIds);
				if (result != null)
				{
					dynamicMappings[block.resourceId] = result;
					MarkUsed(result, usedTypeIds);
					Debug.Log("[ExternalPreview] Unknown resource '" + block.resourceId + "' mapped to unused BlockType '" + result.TypeId + "'.");
					return result;
				}
			}
			if (!string.IsNullOrEmpty(mappingKey) && dynamicMappings != null)
			{
				result = (dynamicMappings[mappingKey] = CreateDynamicType(collection, mappingKey));
				MarkUsed(result, usedTypeIds);
				Debug.LogWarning($"[ExternalPreview] More than {ColorTypeIds.Length} visual resources were supplied. " + "'" + mappingKey + "' uses generated runtime type '" + result.TypeId + "'.");
				return result;
			}
			return result ?? fallback;
		}

		public static BlockTypeData ResolveExact(BlockTypeCollection collection, ExternalBlock block, HashSet<string> usedTypeIds = null)
		{
			if (collection == null || block == null || string.IsNullOrWhiteSpace(block.resourceId))
			{
				return null;
			}
			BlockTypeData result = FindIgnoreCase(collection, block.resourceId);
			if (result == null)
			{
				return null;
			}
			MarkUsed(result, usedTypeIds);
			return result;
		}

		private static BlockTypeData CreateDynamicType(BlockTypeCollection collection, string mappingKey)
		{
			uint hash = StableHash(mappingKey);
			string typeId = "External_" + hash.ToString("X8");
			BlockTypeData existing = FindIgnoreCase(collection, typeId);
			if (existing != null)
			{
				return existing;
			}
			float hue = (float)(hash % 360u) / 360f;
			float saturation = 0.55f + (float)((hash >> 9) % 31u) / 100f;
			float value = 0.78f + (float)((hash >> 17) % 23u) / 100f;
			BlockTypeData type = new BlockTypeData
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
			uint hash = 2166136261u;
			for (int i = 0; i < value.Length; i++)
			{
				char c = value[i];
				if (c >= 'A' && c <= 'Z')
				{
					c = (char)(c + 32);
				}
				hash ^= c;
				hash *= 16777619;
			}
			return hash;
		}

		private static BlockTypeData FindFirstUnusedColor(BlockTypeCollection collection, HashSet<string> usedTypeIds)
		{
			for (int i = 0; i < ColorTypeIds.Length; i++)
			{
				BlockTypeData candidate = FindIgnoreCase(collection, ColorTypeIds[i]);
				if (candidate != null && (usedTypeIds == null || !usedTypeIds.Contains(candidate.TypeId)))
				{
					return candidate;
				}
			}
			return null;
		}

		private static void MarkUsed(BlockTypeData type, HashSet<string> usedTypeIds)
		{
			if (type != null && usedTypeIds != null && !string.IsNullOrEmpty(type.TypeId))
			{
				usedTypeIds.Add(type.TypeId);
			}
		}

		public static BlockTypeCollection CloneAndCompleteCollection(BlockTypeCollection source, ConfigManager manager)
		{
			if (source == null)
			{
				return null;
			}
			List<BlockTypeData> originalTypes = source.BlockTypes;
			source.BlockTypes = new List<BlockTypeData>();
			if (originalTypes != null)
			{
				foreach (BlockTypeData item in originalTypes)
				{
					if (item != null)
					{
						source.BlockTypes.Add(new BlockTypeData
						{
							TypeId = item.TypeId,
							Color = item.Color,
							Sprite = item.Sprite,
							BackgroundSprite = item.BackgroundSprite
						});
					}
				}
			}
			for (int i = 0; i < ColorTypeIds.Length; i++)
			{
				BlockTypeData type = FindIgnoreCase(source, ColorTypeIds[i]);
				if (type == null)
				{
					type = new BlockTypeData
					{
						TypeId = ColorTypeIds[i],
						Color = GetFallbackColor(i)
					};
					source.BlockTypes.Add(type);
				}
				Texture2D texture = GetConfiguredTexture(manager, i);
				if (texture != null)
				{
					type.Sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
					if (IsUnspecifiedColor(type.Color))
					{
						type.Color = GetFallbackColor(i);
					}
				}
			}
			MergeSupplementalCollection(source, "Config/Block/TargetBlockTypeCollection");
			source.ClearCache();
			return source;
		}

		private static void MergeSupplementalCollection(BlockTypeCollection target, string resourcesPath)
		{
			if (target == null || string.IsNullOrEmpty(resourcesPath))
			{
				return;
			}
			BlockTypeCollection supplemental = Resources.Load<BlockTypeCollection>(resourcesPath);
			if (supplemental == null || supplemental.BlockTypes == null)
			{
				return;
			}
			foreach (BlockTypeData item in supplemental.BlockTypes)
			{
				if (item != null && !string.IsNullOrEmpty(item.TypeId) && FindIgnoreCase(target, item.TypeId) == null)
				{
					target.BlockTypes.Add(new BlockTypeData
					{
						TypeId = item.TypeId,
						Color = item.Color,
						Sprite = item.Sprite,
						BackgroundSprite = item.BackgroundSprite
					});
				}
			}
		}

		private static BlockTypeData FindIgnoreCase(BlockTypeCollection collection, string typeId)
		{
			if (collection == null || collection.BlockTypes == null || string.IsNullOrEmpty(typeId))
			{
				return null;
			}
			foreach (BlockTypeData item in collection.BlockTypes)
			{
				if (item != null && string.Equals(item.TypeId, typeId, StringComparison.OrdinalIgnoreCase))
				{
					return item;
				}
			}
			return null;
		}

		private static Texture2D GetConfiguredTexture(ConfigManager manager, int colorIndex)
		{
			if (manager == null)
			{
				return null;
			}
			switch (colorIndex)
			{
			case 0:
				return manager.BlueBlockPic;
			case 1:
				return manager.PurpleBlockPic;
			case 2:
				return manager.RedBlockPic;
			case 3:
				return manager.OrangeBlockPic;
			case 4:
				return manager.CyanBlockPic;
			case 5:
				return manager.GreenBlockPic;
			case 6:
				return manager.YellowBlockPic;
			case 7:
				return manager.PinkBlockPic;
			default:
				return null;
			}
		}

		private static Color GetFallbackColor(int index)
		{
			if (index >= 0 && index < FallbackColors.Length)
			{
				return FallbackColors[index];
			}
			return Color.HSVToRGB(Mathf.Repeat((float)index * 0.618034f, 1f), 0.62f, 0.95f);
		}

		private static bool IsUnspecifiedColor(Color color)
		{
			return Mathf.Approximately(color.r, 1f) && Mathf.Approximately(color.g, 1f) && Mathf.Approximately(color.b, 1f) && Mathf.Approximately(color.a, 1f);
		}

		private static BlockTypeData TryResolveBuiltInResource(BlockTypeCollection collection, string resourceId, string imageName)
		{
			if (collection == null || string.IsNullOrEmpty(resourceId) || string.IsNullOrEmpty(imageName))
			{
				return null;
			}
			int extensionIndex = imageName.LastIndexOf('.');
			if (extensionIndex > 0)
			{
				imageName = imageName.Substring(0, extensionIndex);
			}
			BlockTypeData existing = FindIgnoreCase(collection, resourceId);
			if (existing != null)
			{
				return existing;
			}
			Sprite sprite = Resources.Load<Sprite>("Art/Blocks/" + imageName);
			if (sprite == null)
			{
				Debug.LogWarning("[ExternalPreview] Built-in block image not found: Resources/Art/Blocks/" + imageName);
				return null;
			}
			int colorIndex = GetBaseColorIndex(imageName);
			BlockTypeData type = new BlockTypeData
			{
				TypeId = resourceId,
				Sprite = sprite,
				Color = ((colorIndex >= 0) ? GetFallbackColor(colorIndex) : Color.white)
			};
			collection.BlockTypes.Add(type);
			collection.ClearCache();
			return type;
		}

		private static int GetBaseColorIndex(string imageName)
		{
			if (string.IsNullOrEmpty(imageName))
			{
				return -1;
			}
			if (EqualsIgnoreCase(imageName, "blue") || EqualsIgnoreCase(imageName, "lan"))
			{
				return 0;
			}
			if (EqualsIgnoreCase(imageName, "pur") || EqualsIgnoreCase(imageName, "purple") || EqualsIgnoreCase(imageName, "zi"))
			{
				return 1;
			}
			if (EqualsIgnoreCase(imageName, "red") || EqualsIgnoreCase(imageName, "hong"))
			{
				return 2;
			}
			if (EqualsIgnoreCase(imageName, "orange") || EqualsIgnoreCase(imageName, "cheng"))
			{
				return 3;
			}
			if (EqualsIgnoreCase(imageName, "cyan") || EqualsIgnoreCase(imageName, "qing"))
			{
				return 4;
			}
			if (EqualsIgnoreCase(imageName, "green") || EqualsIgnoreCase(imageName, "lv"))
			{
				return 5;
			}
			if (EqualsIgnoreCase(imageName, "yellow") || EqualsIgnoreCase(imageName, "huang"))
			{
				return 6;
			}
			if (EqualsIgnoreCase(imageName, "pink") || EqualsIgnoreCase(imageName, "fen"))
			{
				return 7;
			}
			return -1;
		}

		private static bool EqualsIgnoreCase(string left, string right)
		{
			return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
		}
	}
}

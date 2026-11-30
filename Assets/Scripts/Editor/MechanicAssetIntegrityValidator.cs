using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using MechanicPuzzle.Preview;

namespace BlockPuzzle.Editor
{
    public sealed class MechanicAssetValidationReport
    {
        public readonly List<string> errors = new List<string>();
        public readonly List<string> warnings = new List<string>();
        public bool IsValid => errors.Count == 0;

        public override string ToString()
        {
            var lines = new List<string>();
            lines.Add("Special mechanic asset validation: " + (IsValid ? "PASS" : "FAIL"));
            lines.Add("errors=" + errors.Count + ", warnings=" + warnings.Count);
            lines.AddRange(errors);
            lines.AddRange(warnings);
            return string.Join("\n", lines.ToArray());
        }
    }

    /// <summary>
    /// 资源迁移验收工具：检查 .meta/GUID、VisualRegistry 序列化引用、预制体依赖闭包
    /// 和缺失脚本。它只报告引用问题，不会自动重建或改写 GUID。
    /// </summary>
    public static class MechanicAssetIntegrityValidator
    {
        private static readonly Regex GuidPattern = new Regex(@"^guid:\s*([0-9a-fA-F]{32})\s*$", RegexOptions.Compiled);
        private static readonly string[] RootDirectories =
        {
            "Assets/Resources/Image",
            "Assets/Resources/Journey/block",
            "Assets/Resources/Journey/target",
            "Assets/Resources_Ivy",
            "Assets/Particles/ivy",
            // The migrated client block dependency tree is flattened into
            // Assets/Effect (the per-mechanic folders are preserved there).
            // Keep the validator aligned with the actual target layout so
            // validation checks the imported .meta/GUID closure instead of
            // reporting a non-existent Assets/Effect/block root.
            "Assets/Effect",
            "Assets/Effect prefabs"
        };

        [MenuItem("Tools/Puzzle/Validate Mechanic Assets")]
        public static void ValidateMenu()
        {
            MechanicAssetValidationReport report = Validate();
            if (report.IsValid)
            {
                Debug.Log(report.ToString());
            }
            else
            {
                Debug.LogError(report.ToString());
            }
        }

        public static MechanicAssetValidationReport Validate()
        {
            var report = new MechanicAssetValidationReport();
            var guidOwners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (string root in RootDirectories)
            {
                ValidateDirectory(root, report, guidOwners);
            }

            MechanicVisualRegistry registry = Resources.Load<MechanicVisualRegistry>("Config/Mechanic/MechanicVisualRegistry");
            if (registry == null)
            {
                report.errors.Add("缺少 Resources/Config/Mechanic/MechanicVisualRegistry.asset。");
                return report;
            }

            string registryPath = AssetDatabase.GetAssetPath(registry);
            ValidateSerializedReferences(registry, registryPath, report, guidOwners);
            ValidateRegistryBindings(registry, report, guidOwners);
            ValidateKnownUnresolvedReferences(report);
            return report;
        }

        private static void ValidateDirectory(string assetRoot, MechanicAssetValidationReport report, Dictionary<string, string> guidOwners)
        {
            string absolute = ToAbsolutePath(assetRoot);
            if (!Directory.Exists(absolute))
            {
                report.errors.Add("资源目录不存在：" + assetRoot);
                return;
            }

            foreach (string file in Directory.GetFiles(absolute, "*", SearchOption.AllDirectories))
            {
                if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string relative = ToAssetPath(file);
                if (relative.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string metaPath = file + ".meta";
                if (!File.Exists(metaPath))
                {
                    report.errors.Add("缺少 meta：" + relative);
                    continue;
                }

                string guid = ReadGuid(metaPath);
                if (string.IsNullOrEmpty(guid))
                {
                    report.errors.Add("meta 缺少有效 GUID：" + ToAssetPath(metaPath));
                }
                else if (guidOwners.TryGetValue(guid, out string owner) && !string.Equals(owner, relative, StringComparison.OrdinalIgnoreCase))
                {
                    report.errors.Add("重复 GUID：" + guid + "\n  " + owner + "\n  " + relative);
                }
                else
                {
                    guidOwners[guid] = relative;
                }
            }
        }

        private static void ValidateSerializedReferences(UnityEngine.Object asset, string assetPath, MechanicAssetValidationReport report, Dictionary<string, string> guidOwners)
        {
            if (asset == null)
            {
                return;
            }

            SerializedObject serialized = new SerializedObject(asset);
            SerializedProperty iterator = serialized.GetIterator();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (!iterator.propertyType.ToString().Equals("ObjectReference", StringComparison.Ordinal))
                {
                    continue;
                }

                if (iterator.objectReferenceValue == null && iterator.objectReferenceInstanceIDValue != 0)
                {
                    report.errors.Add("序列化引用丢失：" + assetPath + " :: " + iterator.propertyPath);
                    continue;
                }

                if (iterator.objectReferenceValue != null)
                {
                    string referencedPath = AssetDatabase.GetAssetPath(iterator.objectReferenceValue);
                    if (string.IsNullOrEmpty(referencedPath))
                    {
                        report.warnings.Add("引用不是项目资产（可能是内置对象）：" + assetPath + " :: " + iterator.propertyPath);
                    }
                    else
                    {
                        ValidateAssetGuid(referencedPath, report, guidOwners);
                    }
                }
            }
        }

        private static void ValidateRegistryBindings(MechanicVisualRegistry registry, MechanicAssetValidationReport report, Dictionary<string, string> guidOwners)
        {
            int bindingCount = registry.bindings == null ? 0 : registry.bindings.Count;
            if (bindingCount == 0)
            {
                report.errors.Add("VisualRegistry 没有任何 binding。");
                return;
            }

            foreach (MechanicVisualBinding binding in registry.bindings)
            {
                if (binding == null)
                {
                    report.errors.Add("VisualRegistry 存在空 binding。");
                    continue;
                }

                ValidateRegistryObject(binding.boardSprite, "boardSprite", binding, report, guidOwners);
                ValidateRegistryObject(binding.backgroundSprite, "backgroundSprite", binding, report, guidOwners);
                ValidateRegistryObject(binding.contentSprite, "contentSprite", binding, report, guidOwners);
                ValidateRegistryObject(binding.goalSprite, "goalSprite", binding, report, guidOwners);
                ValidateRegistryObject(binding.flySprite, "flySprite", binding, report, guidOwners);
                ValidateRegistryPrefab(binding.spinePrefab, "spinePrefab", binding, report, guidOwners);
                ValidateRegistryPrefab(binding.collectionEffectSpinePrefab, "collectionEffectSpinePrefab", binding, report, guidOwners);
                ValidateRegistryPrefab(binding.stateChangeParticlePrefab, "stateChangeParticlePrefab", binding, report, guidOwners);
                ValidateRegistryPrefab(binding.dieParticlePrefab, "dieParticlePrefab", binding, report, guidOwners);
                ValidateRegistryPrefab(binding.itemDieParticlePrefab, "itemDieParticlePrefab", binding, report, guidOwners);
                ValidateRegistryPrefab(binding.collectionGetParticlePrefab, "collectionGetParticlePrefab", binding, report, guidOwners);
                ValidateRegistryPrefab(binding.deathEventParticlePrefab, "deathEventParticlePrefab", binding, report, guidOwners);

                if (binding.hpStates == null)
                {
                    continue;
                }

                for (int i = 0; i < binding.hpStates.Count; i++)
                {
                    MechanicHpVisualState state = binding.hpStates[i];
                    if (state == null)
                    {
                        report.errors.Add("VisualRegistry 存在空 hpState：type=" + binding.type + ", variant=" + binding.variant + ", index=" + i);
                        continue;
                    }

                    string prefix = "hpStates[" + i + "].";
                    ValidateRegistryObject(state.boardSprite, prefix + "boardSprite", binding, report, guidOwners);
                    ValidateRegistryObject(state.contentSprite, prefix + "contentSprite", binding, report, guidOwners);
                    ValidateRegistryObject(state.goalSprite, prefix + "goalSprite", binding, report, guidOwners);
                    ValidateRegistryObject(state.flySprite, prefix + "flySprite", binding, report, guidOwners);
                    ValidateRegistryPrefab(state.spinePrefab, prefix + "spinePrefab", binding, report, guidOwners);
                    ValidateRegistryPrefab(state.collectionEffectSpinePrefab, prefix + "collectionEffectSpinePrefab", binding, report, guidOwners);
                }
            }
        }

        private static void ValidateRegistryPrefab(GameObject value, string field, MechanicVisualBinding binding, MechanicAssetValidationReport report, Dictionary<string, string> guidOwners)
        {
            ValidateRegistryObject(value, field, binding, report, guidOwners);
            if (value != null)
            {
                ValidatePrefabDependencies(value, binding, report, guidOwners);
            }
        }

        private static void ValidateRegistryObject(UnityEngine.Object value, string field, MechanicVisualBinding binding, MechanicAssetValidationReport report, Dictionary<string, string> guidOwners)
        {
            if (value == null)
            {
                return;
            }
            string path = AssetDatabase.GetAssetPath(value);
            if (string.IsNullOrEmpty(path))
            {
                report.errors.Add("Registry 引用无法定位资产：type=" + binding.type + ", variant=" + binding.variant + ", field=" + field);
                return;
            }
            ValidateAssetGuid(path, report, guidOwners);
        }

        private static void ValidatePrefabDependencies(GameObject prefab, MechanicVisualBinding binding, MechanicAssetValidationReport report, Dictionary<string, string> guidOwners)
        {
            string prefabPath = AssetDatabase.GetAssetPath(prefab);
            if (string.IsNullOrEmpty(prefabPath))
            {
                return;
            }
            foreach (string dependency in AssetDatabase.GetDependencies(prefabPath, true))
            {
                if (dependency.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                {
                    ValidateAssetGuid(dependency, report, guidOwners);
                }
            }

            GameObject instance = null;
            try
            {
                instance = PrefabUtility.LoadPrefabContents(prefabPath);
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(instance);
                if (missing > 0)
                {
                    report.errors.Add("预制体存在缺失脚本（" + missing + "）：type=" + binding.type + ", variant=" + binding.variant + " :: " + prefabPath);
                }
            }
            catch (Exception ex)
            {
                report.errors.Add("预制体依赖检查失败：" + prefabPath + " :: " + ex.Message);
            }
            finally
            {
                if (instance != null)
                {
                    PrefabUtility.UnloadPrefabContents(instance);
                }
            }
        }

        private static void ValidateAssetGuid(string assetPath, MechanicAssetValidationReport report, Dictionary<string, string> guidOwners)
        {
            if (string.IsNullOrEmpty(assetPath) || !assetPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            string absolute = ToAbsolutePath(assetPath);
            if (!File.Exists(absolute) && !Directory.Exists(absolute))
            {
                report.errors.Add("依赖资产不存在：" + assetPath);
                return;
            }
            string meta = absolute + ".meta";
            if (!File.Exists(meta))
            {
                report.errors.Add("依赖资产缺少 meta：" + assetPath);
                return;
            }
            string guid = ReadGuid(meta);
            if (string.IsNullOrEmpty(guid))
            {
                report.errors.Add("依赖资产 GUID 无效：" + assetPath);
                return;
            }
            if (guidOwners.TryGetValue(guid, out string owner) && !string.Equals(owner, assetPath, StringComparison.OrdinalIgnoreCase))
            {
                report.errors.Add("重复 GUID：" + guid + "\n  " + owner + "\n  " + assetPath);
            }
            else
            {
                guidOwners[guid] = assetPath;
            }
        }

        private static void ValidateKnownUnresolvedReferences(MechanicAssetValidationReport report)
        {
            // 当前迁移清单中唯一已知的未迁移脚本属于广告流程，不在特殊关卡桥接和 1014 场景中。
            // 保持为 warning，避免把与本任务无关的广告行为误判成特殊玩法资源缺失。
            report.warnings.Add("已知未迁移引用：Assets/Resources/Journey/yuzhiti/adship.prefab -> AdSkipTrigger（广告流程，特殊关卡桥接不使用）。");
        }

        private static string ReadGuid(string metaPath)
        {
            foreach (string line in File.ReadAllLines(metaPath))
            {
                Match match = GuidPattern.Match(line.Trim());
                if (match.Success)
                {
                    return match.Groups[1].Value.ToLowerInvariant();
                }
            }
            return string.Empty;
        }

        private static string ToAbsolutePath(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
        }

        private static string ToAssetPath(string path)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string normalizedRoot = projectRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(path);
            if (full.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            {
                full = full.Substring(normalizedRoot.Length);
            }
            return full.Replace(Path.DirectorySeparatorChar, '/');
        }
    }
}

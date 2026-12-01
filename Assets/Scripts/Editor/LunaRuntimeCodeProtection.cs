#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace BlockPuzzle.Editor
{
    // Keep the analytics callbacks callable when Luna saves cached runtime analysis.
    [InitializeOnLoad]
    public static class LunaRuntimeCodeProtection
    {
        private const string ConfigPath = "luna.json";
        private static DateTime lastWriteUtc;
        private static double nextCheck;

        static LunaRuntimeCodeProtection()
        {
            EditorApplication.delayCall += Protect;
            EditorApplication.update += Check;
        }

        private static void Check()
        {
            if (EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + 0.25;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(ConfigPath) && File.GetLastWriteTimeUtc(ConfigPath) != lastWriteUtc) Protect();
        }

        [MenuItem("Tools/Puzzle/Luna/Protect Runtime Code")]
        public static void Protect()
        {
            if (!File.Exists(ConfigPath)) return;
            try
            {
                JObject config = JObject.Parse(File.ReadAllText(ConfigPath));
                JObject unity = config["unity"] as JObject;
                int changes = ProtectRuntimeEntries(unity);
                if (changes > 0)
                {
                    using (var output = new StringWriter())
                    using (var writer = new Newtonsoft.Json.JsonTextWriter(output)
                    { Formatting = Newtonsoft.Json.Formatting.Indented, Indentation = 4 })
                    {
                        config.WriteTo(writer);
                        writer.Flush();
                        File.WriteAllText(ConfigPath, output.ToString() + Environment.NewLine);
                    }
                    Debug.Log($"[LunaRuntimeCodeProtection] Retained {changes} analytics entries in Luna runtime analysis.");
                }
                lastWriteUtc = File.GetLastWriteTimeUtc(ConfigPath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LunaRuntimeCodeProtection] Cannot protect runtime code: {ex.Message}");
                lastWriteUtc = File.GetLastWriteTimeUtc(ConfigPath);
            }
        }

        public static int ProtectRuntimeEntries(JObject unity)
        {
            if (unity == null) return 0;
            int changes = EnsureRetainedMethods(unity, "BlockPuzzle.Systems.SceneInitializer",
                new[] { "OnCtaClicked", "NotifyAnalyticsEndcardVisibility" }, new string[0]);
            changes += EnsureRetainedMethods(unity, "BlockPuzzle.Systems.IvyPlayableAnalytics", new[]
            {
                "ctor", "Started#get", "Started#set", "Ended#get", "Ended#set", "IsConfigured#get", "IsConfigured#set",
                "DebugLog#get", "DebugLog#set", "PlacementCount#get", "PlacementCount#set", "ProgressMode#get", "ProgressMode#set",
                "BeginRound", "Configure", "MatchesConfiguration", "RecordPlacement", "UpdatePlacementCount",
                "UpdateProgress", "StopChallenge", "InvalidateProgress", "EndcardVisibilityChanged", "SceneReady", "ReportProgress",
                "IvyChallengeStarted", "IvyChallengeFailed", "IvyChallengeSolved", "IvyCtaClicked", "IvyEndcardShown"
            }, new[] { "IvyChallengeStarted", "IvyChallengeFailed", "IvyChallengeSolved", "IvyCtaClicked", "IvyEndcardShown", "Emit", "Evaluate", "IsFinite" });
            changes += EnsureRetainedMethods(unity, "BlockPuzzle.Systems.IvyAnalyticsVisibilityObserver", new[]
            {
                "ctor", "OnEnable", "ObserveAfterActivation", "HasVisibleGraphic", "IsGraphicVisible", "SetVisible", "OnDisable", "OnDestroy"
            }, new[] { "Observe", "ObserveForSession" });
            changes += EnsureRetainedMethods(unity, "BlockPuzzle.Systems.IvyEndcardTracker",
                new[] { "ctor", "ReportWhenVisible" }, new[] { "WatchEndcard" });
            changes += EnsureRetainedMethods(unity, "ChristmasBlockBlast.GameFlowController",
                new[] { "ctor", "Analytics#get", "RequiredTargetCount", "NotifyTargetPickup", "OnCtaClicked", "Start", "Restart", "TryPlace" }, new string[0]);
            changes += EnsureRetainedMethods(unity, "ChristmasBlockBlast.GameUIController",
                new[] { "InitializeLayoutAndSnow", "BindInstallButton", "BeginDrag", "Opening", "ShowEnd" }, new string[0]);
            return changes + RestoreEndcardEngineMethods(unity);
        }

        // Luna v7 can list a static SDK method under instanceMethods. Respect the
        // analyzer's own entry and overload name when restoring this call chain.
        private static readonly Dictionary<string, string[]> EndcardEngineMethods = new Dictionary<string, string[]>
        {
            { "UnityEngine.CanvasRenderer", new[] { "GetAlpha", "GetColor", "cull#get" } },
            { "UnityEngine.Canvas", new[] { "rootCanvas#get", "worldCamera#get", "renderMode#get" } },
            { "UnityEngine.Camera", new[] { "cullingMask#get", "pixelRect#get", "WorldToScreenPoint" } },
            { "UnityEngine.RectTransform", new[] { "GetLocalCorners", "rect#get" } },
            { "UnityEngine.Transform", new[] { "TransformPoint$1" } },
            { "UnityEngine.Rect", new[] { "$ctor1", "x#get", "y#get", "xMin#get", "xMax#get", "yMin#get", "yMax#get", "width#get", "height#get", "MinMaxRect", "Overlaps" } },
            { "UnityEngine.RectTransformUtility", new[] { "WorldToScreenPoint" } },
            { "UnityEngine.CanvasGroup", new[] { "alpha#get", "ignoreParentGroups#get" } },
            { "UnityEngine.UI.Graphic", new[] { "canvas#get", "canvasRenderer#get", "color#get", "rectTransform#get" } }
        };

        private static int RestoreEndcardEngineMethods(JObject unity)
        {
            int changes = 0;
            foreach (JObject entry in unity["unusedMethods"] as JArray ?? new JArray())
            {
                string type = (string)entry["className"];
                if (type == null || !EndcardEngineMethods.TryGetValue(type, out var required)) continue;
                foreach (string group in new[] { "instanceMethods", "staticMethods" })
                {
                    foreach (JObject method in entry[group] as JArray ?? new JArray())
                    {
                        if ((bool?)method["excluded"] != true || Array.IndexOf(required, (string)method["name"]) < 0) continue;
                        method["excluded"] = false;
                        changes++;
                    }
                }
            }
            foreach (JObject entry in unity["unusedClasses"] as JArray ?? new JArray())
            {
                string type = (string)(entry["className"] ?? entry["name"]);
                if (type == null || !EndcardEngineMethods.ContainsKey(type) || (bool?)entry["excluded"] != true) continue;
                entry["excluded"] = false;
                changes++;
            }
            return changes;
        }

        private static int EnsureRetainedMethods(JObject unity, string className, string[] instanceMethods, string[] staticMethods)
        {
            int changes = 0;
            JArray classes = EnsureArray(unity, "unusedClasses");
            JObject classEntry = null;
            foreach (JObject entry in classes)
                if ((string)(entry["className"] ?? entry["name"]) == className) { classEntry = entry; break; }
            if (classEntry == null)
            {
                classes.Add(new JObject { ["name"] = className, ["excluded"] = false });
                changes++;
            }
            else if ((bool?)classEntry["excluded"] != false)
            {
                classEntry["excluded"] = false;
                changes++;
            }

            JArray methods = EnsureArray(unity, "unusedMethods");
            JObject methodClass = null;
            foreach (JObject entry in methods)
                if ((string)entry["className"] == className) { methodClass = entry; break; }
            if (methodClass == null)
            {
                methodClass = new JObject { ["className"] = className, ["staticMethods"] = new JArray(), ["instanceMethods"] = new JArray() };
                methods.Add(methodClass);
            }
            changes += EnsureRetainedGroup(methodClass, "instanceMethods", instanceMethods);
            changes += EnsureRetainedGroup(methodClass, "staticMethods", staticMethods);
            return changes;
        }

        private static int EnsureRetainedGroup(JObject methodClass, string group, string[] required)
        {
            int changes = 0;
            JArray methods = EnsureArray(methodClass, group);
            foreach (string name in required)
            {
                JObject found = null;
                foreach (JObject method in methods)
                    if ((string)method["name"] == name) { found = method; break; }
                if (found == null)
                {
                    methods.Add(new JObject { ["name"] = name, ["excluded"] = false });
                    changes++;
                }
                else if ((bool?)found["excluded"] != false)
                {
                    found["excluded"] = false;
                    changes++;
                }
            }
            return changes;
        }

        private static JArray EnsureArray(JObject parent, string name)
        {
            if (parent[name] == null) parent[name] = new JArray();
            JArray array = parent[name] as JArray;
            if (array == null) throw new InvalidOperationException("Luna runtime protection expected array: " + name);
            return array;
        }
    }
}
#endif

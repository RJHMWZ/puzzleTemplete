using BlockPuzzle.Editor;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BlockPuzzle.Tests.Editor
{
    public class LunaRuntimeCodeProtectionTests
    {
        [Test]
        public void InsertsAnalyticsEntriesMissingFromAnOldAnalysisAndIsIdempotent()
        {
            JObject unity = new JObject();
            Assert.Greater(LunaRuntimeCodeProtection.ProtectRuntimeEntries(unity), 0);
            AssertRetained(unity, "BlockPuzzle.Systems.SceneInitializer", "instanceMethods", "OnCtaClicked");
            foreach (string method in new[] { "UpdatePlacementCount", "SceneReady", "EndcardVisibilityChanged" })
                AssertRetained(unity, "BlockPuzzle.Systems.IvyPlayableAnalytics", "instanceMethods", method);
            foreach (string method in new[] { "IvyCtaClicked", "IvyChallengeStarted", "IvyChallengeFailed", "IvyChallengeSolved", "IvyEndcardShown", "Emit", "Evaluate" })
                AssertRetained(unity, "BlockPuzzle.Systems.IvyPlayableAnalytics", "staticMethods", method);
            AssertRetained(unity, "BlockPuzzle.Systems.IvyAnalyticsVisibilityObserver", "staticMethods", "Observe");
            AssertRetained(unity, "BlockPuzzle.Systems.IvyAnalyticsVisibilityObserver", "staticMethods", "ObserveForSession");
            foreach (string method in new[] { "Analytics#get", "NotifyTargetPickup", "OnCtaClicked", "Restart", "TryPlace" })
                AssertRetained(unity, "ChristmasBlockBlast.GameFlowController", "instanceMethods", method);
            AssertRetained(unity, "BlockPuzzle.Systems.IvyEndcardTracker", "staticMethods", "WatchEndcard");
            AssertRetained(unity, "BlockPuzzle.Systems.IvyEndcardTracker", "instanceMethods", "ReportWhenVisible");
            AssertRetained(unity, "BlockPuzzle.Systems.IvyAnalyticsVisibilityObserver", "instanceMethods", "OnEnable");
            string first = unity.ToString();
            Assert.AreEqual(0, LunaRuntimeCodeProtection.ProtectRuntimeEntries(unity));
            Assert.AreEqual(first, unity.ToString());
        }

        [Test]
        public void RepairsExcludedAnalyticsMethodsAndClassesWithoutDuplicatingEntries()
        {
            JObject unity = JObject.Parse(@"{
                'unusedMethods': [
                    {'className':'BlockPuzzle.Systems.SceneInitializer','instanceMethods':[{'name':'OnCtaClicked','excluded':true}]},
                    {'className':'BlockPuzzle.Systems.IvyPlayableAnalytics','staticMethods':[
                        {'name':'IvyCtaClicked','excluded':true}, {'name':'IvyChallengeFailed','excluded':true},
                        {'name':'IvyChallengeSolved','excluded':true}, {'name':'Evaluate','excluded':true}]}
                ],
                'unusedClasses': [
                    {'name':'BlockPuzzle.Systems.SceneInitializer','excluded':true},
                    {'className':'BlockPuzzle.Systems.IvyPlayableAnalytics','excluded':true},
                    {'name':'BlockPuzzle.Systems.IvyAnalyticsVisibilityObserver','excluded':true}]
            }");
            Assert.GreaterOrEqual(LunaRuntimeCodeProtection.ProtectRuntimeEntries(unity), 8);
            AssertRetained(unity, "BlockPuzzle.Systems.SceneInitializer", "instanceMethods", "OnCtaClicked");
            foreach (string method in new[] { "IvyCtaClicked", "IvyChallengeFailed", "IvyChallengeSolved" })
                AssertRetained(unity, "BlockPuzzle.Systems.IvyPlayableAnalytics", "staticMethods", method);
            AssertRetained(unity, "BlockPuzzle.Systems.IvyPlayableAnalytics", "staticMethods", "Evaluate");
            AssertRetained(unity, "BlockPuzzle.Systems.IvyAnalyticsVisibilityObserver", "staticMethods", "Observe");
            Assert.AreEqual(0, LunaRuntimeCodeProtection.ProtectRuntimeEntries(unity));
        }

        [Test]
        public void RestoresOnlyEngineCallsUsedToCheckEndcardVisibility()
        {
            var unity = JObject.Parse(@"{
                'unusedClasses':[{'name':'UnityEngine.CanvasRenderer','excluded':true}],
                'unusedMethods':[
                    {'className':'UnityEngine.CanvasRenderer','instanceMethods':[{'name':'GetAlpha','excluded':true},{'name':'SetAlpha','excluded':true}]},
                    {'className':'UnityEngine.RectTransformUtility','instanceMethods':[{'name':'WorldToScreenPoint','excluded':true}]},
                    {'className':'UnityEngine.Rect','staticMethods':[{'name':'MinMaxRect','excluded':true}]},
                    {'className':'UnityEngine.Transform','instanceMethods':[{'name':'TransformPoint$1','excluded':true},{'name':'TransformPoint','excluded':true}]}
                ]
            }");
            LunaRuntimeCodeProtection.ProtectRuntimeEntries(unity);
            AssertRetained(unity, "UnityEngine.CanvasRenderer", "instanceMethods", "GetAlpha");
            Assert.IsTrue((bool)unity["unusedMethods"][0]["instanceMethods"][1]["excluded"]);
            Assert.IsFalse((bool)unity["unusedMethods"][1]["instanceMethods"][0]["excluded"]);
            Assert.IsFalse((bool)unity["unusedMethods"][2]["staticMethods"][0]["excluded"]);
            Assert.IsFalse((bool)unity["unusedMethods"][3]["instanceMethods"][0]["excluded"]);
            Assert.IsTrue((bool)unity["unusedMethods"][3]["instanceMethods"][1]["excluded"]);
            Assert.AreEqual(0, LunaRuntimeCodeProtection.ProtectRuntimeEntries(unity));
        }

        private static void AssertRetained(JObject unity, string className, string group, string methodName)
        {
            JObject retainedClass = ((JArray)unity["unusedClasses"]).OfType<JObject>()
                .Single(entry => (string)(entry["className"] ?? entry["name"]) == className);
            Assert.IsFalse((bool)retainedClass["excluded"]);
            JObject methods = ((JArray)unity["unusedMethods"]).OfType<JObject>()
                .Single(entry => (string)entry["className"] == className);
            JObject method = ((JArray)methods[group]).OfType<JObject>()
                .Single(entry => (string)entry["name"] == methodName);
            Assert.IsFalse((bool)method["excluded"]);
        }
    }
}

using System;
using System.IO;
using System.Text.RegularExpressions;
using EditorTool;
using NUnit.Framework;

namespace BlockPuzzle.Tests.Editor
{
    public class IvyAnalyticsExportTests
    {
        private const string Original = "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><script src=\"game.js\"></script></head><body></body></html>";

        [Test]
        public void InstallsExactlyTwelveEmptyGlobalsBeforeAllResourcesAndIsIdempotent()
        {
            string html = IvyAnalyticsExport.Inject(Original);
            Assert.AreEqual(html, IvyAnalyticsExport.Inject(html));
            Assert.AreEqual(1, Regex.Matches(html, "id=\"ivy-analytics-placeholders\"").Count);
            Assert.AreEqual(1, Regex.Matches(html, "id=\"ivy-analytics-runtime\"").Count);
            Assert.AreEqual(12, Regex.Matches(IvyAnalyticsExport.PlaceholderScript, @"window\.Ivy\w+ = function \(\) \{\};").Count);
            Assert.Less(html.IndexOf("ivy-analytics-placeholders", StringComparison.Ordinal), html.IndexOf("ivy-analytics-runtime", StringComparison.Ordinal));
            Assert.Less(html.IndexOf("ivy-analytics-runtime", StringComparison.Ordinal), html.IndexOf("<meta", StringComparison.Ordinal));
            Assert.Less(html.IndexOf("ivy-analytics-runtime", StringComparison.Ordinal), html.IndexOf("game.js", StringComparison.Ordinal));
        }

        [Test]
        public void RefusesToOverwriteWebsiteReportingImplementation()
        {
            string html = IvyAnalyticsExport.Inject(Original).Replace("window.IvyLoaded = function () {};", "window.IvyLoaded = function () { sdk.report('LOADED'); };");
            var error = Assert.Throws<InvalidOperationException>(() => IvyAnalyticsExport.Inject(html));
            StringAssert.Contains("website-processed", error.Message);
            Assert.Throws<InvalidOperationException>(() => IvyAnalyticsExport.Inject(Original + "<script>window.IvyLoaded=function(){send();};</script>"));
            Assert.Throws<InvalidOperationException>(() => IvyAnalyticsExport.Inject(Original + "<script>window['IvyLoaded']=function(){send();};</script>"));
        }

        [Test]
        public void AllowsCompiledClassMethodsAndGlobalInvocations()
        {
            string html = Original.Replace("</body>", "<script>BlockPuzzle.Systems.IvyPlayableAnalytics.IvyCtaClicked = function () {}; window.IvyCtaClicked();</script></body>");
            Assert.DoesNotThrow(() => IvyAnalyticsExport.Inject(html));
        }

        [Test]
        public void RefusesDuplicateContractOrUnknownRuntimeRatherThanSilentlyReplacingIt()
        {
            string html = IvyAnalyticsExport.Inject(Original);
            Assert.Throws<InvalidOperationException>(() => IvyAnalyticsExport.Inject(html.Replace("</head>", "<script id=\"ivy-analytics-placeholders\">" + IvyAnalyticsExport.PlaceholderScript + "</script></head>")));
            Assert.Throws<InvalidOperationException>(() => IvyAnalyticsExport.Inject(html.Replace("'use strict';", "'different runtime';")));
        }

        [Test]
        public void SharedLocalConversionPreservesLunaOverridesAndInstallsContract()
        {
            string directory = Path.Combine(Path.GetTempPath(), "ivy-local-export-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(directory, "cache", "211"));
            Directory.CreateDirectory(Path.Combine(directory, "cache", "210"));
            Directory.CreateDirectory(Path.Combine(directory, "assets"));
            try
            {
                File.WriteAllText(Path.Combine(directory, "cache", "211", "scripts.js"), "BASE122_CACHE_SENTINEL();");
                File.WriteAllText(Path.Combine(directory, "cache", "210", "scripts.js"), "BASE64_CACHE_SENTINEL();");
                File.WriteAllText(Path.Combine(directory, "index.html"), "<!DOCTYPE html><html><head>" +
                    "<script>window.LUNA_PLAYGROUND_CREATIVE_ID,window.LUNA_PLAYGROUND_OVERRIDES;window.LUNA_PLAYGROUND_PACKAGE_CONFIG={testValue:'keep'};</script>" +
                    "<script>window.$environment={};</script><script>window.pi.apply(window,[]);</script></head><body></body></html>");
                string html = PlayableTools.GenerateLocalPackageHtml(directory, "test", "ios", "android");
                StringAssert.Contains("window.LUNA_PLAYGROUND_PACKAGE_CONFIG", html);
                StringAssert.Contains("testValue:'keep'", html);
                StringAssert.Contains("ivy-analytics-placeholders", html);
                StringAssert.Contains("ivy-analytics-runtime", html);
                StringAssert.Contains(PlayableConfigCompatibilityExport.ScriptId, html);
                StringAssert.Contains("BASE122_CACHE_SENTINEL", html);
                StringAssert.DoesNotContain("BASE64_CACHE_SENTINEL", html);
                Assert.AreEqual(1, Regex.Matches(html, "id=\"" + PlayableConfigCompatibilityExport.ScriptId + "\"").Count);
                Assert.Less(html.IndexOf("ivy-analytics-runtime", StringComparison.Ordinal), html.IndexOf(PlayableConfigCompatibilityExport.ScriptId, StringComparison.Ordinal));
                Assert.Less(html.IndexOf(PlayableConfigCompatibilityExport.ScriptId, StringComparison.Ordinal), html.IndexOf("window.LUCID", StringComparison.Ordinal));
                Assert.Less(html.IndexOf("ivy-analytics-runtime", StringComparison.Ordinal), html.IndexOf("window.LUCID", StringComparison.Ordinal));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [TestCase("OnCtaClicked", true)]
        [TestCase("AdSkip", true)]
        [TestCase("InvokeChallengeAdSkipOnce", false)]
        public void CtaBindingValidationAcceptsTheExplicitClickEntry(string method, bool expected)
        {
            Assert.AreEqual(expected, PlayableTools.IsCtaMethod(method));
        }
    }
}

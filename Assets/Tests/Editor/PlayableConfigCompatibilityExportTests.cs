using System;
using System.Text.RegularExpressions;
using EditorTool;
using NUnit.Framework;

namespace BlockPuzzle.Tests.Editor
{
    public class PlayableConfigCompatibilityExportTests
    {
        [Test]
        public void InjectPlacesCompatibilityBeforeExistingHeadScripts()
        {
            const string source = "<!doctype html><html><head data-test='kept'>\n<script id='sdk'>SDK_SENTINEL()</script></head><body>BODY_SENTINEL</body></html>";
            string result = PlayableConfigCompatibilityExport.Inject(source);
            Assert.Less(result.IndexOf("id=\"" + PlayableConfigCompatibilityExport.ScriptId, StringComparison.Ordinal),
                result.IndexOf("id='sdk'", StringComparison.Ordinal));
            StringAssert.Contains("<head data-test='kept'>", result);
            StringAssert.Contains("<script id='sdk'>SDK_SENTINEL()</script>", result);
            StringAssert.Contains("<body>BODY_SENTINEL</body>", result);
        }

        [Test]
        public void RepeatedInjectionIsByteIdenticalAndContainsOneOwnedScript()
        {
            string once = PlayableConfigCompatibilityExport.Inject("<html><head>\r\n  <title>Playable</title></head><body></body></html>");
            string twice = PlayableConfigCompatibilityExport.Inject(once);
            Assert.AreEqual(once, twice);
            Assert.AreEqual(1, Regex.Matches(twice, "id=\"" + PlayableConfigCompatibilityExport.ScriptId + "\"").Count);
        }

        [Test]
        public void KnownScriptInBodyMovesBeforeSdkWithoutDuplication()
        {
            string source = "<html><head><script id='sdk'>SDK()</script></head><body>"
                + KnownScript() + "<p>kept</p></body></html>";
            string result = PlayableConfigCompatibilityExport.Inject(source);
            Assert.Less(result.IndexOf(PlayableConfigCompatibilityExport.ScriptId, StringComparison.Ordinal), result.IndexOf("id='sdk'", StringComparison.Ordinal));
            Assert.AreEqual(1, Regex.Matches(result, "id=\"" + PlayableConfigCompatibilityExport.ScriptId + "\"").Count);
            StringAssert.Contains("<p>kept</p>", result);
        }

        [Test]
        public void KnownScriptWithCrLfRemainsRecognized()
        {
            string script = KnownScript().Replace("\r\n", "\n").Replace("\n", "\r\n");
            string result = PlayableConfigCompatibilityExport.Inject("<head>" + script + "</head>");
            Assert.AreEqual(1, Regex.Matches(result, "id=\"" + PlayableConfigCompatibilityExport.ScriptId + "\"").Count);
        }

        [Test]
        public void DuplicateOwnedScriptsAreRejectedEvenWhenBothAreKnown()
        {
            Assert.Throws<InvalidOperationException>(() => PlayableConfigCompatibilityExport.Inject("<head>" + KnownScript() + KnownScript() + "</head>"));
        }

        [TestCase("\"ivy-playable-config-compat\"")]
        [TestCase("'ivy-playable-config-compat'")]
        [TestCase("ivy-playable-config-compat")]
        public void UnknownSameIdScriptIsRejectedForAllHtmlQuoteStyles(string id)
        {
            Assert.Throws<InvalidOperationException>(() => PlayableConfigCompatibilityExport.Inject("<head><script id=" + id + ">unknown()</script></head>"));
        }

        [Test]
        public void ExternalScriptCannotClaimTheOwnedId()
        {
            string source = "<head><script src='remote.js' id='" + PlayableConfigCompatibilityExport.ScriptId + "'>"
                + PlayableConfigCompatibilityExport.RuntimeScript + "</script></head>";
            Assert.Throws<InvalidOperationException>(() => PlayableConfigCompatibilityExport.Inject(source));
        }

        [Test]
        public void IncompleteOwnedScriptIsRejected()
        {
            Assert.Throws<InvalidOperationException>(() => PlayableConfigCompatibilityExport.Inject("<head><script id='" + PlayableConfigCompatibilityExport.ScriptId + "'>"));
        }

        [Test]
        public void SimilarIdAndOtherScriptsArePreserved()
        {
            string other = "<script id='" + PlayableConfigCompatibilityExport.ScriptId + "-other'>other()</script>";
            string result = PlayableConfigCompatibilityExport.Inject("<head>" + other + "</head>");
            StringAssert.Contains(other, result);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void EmptyInputIsRejected(string html)
        {
            Assert.Throws<ArgumentException>(() => PlayableConfigCompatibilityExport.Inject(html));
        }

        [Test]
        public void HtmlWithoutHeadIsRejected()
        {
            Assert.Throws<InvalidOperationException>(() => PlayableConfigCompatibilityExport.Inject("<html><body></body></html>"));
        }

        [Test]
        public void SceneOptOutIsAvailableBeforeTheSdkReadsAnOlderProfile()
        {
            string html = PlayableConfigCompatibilityExport.Inject("<html><head><script>start()</script></head></html>", false);
            StringAssert.Contains("data-platform-default=\"off\"", html);
            Assert.AreEqual(html, PlayableConfigCompatibilityExport.Inject(html, false));
            Assert.Less(html.IndexOf("data-platform-default=", StringComparison.Ordinal), html.IndexOf("start()", StringComparison.Ordinal));
        }

        private static string KnownScript() => "<script id=\"" + PlayableConfigCompatibilityExport.ScriptId + "\">"
            + PlayableConfigCompatibilityExport.RuntimeScript + "</script>";
    }
}

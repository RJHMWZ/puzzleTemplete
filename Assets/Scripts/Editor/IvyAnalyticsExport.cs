using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace EditorTool
{
    /// <summary>Installs the original-package contract. Never replaces a website reporting implementation.</summary>
    public static class IvyAnalyticsExport
    {
        public const string PlaceholderId = "ivy-analytics-placeholders";
        public const string RuntimeId = "ivy-analytics-runtime";
        public static readonly string[] EventNames =
        {
            "IvyLoading", "IvyLoaded", "IvyDisplayed", "IvyChallengeStarted",
            "IvyChallengeFailed", "IvyChallengeRetry", "IvyChallengePass25", "IvyChallengePass50",
            "IvyChallengePass75", "IvyChallengeSolved", "IvyEndcardShown", "IvyCtaClicked"
        };

        private static readonly Regex Scripts = new Regex(@"<script\b(?<attributes>[^>]*)>(?<body>.*?)</script\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        private static readonly Regex ScriptId = new Regex(@"(?:^|\s)id\s*=\s*(?:""(?<id>[^""]*)""|'(?<id>[^']*)'|(?<id>[^\s>]+))", RegexOptions.IgnoreCase);
        private static readonly Regex Head = new Regex(@"<head\b[^>]*>", RegexOptions.IgnoreCase);

        public static string PlaceholderScript => string.Join("\n", EventNames.Select(name => "window." + name + " = function () {};"));

        public static string Inject(string html)
        {
            if (string.IsNullOrWhiteSpace(html)) throw new ArgumentException("Cannot install Ivy analytics into empty HTML.", nameof(html));
            ValidateOriginalContract(html);
            // Only remove our own known empty contract/runtime, then place exactly one pair first in head.
            string clean = Scripts.Replace(html, match => IsOwned(match) ? string.Empty : match.Value);
            Match head = Head.Match(clean);
            if (!head.Success) throw new InvalidOperationException("Ivy analytics requires an explicit <head> in the original HTML.");
            int headEnd = head.Index + head.Length;
            int whitespaceEnd = headEnd;
            while (whitespaceEnd < clean.Length && char.IsWhiteSpace(clean[whitespaceEnd])) whitespaceEnd++;
            clean = clean.Remove(headEnd, whitespaceEnd - headEnd);
            string scripts = "\n<script id=\"" + PlaceholderId + "\">\n" + PlaceholderScript + "\n</script>\n" +
                             "<script id=\"" + RuntimeId + "\">\n" + RuntimeScript + "\n</script>\n";
            return clean.Insert(headEnd, scripts);
        }

        public static void ValidateOriginalContract(string html)
        {
            int placeholders = 0;
            int runtimes = 0;
            foreach (Match match in Scripts.Matches(html))
            {
                string id = ScriptId.Match(match.Groups["attributes"].Value).Groups["id"].Value;
                string body = match.Groups["body"].Value;
                if (id == PlaceholderId)
                {
                    placeholders++;
                    string rest = body;
                    foreach (string name in EventNames)
                    {
                        string empty = @"\bwindow\s*\.\s*" + name + @"\s*=\s*function\s*\(\s*\)\s*\{\s*\}\s*;?";
                        if (Regex.Matches(rest, empty).Count != 1)
                            throw ProtectedImplementation();
                        rest = Regex.Replace(rest, empty, string.Empty);
                    }
                    if (!string.IsNullOrWhiteSpace(rest)) throw ProtectedImplementation();
                }
                else if (id == RuntimeId)
                {
                    runtimes++;
                    if (!IsProjectRuntime(body))
                        throw new InvalidOperationException("Existing ivy-analytics-runtime differs from this export version; inspect it before replacing it.");
                }
                else
                {
                    // Calls are allowed. Definitions outside the original empty contract are not overwritten.
                    foreach (string name in EventNames)
                    {
                        string globalDefinition = @"\bfunction\s+" + name + @"\s*\(|\bwindow\s*(?:\.\s*" + name + @"|\[\s*['""]" + name + @"['""]\s*\])\s*=(?!=)|(?:^|[;{}\r\n])\s*(?:(?:var|let|const)\s+)?" + name + @"\s*=(?!=)";
                        if (Regex.IsMatch(body, globalDefinition))
                            throw ProtectedImplementation();
                    }
                }
            }
            if (placeholders > 1 || runtimes > 1)
                throw new InvalidOperationException("Duplicate Ivy analytics script IDs found; inspect the source package before export.");
        }

        private static bool IsOwned(Match match)
        {
            string id = ScriptId.Match(match.Groups["attributes"].Value).Groups["id"].Value;
            return id == PlaceholderId || id == RuntimeId;
        }

        private static bool IsProjectRuntime(string body)
        {
            string normalized = body.Trim().Replace("\r\n", "\n");
            if (normalized == RuntimeScript.Trim().Replace("\r\n", "\n")) return true;

            // Original HTML from the previous exporter is also a valid input to a re-export.
            const string previousRuntimeSha256 = "51DBBC99E8F0626F0B78F235B76FA91AA25D9D31E068302AF4B0B2040372E16D";
            using (var hash = SHA256.Create())
            {
                var digest = hash.ComputeHash(Encoding.UTF8.GetBytes(normalized));
                return BitConverter.ToString(digest).Replace("-", "") == previousRuntimeSha256;
            }
        }

        private static InvalidOperationException ProtectedImplementation()
        {
            return new InvalidOperationException("Ivy analytics found non-empty, incomplete, or external global definitions. This may be a website-processed HTML; export a fresh original Luna ZIP instead of overwriting its reporting implementation.");
        }

        // Deliberately self-contained: tests execute this owned script against a mock DOM, never source HTML.
        public const string RuntimeScript = @"(function (w, d) {
    'use strict';
    if (w.IvyAnalyticsRuntime) { return; }
    var sent = {}, loaded = false, started = false, paused = false;
    var ready = false, endcard = false, boundMraid = null;
    var allowed = ['IvyLoading','IvyLoaded','IvyDisplayed','IvyChallengeStarted','IvyChallengeFailed','IvyChallengeRetry','IvyChallengePass25','IvyChallengePass50','IvyChallengePass75','IvyChallengeSolved','IvyEndcardShown','IvyCtaClicked'];
    function debug(name, error) {
        if (!w.IVY_ANALYTICS_DEBUG) { return; }
        try {
            (w.IvyAnalyticsDebugEvents || (w.IvyAnalyticsDebugEvents = [])).push({name:name, error:!!error});
        } catch (ignored) {}
    }
    function invoke(name) {
        if (allowed.indexOf(name) < 0) { return false; }
        try {
            if (typeof w[name] !== 'function') { return false; }
            w[name]();
            debug(name, false);
            return true;
        } catch (error) { debug(name, error); return false; }
    }
    function emitOnce(name) {
        if (sent[name]) { return; }
        sent[name] = true;
        invoke(name);
    }
    function isVisible() {
        if (paused || d.hidden === true || (d.visibilityState && d.visibilityState !== 'visible')) { return false; }
        try {
            var m = w.mraid;
            if (m) {
                if (typeof m.getState !== 'function' || typeof m.isViewable !== 'function') { return false; }
                var state = m.getState();
                if (state === 'loading' || state === 'hidden' || !m.isViewable()) { return false; }
            }
            return true;
        } catch (error) { return false; }
    }
    function displayIfReady() {
        bindMraid();
        if (!loaded || !started || !ready || !isVisible()) { return; }
        emitOnce('IvyDisplayed');
        if (endcard) { emitOnce('IvyEndcardShown'); }
    }
    function bindMraid() {
        var m = w.mraid;
        if (!m || m === boundMraid || typeof m.addEventListener !== 'function') { return; }
        try {
            boundMraid = m;
            m.addEventListener('ready', displayIfReady);
            m.addEventListener('viewableChange', displayIfReady);
            m.addEventListener('stateChange', displayIfReady);
        } catch (error) { boundMraid = null; debug('mraid-listener', error); }
    }
    w.IvyAnalyticsRuntime = {
        invoke: invoke,
        isVisible: isVisible,
        IsVisible: isVisible,
        sceneReady: function (value) {
            if (value === false) { ready = false; return; }
            w.dispatchEvent(new w.Event('ivy:scene-ready'));
        },
        endcardReady: function (value) { endcard = value === true; displayIfReady(); }
    };
    w.addEventListener('ivy:scene-ready', function () { ready = true; displayIfReady(); });
    w.addEventListener('luna:build', function () { loaded = true; emitOnce('IvyLoaded'); displayIfReady(); });
    w.addEventListener('luna:start', function () { started = true; paused = false; displayIfReady(); });
    w.addEventListener('luna:pause', function () { paused = true; });
    w.addEventListener('luna:resume', function () { started = true; paused = false; displayIfReady(); });
    d.addEventListener('visibilitychange', displayIfReady);
    bindMraid();
    emitOnce('IvyLoading');
})(window, document);";
    }
}

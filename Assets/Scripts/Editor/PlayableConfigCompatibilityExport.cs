#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace EditorTool
{
    /// <summary>Applies the platform configuration switch before Luna overrides serialized scene fields.</summary>
    public static class PlayableConfigCompatibilityExport
    {
        public const string ScriptId = "ivy-playable-config-compat";

        public const string RuntimeScript = @"(function (w) {
    'use strict';
    var marker = '__ivyPlayableConfigCompat';
    var state = w[marker];
    function warn(message) {
        if (w.console && typeof w.console.warn === 'function') {
            w.console.warn('[IvyPlayableConfigCompat] ' + message);
        }
    }
    if (state && state.version !== 2) {
        warn('An unknown compatibility marker already exists; no property was replaced.');
        return;
    }
    if (state && state.installed) { return; }
    if (!state) {
        state = { version: 2, installed: false, mode: 'pending', fallbackListener: null, warnedFallback: false };
        try {
            Object.defineProperty(w, marker, { value: state, enumerable: false, configurable: false, writable: false });
        } catch (error) {
            warn('Cannot retain installation state; no property was replaced.');
            return;
        }
    }
    var script = w.document && w.document.currentScript;
    var platformDefault = !script || script.getAttribute('data-platform-default') !== 'off';
    var ruleFields = ['AnalyticsProgressType', 'AnalyticsStepSource', 'AnalyticsTimeSource',
        'AnalyticsUnlimited25', 'AnalyticsUnlimited50', 'AnalyticsUnlimited75',
        'AnalyticsTargetScore', 'AnalyticsDebugLog', 'UseConfigManagerGameRules',
        'TimeLimit', 'AutoSkipStep', 'AutoSkipStep2', 'AutoSkipStep3', 'AutoSkipStep4',
        'AutoSkipStep6', 'AutoSkipStep7'];
    function selectRules(overrides) {
        var name = 'Manager.ConfigManager';
        var fields = overrides[name];
        if (!fields || typeof fields !== 'object') return overrides;
        var choice = fields.UsePlatformConfig;
        var explicit = Array.isArray(choice) && choice[0] === 'boolean';
        // Older profiles without the new field keep their existing rule selection.
        if (!explicit && platformDefault) return overrides;
        var enabled = explicit && !!choice[1];
        var legacy = fields.UseConfigManagerGameRules;
        if (enabled && legacy && legacy[0] === 'boolean' && legacy[1]) return overrides;
        var selected = {};
        Object.keys(fields).forEach(function (key) {
            if (enabled && key === 'UseConfigManagerGameRules') return;
            var include = enabled || ruleFields.indexOf(key) < 0;
            // Luna enumerates the visible keys. Writes by a preview host still
            // update its saved tuples, even when a rule is currently hidden.
            Object.defineProperty(selected, key, {
                enumerable: include, configurable: true,
                get: function () { return include ? fields[key] : undefined; },
                set: function (tuple) { fields[key] = tuple; }
            });
        });
        if (enabled) selected.UseConfigManagerGameRules = ['boolean', 1];
        var view = Object.assign({}, overrides);
        view[name] = selected;
        return view;
    }
    function normalize(overrides) {
        if (!overrides || typeof overrides !== 'object' || Array.isArray(overrides)) { return overrides; }
        var classes;
        try { classes = Object.keys(overrides); }
        catch (error) { warn('Cannot enumerate override classes.'); return overrides; }
        classes.forEach(function (className) {
            var fields, names;
            try {
                fields = overrides[className];
                if (!fields || typeof fields !== 'object' || Array.isArray(fields)) { return; }
                names = Object.keys(fields);
            } catch (error) { warn('Cannot enumerate one override class.'); return; }
            names.forEach(function (fieldName) {
                try {
                    var tuple = fields[fieldName];
                    if (Array.isArray(tuple) && tuple.length === 2 && tuple[0] === 'int32') {
                        tuple[0] = 'int';
                    }
                } catch (error) {
                    warn('Cannot normalize int32 field ' + className + '.' + fieldName + '; other fields continue.');
                }
            });
        });
        return selectRules(overrides);
    }
    function normalizeCurrent() {
        // A non-configurable global cannot supply a new view through a getter.
        // Apply the selected class to its current object for the SDK instead.
        try {
            var current = w.playgroundOverrides;
            var selected = normalize(current);
            if (selected !== current) current['Manager.ConfigManager'] = selected['Manager.ConfigManager'];
        }
        catch (error) { warn('Cannot read current playground overrides.'); }
    }
    function useFallback() {
        state.installed = false;
        state.mode = 'fallback';
        if (!state.warnedFallback) {
            warn('playgroundOverrides cannot be hooked; its original descriptor is retained. Only current values and luna:build receive fallback normalization.');
            state.warnedFallback = true;
        }
        normalizeCurrent();
        if (!state.fallbackListener && typeof w.addEventListener === 'function') {
            state.fallbackListener = normalizeCurrent;
            w.addEventListener('luna:build', state.fallbackListener);
        }
    }
    var descriptor;
    try { descriptor = Object.getOwnPropertyDescriptor(w, 'playgroundOverrides'); }
    catch (error) { useFallback(); return; }
    if (descriptor && !descriptor.configurable) { useFallback(); return; }
    var replacement = {
        configurable: descriptor ? descriptor.configurable : true,
        enumerable: descriptor ? descriptor.enumerable : true
    };
    if (descriptor && (Object.prototype.hasOwnProperty.call(descriptor, 'get')
        || Object.prototype.hasOwnProperty.call(descriptor, 'set'))) {
        var originalGet = descriptor.get;
        var originalSet = descriptor.set;
        replacement.get = function () {
            return normalize(originalGet ? originalGet.call(this) : undefined);
        };
        if (originalSet) {
            replacement.set = function (value) { originalSet.call(this, value); };
        }
    } else {
        var current = descriptor ? descriptor.value : w.playgroundOverrides;
        replacement.get = function () { return normalize(current); };
        if (!descriptor || descriptor.writable) {
            replacement.set = function (value) { current = value; };
        }
    }
    try {
        Object.defineProperty(w, 'playgroundOverrides', replacement);
        state.installed = true;
        state.mode = 'reader';
        if (state.fallbackListener && typeof w.removeEventListener === 'function') {
            w.removeEventListener('luna:build', state.fallbackListener);
            state.fallbackListener = null;
        }
    } catch (error) { useFallback(); }
})(window);";

        private static readonly Regex ScriptTags = new Regex(@"<script\b(?<attributes>[^>]*)>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        private static readonly Regex Scripts = new Regex(@"<script\b(?<attributes>[^>]*)>(?<body>.*?)</script\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        private static readonly Regex IdAttribute = new Regex(@"(?:^|\s)id\s*=\s*(?:""(?<id>[^""]*)""|'(?<id>[^']*)'|(?<id>[^\s>]+))", RegexOptions.IgnoreCase);
        private static readonly Regex SourceAttribute = new Regex(@"(?:^|\s)src\s*=", RegexOptions.IgnoreCase);
        private static readonly Regex Head = new Regex(@"<head\b[^>]*>", RegexOptions.IgnoreCase);

        public static bool ReadPlatformDefault(string schemaPath)
        {
            if (!File.Exists(schemaPath)) return true;
            var setting = JObject.Parse(File.ReadAllText(schemaPath))["fields"]?["Manager.ConfigManager"]?["UsePlatformConfig"]?["defaultValue"];
            return setting == null || setting.Value<bool>();
        }

        private static bool IsKnownRuntime(string body)
        {
            string normalized = NormalizeBody(body);
            if (normalized == NormalizeBody(RuntimeScript)) return true;
            // Recognize only the exact previously exported v1 shim.
            using (var sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(normalized))) ==
                    "YErWHHIjLOF4u6go+uEHQPgSs0Fk4M2v0ZfAOHwBRoM=";
        }

        public static string Inject(string html, bool platformDefault = true)
        {
            if (string.IsNullOrWhiteSpace(html)) throw new ArgumentException("Cannot inject configuration compatibility into empty HTML.", nameof(html));
            Match[] ownedTags = ScriptTags.Matches(html).Cast<Match>().Where(IsOwned).ToArray();
            if (ownedTags.Length > 1) throw new InvalidOperationException("Duplicate configuration compatibility script IDs found.");
            Match[] ownedScripts = Scripts.Matches(html).Cast<Match>().Where(IsOwned).ToArray();
            if (ownedTags.Length != ownedScripts.Length
                || ownedScripts.Any(script => SourceAttribute.IsMatch(script.Groups["attributes"].Value)
                    || !IsKnownRuntime(script.Groups["body"].Value)))
                throw new InvalidOperationException("An unknown or incomplete script uses the configuration compatibility ID; inspect it before exporting.");

            string clean = Scripts.Replace(html, script => IsOwned(script) ? string.Empty : script.Value);
            Match head = Head.Match(clean);
            if (!head.Success) throw new InvalidOperationException("Configuration compatibility requires an explicit HTML head.");
            int start = head.Index + head.Length;
            int content = start;
            while (content < clean.Length && char.IsWhiteSpace(clean[content])) content++;
            string defaultAttribute = platformDefault ? string.Empty : " data-platform-default=\"off\"";
            return clean.Substring(0, start) + "\n<script id=\"" + ScriptId + "\"" + defaultAttribute + ">" + RuntimeScript
                + "</script>\n" + clean.Substring(content);
        }

        private static bool IsOwned(Match script)
        {
            Match id = IdAttribute.Match(script.Groups["attributes"].Value);
            return id.Success && string.Equals(id.Groups["id"].Value, ScriptId, StringComparison.Ordinal);
        }

        private static string NormalizeBody(string body) => body.Replace("\r\n", "\n").Trim();
    }
}
#endif

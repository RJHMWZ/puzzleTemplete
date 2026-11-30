using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace EditorTool
{
    public static class PlayableHtmlResourceEncoding
    {
        // Match SDK text payloads together with the consumer that identifies
        // them. Sounds and blobs use decompressArrayBuffer and stay untouched.
        private static readonly Regex TextPayload = new Regex(
            @"decompressString\(\s*""(?<payload>[^""]+)""\s*,\s*(?<encoded>true|false)\s*\)" +
            @"(?<consumer>\.then\(\s*function\(\s*\w+\s*\)\s*\{\s*window\.(?:jsons\[\s*""[^""]+""\s*\]|eval\(\s*code\s*\)))");

        public static string UseBase64Text(string compact, string pairedFile)
        {
            if (!compact.Contains("decompressString(")) return compact;
            string KeepCompact()
            {
                Debug.LogWarning("Using the original compact Luna cache; no matching Base64 text payload: " + pairedFile);
                return compact;
            }
            if (!File.Exists(pairedFile)) return KeepCompact();

            MatchCollection from = TextPayload.Matches(compact);
            MatchCollection to = TextPayload.Matches(File.ReadAllText(pairedFile));
            if (from.Count == 0 || from.Count != to.Count) return KeepCompact();
            var result = new StringBuilder(compact.Length);
            int offset = 0;
            for (int i = 0; i < from.Count; i++)
            {
                Match current = from[i], replacement = to[i];
                if (current.Groups["encoded"].Value != "true" || replacement.Groups["encoded"].Value != "false"
                    || current.Groups["consumer"].Value != replacement.Groups["consumer"].Value
                    || !SameCompressedBytes(current.Groups["payload"].Value, replacement.Groups["payload"].Value))
                    return KeepCompact();
                result.Append(compact, offset, current.Index - offset);
                result.Append(replacement.Value);
                offset = current.Index + current.Length;
            }
            return result.Append(compact, offset, compact.Length - offset).ToString();
        }

        private static readonly int[] Base122Escapes = { 0, 10, 13, 34, 38, 92 };

        // Luna packs seven-bit groups and escapes six HTML/JS-sensitive values.
        // Compare the compressed bytes directly so old or partial cache pairs
        // with the same resource names cannot substitute another build's code.
        private static bool SameCompressedBytes(string compact, string base64)
        {
            byte[] bytes;
            try { bytes = Convert.FromBase64String(base64); }
            catch (FormatException) { return false; }
            int bits = 0, pending = 0, index = 0;
            bool MatchesGroup(int value)
            {
                pending = (pending << 7) | value;
                bits += 7;
                if (bits < 8) return true;
                bits -= 8;
                int decoded = pending >> bits;
                pending &= (1 << bits) - 1;
                return index < bytes.Length && bytes[index++] == decoded;
            }
            foreach (char symbol in compact)
            {
                if (symbol > 0x7ff) return false;
                if (symbol > 127)
                {
                    int escape = (symbol >> 8) & 7;
                    if (escape != 7 && (escape >= Base122Escapes.Length || !MatchesGroup(Base122Escapes[escape])))
                        return false;
                }
                if (!MatchesGroup(symbol & 127)) return false;
            }
            return index == bytes.Length && pending == 0;
        }

        public static void ShareFixedImageSources(List<HtmlNode> nodes, string playgroundPath)
        {
            if (!File.Exists(playgroundPath)) return;
            var configured = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var assets = JObject.Parse(File.ReadAllText(playgroundPath))["assets"] as JObject;
                if (assets == null) return;
                foreach (var field in assets.Properties())
                {
                    var id = (field.Value as JObject)?["id"];
                    if (id == null || (id.Type != JTokenType.String && id.Type != JTokenType.Integer)) return;
                    configured.Add(id.ToString());
                }
            }
            catch (JsonException exception)
            {
                Debug.LogWarning("Keeping individual image sources: " + exception.Message);
                return;
            }

            // Website-configurable images must retain their individual src so
            // replacing one texture there can never also replace another.
            var sources = new Dictionary<string, string>(StringComparer.Ordinal);
            bool shared = false;
            foreach (var node in nodes)
            {
                if (node.TagName != "img" || !node.Attributes.TryGetValue("id", out var id)
                    || !node.Attributes.TryGetValue("src", out var uri)
                    || configured.Contains(Path.GetFileNameWithoutExtension(id))) continue;
                if (!sources.TryGetValue(uri, out string sourceId))
                {
                    sources.Add(uri, id);
                    continue;
                }
                node.Attributes.Remove("src");
                node.Attributes.Add("data-luna-image-source", sourceId);
                shared = true;
            }
            if (!shared) return;
            nodes.Add(HtmlNode.Create("script", new Dictionary<string, string> { ["id"] = "luna-shared-image-sources" },
                "(function(){var images=document.querySelectorAll('img[data-luna-image-source]');" +
                "for(var i=0;i<images.length;i++){var image=images[i];if(!image.hasAttribute('src'))" +
                "image.src=document.getElementById(image.getAttribute('data-luna-image-source')).src;}})();"));
        }
    }
}

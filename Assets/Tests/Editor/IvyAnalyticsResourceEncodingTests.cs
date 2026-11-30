using System.Collections.Generic;
using System.IO;
using System.Linq;
using EditorTool;
using NUnit.Framework;

namespace BlockPuzzle.Tests.Editor
{
    public class IvyAnalyticsResourceEncodingTests
    {
        private string pairedFile;

        [SetUp]
        public void SetUp() => pairedFile = Path.GetTempFileName();

        [TearDown]
        public void TearDown() => File.Delete(pairedFile);

        private const string Game = "decompressString(\"\u0102ABCDEF\", true).then( function( code ) { window.eval( code )";
        private const string Scene = "decompressString(\"ABCDEFG\u0780\", true).then( function( json ) { window.jsons[ \"scene.json\" ]";
        private const string Sound = "decompressArrayBuffer(\"MP3\", true)";

        [Test]
        public void UsesPairedTextConsumersButKeepsTheOriginalBinary()
        {
            string from = Game + ";" + Sound + ";" + Scene;
            string to = from.Replace("true", "false")
                .Replace("\u0102ABCDEF", "FAoMKHEixg==").Replace("ABCDEFG\u0780", "gwocSLGjgA==");
            File.WriteAllText(pairedFile, to);
            string mixed = PlayableHtmlResourceEncoding.UseBase64Text(from, pairedFile);
            Assert.AreEqual(to.Replace("decompressArrayBuffer(\"MP3\", false)", Sound), mixed);

            File.WriteAllText(pairedFile, to.Replace("scene.json", "other.json"));
            Assert.AreEqual(from, PlayableHtmlResourceEncoding.UseBase64Text(from, pairedFile));
            File.WriteAllText(pairedFile, to.Replace("gwocSLGjgA==", "awocSLGjgA=="));
            Assert.AreEqual(from, PlayableHtmlResourceEncoding.UseBase64Text(from, pairedFile));
        }

        [Test]
        public void MissingBase64CompanionKeepsTheWholeCompactFile()
        {
            File.Delete(pairedFile);
            Assert.AreEqual(Game, PlayableHtmlResourceEncoding.UseBase64Text(Game, pairedFile));
        }

        private static HtmlNode Image(string id) => HtmlNode.Create("img", new Dictionary<string, string>
        {
            ["id"] = "assets/bundles/-1/" + id + ".png", ["src"] = "data:image/png;base64,eA=="
        });

        [Test]
        public void ConfigurableImagesRetainIndependentSourcesEvenWhenTheirBytesMatch()
        {
            var nodes = new List<HtmlNode> { Image("30"), Image("31"), Image("32"), Image("33") };
            File.WriteAllText(pairedFile, "{\"assets\":{\"a\":{\"id\":\"30\"},\"b\":{\"id\":32}}}");
            PlayableHtmlResourceEncoding.ShareFixedImageSources(nodes, pairedFile);
            foreach (int index in new[] { 0, 1, 2 })
                Assert.IsTrue(nodes[index].Attributes.ContainsKey("src"));
            Assert.IsFalse(nodes[3].Attributes.ContainsKey("src"));
            Assert.AreEqual(nodes[1].Attributes["id"], nodes[3].Attributes["data-luna-image-source"]);
            Assert.AreEqual("luna-shared-image-sources", nodes.Last().Attributes["id"]);
        }

        [TestCase("{}")]
        [TestCase("{\"assets\":{\"unknown\":{}}}")]
        public void IncompleteAssetManifestPreservesAllIndependentNodes(string manifest)
        {
            var nodes = new List<HtmlNode> { Image("30"), Image("31") };
            File.WriteAllText(pairedFile, manifest);
            PlayableHtmlResourceEncoding.ShareFixedImageSources(nodes, pairedFile);
            Assert.AreEqual(2, nodes.Count);
            Assert.IsTrue(nodes.All(node => node.Attributes.ContainsKey("src")));
        }
    }
}

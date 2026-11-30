using System.IO;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using BlockPuzzle.Configs;
using MechanicPuzzle.Shared;

namespace BlockPuzzle.Tests.Editor
{
    public class MechanicLevelDocumentTests
    {
        [Test]
        public void TargetBoxItemClearDoesNotQueueWholeBoxHit()
        {
            var config = new MechanicLevelConfig();
            config.board[4][2] = new List<int> { MechanicBlockTypes.TargetBox, 1 };
            var board = new MechanicPuzzle.Preview.MechanicBoardRuntime(config);
            var entity = board.GetMultiCellOwnerAt(2, 2);
            Assert.IsNotNull(entity);

            Assert.IsTrue(board.TryConsumeMultiCellClear(2, 2, out _));
            Assert.AreEqual(1, board.ConsumeAnimationRequests().Count,
                "Opening the door still queues its state-change effect.");

            Assert.IsTrue(board.TryConsumeMultiCellClear(2, 2, out _));
            Assert.IsFalse(entity.targetBoxItems[0, 0]);
            Assert.IsTrue(entity.targetBoxItems[1, 0]);
            Assert.IsTrue(entity.targetBoxItems[0, 1]);
            Assert.IsTrue(entity.targetBoxItems[1, 1]);
            Assert.IsEmpty(board.ConsumeAnimationRequests(),
                "Clearing one item must not raise the entire box above surviving items.");
        }

        [Test]
        public void BlockGroupScatterOverridesRoundTripAndDriveRuntimeVariants()
        {
            MechanicLevelDocument document = MechanicLevelDocument.CreateEmpty();
            document.Config.board[2][3] = new List<int> { MechanicBlockTypes.BlockGroup, 1 };
            document.Config.blockGroupScatters.Add(new MechanicBlockGroupScatterConfig
            {
                x = 3,
                y = 2,
                variants = new List<int> { 7, 7, 7, 7 }
            });

            MechanicLevelConfig restored = MechanicJsonCodec.FromJson(document.ToJson());
            Assert.IsEmpty(MechanicValidator.Validate(restored));
            var runtime = new MechanicPuzzle.Preview.MechanicBoardRuntime(restored);
            var scatter = runtime.QueueBlockGroupScatter(3, 5, 1, 1);
            CollectionAssert.AreEqual(new[] { 7, 7, 7, 7 }, scatter.blockVariants);

            restored.blockGroupScatters[0].variants[2] = 8;
            Assert.IsNotEmpty(MechanicValidator.Validate(restored));
        }

        [Test]
        public void QueueBlockGroupColorsOverrideBoardDefaultsForThatInstance()
        {
            var config = new MechanicLevelConfig();
            config.blockGroupScatters.Add(new MechanicBlockGroupScatterConfig
            {
                x = 3, y = 2, variants = new List<int> { 7, 7, 7, 7 }
            });
            var runtime = new MechanicPuzzle.Preview.MechanicBoardRuntime(config);

            var queueScatter = runtime.QueueBlockGroupScatter(3, 5, 1, 1, new[] { 1, 2, 3, 4 });
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, queueScatter.blockVariants);

            var boardScatter = runtime.QueueBlockGroupScatter(3, 5, 1, 1);
            CollectionAssert.AreEqual(new[] { 7, 7, 7, 7 }, boardScatter.blockVariants);
        }

        [Test]
        public void ExistingDocumentAddsBlockGroupOverridesWithoutChangingOtherFields()
        {
            const string json = "{\"board\":[],\"futureField\":{\"keep\":true}}";
            MechanicLevelDocument document = MechanicLevelDocument.FromJson(json);
            Assert.IsNull(JObject.Parse(document.ToJson())["blockGroupScatters"]);
            document.Config.blockGroupScatters.Add(new MechanicBlockGroupScatterConfig
            {
                x = 1,
                y = 2,
                variants = new List<int> { 0, 7, 0, 2 }
            });
            JObject saved = JObject.Parse(document.ToJson());
            Assert.AreEqual(7, saved["blockGroupScatters"][0]["variants"][1].Value<int>());
            Assert.IsTrue(saved["futureField"]["keep"].Value<bool>());
            Assert.IsNull(saved["version"]);
        }

        [Test]
        public void Special4_RoundTripsAllLegacySections()
        {
            TextAsset sample = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/MechanicLevels/special_4.json");
            Assert.NotNull(sample);

            MechanicLevelDocument document = MechanicLevelDocument.FromJson(sample.text);
            Assert.AreEqual(1, document.Config.version);
            Assert.AreEqual(8, document.Config.board.Count);
            Assert.AreEqual(8, document.Config.board[0].Count);
            Assert.AreEqual(4, document.Config.curtains.Count);
            Assert.AreEqual(4, document.Config.blockQueue.Count);

            JObject source = JObject.Parse(sample.text);
            JObject exported = JObject.Parse(document.ToJson());
            Assert.IsTrue(JToken.DeepEquals(source["board"], exported["board"]));
            Assert.IsTrue(JToken.DeepEquals(source["curtains"], exported["curtains"]));
            Assert.IsTrue(JToken.DeepEquals(source["blockQueue"], exported["blockQueue"]));
        }

        [Test]
        public void VersionRoundsIsCheckDieAndUnknownFieldsArePreserved()
        {
            const string json = "{\"version\":999,\"board\":[],\"stepCount\":7,\"target\":{\"mode\":\"collect\",\"values\":[]},\"curtains\":[],\"blockQueue\":[],\"rounds\":[{\"groups\":[{\"rows\":1,\"cols\":1,\"isCheckDie\":true,\"blocks\":[]}]}],\"futureField\":{\"owner\":\"middle-platform\"}}";
            MechanicLevelDocument document = MechanicLevelDocument.FromJson(json);
            Assert.IsTrue(document.HasVersion);
            Assert.IsTrue(document.HasRounds);
            Assert.IsTrue(document.TryGetUniformIsCheckDie(out bool isCheckDie));
            Assert.IsTrue(isCheckDie);

            Assert.IsTrue(document.TrySetIsCheckDie(false));
            JObject exported = JObject.Parse(document.ToJson());
            Assert.AreEqual(999, exported.Value<int>("version"));
            Assert.AreEqual(false, exported["rounds"][0]["groups"][0].Value<bool>("isCheckDie"));
            Assert.AreEqual("middle-platform", exported["futureField"].Value<string>("owner"));
        }

        [Test]
        public void MissingVersionRemainsMissingOnExport()
        {
            const string json = "{\"board\":[],\"target\":{\"values\":[]},\"curtains\":[],\"blockQueue\":[]}";
            MechanicLevelDocument document = MechanicLevelDocument.FromJson(json);
            JObject exported = JObject.Parse(document.ToJson());
            Assert.IsNull(exported["version"]);
        }

        [Test]
        public void OriginalSpecialSamplesKeepExplicitMechanicEntitiesDistinctFromTargets()
        {
            TextAsset special4 = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/MechanicLevels/special_4.json");
            TextAsset special2 = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/MechanicLevels/special_2.json");
            Assert.NotNull(special4);
            Assert.NotNull(special2);

            MechanicLevelConfig special4Config = MechanicJsonCodec.FromJson(special4.text);
            MechanicLevelConfig special2Config = MechanicJsonCodec.FromJson(special2.text);

            // special_4 is the source 1014 sample: it declares 6/11/12 goals,
            // but does not place those entities on the board. The runtime must
            // report this instead of inventing a spawn rule.
            Assert.IsFalse(ContainsBoardType(special4Config, 6));
            Assert.IsFalse(ContainsBoardType(special4Config, 11));
            Assert.IsFalse(ContainsBoardType(special4Config, 12));

            // special_2 is the source control sample proving the protocol's
            // actual representation: TargetBox, rabbit and penguin are
            // explicit board cells.
            Assert.IsTrue(ContainsBoardType(special2Config, 6));
            Assert.IsTrue(ContainsBoardType(special2Config, 11));
            Assert.IsTrue(ContainsBoardType(special2Config, 12));
        }

        [Test]
        public void AllSpecialElementsSample_CoversEverySupportedTypeAndValidates()
        {
            TextAsset sample = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/MechanicLevels/all_special_elements.json");
            Assert.NotNull(sample);

            MechanicLevelConfig config = MechanicJsonCodec.FromJson(sample.text);
            List<string> errors = MechanicValidator.Validate(config);
            Assert.IsEmpty(errors, string.Join(" | ", errors));
            CollectionAssert.AreEqual(
                new[] { 21, 1, 1, 2, 1, 1, 4, 1, 1, 3, 1, 1 },
                config.target.values,
                "The all-elements sample must also exercise the proven client collection-goal chain.");

            var types = new HashSet<int>();
            foreach (var row in config.board)
            {
                foreach (var cell in row)
                {
                    if (cell != null && cell.Count >= 2)
                    {
                        types.Add(cell[0]);
                    }

                    if (cell != null && cell.Count == 4)
                    {
                        types.Add(cell[2]);
                    }
                }
            }

            // Curtains are serialized in their own legacy section rather than as
            // board cells, but they are still a supported mechanic type that the
            // all-elements sample must cover.
            foreach (var curtain in config.curtains)
            {
                if (curtain != null)
                {
                    types.Add(curtain.type);
                }
            }

            foreach (int type in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 20, 21, 22 })
            {
                Assert.IsTrue(types.Contains(type), "Sample is missing mechanism type " + type);
            }
        }

        [Test]
        public void ChallengeLevel_ExplicitQueueColorEncodingIsValid()
        {
            LevelConfig level = AssetDatabase.LoadAssetAtPath<LevelConfig>(
                "Assets/Resources/Config/Level/ChallengeLevel.asset");
            Assert.NotNull(level);

            MechanicLevelConfig config = MechanicJsonCodec.FromJson(level.SpecialMechanicJson);
            List<string> errors = MechanicValidator.Validate(config);
            Assert.IsEmpty(errors, string.Join(" | ", errors));
            Assert.IsTrue(
                config.blockQueue.Exists(matrix => matrix.Exists(row => row.Contains(MechanicBlockDefs.ExplicitFirstNormalColorQueueValue))),
                "ChallengeLevel should retain the explicit Normal variant 1 queue encoding.");
        }

        [Test]
        public void AdjacentCrystalPaths_AreValidatedAsSeparatePaths()
        {
            // Two right-facing crystal paths are allowed to touch: the base of
            // the second path follows the extension of the first one directly.
            // MechanicBoardRuntime builds these as two paths, so validation must
            // not treat the second base as an invalid extension of the first.
            const string json = "{\"version\":1,\"target\":{\"values\":[]},\"board\":[[[ ],[ ],[ ],[ ],[ ],[ ],[ ],[ ]],[[14,2],[14,6],[14,6],[14,6],[14,2],[14,6],[14,6],[14,6]],[[ ],[ ],[ ],[ ],[ ],[ ],[ ],[ ]],[[ ],[ ],[ ],[ ],[ ],[ ],[ ],[ ]],[[ ],[ ],[ ],[ ],[ ],[ ],[ ],[ ]],[[ ],[ ],[ ],[ ],[ ],[ ],[ ],[ ]],[[ ],[ ],[ ],[ ],[ ],[ ],[ ],[ ]],[[ ],[ ],[ ],[ ],[ ],[ ],[ ],[ ]]],\"curtains\":[],\"blockQueue\":[]}";
            MechanicLevelConfig config = MechanicJsonCodec.FromJson(json);

            List<string> errors = MechanicValidator.Validate(config);

            Assert.IsEmpty(errors, string.Join(" | ", errors));
        }

        [Test]
        public void PerpendicularCrystalPaths_TouchWithoutSharingACell()
        {
            var config = new MechanicLevelConfig();
            config.board = new List<List<List<int>>>();
            for (int y = 0; y < 8; y++)
            {
                var row = new List<List<int>>();
                for (int x = 0; x < 8; x++) row.Add(new List<int>());
                config.board.Add(row);
            }

            // The up-facing path ends at (3,3). The left-facing path starts
            // at (7,3) and stops beside it at (4,3), without a shared cell.
            config.board[7][3] = new List<int> { MechanicBlockTypes.Crystal, 1 };
            for (int y = 3; y <= 6; y++)
                config.board[y][3] = new List<int> { MechanicBlockTypes.Crystal, 5 };
            config.board[3][7] = new List<int> { MechanicBlockTypes.Crystal, 4 };
            for (int x = 4; x <= 6; x++)
                config.board[3][x] = new List<int> { MechanicBlockTypes.Crystal, 8 };

            Assert.IsEmpty(MechanicValidator.Validate(config));
            var runtime = new MechanicPuzzle.Preview.MechanicBoardRuntime(config);
            Assert.AreEqual(2, new List<MechanicPuzzle.Preview.MechanicCrystalPathEntity>(runtime.CrystalPathEntities).Count);

            // An extension that no base owns must still fail validation.
            config.board[1][1] = new List<int> { MechanicBlockTypes.Crystal, 8 };
            Assert.IsTrue(MechanicValidator.Validate(config).Exists(error => error.Contains("not connected")));
        }

        [Test]
        public void BirdNestCatVariantUsesClientBirdNestGoalBucket()
        {
            var counter = new MechanicPuzzle.Preview.MechanicTargetCounter(new MechanicTargetConfig
            {
                values = new List<int> { MechanicBlockTypes.BirdNest, 1, 1 }
            });

            counter.Collect(MechanicBlockTypes.BirdNest, 5);

            Assert.IsTrue(counter.IsComplete(), "The one-cell 9_5 cat must satisfy the client's 9_1 BirdNest goal.");
        }

        [Test]
        public void MigratedMechanicAssets_HaveClosedSerializedReferences()
        {
            BlockPuzzle.Editor.MechanicAssetValidationReport report =
                BlockPuzzle.Editor.MechanicAssetIntegrityValidator.Validate();

            Assert.IsTrue(report.IsValid, report.ToString());
        }

        [Test]
        public void AllSpecialElementsSample_HasRenderableRegistryBindingForEveryConfiguredVariant()
        {
            TextAsset sample = AssetDatabase.LoadAssetAtPath<TextAsset>(
                "Assets/Resources/MechanicLevels/all_special_elements.json");
            MechanicPuzzle.Preview.MechanicVisualRegistry registry =
                AssetDatabase.LoadAssetAtPath<MechanicPuzzle.Preview.MechanicVisualRegistry>(
                    "Assets/Resources/Config/Mechanic/MechanicVisualRegistry.asset");

            Assert.NotNull(sample);
            Assert.NotNull(registry);

            MechanicLevelConfig config = MechanicJsonCodec.FromJson(sample.text);
            var variants = new HashSet<string>();
            foreach (var row in config.board)
            {
                foreach (var cell in row)
                {
                    if (cell == null || cell.Count < 2)
                    {
                        continue;
                    }

                    variants.Add(cell[0] + ":" + cell[1]);
                    if (cell.Count == 4)
                    {
                        variants.Add(cell[2] + ":" + cell[3]);
                    }
                }
            }

            foreach (var curtain in config.curtains)
            {
                variants.Add(curtain.type + ":" + curtain.variant);
            }

            foreach (string key in variants)
            {
                string[] parts = key.Split(':');
                int type = int.Parse(parts[0]);
                int variant = int.Parse(parts[1]);
                Assert.IsTrue(registry.TryGetBinding(type, variant, out var binding),
                    "Missing visual binding for " + key);
                Assert.IsTrue(binding.boardSprite != null || binding.spinePrefab != null,
                    "Binding has no renderable board visual for " + key);
            }
        }

        [Test]
        public void RepeatedMultiCellLegacyCells_CollapseToJsonAnchor()
        {
            const string json = "{\"version\":1,\"target\":{\"values\":[]},\"board\":[[[ ],[ ],[ ],[ ],[ ],[ ],[ ],[ ]],[[8,11],[ ],[ ],[ ],[ ],[ ],[ ],[ ]],[[8,11],[ ],[ ],[ ],[ ],[ ],[ ],[ ]],[[8,11],[ ],[ ],[ ],[ ],[ ],[ ],[ ]],[[8,11],[ ],[ ],[ ],[ ],[ ],[ ],[ ]],[[8,11],[ ],[ ],[ ],[ ],[ ],[ ],[ ]],[[ ],[ ],[ ],[ ],[ ],[ ],[ ],[ ]],[[ ],[ ],[ ],[ ],[ ],[ ],[ ],[ ]]],\"curtains\":[],\"blockQueue\":[]}";
            MechanicLevelConfig config = MechanicJsonCodec.FromJson(json);

            Assert.AreEqual(8, config.board[1][0][0]);
            Assert.AreEqual(11, config.board[1][0][1]);
            for (int jsonY = 2; jsonY <= 5; jsonY++)
            {
                Assert.IsEmpty(config.board[jsonY][0], "Repeated CupHolder cell was not collapsed at row " + jsonY);
            }
        }

        private static bool ContainsBoardType(MechanicLevelConfig config, int type)
        {
            if (config?.board == null)
                return false;

            foreach (var row in config.board)
            {
                if (row == null)
                    continue;

                foreach (var cell in row)
                {
                    if (cell != null && cell.Count > 0 && cell[0] == type)
                        return true;

                    if (cell != null && cell.Count > 2 && cell[2] == type)
                        return true;
                }
            }

            return false;
        }
    }
}

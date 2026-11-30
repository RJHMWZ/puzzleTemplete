using NUnit.Framework;
using System.IO;
using UnityEngine;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Systems;
using MechanicPuzzle.Preview;
using MechanicPuzzle.Shared;

public class ExternalPreviewConfigAdapterTests
{
    private LevelConfig source;
    private GridConfig sourceGrid;
    private BlockTypeCollection sourceTypes;
    private ShapeLibrary sourceShapeLibrary;

    [SetUp]
    public void SetUp()
    {
        sourceShapeLibrary = null;
        source = ScriptableObject.CreateInstance<LevelConfig>();
        sourceGrid = ScriptableObject.CreateInstance<GridConfig>();
        sourceTypes = ScriptableObject.CreateInstance<BlockTypeCollection>();
        sourceTypes.BlockTypes.Add(new BlockTypeData { TypeId = "Blue", Color = Color.blue });
        source.BlockTypeCollection = sourceTypes;
        source.GridConfigs = new[]
        {
            new GridConfigEntry
            {
                SlotId = "Main", LayoutIndex = 0, Config = sourceGrid,
                InitialBlocks = new InitialBlockData[0]
            }
        };
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(source);
        Object.DestroyImmediate(sourceGrid);
        Object.DestroyImmediate(sourceTypes);
        if (sourceShapeLibrary != null)
            Object.DestroyImmediate(sourceShapeLibrary);
    }

    [Test]
    public void BoardJson_ClonesAndFlipsCoordinatesWithoutMutatingSource()
    {
        const string json = "{\"version\":4,\"board\":{\"rows\":4,\"cols\":5,\"blocks\":[{\"row\":0,\"col\":1,\"kind\":\"Normal\",\"colorIndex\":0}]}}";
        ExternalShapeRoundQueue queue;

        LevelConfig runtime = ExternalPreviewConfigAdapter.Build(source, json, null, out queue);

        Assert.AreNotSame(source, runtime);
        Assert.AreNotSame(sourceGrid, runtime.GridConfigs[0].Config);
        Assert.AreEqual(5, runtime.GridConfigs[0].Config.Width);
        Assert.AreEqual(4, runtime.GridConfigs[0].Config.Height);
        Assert.AreEqual(new Vector2Int(1, 3), runtime.GridConfigs[0].InitialBlocks[0].Position);
        Assert.AreEqual(10, sourceGrid.Width);
        Assert.IsNull(queue);
        Object.DestroyImmediate(runtime.GridConfigs[0].Config);
        Object.DestroyImmediate(runtime.BlockTypeCollection);
        Object.DestroyImmediate(runtime);
    }

    [Test]
    public void DisplayColor_UsesChallengeLevelCollectionColorForBuiltInType()
    {
        Color authored = new Color(0.11f, 0.72f, 0.91f, 1f);
        var type = new BlockTypeData { TypeId = "Blue", Color = authored };

        Assert.AreEqual(authored, ExternalBlockTypeResolver.GetDisplayColor(type));
    }

    [Test]
    public void GridSlots_PreserveSerializedOrderForCandidateAlignment()
    {
        var secondGrid = ScriptableObject.CreateInstance<GridConfig>();
        source.GridConfigs = new[]
        {
            new GridConfigEntry { SlotId = "C", LayoutIndex = 0, Config = sourceGrid },
            new GridConfigEntry { SlotId = "B", LayoutIndex = 0, Config = secondGrid },
            new GridConfigEntry { SlotId = "C", LayoutIndex = 1, Config = sourceGrid }
        };

        CollectionAssert.AreEqual(new[] { "C", "B" }, source.GetAllSlotIds());
        var initialGrids = source.GetAllInitialGrids();
        Assert.AreEqual(2, initialGrids.Count);
        Assert.AreEqual("C", initialGrids[0].SlotId);
        Assert.AreEqual("B", initialGrids[1].SlotId);

        Object.DestroyImmediate(secondGrid);
    }

    [Test]
    public void RuntimeCollection_PreservesAuthoredColorWhenManagerSuppliesSprite()
    {
        Color authored = new Color(0.18f, 0.63f, 0.86f, 1f);
        sourceTypes.BlockTypes[0].Color = authored;

        var managerObject = new GameObject("ConfigManagerTest");
        var manager = managerObject.AddComponent<Manager.ConfigManager>();
        var texture = new Texture2D(1, 1);
        manager.BlueBlockPic = texture;

        BlockTypeCollection runtimeCollection = ExternalBlockTypeResolver.CloneAndCompleteCollection(sourceTypes, manager);

        Assert.AreEqual(authored, runtimeCollection.GetType("Blue").Color);

        if (!ReferenceEquals(runtimeCollection, sourceTypes))
        {
            Object.DestroyImmediate(runtimeCollection);
        }
        Object.DestroyImmediate(texture);
        Object.DestroyImmediate(managerObject);
    }

    [Test]
    public void MechanicNormalVisual_UsesPaletteColorInsteadOfRegistryVisualIdColor()
    {
        Color authored = new Color(0.92f, 0.17f, 0.44f, 1f);
        // MechanicVisualRegistry variant 1 is the client's yellow palette
        // entry, not the ordinary red entry used by the modern adapter.
        sourceTypes.BlockTypes.Add(new BlockTypeData { TypeId = "Yellow", Color = authored });

        var registry = ScriptableObject.CreateInstance<MechanicVisualRegistry>();
        registry.bindings.Add(new MechanicVisualBinding
        {
            type = MechanicBlockTypes.Normal,
            variant = 1,
            blockTypeId = "1_1"
        });

        BlockTypeData resolved = MechanicVisualResolver.CreateBlockTypeData(
            registry,
            source,
            MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Normal, 1));

        Assert.NotNull(resolved);
        Assert.AreEqual("1_1", resolved.TypeId);
        Assert.AreEqual(authored, resolved.Color);

        var shape = MechanicProjectAdapter.CreateShapeFromQueueCells(
            new[] { new MechanicQueueCell(0, 0, 1) },
            source,
            1,
            registry);
        Assert.NotNull(shape);
        Assert.AreEqual(authored, shape.Blocks[0].Type.Color);

        // The two colours allowed for ChallengeLevel candidates must use the
        // same registry/editor variants as the initial board: 2=green and
        // 6=orange. This catches the old 2=yellow / 6=purple permutation.
        sourceTypes.BlockTypes.Add(new BlockTypeData { TypeId = "Green", Color = Color.green });
        sourceTypes.BlockTypes.Add(new BlockTypeData { TypeId = "Orange", Color = new Color(1f, 0.5f, 0.1f) });
        registry.bindings.Add(new MechanicVisualBinding
        {
            type = MechanicBlockTypes.Normal,
            variant = 2,
            blockTypeId = "1_2"
        });
        registry.bindings.Add(new MechanicVisualBinding
        {
            type = MechanicBlockTypes.Normal,
            variant = 6,
            blockTypeId = "1_6"
        });
        BlockTypeData green = MechanicVisualResolver.CreateBlockTypeData(
            registry,
            source,
            MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Normal, 2));
        BlockTypeData orangePalette = MechanicVisualResolver.CreateBlockTypeData(
            registry,
            source,
            MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Normal, 6));
        Assert.AreEqual(Color.green, green.Color);
        Assert.AreEqual(new Color(1f, 0.5f, 0.1f), orangePalette.Color);

        // A valid legacy queue variant must receive a colour even when a
        // collection binding is absent; the protocol fallback must never leave
        // a normal candidate white.
        registry.bindings.Add(new MechanicVisualBinding
        {
            type = MechanicBlockTypes.Normal,
            variant = 5,
            blockTypeId = "1_5"
        });
        BlockTypeData orange = MechanicVisualResolver.CreateBlockTypeData(
            registry,
            source,
            MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Normal, 5));
        Assert.NotNull(orange);
        Assert.AreNotEqual(Color.white, orange.Color);

        Object.DestroyImmediate(registry);
    }

    [TestCase(1)]
    [TestCase(5)]
    [TestCase(999)]
    public void AnyVersion_WithCompatibleFields_IsAccepted(int version)
    {
        string json = $"{{\"version\":{version},\"board\":{{\"rows\":3,\"cols\":4,\"blocks\":[]}}}}";
        ExternalShapeRoundQueue queue;

        LevelConfig runtime = ExternalPreviewConfigAdapter.Build(source, json, null, out queue);

        Assert.AreEqual(4, runtime.GridConfigs[0].Config.Width);
        Assert.AreEqual(3, runtime.GridConfigs[0].Config.Height);
        Object.DestroyImmediate(runtime.GridConfigs[0].Config);
        Object.DestroyImmediate(runtime.BlockTypeCollection);
        Object.DestroyImmediate(runtime);
    }

    [Test]
    public void MissingVersion_WithCompatibleFields_IsAccepted()
    {
        const string json = "{\"board\":{\"rows\":2,\"cols\":3,\"blocks\":[]}}";
        ExternalShapeRoundQueue queue;

        LevelConfig runtime = ExternalPreviewConfigAdapter.Build(source, json, null, out queue);

        Assert.AreEqual(3, runtime.GridConfigs[0].Config.Width);
        Assert.AreEqual(2, runtime.GridConfigs[0].Config.Height);
        Object.DestroyImmediate(runtime.GridConfigs[0].Config);
        Object.DestroyImmediate(runtime.BlockTypeCollection);
        Object.DestroyImmediate(runtime);
    }

    [Test]
    public void RoundsJson_PreservesEmptySlotAndWaitsForIssuedShapes()
    {
        const string json = "{\"version\":4,\"rounds\":[{\"groups\":[{\"rows\":2,\"cols\":2,\"blocks\":[{\"row\":0,\"col\":0,\"kind\":\"Normal\",\"colorIndex\":0},{\"row\":1,\"col\":0,\"kind\":\"Normal\",\"colorIndex\":0}]},{\"rows\":1,\"cols\":1,\"blocks\":[]},{\"rows\":1,\"cols\":1,\"blocks\":[{\"row\":0,\"col\":0,\"kind\":\"Normal\",\"colorIndex\":0}]}]},{\"groups\":[{\"rows\":1,\"cols\":1,\"blocks\":[{\"row\":0,\"col\":0,\"kind\":\"Normal\",\"colorIndex\":0}]},{\"rows\":1,\"cols\":1,\"blocks\":[]},{\"rows\":1,\"cols\":1,\"blocks\":[]}]}]}";
        ExternalShapeRoundQueue queue;
        LevelConfig runtime = ExternalPreviewConfigAdapter.Build(source, json, null, out queue);

        Assert.IsTrue(queue.TryTakeNextSlot(out var first));
        Assert.AreEqual(new Vector2Int(0, 1), first.GetRotatedOffsets()[0]);
        Assert.IsTrue(queue.TryTakeNextSlot(out var empty));
        Assert.IsNull(empty);
        Assert.IsTrue(queue.TryTakeNextSlot(out var third));
        Assert.NotNull(third);
        Assert.IsFalse(queue.TryTakeNextSlot(out _));

        queue.OnShapePlaced();
        queue.OnShapePlaced();
        Assert.IsFalse(queue.TryTakeNextSlot(out _));
        queue.OnShapePlaced();
        Assert.IsTrue(queue.TryTakeNextSlot(out var nextRound));
        Assert.NotNull(nextRound);

        Object.DestroyImmediate(runtime.BlockTypeCollection);
        Object.DestroyImmediate(runtime);
    }

    [Test]
    public void ChallengeLevelRounds_UseOneGreenOrOrangeColourPerCandidate()
    {
        source.name = "ChallengeLevel";
        sourceTypes.BlockTypes.Add(new BlockTypeData { TypeId = "Green", Color = Color.green });
        sourceTypes.BlockTypes.Add(new BlockTypeData { TypeId = "Orange", Color = new Color(1f, 0.5f, 0.1f) });

        const string json = "{\"rounds\":[{\"groups\":[{\"rows\":2,\"cols\":2,\"blocks\":[{\"row\":0,\"col\":0,\"kind\":\"Normal\",\"colorIndex\":2},{\"row\":0,\"col\":1,\"kind\":\"Normal\",\"colorIndex\":3},{\"row\":1,\"col\":0,\"kind\":\"Normal\",\"colorIndex\":5},{\"row\":1,\"col\":1,\"kind\":\"Normal\",\"colorIndex\":6}]},{\"rows\":1,\"cols\":1,\"blocks\":[]},{\"rows\":1,\"cols\":1,\"blocks\":[]}]}]}";
        ExternalShapeRoundQueue queue;
        LevelConfig runtime = ExternalPreviewConfigAdapter.Build(source, json, null, out queue);

        Assert.NotNull(queue);
        Assert.IsTrue(queue.TryTakeNextSlot(out var shape));
        Assert.NotNull(shape);
        Assert.IsTrue(shape.Blocks[0].Type.TypeId == "Green" || shape.Blocks[0].Type.TypeId == "Orange");
        for (int i = 1; i < shape.Blocks.Length; i++)
            Assert.AreEqual(shape.Blocks[0].Type.TypeId, shape.Blocks[i].Type.TypeId);

        Object.DestroyImmediate(runtime.GridConfigs[0].Config);
        Object.DestroyImmediate(runtime.BlockTypeCollection);
        Object.DestroyImmediate(runtime);
    }

    [Test]
    public void ChallengeShapeFactory_UsesConfiguredRandomPoolAndAppliesSpecialInjection()
    {
        source.name = "ChallengeLevel";
        sourceTypes.BlockTypes.Add(new BlockTypeData { TypeId = "Green", Color = Color.green });
        sourceTypes.BlockTypes.Add(new BlockTypeData { TypeId = "Orange", Color = new Color(1f, 0.5f, 0.1f) });
        sourceTypes.BlockTypes.Add(new BlockTypeData { TypeId = "TargetBlock_red", Color = Color.red });

        sourceShapeLibrary = ScriptableObject.CreateInstance<ShapeLibrary>();
        sourceShapeLibrary.Templates = new[]
        {
            new ShapeTemplate
            {
                TemplateId = "Pair",
                Offsets = new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) }
            }
        };
        source.ShapeLibrary = sourceShapeLibrary;

        var variant = new ShapeVariant
        {
            VariantId = "Pair_Random",
            TemplateId = "Pair",
            ColorMode = ShapeColorMode.RandomPerBlock,
            RandomColorPool = new[] { "Blue" },
            SpecialBlocks = new[]
            {
                new SpecialBlockConfig { BlockTypeId = "TargetBlock_red", Count = 3, Chance = 1f }
            }
        };

        var normalVariant = new ShapeVariant
        {
            VariantId = "Pair_Random_Normal",
            TemplateId = "Pair",
            ColorMode = ShapeColorMode.RandomPerBlock,
            RandomColorPool = new[] { "Blue" }
        };
        Shape normalShape = new ShapeFactory(source, null).CreateFromVariant(normalVariant);
        Assert.NotNull(normalShape);
        for (int i = 0; i < normalShape.Blocks.Length; i++)
            Assert.AreEqual("Blue", normalShape.Blocks[i].Type.TypeId);

        Shape shape = new ShapeFactory(source, null).CreateFromVariant(variant);

        Assert.NotNull(shape);
        for (int i = 0; i < shape.Blocks.Length; i++)
            Assert.AreEqual("TargetBlock_red", shape.Blocks[i].Type.TypeId);
    }

    [Test]
    public void InvalidBoardJson_FallsBackToTemplateBoardOnly()
    {
        ExternalShapeRoundQueue queue;
        LevelConfig runtime = ExternalPreviewConfigAdapter.Build(source, "{bad json", null, out queue);

        Assert.AreSame(sourceGrid, runtime.GridConfigs[0].Config);
        Assert.AreEqual(10, runtime.GridConfigs[0].Config.Width);
        Object.DestroyImmediate(runtime.BlockTypeCollection);
        Object.DestroyImmediate(runtime);
    }

    [Test]
    public void CombinedEnvelopeAndNamedResourceAlias_AreSupportedFromOneField()
    {
        const string json = "{\"version\":4,\"board\":{\"rows\":8,\"cols\":8,\"blocks\":[{\"row\":0,\"col\":0,\"kind\":\"Normal\",\"colorIndex\":0,\"resourceId\":\"normal_cheng\"}]},\"rounds\":[{\"groups\":[{\"rows\":5,\"cols\":5,\"blocks\":[{\"row\":0,\"col\":0,\"kind\":\"Normal\",\"colorIndex\":0,\"resourceId\":\"normal_cheng\"}]},{\"rows\":5,\"cols\":5,\"blocks\":[]},{\"rows\":5,\"cols\":5,\"blocks\":[]}]}]}";
        ExternalShapeRoundQueue queue;

        LevelConfig runtime = ExternalPreviewConfigAdapter.Build(source, json, null, out queue);

        Assert.AreEqual("Orange", runtime.GridConfigs[0].InitialBlocks[0].BlockTypeId);
        Assert.NotNull(queue);
        Assert.IsTrue(queue.TryTakeNextSlot(out var shape));
        Assert.AreEqual("Orange", shape.Blocks[0].Type.TypeId);
        Object.DestroyImmediate(runtime.GridConfigs[0].Config);
        Object.DestroyImmediate(runtime.BlockTypeCollection);
        Object.DestroyImmediate(runtime);
    }

    [Test]
    public void TargetBlockBoard_ResolvesExactIdentityAndInjectsCollectionGoal()
    {
        const string json = "{\"version\":5,\"board\":{\"rows\":3,\"cols\":3,\"blocks\":[{\"row\":0,\"col\":0,\"kind\":\"TargetBlock\",\"colorIndex\":2,\"resourceId\":\"TargetBlock_red\"}]},\"rounds\":[{\"groups\":[{\"rows\":1,\"cols\":1,\"blocks\":[{\"row\":0,\"col\":0,\"kind\":\"TargetBlock\",\"colorIndex\":2,\"resourceId\":\"TargetBlock_red\"}]},{\"rows\":1,\"cols\":1,\"blocks\":[]},{\"rows\":1,\"cols\":1,\"blocks\":[]}]}],\"collectionGoals\":[{\"blockTypeId\":\"TargetBlock_red\",\"requiredCount\":1}]}";
        ExternalShapeRoundQueue queue;

        LevelConfig runtime = ExternalPreviewConfigAdapter.Build(source, json, null, out queue);

        var targetType = runtime.BlockTypeCollection.GetType("TargetBlock_red");
        Assert.NotNull(targetType);
        Assert.NotNull(targetType.Sprite);
        Assert.AreEqual("TargetBlock_red", runtime.GridConfigs[0].InitialBlocks[0].BlockTypeId);
        Assert.AreEqual(1, runtime.CollectionGoals.Length);
        Assert.AreEqual("TargetBlock_red", runtime.CollectionGoals[0].BlockTypeId);
        Assert.AreEqual(1, runtime.CollectionGoals[0].RequiredCount);
        Assert.IsNull(source.CollectionGoals);
        Assert.NotNull(queue);
        Assert.IsTrue(queue.TryTakeNextSlot(out var targetShape));
        Assert.NotNull(targetShape);
        Assert.AreEqual("TargetBlock_red", targetShape.Blocks[0].Type.TypeId);

        Object.DestroyImmediate(runtime.GridConfigs[0].Config);
        Object.DestroyImmediate(runtime.BlockTypeCollection);
        Object.DestroyImmediate(runtime);
    }

    [Test]
    public void InvalidTargetBlockResource_DoesNotFallbackToNormal()
    {
        const string json = "{\"board\":{\"rows\":2,\"cols\":2,\"blocks\":[{\"row\":0,\"col\":0,\"kind\":\"TargetBlock\",\"colorIndex\":2,\"resourceId\":\"TargetBlock_missing\"}]}}";
        ExternalShapeRoundQueue queue;

        Assert.Throws<System.InvalidOperationException>(() =>
            ExternalPreviewConfigAdapter.Build(source, json, null, out queue));
    }

    [Test]
    public void UnsupportedMechanismKind_FailsClosedInsteadOfSkippingOrFallingBack()
    {
        const string json = "{\"board\":{\"rows\":2,\"cols\":2,\"blocks\":[{\"row\":0,\"col\":0,\"kind\":\"GiftBox\",\"colorIndex\":0,\"resourceId\":\"5-1\"}]}}";
        ExternalShapeRoundQueue queue;

        var exception = Assert.Throws<System.InvalidOperationException>(() =>
            ExternalPreviewConfigAdapter.Build(source, json, null, out queue));

        StringAssert.Contains("Unsupported block kind", exception.Message);
        StringAssert.Contains("GiftBox", exception.Message);
    }

    [Test]
    public void UnknownCollectionGoal_DoesNotFallbackToTemplateGoals()
    {
        source.CollectionGoals = new[]
        {
            new CollectionGoal { BlockTypeId = "Blue", RequiredCount = 3 }
        };
        const string json = "{\"board\":{\"rows\":2,\"cols\":2,\"blocks\":[]},\"collectionGoals\":[{\"blockTypeId\":\"TargetBlock_missing\",\"requiredCount\":1}]}";
        ExternalShapeRoundQueue queue;

        Assert.Throws<System.InvalidOperationException>(() =>
            ExternalPreviewConfigAdapter.Build(source, json, null, out queue));
    }

    [Test]
    public void ExplicitEmptyCollectionGoals_ClearOnlyRuntimeGoals()
    {
        source.CollectionGoals = new[]
        {
            new CollectionGoal { BlockTypeId = "Blue", RequiredCount = 3 }
        };
        const string json = "{\"board\":{\"rows\":2,\"cols\":2,\"blocks\":[]},\"collectionGoals\":[]}";
        ExternalShapeRoundQueue queue;

        LevelConfig runtime = ExternalPreviewConfigAdapter.Build(source, json, null, out queue);

        Assert.NotNull(runtime.CollectionGoals);
        Assert.AreEqual(0, runtime.CollectionGoals.Length);
        Assert.AreEqual(1, source.CollectionGoals.Length);
        Object.DestroyImmediate(runtime.GridConfigs[0].Config);
        Object.DestroyImmediate(runtime.BlockTypeCollection);
        Object.DestroyImmediate(runtime);
    }

    [Test]
    public void IsCheckDieOnlyChangesDtoAndDoesNotChangeNormalRuntimeOutput()
    {
        const string prefix = "{\"board\":{\"rows\":2,\"cols\":2,\"blocks\":[]},\"rounds\":[{\"groups\":[{\"rows\":1,\"cols\":1,\"isCheckDie\":";
        const string suffix = ",\"blocks\":[{\"row\":0,\"col\":0,\"kind\":\"Normal\",\"colorIndex\":0}]},{\"rows\":1,\"cols\":1,\"blocks\":[]},{\"rows\":1,\"cols\":1,\"blocks\":[]}]}]}";
        ExternalShapeRoundQueue trueQueue;
        ExternalShapeRoundQueue falseQueue;

        LevelConfig trueRuntime = ExternalPreviewConfigAdapter.Build(source, prefix + "true" + suffix, null, out trueQueue);
        LevelConfig falseRuntime = ExternalPreviewConfigAdapter.Build(source, prefix + "false" + suffix, null, out falseQueue);

        Assert.NotNull(trueQueue);
        Assert.NotNull(falseQueue);
        Assert.IsTrue(trueQueue.TryTakeNextSlot(out var trueShape));
        Assert.IsTrue(falseQueue.TryTakeNextSlot(out var falseShape));
        Assert.AreEqual(trueShape.Blocks.Length, falseShape.Blocks.Length);
        Assert.AreEqual(trueShape.Blocks[0].Type.TypeId, falseShape.Blocks[0].Type.TypeId);
        Assert.AreEqual(trueRuntime.GridConfigs[0].InitialBlocks.Length, falseRuntime.GridConfigs[0].InitialBlocks.Length);
        Assert.AreEqual(trueRuntime.GridConfigs[0].Config.Width, falseRuntime.GridConfigs[0].Config.Width);
        Assert.AreEqual(trueRuntime.GridConfigs[0].Config.Height, falseRuntime.GridConfigs[0].Config.Height);

        Object.DestroyImmediate(trueRuntime.GridConfigs[0].Config);
        Object.DestroyImmediate(trueRuntime.BlockTypeCollection);
        Object.DestroyImmediate(trueRuntime);
        Object.DestroyImmediate(falseRuntime.GridConfigs[0].Config);
        Object.DestroyImmediate(falseRuntime.BlockTypeCollection);
        Object.DestroyImmediate(falseRuntime);
    }

    [Test]
    public void LegacyMechanicJson_IsRoutedToClientBridge_AndModernEnvelopeIsNot()
    {
        const string legacy = "{\"version\":5,\"board\":[[]]}";
        const string modern = "{\"version\":5,\"board\":{\"rows\":8,\"cols\":8,\"blocks\":[]}}";

        Assert.IsTrue(MechanicPreviewBridge.IsLegacyMechanicJson(legacy));
        Assert.IsFalse(MechanicPreviewBridge.IsLegacyMechanicJson(modern));
        Assert.IsFalse(MechanicPreviewBridge.IsLegacyMechanicJson(null));
    }

    [Test]
    public void ImportedClientMechanicSample_DeserializesAndValidates()
    {
        string path = Path.Combine(Application.dataPath, "Resources", "MechanicLevels", "demo_level.json");
        Assert.IsTrue(File.Exists(path), "Expected migrated client sample at " + path);

        MechanicLevelConfig config = MechanicJsonCodec.FromJson(File.ReadAllText(path));
        var errors = MechanicValidator.Validate(config);

        Assert.IsNotNull(config);
        Assert.AreEqual(8, config.board.Count);
        Assert.AreEqual(8, config.board[0].Count);
        Assert.IsEmpty(errors, string.Join(" | ", errors));
        Assert.IsNotEmpty(config.curtains);
        Assert.IsNotEmpty(config.blockQueue);
    }

    [Test]
    public void ImportedClientMechanicTypeCodes_AreExplicitlySupported()
    {
        int[] clientTypeCodes = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 20, 21, 22 };
        foreach (int typeCode in clientTypeCodes)
        {
            Assert.IsTrue(MechanicBlockTypes.IsSupported(typeCode), "Missing client mechanism type code " + typeCode);
        }
    }

    [Test]
    public void ImportedMechanicPrefabs_UsePuzzleTemplateSpineAdapter()
    {
        const string legacySpineEffectPlayerGuid = "29189d4ca6c375247b752662b088af0f";
        const string targetAdapterGuid = "f6a22f2e9c8a4d2f9b4b5e6c7d8e9f01";
        string[] prefabPaths =
        {
            Path.Combine(Application.dataPath, "Effect prefabs", "block", "ice.prefab"),
            Path.Combine(Application.dataPath, "Effect prefabs", "block", "rabbit.prefab"),
            Path.Combine(Application.dataPath, "Effect prefabs", "lineclear", "lineclear.prefab"),
            Path.Combine(Application.dataPath, "Effect prefabs", "lineclear", "lineclear2.prefab")
        };

        foreach (string path in prefabPaths)
        {
            Assert.IsTrue(File.Exists(path), "Expected migrated prefab at " + path);
            string text = File.ReadAllText(path);
            Assert.IsFalse(text.Contains(legacySpineEffectPlayerGuid), "Legacy client script reference remains in " + path);
            Assert.IsTrue(text.Contains(targetAdapterGuid), "PuzzleTemplate adapter is not attached to " + path);
        }
    }

    [Test]
    public void UnknownResources_UseDistinctUnusedTypesAndAreNotSkipped()
    {
        const string json = "{\"version\":4,\"board\":{\"rows\":3,\"cols\":3,\"blocks\":[{\"row\":0,\"col\":0,\"kind\":\"Normal\",\"colorIndex\":26,\"resourceId\":\"normal_image_2\"},{\"row\":0,\"col\":1,\"kind\":\"Normal\",\"colorIndex\":26,\"resourceId\":\"normal_image_2\"},{\"row\":0,\"col\":2,\"kind\":\"Normal\",\"colorIndex\":8,\"resourceId\":\"normal_k9\"}]},\"rounds\":[]}";
        ExternalShapeRoundQueue queue;

        LevelConfig runtime = ExternalPreviewConfigAdapter.Build(source, json, null, out queue);

        Assert.AreEqual(3, runtime.GridConfigs[0].InitialBlocks.Length);
        Assert.AreEqual(runtime.GridConfigs[0].InitialBlocks[0].BlockTypeId, runtime.GridConfigs[0].InitialBlocks[1].BlockTypeId);
        Assert.AreNotEqual(runtime.GridConfigs[0].InitialBlocks[0].BlockTypeId, runtime.GridConfigs[0].InitialBlocks[2].BlockTypeId);
        Object.DestroyImmediate(runtime.GridConfigs[0].Config);
        Object.DestroyImmediate(runtime.BlockTypeCollection);
        Object.DestroyImmediate(runtime);
    }
}

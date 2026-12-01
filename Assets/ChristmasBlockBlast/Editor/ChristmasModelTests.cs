using System;
using System.Linq;
using System.Collections.Generic;
using BlockPuzzle.Systems;
using NUnit.Framework;
using UnityEngine;

namespace ChristmasBlockBlast.Editor
{
    public sealed class ChristmasModelTests
    {
        [Test] public void CollectionAnalyticsCountsOnlyNeededItemsAndReportsProgressBeforeWin()
        {
            var events = new List<string>();
            var analytics = new IvyPlayableAnalytics(events.Add);
            var targets = new CollectTargetController(0, 1, 2, 6);
            analytics.Configure(IvyAnalyticsProgressMode.CollectionGoals, 8);
            analytics.IvyChallengeStarted();
            for (int i = 0; i < 10; i++)
            {
                targets.Collect(0); targets.Collect(7);
                analytics.UpdateProgress(8 - targets.Remaining.Sum());
            }
            CollectionAssert.AreEqual(new[] { "IvyChallengeStarted", "IvyChallengePass25" }, events);
            Assert.IsFalse(targets.Complete, "Excess of one item must not replace the other goal.");
            for (int i = 0; i < 6; i++)
            {
                targets.Collect(1);
                analytics.UpdateProgress(8 - targets.Remaining.Sum());
            }
            Assert.IsTrue(targets.Complete);
            analytics.IvyChallengeSolved(); analytics.IvyChallengeFailed();
            CollectionAssert.AreEqual(new[] { "IvyChallengeStarted", "IvyChallengePass25", "IvyChallengePass50", "IvyChallengePass75", "IvyChallengeSolved" }, events);
            analytics.BeginRound();
            analytics.Configure(IvyAnalyticsProgressMode.CollectionGoals, 30);
            analytics.IvyChallengeStarted();
            analytics.UpdateProgress(7);
            Assert.AreEqual(1, events.Count(e => e == "IvyChallengePass25"));
            analytics.UpdateProgress(8);
            Assert.AreEqual(2, events.Count(e => e == "IvyChallengePass25"));
            Assert.IsFalse(events.Contains("IvyChallengeRetry"));
        }
        [Test] public void InitialBoardAndThreePresetTraysMatchReference()
        {
            var board = new BoardController(); board.Prefill(); Assert.AreEqual(48, board.EmptyCount);
            foreach (var cell in ShapeLibrary.Prefill) Assert.AreEqual(7, board.Skins[cell.X, cell.Y]);
            Assert.AreEqual(44, ShapeLibrary.Shapes.Count);
            var generator = new PieceGenerator(board, new System.Random(12));
            foreach (var preset in ShapeLibrary.Presets)
            {
                var tray = generator.GenerateTray(new[] { 1, 4 });
                for (int slot = 0; slot < 3; slot++) Assert.AreEqual(new PieceData(ShapeLibrary.Shapes[preset[slot]], 0).Fingerprint, tray[slot].Fingerprint);
                Assert.IsTrue(tray.Any(p => p.Items.Any(i => i >= 0)));
                foreach (var piece in tray) foreach (var item in piece.Items.Where(i => i >= 0)) Assert.AreEqual(piece.Skin, item);
            }
        }
        [Test] public void CrossClearCollectsIntersectionOnlyOnceAndUsesReferenceScore()
        {
            var board = new BoardController();
            for (int i = 1; i < 8; i++) { board.Skins[i, 0] = 0; board.Skins[0, i] = 0; }
            var single = new PieceData(ShapeLibrary.Shapes["Single"], 2); single.Items[0] = 2;
            var preview = board.Preview(single, 0, 0);
            Assert.AreEqual(2, preview.LineCount); Assert.AreEqual(50, board.EmptyCount); Assert.AreEqual(0, board.Score);
            Assert.IsTrue(board.Place(single, 0, 0)); Assert.IsFalse(board.Place(single, 0, 0));
            var clear = board.ClearLines(); Assert.AreEqual(15, clear.Cells.Count); CollectionAssert.AreEqual(new[] { 2 }, clear.CollectedItems);
            Assert.AreEqual(401, board.Score); Assert.AreEqual(64, board.EmptyCount); Assert.IsEmpty(board.ClearLines().CollectedItems);
        }
        [TestCase("I4H", 7, 0)] [TestCase("I4V", 0, 7)] [TestCase("Square2", -1, 2)]
        public void InvalidPlacementDoesNotMutateBoard(string key, int x, int y)
        {
            var board = new BoardController(); var piece = new PieceData(ShapeLibrary.Shapes[key], 1);
            Assert.IsFalse(board.Place(piece, x, y)); Assert.AreEqual(64, board.EmptyCount); Assert.AreEqual(0, board.Score);
        }
        [Test] public void ConfigCountsAndWinStateStayInSyncAcrossRestarts()
        {
            var config = ScriptableObject.CreateInstance<ChristmasBlockBlastConfig>();
            try
            {
                config.FirstTargetRequiredCount = 1; config.SecondTargetRequiredCount = 2;
                var targets = new CollectTargetController(0, 7, config.RequiredCount(0), config.RequiredCount(1));
                Assert.AreEqual(-1, targets.Collect(3)); Assert.IsFalse(targets.Complete);
                targets.Collect(0); targets.Collect(7); Assert.IsFalse(targets.Complete); targets.Collect(7); Assert.IsTrue(targets.Complete);
                targets.Collect(7); Assert.AreEqual(0, targets.Remaining[1]);
                config.FirstTargetRequiredCount = 5;
                var restarted = new CollectTargetController(0, 7, config.RequiredCount(0), config.RequiredCount(1)); Assert.AreEqual(5, restarted.Remaining[0]);
                config.SecondTargetRequiredCount = -30; Assert.AreEqual(1, config.RequiredCount(1)); Assert.IsNull(config.SuccessLogo);
            }
            finally { UnityEngine.Object.DestroyImmediate(config); }
        }
        [Test] public void ComboTriggersOnThirdClearAndExpiresAfterTenSeconds()
        {
            var combo = new ComboController(); Assert.AreEqual(0, combo.Clear(0)); Assert.AreEqual(0, combo.Clear(1));
            Assert.AreEqual(100, combo.Clear(2)); Assert.AreEqual(200, combo.Clear(3));
            combo.Tick(12.99); Assert.AreEqual(2, combo.Level); combo.Tick(13); Assert.AreEqual(0, combo.Level);
        }
        [Test] public void FullBoardHasNoValidPlacementAndEmptyTrayIsNotGameOver()
        {
            var board = new BoardController(); var single = new PieceData(ShapeLibrary.Shapes["Single"], 0);
            for (int x = 0; x < 8; x++) for (int y = 0; y < 8; y++) board.Skins[x, y] = 0;
            Assert.IsTrue(board.IsGameOver(new[] { single, null, null })); Assert.IsFalse(board.IsGameOver(new PieceData[3]));
        }
    }
}

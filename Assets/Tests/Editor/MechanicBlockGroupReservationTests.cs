using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using MechanicPuzzle.Preview;
using NUnit.Framework;
using UnityEngine;

public class MechanicBlockGroupReservationTests
{
    [Test]
    public void ConcurrentScatterRequestsChooseDistinctDestinations()
    {
        var runtime = new MechanicBoardRuntime(null);
        var first = runtime.QueueBlockGroupScatter(0, 0, 1, 1);
        var second = runtime.QueueBlockGroupScatter(7, 7, 1, 1);

        runtime.ResolveBlockGroupScatterTargets(first);
        runtime.ResolveBlockGroupScatterTargets(second);

        Assert.AreEqual(4, first.targetCells.Count);
        Assert.AreEqual(4, second.targetCells.Count);
        var distinct = new HashSet<Vector2Int>(first.targetCells);
        distinct.UnionWith(second.targetCells);
        Assert.AreEqual(8, distinct.Count);
    }

    [Test]
    public void ReservedScatterDestinationRejectsPlayerShapeUntilReleased()
    {
        var config = ScriptableObject.CreateInstance<GridConfig>();
        try
        {
            config.Width = 8;
            config.Height = 8;
            var chessboard = new Chessboard();
            chessboard.Initialize(config);
            var target = new Vector2Int(3, 4);
            var shape = new Shape(
                new[] { new Block(new BlockTypeData { TypeId = "test" }) },
                new[] { Vector2Int.zero });

            Assert.IsTrue(chessboard.CanPlaceShape(shape, target));
            int token = chessboard.ReservePlacementCells(new[] { target });
            Assert.Greater(token, 0);
            Assert.IsFalse(chessboard.CanPlaceShape(shape, target));
            Assert.IsTrue(chessboard.ReleasePlacementReservation(token));
            Assert.IsTrue(chessboard.CanPlaceShape(shape, target));
        }
        finally
        {
            Object.DestroyImmediate(config);
        }
    }
}

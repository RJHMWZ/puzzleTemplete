using System.Collections.Generic;
using MechanicPuzzle.Preview;
using MechanicPuzzle.Shared;
using NUnit.Framework;
using UnityEngine;

public class MechanicCoverInteractionTests
{
    [Test]
    public void CoverOnOneMultiCellMemberPausesWholeBaseUntilRemoved()
    {
        var config = new MechanicLevelConfig();
        config.board = new List<List<List<int>>>();
        for (int y = 0; y < 8; y++)
        {
            var row = new List<List<int>>();
            for (int x = 0; x < 8; x++) row.Add(new List<int>());
            config.board.Add(row);
        }

        config.board[4][2] = new List<int> { MechanicBlockTypes.TargetBox, 1 };
        var board = new MechanicBoardRuntime(config);
        var entity = board.GetMultiCellOwnerAt(2, 2);
        Assert.IsNotNull(entity);

        board.cells[3, 3].overlayBlock = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Ice, 1);
        Assert.IsTrue(board.IsBaseInteractionBlocked(2, 2));
        Assert.IsFalse(board.TryConsumeMultiCellClear(2, 2, out _));

        board.cells[3, 3].overlayBlock = null;
        Assert.IsFalse(board.IsBaseInteractionBlocked(2, 2));
    }

    [Test]
    public void JewelryBoxIgnoresPlacementToggleWhileCoveredAndRespondsAfterRemoval()
    {
        var board = new MechanicBoardRuntime(new MechanicLevelConfig());
        var box = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.JewelryBox, 1);
        board.cells[2, 2].baseBlock = box;
        var position = new HashSet<Vector2Int> { new Vector2Int(2, 2) };

        board.cells[2, 2].curtainOwnerId = 1;
        Assert.IsTrue(board.IsBaseInteractionBlocked(2, 2));
        Assert.IsFalse(board.ToggleJewelryBoxesAt(position));
        Assert.IsFalse(board.TriggerBaseFromClearEvent(2, 2));
        Assert.AreEqual(1, box.variant);

        board.cells[2, 2].curtainOwnerId = 0;
        board.cells[2, 2].overlayBlock = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Ice, 1);
        Assert.IsTrue(board.IsBaseInteractionBlocked(2, 2));
        Assert.IsFalse(board.ToggleJewelryBoxesAt(position));
        Assert.AreEqual(1, box.variant);

        board.cells[2, 2].overlayBlock = null;
        Assert.IsFalse(board.IsBaseInteractionBlocked(2, 2));
        Assert.IsTrue(board.ToggleJewelryBoxesAt(position));
        Assert.AreEqual(2, box.variant);
    }
}

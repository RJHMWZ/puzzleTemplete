using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ChristmasBlockBlast.Editor
{
    public sealed class ChristmasEffectsTests
    {
        [Test] public void CrossOutlineHasNoInternalEdgesAndOneClosedUnion()
        {
            var cells = new HashSet<CellPosition>();
            for (int i = 0; i < 8; i++) { cells.Add(new CellPosition(i, 3)); cells.Add(new CellPosition(4, i)); }
            var edges = BoardOutlineGeometry.Edges(cells); var loops = BoardOutlineGeometry.Loops(edges);
            Assert.AreEqual(32, edges.Count); Assert.AreEqual(1, loops.Count);
            Assert.IsTrue(edges.All(e => Vector2.Distance(e.From, e.To) > 0));
            Assert.AreEqual(16, BoardOutlineGeometry.Boundary(0, true));
            Assert.AreEqual(644.5f, BoardOutlineGeometry.Boundary(8, true));
            Assert.AreEqual(643.5f, BoardOutlineGeometry.Boundary(8, false));
        }
        [Test] public void SeparatedRowsRemainSeparateOutlineLoops()
        {
            var cells = new HashSet<CellPosition>();
            for (int i = 0; i < 8; i++) { cells.Add(new CellPosition(i, 0)); cells.Add(new CellPosition(i, 7)); }
            Assert.AreEqual(2, BoardOutlineGeometry.Loops(BoardOutlineGeometry.Edges(cells)).Count);
        }
        [UnityTest] public IEnumerator PreviewUsesCoordinateSkinsUnionOutlineAndRestoresWithoutModelMutation()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ChristmasBlockBlast.unity");
            yield return new EnterPlayMode(); yield return new WaitForSecondsRealtime(1);
            var game = Object.FindObjectOfType<GameFlowController>(); var view = game.GetComponent<GameUIController>();
            Assert.IsTrue(game.Art.SpineMaterial.IsKeywordEnabled("_STRAIGHT_ALPHA_INPUT"), "Extracted PNGs store straight alpha; PMA sampling produces colored texture rectangles");
            var guide = view.BoardRoot.Find("GuideOutline").GetComponent<GuideOutlineGraphic>();
            Assert.IsTrue(guide.gameObject.activeSelf); Assert.AreEqual(1, guide.LoopCount);
            game.Board.Reset();
            for (int x = 0; x < 8; x++) for (int y = 0; y < 8; y++)
                if ((x < 4 && y < 4) || (x >= 4 && y >= 4)) game.Board.Skins[x, y] = 7;
            var square = new PieceData(ShapeLibrary.Shapes["Square4"], 4); game.Tray[0] = square;
            var point = view.BoardRoot.TransformPoint(new Vector3(16 + 4 * 78.5f + square.Width * 79 / 2f, -(15 + square.Height * 79 / 2f + square.Height * 79 * .5f)));
            Assert.IsTrue(view.BeginDrag(0, RectTransformUtility.WorldToScreenPoint(null, view.Slots[0].TransformPoint(view.Slots[0].rect.center))));
            view.Drag(RectTransformUtility.WorldToScreenPoint(null, point)); yield return null;
            var hint = view.BoardRoot.Find("ClearHint").GetComponent<ClearHintGraphic>();
            Assert.IsTrue(hint.gameObject.activeSelf); Assert.AreEqual(1, hint.LoopCount); Assert.AreEqual(36, hint.ParticleCount);
            Assert.AreEqual("S1", view.BoardRoot.Find("Cell_0_0").GetComponent<Image>().sprite.name);
            Assert.AreEqual("S8", view.BoardRoot.Find("Cell_7_0").GetComponent<Image>().sprite.name);
            Assert.AreEqual("S6", view.BoardRoot.Find("Cell_7_5").GetComponent<Image>().sprite.name);
            Assert.AreEqual(32, game.Board.EmptyCount); Assert.AreEqual(0, game.Board.Score);
            view.EndDrag(new Vector2(-10000, -10000)); yield return new WaitForSecondsRealtime(.4f);
            Assert.IsFalse(hint.gameObject.activeSelf); Assert.AreEqual("M8", view.BoardRoot.Find("Cell_0_0").GetComponent<Image>().sprite.name);
            Assert.IsFalse(view.BoardRoot.Find("Cell_4_0").gameObject.activeSelf);
            Assert.AreEqual(32, game.Board.EmptyCount); Assert.AreSame(square, game.Tray[0]);
            var vfx = game.GetComponent<VFXController>(); vfx.PlayCombo(view.BoardRoot, 12); yield return new WaitForSecondsRealtime(.35f);
            Assert.IsNotNull(view.BoardRoot.Find("ComboArtwork/ComboWord").GetComponent<Image>().sprite);
            Assert.AreEqual(2, view.BoardRoot.Find("ComboArtwork/ComboNumber").childCount);
            var spine = view.BoardRoot.GetComponentsInChildren<Spine.Unity.SkeletonGraphic>();
            Assert.IsNotEmpty(spine);
            foreach (var graphic in spine)
            {
                var mesh = graphic.canvasRenderer.GetMesh();
                if (mesh && mesh.vertexCount > 0)
                {
                    float extent = Mathf.Max(mesh.bounds.size.x, mesh.bounds.size.y) * graphic.transform.localScale.x;
                    Assert.Less(extent, 2000, "Original Spine must render in board pixel units, not 100 times larger");
                    Assert.Greater(extent, 10);
                }
            }
            yield return new WaitForSecondsRealtime(1);
            Assert.IsNull(view.BoardRoot.Find("ComboArtwork"));
            yield return new ExitPlayMode();
        }
    }
}

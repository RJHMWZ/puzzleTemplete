using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChristmasBlockBlast.Editor
{
    public sealed class ChristmasLayoutTests
    {
        [Test] public void StaleSimulatorSafeAreaCannotSelectPortraitForFullHdLandscape()
        {
            Vector2 resolution = new Vector2(1920, 1080);
            var stale = new Rect(0, 0, 1536, 2048);
            var safe = ReferenceLayout.CanvasSafeArea(resolution, new Rect(Vector2.zero, resolution), resolution, stale);
            Assert.AreEqual(new Rect(0, 0, 1920, 1080), safe);
            Assert.IsTrue(new ReferenceLayout(safe.size).Landscape);
        }
        [Test] public void StaleSimulatorSafeAreaCannotEnlargePortraitBeyondItsRenderTarget()
        {
            Vector2 resolution = new Vector2(1080, 1920);
            var safe = ReferenceLayout.CanvasSafeArea(resolution, new Rect(Vector2.zero, resolution), resolution, new Rect(0, 0, 1536, 2048));
            var layout = new ReferenceLayout(safe.size);
            Assert.AreEqual(new Rect(0, 0, 1080, 1920), safe);
            Assert.IsFalse(layout.Landscape); Assert.AreEqual(1.5f, layout.TotalScale);
            Assert.AreEqual(new Vector2(720, 1280), layout.RootSize);
        }
        [Test] public void ValidDeviceInsetsArePreservedAndConvertedToCanvasUnits()
        {
            var safe = ReferenceLayout.CanvasSafeArea(new Vector2(540, 1170), new Rect(0, 0, 1080, 2340), new Vector2(1080, 2340), new Rect(0, 100, 1080, 2140));
            Assert.AreEqual(new Rect(0, 50, 540, 1070), safe);
        }
        [TestCase(1080, 1920, false)] [TestCase(1920, 1080, true)] [TestCase(2560, 1080, true)]
        [TestCase(1080, 2340, false)] [TestCase(1536, 2048, false)]
        public void FixedAutoFillsViewportAndKeepsSquareBoard(int width, int height, bool landscape)
        {
            var layout = new ReferenceLayout(new Vector2(width, height));
            Assert.AreEqual(landscape, layout.Landscape);
            Assert.That(layout.RootSize.x * layout.TotalScale, Is.EqualTo(width).Within(.01));
            Assert.That(layout.RootSize.y * layout.TotalScale, Is.EqualTo(height).Within(.01));
            Assert.GreaterOrEqual(layout.StageSize.x, 719.99f); Assert.GreaterOrEqual(layout.StageSize.y, 1279.99f);
            Assert.LessOrEqual(660 * layout.TotalScale, Mathf.Min(width, height) + .01f);
        }
        [UnityTest] public IEnumerator ReferencePositionsAndDragStayCorrectAfterOrientationChange()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ChristmasBlockBlast.unity");
            yield return new EnterPlayMode(); yield return new WaitForSecondsRealtime(1);
            var game = Object.FindObjectOfType<GameFlowController>(); var view = game.GetComponent<GameUIController>();
            var snapshot = (int[,])game.Board.Skins.Clone();
            view.ApplyLayout(new Rect(0, 0, 1080, 1920));
            Assert.That(view.Root.localScale.x, Is.EqualTo(1.5f).Within(.001));
            Assert.AreEqual(new Vector2(30, -230), view.BoardRoot.anchoredPosition);
            Assert.AreEqual(new Vector2(30, -950), view.Root.Find("Tray").GetComponent<RectTransform>().anchoredPosition);
            view.ApplyLayout(new Rect(0, 0, 1920, 1080));
            Assert.IsTrue(view.CurrentLayout.Landscape);
            Vector2 boardCenter = (Vector2)view.BoardRoot.anchoredPosition + new Vector2(330, -330);
            Assert.That(boardCenter.x, Is.EqualTo(view.Root.rect.width / 2).Within(1));
            Assert.That(-boardCenter.y, Is.EqualTo(view.Root.rect.height / 2).Within(1));
            Assert.AreEqual(new Vector2(198, 660), view.Root.Find("Tray").GetComponent<RectTransform>().sizeDelta);
            CollectionAssert.AreEqual(snapshot, game.Board.Skins);
            // Use the updated transforms, as the actual pointer path does.
            var piece = game.Tray[1];
            Vector2 start = RectTransformUtility.WorldToScreenPoint(null, view.Slots[1].TransformPoint(view.Slots[1].rect.center));
            Assert.IsTrue(view.BeginDrag(1, start));
            Vector3 drop = view.BoardRoot.TransformPoint(new Vector3(16 + 4 * 78.5f + piece.Width * 79 / 2f, -(15 + 78.5f + piece.Height * 79)));
            view.EndDrag(RectTransformUtility.WorldToScreenPoint(null, drop));
            yield return new WaitForSecondsRealtime(.5f);
            Assert.IsNull(game.Tray[1]); Assert.AreEqual(39, game.Board.EmptyCount);
            yield return new ExitPlayMode();
        }
    }
}

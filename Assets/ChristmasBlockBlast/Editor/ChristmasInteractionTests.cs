using System.Collections;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using BlockPuzzle.Systems;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace ChristmasBlockBlast.Editor
{
    public sealed class ChristmasInteractionTests
    {
        private static List<string> CaptureAnalytics(GameFlowController game)
        {
            var events = new List<string>();
            typeof(GameFlowController).GetField("analytics", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(game, new IvyPlayableAnalytics(events.Add));
            return events;
        }
        private static void DragTo(GameUIController view, int slot, int x, int y, PieceData piece)
        {
            var target = view.Slots[slot].gameObject;
            var pointer = new PointerEventData(EventSystem.current) { pointerId = -1, button = PointerEventData.InputButton.Left };
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, view.Slots[slot].TransformPoint(view.Slots[slot].rect.center));
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.beginDragHandler);
            Vector3 drop = view.BoardRoot.TransformPoint(new Vector3(16 + x * 78.5f + piece.Width * 79 / 2f, -(15 + y * 78.5f + piece.Height * 79 / 2f + Mathf.Min(320, piece.Height * 79 * .5f))));
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, drop);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.endDragHandler);
        }

        [UnityTest] public IEnumerator InstallButtonsReceivePointerClicksBeforeAndAboveEndcard()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ChristmasBlockBlast.unity");
            yield return new EnterPlayMode(); yield return new WaitForSecondsRealtime(1);
            var game = Object.FindObjectOfType<GameFlowController>();
            var view = game.GetComponent<GameUIController>();
            var events = CaptureAnalytics(game);
            var overlay = view.Root.Find("GameOver").gameObject;
            foreach (bool endcardVisible in new[] { false, true })
            {
                overlay.SetActive(endcardVisible);
                Canvas.ForceUpdateCanvases(); yield return null;
                foreach (string name in new[] { "Install", "Icon_BlockBlast" })
                {
                    var target = (RectTransform)view.Root.Find("InstallOverlay/" + name);
                    var pointer = new PointerEventData(EventSystem.current)
                    {
                        button = PointerEventData.InputButton.Left,
                        position = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(target.rect.center))
                    };
                    var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
                    Assert.IsNotEmpty(hits);
                    var button = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
                    Assert.AreEqual(target.gameObject, button, "CTA must receive the click above the endcard dimmer.");
                    int before = events.Count(e => e == "IvyCtaClicked");
                    ExecuteEvents.Execute(button, pointer, ExecuteEvents.pointerClickHandler);
                    Assert.AreEqual(before + 1, events.Count(e => e == "IvyCtaClicked"));
                    Assert.IsFalse(events.Contains("IvyChallengeFailed"));
                    Assert.IsFalse(events.Contains("IvyChallengeSolved"));
                    yield return null;
                }
            }
            yield return new ExitPlayMode();
        }

        [UnityTest] public IEnumerator PointerDragReturnsInvalidThenPlacesAndPreservesBoardAcrossLayouts()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ChristmasBlockBlast.unity");
            yield return new EnterPlayMode();
            yield return new WaitForSecondsRealtime(1);
            var game = Object.FindObjectOfType<GameFlowController>(); var view = game.GetComponent<GameUIController>();
            Assert.AreEqual(48, game.Board.EmptyCount);
            var piece = game.Tray[1];
            DragTo(view, 1, 0, 0, piece);
            yield return new WaitForSecondsRealtime(.4f);
            Assert.AreSame(piece, game.Tray[1]); Assert.AreEqual(48, game.Board.EmptyCount); Assert.IsFalse(view.Busy);
            DragTo(view, 1, 4, 1, piece);
            yield return new WaitForSecondsRealtime(.6f);
            Assert.IsNull(game.Tray[1]); Assert.AreEqual(39, game.Board.EmptyCount); Assert.AreEqual(9, game.Board.Score);
            var snapshot = (int[,])game.Board.Skins.Clone();
            view.ApplyLayout(new Rect(0, 0, 1280, 720)); yield return null;
            Assert.Greater(view.Slots[1].anchoredPosition.y, view.Slots[2].anchoredPosition.y);
            CollectionAssert.AreEqual(snapshot, game.Board.Skins);
            view.ApplyLayout(new Rect(0, 0, 720, 1280)); yield return null;
            Assert.Less(view.Slots[1].anchoredPosition.x, view.Slots[2].anchoredPosition.x);
            CollectionAssert.AreEqual(snapshot, game.Board.Skins);
            yield return new ExitPlayMode();
        }

        [UnityTest] public IEnumerator PointerCrossClearUsesPlatformCountsWinsAndRestartReadsInspectorFallback()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ChristmasBlockBlast.unity");
            yield return new EnterPlayMode();
            yield return new WaitForSecondsRealtime(1);
            var game = Object.FindObjectOfType<GameFlowController>(); var view = game.GetComponent<GameUIController>();
            var config = Object.Instantiate(game.Config); game.Config = config;
            var events = CaptureAnalytics(game);
            config.RandomTargetItems = false; config.FirstTargetItem = 0; config.SecondTargetItem = 1;
            config.FirstTargetRequiredCount = config.SecondTargetRequiredCount = 15;
            game.FirstTargetCountOverride = 1; game.SecondTargetCountOverride = 2;
            game.Restart(); yield return new WaitForSecondsRealtime(1);
            CollectionAssert.AreEqual(new[] { 1, 2 }, game.Targets.Remaining);
            game.Board.Reset();
            for (int i = 1; i < 8; i++) { game.Board.Skins[i, 0] = 0; game.Board.Skins[0, i] = 1; }
            game.Board.Items[1, 0] = 1;
            game.Board.Items[2, 0] = 1;
            var single = new PieceData(ShapeLibrary.Shapes["Single"], 0); single.Items[0] = 0;
            game.Tray[0] = single;
            DragTo(view, 0, 0, 0, single);
            yield return new WaitForSecondsRealtime(4);
            Assert.AreEqual(401, game.Board.Score); Assert.AreEqual(64, game.Board.EmptyCount);
            CollectionAssert.AreEqual(new[] { 0, 0 }, game.Targets.Remaining);
            Assert.IsTrue(game.Ended); Assert.IsTrue(game.Won);
            CollectionAssert.AreEqual(new[] { "IvyChallengeStarted", "IvyChallengePass25", "IvyChallengePass50", "IvyChallengePass75", "IvyChallengeSolved" },
                events.Where(e => e.StartsWith("IvyChallenge")));
            Assert.IsTrue(view.Root.Find("GameOver").gameObject.activeSelf);
            Assert.IsFalse(view.Root.Find("GameOver/Panel/FailureLogo").gameObject.activeSelf);
            Assert.AreEqual(15, config.FirstTargetRequiredCount);
            Assert.AreEqual(15, config.SecondTargetRequiredCount);
            game.FirstTargetCountOverride = game.SecondTargetCountOverride = 0;
            config.FirstTargetRequiredCount = 5; config.SecondTargetRequiredCount = 10;
            var retry = view.Root.Find("GameOver/Panel/TryBtn/Bg").gameObject;
            ExecuteEvents.Execute(retry, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
            yield return new WaitForSecondsRealtime(1);
            CollectionAssert.AreEqual(new[] { 5, 10 }, game.Targets.Remaining);
            Assert.AreEqual(48, game.Board.EmptyCount); Assert.IsFalse(game.Ended);
            Assert.IsFalse(view.Root.Find("GameOver").gameObject.activeSelf);
            Assert.IsFalse(game.Analytics.Started);
            Assert.IsFalse(game.Analytics.Ended);
            Assert.IsFalse(events.Contains("IvyChallengeRetry"));
            Object.Destroy(config);
            yield return new ExitPlayMode();
        }

        [UnityTest] public IEnumerator NoMoveAfterPointerPlacementShowsFailureWithoutSuccessBrand()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ChristmasBlockBlast.unity");
            yield return new EnterPlayMode(); yield return new WaitForSecondsRealtime(1);
            var game = Object.FindObjectOfType<GameFlowController>(); var view = game.GetComponent<GameUIController>();
            var events = CaptureAnalytics(game);
            game.Analytics.Configure(IvyAnalyticsProgressMode.CollectionGoals, game.Targets.Remaining.Sum());
            game.Board.Reset();
            // A checkerboard has no full lines and only isolated empty cells.
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) if ((x + y) % 2 == 0) game.Board.Skins[x, y] = 0;
            var single = new PieceData(ShapeLibrary.Shapes["Single"], 0);
            game.Tray[0] = single;
            game.Tray[1] = new PieceData(ShapeLibrary.Shapes["Square2"], 1);
            game.Tray[2] = new PieceData(ShapeLibrary.Shapes["I4H"], 2);
            DragTo(view, 0, 1, 0, single); yield return new WaitForSecondsRealtime(1);
            Assert.IsTrue(game.Ended); Assert.IsFalse(game.Won);
            CollectionAssert.AreEqual(new[] { "IvyChallengeStarted", "IvyChallengeFailed" }, events.Where(e => e.StartsWith("IvyChallenge")));
            Assert.IsTrue(view.Root.Find("GameOver").gameObject.activeSelf);
            Assert.IsTrue(view.Root.Find("GameOver/Panel/FailureLogo").gameObject.activeSelf);
            Assert.IsFalse(view.Root.Find("GameOver/Panel/SuccessLogo").gameObject.activeSelf);
            yield return new ExitPlayMode();
        }
    }
}

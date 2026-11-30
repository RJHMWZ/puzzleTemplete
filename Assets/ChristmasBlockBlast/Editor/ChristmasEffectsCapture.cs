using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using Unity.EditorCoroutines.Editor;

namespace ChristmasBlockBlast.Editor
{
    // Explicit MCP visual review fixture, Editor-only. Never added to the saved scene.
    // Fixtures prepare board states; all effects are triggered through real pointer events.
    public static class ChristmasEffectsCapture
    {
        public static bool Finished;
        public static string Report = "Idle";
        private static GameFlowController game;
        private static GameUIController view;
        private static PointerEventData pointer;
        private static GameObject dragTarget;
        private const string Folder = "deliverables/christmas-reference/effects-review/";
        public static string Begin()
        {
            if (!Application.isPlaying) return "Enter Play Mode first";
            game = Object.FindObjectOfType<GameFlowController>();
            if (!game) return "Christmas scene is not running";
            if (Report == "Running") return "Capture fixture already running";
            Finished = false; Report = "Running";
            EditorCoroutineUtility.StartCoroutineOwnerless(Run());
            return "Started guide, union preview, column preview and clear/Combo capture sequence";
        }
        private static void Hold(int slot, int x, int y)
        {
            var piece = game.Tray[slot]; dragTarget = view.Slots[slot].gameObject;
            pointer = new PointerEventData(EventSystem.current) { pointerId = -1, button = PointerEventData.InputButton.Left };
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, view.Slots[slot].TransformPoint(view.Slots[slot].rect.center));
            ExecuteEvents.Execute(dragTarget, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(dragTarget, pointer, ExecuteEvents.beginDragHandler);
            Vector3 point = view.BoardRoot.TransformPoint(new Vector3(16 + x * 78.5f + piece.Width * 79 / 2f, -(15 + y * 78.5f + piece.Height * 79)));
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, point);
            ExecuteEvents.Execute(dragTarget, pointer, ExecuteEvents.dragHandler);
        }
        private static void Release() => ExecuteEvents.Execute(dragTarget, pointer, ExecuteEvents.endDragHandler);
        private static IEnumerator Capture(string name)
        {
            yield return null;
            ScreenCapture.CaptureScreenshot(Folder + name + ".png");
            // CaptureScreenshot writes at the end of a rendered frame. Keep the fixture
            // unchanged until then; otherwise the guide capture can contain the next board.
            yield return new EditorWaitForSeconds(.08f);
        }
        private static IEnumerator Run()
        {
            Directory.CreateDirectory(Folder);
            view = game.GetComponent<GameUIController>();
            game.Restart(); yield return new EditorWaitForSeconds(.85f);
            yield return Capture("01-guide-dashes");
            typeof(GameUIController).GetField("firstMove", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(view, false);
            game.Board.Reset();
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++)
                if ((x < 4 && y < 4) || (x >= 4 && y >= 4)) game.Board.Skins[x, y] = 7;
            game.Tray[0] = new PieceData(ShapeLibrary.Shapes["Square4"], 4);
            Hold(0, 4, 0); yield return new EditorWaitForSeconds(.2f);
            yield return Capture("02-union-preview");
            yield return new EditorWaitForSeconds(.45f); yield return Capture("03-union-pulse");
            Release(); yield return new EditorWaitForSeconds(2);
            game.Board.Reset(); game.Combo.Reset(); game.Combo.Clear(Time.unscaledTimeAsDouble); game.Combo.Clear(Time.unscaledTimeAsDouble);
            for (int y = 1; y < 8; y++) { game.Board.Skins[0, y] = 0; game.Board.Skins[1, y] = 1; }
            for (int y = 0; y < 5; y++) game.Board.Skins[7, y] = 6;
            game.Board.Skins[2, 3] = 1; game.Board.Skins[2, 4] = 1; game.Board.Skins[2, 5] = 2;
            var domino = new PieceData(ShapeLibrary.Shapes["DominoH"], 0);
            domino.Items[0] = game.Targets.ItemIds[0]; domino.Items[1] = game.Targets.ItemIds[1]; game.Tray[0] = domino;
            Hold(0, 0, 0); yield return new EditorWaitForSeconds(.2f);
            yield return Capture("04-column-preview");
            Release(); yield return new EditorWaitForSeconds(.12f); yield return Capture("05-clear-particles");
            yield return new EditorWaitForSeconds(.28f); yield return Capture("06-good-combo");
            yield return new EditorWaitForSeconds(.3f); yield return Capture("07-good-combo-late");
            yield return new EditorWaitForSeconds(1);
            Report = "Completed: guide dash, connected outline at two phases, vertical rainbow preview, original clear Spine, Good and Combo 1; score=" + game.Board.Score;
            File.WriteAllText(Folder + "capture-result.txt", Report);
            game.Restart(); Finished = true;
        }
    }
}

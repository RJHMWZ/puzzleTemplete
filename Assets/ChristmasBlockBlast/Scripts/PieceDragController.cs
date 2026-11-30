using UnityEngine;
using UnityEngine.EventSystems;

namespace ChristmasBlockBlast
{
    public sealed class PieceDragController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerDownHandler
    {
        public GameUIController View;
        public int Slot;
        private int pointer = int.MinValue;
        public void OnPointerDown(PointerEventData e) { View.UnlockAudio(); }
        public void OnBeginDrag(PointerEventData e)
        {
            if (pointer != int.MinValue || !View.BeginDrag(Slot, e.position)) return;
            pointer = e.pointerId;
        }
        public void OnDrag(PointerEventData e) { if (pointer == e.pointerId) View.Drag(e.position); }
        public void OnEndDrag(PointerEventData e)
        {
            if (pointer != e.pointerId) return;
            pointer = int.MinValue; View.EndDrag(e.position);
        }
        private void OnDisable() { pointer = int.MinValue; }
    }
}

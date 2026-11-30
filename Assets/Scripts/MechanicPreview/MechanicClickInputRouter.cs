using System;
using BlockPuzzle.Views;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
    public class MechanicClickInputRouter : MonoBehaviour
    {
        private GridView gridView;
        private Action<Vector2Int> onCellClicked;

        public void Bind(GridView targetGridView, Action<Vector2Int> clickHandler)
        {
            gridView = targetGridView;
            onCellClicked = clickHandler;
        }

        private void Update()
        {
            if (gridView == null || onCellClicked == null || !Input.GetMouseButtonDown(0))
            {
                return;
            }

            Camera camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            Vector3 screenPosition = Input.mousePosition;
            screenPosition.z = -camera.transform.position.z;
            Vector3 worldPosition = camera.ScreenToWorldPoint(screenPosition);
            Vector2Int gridPosition = gridView.WorldToGridPosition(worldPosition);
            if (!gridView.IsValidCellPosition(gridPosition))
            {
                return;
            }

            onCellClicked.Invoke(gridPosition);
        }
    }
}

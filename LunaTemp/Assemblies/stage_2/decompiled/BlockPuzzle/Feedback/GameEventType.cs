namespace BlockPuzzle.Feedback
{
	public enum GameEventType
	{
		None,
		ShapePlaced,
		BlockDestroyed,
		LinesCleared,
		LineClearPreview,
		ShapeDragPreview,
		ShapeDropCancelled,
		Combo,
		GridCleared,
		GameOver,
		GameWin,
		ShapeSlotRefilled,
		GridInitialized,
		ShapePickedUp,
		CollectionBlockDestroyed,
		MatchCleared
	}
}

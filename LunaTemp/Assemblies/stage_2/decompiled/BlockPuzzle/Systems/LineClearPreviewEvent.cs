using System.Collections.Generic;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
	public class LineClearPreviewEvent : IEvent
	{
		public List<int> PreviewRows { get; set; }

		public List<int> PreviewColumns { get; set; }

		public Chessboard Chessboard { get; set; }

		public Shape SourceShape { get; set; }

		public bool HasPreview => (PreviewRows != null && PreviewRows.Count > 0) || (PreviewColumns != null && PreviewColumns.Count > 0);

		public LineClearPreviewEvent(List<int> previewRows, List<int> previewColumns, Chessboard chessboard, Shape sourceShape = null)
		{
			PreviewRows = previewRows ?? new List<int>();
			PreviewColumns = previewColumns ?? new List<int>();
			Chessboard = chessboard;
			SourceShape = sourceShape;
		}
	}
}

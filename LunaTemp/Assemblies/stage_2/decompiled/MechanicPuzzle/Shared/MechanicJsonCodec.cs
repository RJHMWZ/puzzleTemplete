using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace MechanicPuzzle.Shared
{
	public static class MechanicJsonCodec
	{
		private static readonly JsonSerializerSettings DeserializeSettings = new JsonSerializerSettings
		{
			ObjectCreationHandling = ObjectCreationHandling.Replace
		};

		public static MechanicLevelConfig FromJson(string json)
		{
			if (string.IsNullOrWhiteSpace(json))
			{
				return new MechanicLevelConfig();
			}
			MechanicLevelConfig config = JsonConvert.DeserializeObject<MechanicLevelConfig>(json, DeserializeSettings) ?? new MechanicLevelConfig();
			config.target = config.target ?? new MechanicTargetConfig();
			config.target.values = config.target.values ?? new List<int>();
			config.curtains = config.curtains ?? new List<MechanicCurtainConfig>();
			config.blockQueue = config.blockQueue ?? new List<List<List<int>>>();
			config.board = ParseBoard(config.board);
			return config;
		}

		public static string ToJson(MechanicLevelConfig config)
		{
			return JsonConvert.SerializeObject(config ?? new MechanicLevelConfig(), Formatting.Indented);
		}

		private static List<List<List<int>>> ParseBoard(List<List<List<int>>> board)
		{
			board = board ?? new List<List<List<int>>>();
			if (board.Count == 0)
			{
				return MechanicBoardFactory.CreateEmptyBoard();
			}
			for (int rowIndex = 0; rowIndex < board.Count; rowIndex++)
			{
				if (board[rowIndex] == null)
				{
					board[rowIndex] = new List<List<int>>();
				}
				for (int cellIndex = 0; cellIndex < board[rowIndex].Count; cellIndex++)
				{
					if (board[rowIndex][cellIndex] == null)
					{
						board[rowIndex][cellIndex] = new List<int>();
					}
				}
			}
			NormalizeRepeatedMultiCellAnchors(board);
			return board;
		}

		private static void NormalizeRepeatedMultiCellAnchors(List<List<List<int>>> board)
		{
			if (board == null)
			{
				return;
			}
			bool[,] claimed = new bool[8, 8];
			for (int jsonY = 0; jsonY < board.Count && jsonY < 8; jsonY++)
			{
				List<List<int>> row = board[jsonY];
				if (row == null)
				{
					continue;
				}
				for (int x = 0; x < row.Count && x < 8; x++)
				{
					List<int> cell = row[x];
					if (cell == null || cell.Count < 2)
					{
						continue;
					}
					int type = cell[0];
					int variant = cell[1];
					MechanicBlockDef def = MechanicBlockDefs.Get(type, variant);
					if (!IsMultiCellBase(type, def))
					{
						continue;
					}
					int width = Math.Max(1, def.width);
					int height = Math.Max(1, def.height);
					if (x + width > 8 || jsonY + height > 8 || claimed[x, jsonY])
					{
						continue;
					}
					bool unambiguous = true;
					for (int dy2 = 0; dy2 < height && unambiguous; dy2++)
					{
						int footprintY = jsonY + dy2;
						if (footprintY < 0 || footprintY >= board.Count || board[footprintY] == null)
						{
							unambiguous = false;
							break;
						}
						for (int dx2 = 0; dx2 < width; dx2++)
						{
							List<List<int>> footprintRow = board[footprintY];
							if (x + dx2 >= footprintRow.Count)
							{
								unambiguous = false;
								break;
							}
							List<int> footprintCell = footprintRow[x + dx2];
							if (footprintCell != null && footprintCell.Count != 0)
							{
								if (footprintCell.Count != 2)
								{
									unambiguous = false;
									break;
								}
								int footprintType = ((footprintCell.Count >= 2) ? footprintCell[0] : 0);
								int footprintVariant = ((footprintCell.Count >= 2) ? footprintCell[1] : 0);
								if (footprintType != type || footprintVariant != variant)
								{
									unambiguous = false;
									break;
								}
							}
						}
					}
					if (!unambiguous)
					{
						continue;
					}
					for (int dy = 0; dy < height; dy++)
					{
						for (int dx = 0; dx < width; dx++)
						{
							claimed[x + dx, jsonY + dy] = true;
							if (dx != 0 || dy != 0)
							{
								List<int> duplicate = board[jsonY + dy][x + dx];
								if (duplicate != null && duplicate.Count >= 2 && duplicate[0] == type && duplicate[1] == variant)
								{
									duplicate.Clear();
								}
							}
						}
					}
				}
			}
		}

		private static bool IsMultiCellBase(int type, MechanicBlockDef def)
		{
			if (def == null || def.isOverlay || (def.width <= 1 && def.height <= 1))
			{
				return false;
			}
			return type == 5 || type == 9 || type == 8 || type == 6;
		}
	}
}

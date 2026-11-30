using Newtonsoft.Json;
using System.Collections.Generic;

namespace MechanicPuzzle.Shared
{
    public static class MechanicJsonCodec
    {
        private static readonly JsonSerializerSettings DeserializeSettings = new JsonSerializerSettings
        {
            // Protocol models initialize their collections so they are convenient
            // to author in Unity. Newtonsoft's default Populate behavior appends
            // JSON arrays to those initial values (an 8-row board became 16 rows).
            // A JSON document is a complete level snapshot, so its collections
            // must replace model defaults instead.
            ObjectCreationHandling = ObjectCreationHandling.Replace
        };

        public static MechanicLevelConfig FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new MechanicLevelConfig();
            }

            // Luna exports the core Newtonsoft.Json assembly but does not expose
            // Newtonsoft.Json.Linq. Deserialize directly into the protocol model
            // so the playable does not depend on the LINQ DOM namespace.
            var config = JsonConvert.DeserializeObject<MechanicLevelConfig>(json, DeserializeSettings) ?? new MechanicLevelConfig();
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

            // The client legacy protocol stores a multi-cell entity once at its
            // JSON-top anchor. Older hand-authored files may repeat the same
            // [type, variant] pair across the whole footprint. Normalize only
            // an unambiguous repeated footprint so the runtime cannot create
            // shifted duplicate entities, while leaving malformed/mixed cells
            // available for validation instead of guessing their meaning.
            NormalizeRepeatedMultiCellAnchors(board);
            return board;
        }

        private static void NormalizeRepeatedMultiCellAnchors(List<List<List<int>>> board)
        {
            if (board == null)
            {
                return;
            }

            bool[,] claimed = new bool[MechanicBoardFactory.BoardWidth, MechanicBoardFactory.BoardHeight];
            for (int jsonY = 0; jsonY < board.Count && jsonY < MechanicBoardFactory.BoardHeight; jsonY++)
            {
                List<List<int>> row = board[jsonY];
                if (row == null)
                {
                    continue;
                }

                for (int x = 0; x < row.Count && x < MechanicBoardFactory.BoardWidth; x++)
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

                    int width = System.Math.Max(1, def.width);
                    int height = System.Math.Max(1, def.height);
                    if (x + width > MechanicBoardFactory.BoardWidth
                        || jsonY + height > MechanicBoardFactory.BoardHeight)
                    {
                        continue;
                    }

                    if (claimed[x, jsonY])
                    {
                        continue;
                    }

                    bool unambiguous = true;
                    for (int dy = 0; dy < height && unambiguous; dy++)
                    {
                        int footprintY = jsonY + dy;
                        if (footprintY < 0 || footprintY >= board.Count || board[footprintY] == null)
                        {
                            unambiguous = false;
                            break;
                        }

                        for (int dx = 0; dx < width; dx++)
                        {
                            List<List<int>> footprintRow = board[footprintY];
                            if (x + dx >= footprintRow.Count)
                            {
                                unambiguous = false;
                                break;
                            }

                            List<int> footprintCell = footprintRow[x + dx];
                            if (footprintCell == null || footprintCell.Count == 0)
                            {
                                continue;
                            }

                            // A four-int cell carries an overlay in addition
                            // to the base pair. Do not clear it as if it were
                            // a duplicate-only base cell.
                            if (footprintCell.Count != 2)
                            {
                                unambiguous = false;
                                break;
                            }

                            int footprintType = footprintCell.Count >= 2 ? footprintCell[0] : 0;
                            int footprintVariant = footprintCell.Count >= 2 ? footprintCell[1] : 0;
                            if (footprintType != type || footprintVariant != variant)
                            {
                                // A different base or an overlay makes the
                                // footprint ambiguous; preserve it for the
                                // validator/runtime to report explicitly.
                                unambiguous = false;
                                break;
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
                            if (dx == 0 && dy == 0)
                            {
                                continue;
                            }

                            List<int> duplicate = board[jsonY + dy][x + dx];
                            if (duplicate != null
                                && duplicate.Count >= 2
                                && duplicate[0] == type
                                && duplicate[1] == variant)
                            {
                                // A repeated legacy base pair has no distinct
                                // per-cell state; collapse it to the anchor.
                                duplicate.Clear();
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

            return type == MechanicBlockTypes.GiftBox
                || type == MechanicBlockTypes.BirdNest
                || type == MechanicBlockTypes.CupHolder
                || type == MechanicBlockTypes.TargetBox;
        }

    }
}

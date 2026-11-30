using System.Collections.Generic;

namespace MechanicPuzzle.Shared
{
    public static class MechanicValidator
    {
        public static List<string> Validate(MechanicLevelConfig config)
        {
            var errors = new List<string>();
            if (config == null)
            {
                errors.Add("Level config is null.");
                return errors;
            }

            ValidateBoard(config.board, errors);
            ValidateTargets(config.target, errors);
            ValidateCurtains(config, errors);
            ValidateBlockGroupScatters(config, errors);
            ValidateCrystals(config.board, errors);
            ValidatePipes(config.board, errors);
            ValidateBlockQueue(config.blockQueue, errors);
            return errors;
        }

        private static void ValidateBoard(List<List<List<int>>> board, List<string> errors)
        {
            if (board == null || board.Count != MechanicBoardFactory.BoardHeight)
            {
                errors.Add("Board must contain 8 rows.");
                return;
            }

            for (int y = 0; y < board.Count; y++)
            {
                if (board[y] == null || board[y].Count != MechanicBoardFactory.BoardWidth)
                {
                    errors.Add($"Board row {y} must contain 8 cells.");
                    continue;
                }

                for (int x = 0; x < board[y].Count; x++)
                {
                    var cell = board[y][x];
                    if (cell == null)
                    {
                        errors.Add($"Board cell ({x},{y}) is null.");
                        continue;
                    }

                    if (cell.Count != 0 && cell.Count != 2 && cell.Count != 4)
                    {
                        errors.Add($"Board cell ({x},{y}) must contain 0, 2, or 4 ints.");
                        continue;
                    }

                    if (cell.Count >= 2)
                    {
                        ValidateBlockPair(cell[0], cell[1], $"Board cell ({x},{y}) base", errors);
                    }

                    if (cell.Count == 4)
                    {
                        ValidateBlockPair(cell[2], cell[3], $"Board cell ({x},{y}) overlay", errors);
                    }
                }
            }
        }

        private static void ValidateBlockPair(int type, int variant, string context, List<string> errors)
        {
            if (!MechanicBlockTypes.IsSupported(type))
            {
                errors.Add($"{context} uses unsupported mechanism type {type}.");
                return;
            }

            if (variant <= 0)
            {
                errors.Add($"{context} uses invalid variant {variant}.");
            }
        }

        private static void ValidateTargets(MechanicTargetConfig target, List<string> errors)
        {
            if (target == null)
            {
                errors.Add("Target config is null.");
                return;
            }

            if (target.values == null)
            {
                errors.Add("Target values is null.");
                return;
            }

            if (target.values.Count % 3 != 0)
            {
                errors.Add("Target values must be grouped by type, variant, count.");
            }
        }

        private static void ValidateCurtains(MechanicLevelConfig config, List<string> errors)
        {
            if (config.curtains == null)
            {
                return;
            }

            foreach (var curtain in config.curtains)
            {
                if (curtain.x < 0 || curtain.x >= MechanicBoardFactory.BoardWidth || curtain.y < 0 || curtain.y >= MechanicBoardFactory.BoardHeight)
                {
                    errors.Add($"Curtain anchor ({curtain.x},{curtain.y}) is outside board.");
                }

                var def = MechanicBlockDefs.Get(MechanicBlockTypes.Curtain, curtain.variant);
                if (curtain.x + def.width > MechanicBoardFactory.BoardWidth || curtain.y + def.height > MechanicBoardFactory.BoardHeight)
                {
                    errors.Add($"Curtain variant {curtain.variant} at ({curtain.x},{curtain.y}) overflows board.");
                }
            }
        }

        private static void ValidateBlockGroupScatters(MechanicLevelConfig config, List<string> errors)
        {
            if (config.blockGroupScatters == null)
            {
                return;
            }

            var seen = new HashSet<int>();
            foreach (var scatter in config.blockGroupScatters)
            {
                if (scatter == null)
                {
                    errors.Add("BlockGroup scatter config is null.");
                    continue;
                }

                if (scatter.x < 0 || scatter.x >= MechanicBoardFactory.BoardWidth ||
                    scatter.y < 0 || scatter.y >= MechanicBoardFactory.BoardHeight)
                {
                    errors.Add($"BlockGroup scatter anchor ({scatter.x},{scatter.y}) is outside board.");
                    continue;
                }

                if (!seen.Add(scatter.y * MechanicBoardFactory.BoardWidth + scatter.x))
                {
                    errors.Add($"Duplicate BlockGroup scatter config at ({scatter.x},{scatter.y}).");
                }

                if (config.board == null || config.board.Count <= scatter.y ||
                    config.board[scatter.y] == null || config.board[scatter.y].Count <= scatter.x ||
                    config.board[scatter.y][scatter.x] == null ||
                    config.board[scatter.y][scatter.x].Count < 2 ||
                    config.board[scatter.y][scatter.x][0] != MechanicBlockTypes.BlockGroup)
                {
                    errors.Add($"BlockGroup scatter config at ({scatter.x},{scatter.y}) has no BlockGroup.");
                }

                if (scatter.variants == null || scatter.variants.Count != 4)
                {
                    errors.Add($"BlockGroup scatter config at ({scatter.x},{scatter.y}) requires four variants.");
                    continue;
                }

                for (int i = 0; i < scatter.variants.Count; i++)
                {
                    if (scatter.variants[i] < 0 || scatter.variants[i] > 7)
                    {
                        errors.Add($"BlockGroup scatter config at ({scatter.x},{scatter.y}) slot {i + 1} must be 0..7.");
                    }
                }
            }
        }

        private static void ValidateCrystals(List<List<List<int>>> board, List<string> errors)
        {
            if (board == null || board.Count != MechanicBoardFactory.BoardHeight)
            {
                return;
            }

            foreach (int crystalType in new[] { MechanicBlockTypes.Crystal, MechanicBlockTypes.CrystalBlue })
            {
            var visited = new bool[MechanicBoardFactory.BoardWidth, MechanicBoardFactory.BoardHeight];
            for (int jsonY = 0; jsonY < board.Count; jsonY++)
            {
                if (board[jsonY] == null)
                {
                    continue;
                }

                for (int x = 0; x < board[jsonY].Count && x < MechanicBoardFactory.BoardWidth; x++)
                {
                    var cell = board[jsonY][x];
                    if (!IsCrystalCell(cell, crystalType, out int variant) || !IsCrystalBase(variant))
                    {
                        continue;
                    }

                    int boardY = JsonYToBoardY(jsonY);
                    int direction = variant;
                    int dx;
                    int dy;
                    GetDirectionDelta(direction, out dx, out dy);
                    int length = 1;
                    visited[x, boardY] = true;

                    int cursorX = x + dx;
                    int cursorY = boardY + dy;
                    while (IsInside(cursorX, cursorY))
                    {
                        var nextCell = GetBoardCell(board, cursorX, cursorY);
                        if (!IsCrystalCell(nextCell, crystalType, out int nextVariant))
                        {
                            break;
                        }

                        if (nextVariant != direction + 4)
                        {
                            // Another path may touch this one at a base or at an extension
                            // facing a different direction. The runtime stops at either cell.
                            // The final visited check still rejects an orphan extension.
                            break;
                        }

                        visited[cursorX, cursorY] = true;
                        length++;
                        cursorX += dx;
                        cursorY += dy;
                    }

                    if (length < 2)
                    {
                        errors.Add($"Crystal base at ({x},{boardY}) must have at least one extension segment.");
                    }
                }
            }

            for (int jsonY = 0; jsonY < board.Count; jsonY++)
            {
                if (board[jsonY] == null)
                {
                    continue;
                }

                for (int x = 0; x < board[jsonY].Count && x < MechanicBoardFactory.BoardWidth; x++)
                {
                    var cell = board[jsonY][x];
                    if (!IsCrystalCell(cell, crystalType, out int variant) || IsCrystalBase(variant))
                    {
                        continue;
                    }

                    int boardY = JsonYToBoardY(jsonY);
                    if (!visited[x, boardY])
                    {
                        errors.Add($"Crystal extension at ({x},{boardY}) is not connected to a valid base.");
                    }
                }
            }
            }
        }

        private static bool IsCrystalCell(List<int> cell, int crystalType, out int variant)
        {
            variant = 0;
            if (cell == null || cell.Count < 2 || cell[0] != crystalType)
            {
                return false;
            }

            variant = cell[1];
            return true;
        }

        private static List<int> GetBoardCell(List<List<List<int>>> board, int x, int boardY)
        {
            int jsonY = BoardYToJsonY(boardY);
            if (board == null || jsonY < 0 || jsonY >= board.Count || board[jsonY] == null || x < 0 || x >= board[jsonY].Count)
            {
                return null;
            }

            return board[jsonY][x];
        }

        private static bool IsInside(int x, int y)
        {
            return x >= 0 && x < MechanicBoardFactory.BoardWidth && y >= 0 && y < MechanicBoardFactory.BoardHeight;
        }

        private static bool IsCrystalBase(int variant)
        {
            return variant >= 1 && variant <= 4;
        }

        private static void ValidatePipes(List<List<List<int>>> board, List<string> errors)
        {
            if (board == null || board.Count != MechanicBoardFactory.BoardHeight)
            {
                return;
            }

            var visited = new bool[MechanicBoardFactory.BoardWidth, MechanicBoardFactory.BoardHeight];
            for (int jsonY = 0; jsonY < board.Count; jsonY++)
            {
                if (board[jsonY] == null)
                {
                    continue;
                }

                for (int x = 0; x < board[jsonY].Count && x < MechanicBoardFactory.BoardWidth; x++)
                {
                    var cell = board[jsonY][x];
                    if (!IsPipeCell(cell, out int variant) || !IsPipeStart(variant))
                    {
                        continue;
                    }

                    int boardY = JsonYToBoardY(jsonY);
                    int moveDirection = variant;
                    int dx;
                    int dy;
                    GetDirectionDelta(moveDirection, out dx, out dy);
                    int cursorX = x + dx;
                    int cursorY = boardY + dy;
                    int length = 1;
                    visited[x, boardY] = true;
                    var pathVisited = new bool[MechanicBoardFactory.BoardWidth, MechanicBoardFactory.BoardHeight];
                    pathVisited[x, boardY] = true;

                    while (IsInside(cursorX, cursorY))
                    {
                        if (pathVisited[cursorX, cursorY])
                        {
                            errors.Add($"Pipe at ({x},{boardY}) loops at ({cursorX},{cursorY}).");
                            break;
                        }

                        var nextCell = GetBoardCell(board, cursorX, cursorY);
                        if (!IsPipeCell(nextCell, out int nextVariant))
                        {
                            break;
                        }

                        if (IsPipeStart(nextVariant))
                        {
                            errors.Add($"Pipe at ({x},{boardY}) runs into another start at ({cursorX},{cursorY}).");
                            break;
                        }

                        if (!TryGetPipeExitDirection(nextVariant, moveDirection, out int exitDirection))
                        {
                            errors.Add($"Pipe at ({x},{boardY}) cannot move through variant {nextVariant} at ({cursorX},{cursorY}) from direction {moveDirection}.");
                            break;
                        }

                        visited[cursorX, cursorY] = true;
                        pathVisited[cursorX, cursorY] = true;
                        length++;
                        moveDirection = exitDirection;
                        GetDirectionDelta(moveDirection, out dx, out dy);
                        cursorX += dx;
                        cursorY += dy;
                    }

                    if (length < 2)
                    {
                        errors.Add($"Pipe start at ({x},{boardY}) must have at least one connected segment.");
                    }
                }
            }

            for (int jsonY = 0; jsonY < board.Count; jsonY++)
            {
                if (board[jsonY] == null)
                {
                    continue;
                }

                for (int x = 0; x < board[jsonY].Count && x < MechanicBoardFactory.BoardWidth; x++)
                {
                    var cell = board[jsonY][x];
                    if (!IsPipeCell(cell, out int variant) || IsPipeStart(variant))
                    {
                        continue;
                    }

                    int boardY = JsonYToBoardY(jsonY);
                    if (!visited[x, boardY])
                    {
                        errors.Add($"Pipe segment at ({x},{boardY}) is not connected to a valid start.");
                    }
                }
            }
        }

        private static bool IsPipeCell(List<int> cell, out int variant)
        {
            variant = 0;
            if (cell == null || cell.Count < 2 || cell[0] != MechanicBlockTypes.Pipe)
            {
                return false;
            }

            variant = cell[1];
            return true;
        }

        private static bool IsPipeStart(int variant)
        {
            return variant >= 1 && variant <= 4;
        }

        private static bool TryGetPipeExitDirection(int variant, int moveDirection, out int exitDirection)
        {
            exitDirection = 0;
            switch (variant)
            {
                case 5:
                    return TryResolvePipeCorner(moveDirection, 2, 3, out exitDirection);
                case 6:
                    return TryResolvePipeCorner(moveDirection, 4, 3, out exitDirection);
                case 7:
                    return TryResolvePipeCorner(moveDirection, 4, 1, out exitDirection);
                case 8:
                    return TryResolvePipeCorner(moveDirection, 2, 1, out exitDirection);
                case 9:
                case 11:
                    if (moveDirection == 1 || moveDirection == 3)
                    {
                        exitDirection = moveDirection;
                        return true;
                    }

                    return false;
                case 10:
                case 12:
                    if (moveDirection == 2 || moveDirection == 4)
                    {
                        exitDirection = moveDirection;
                        return true;
                    }

                    return false;
                default:
                    return false;
            }
        }

        private static bool TryResolvePipeCorner(int moveDirection, int sideA, int sideB, out int exitDirection)
        {
            if (moveDirection == OppositeDirection(sideA))
            {
                exitDirection = sideB;
                return true;
            }

            if (moveDirection == OppositeDirection(sideB))
            {
                exitDirection = sideA;
                return true;
            }

            exitDirection = 0;
            return false;
        }

        private static int OppositeDirection(int direction)
        {
            switch (direction)
            {
                case 1:
                    return 3;
                case 2:
                    return 4;
                case 3:
                    return 1;
                case 4:
                    return 2;
                default:
                    return 0;
            }
        }

        private static void GetDirectionDelta(int direction, out int dx, out int dy)
        {
            dx = 0;
            dy = 0;
            switch (direction)
            {
                case 1:
                    dy = 1;
                    break;
                case 2:
                    dx = 1;
                    break;
                case 3:
                    dy = -1;
                    break;
                case 4:
                    dx = -1;
                    break;
            }
        }

        private static int BoardYToJsonY(int boardY)
        {
            return MechanicBoardFactory.BoardHeight - 1 - boardY;
        }

        private static int JsonYToBoardY(int jsonY)
        {
            return MechanicBoardFactory.BoardHeight - 1 - jsonY;
        }

        private static void ValidateBlockQueue(List<List<List<int>>> blockQueue, List<string> errors)
        {
            if (blockQueue == null)
            {
                return;
            }

            for (int i = 0; i < blockQueue.Count; i++)
            {
                var matrix = blockQueue[i];
                if (matrix == null || matrix.Count != MechanicBoardFactory.QueueMatrixSize)
                {
                    errors.Add($"Queue block {i} must contain 5 rows.");
                    continue;
                }

                bool hasCell = false;
                for (int y = 0; y < matrix.Count; y++)
                {
                    if (matrix[y] == null || matrix[y].Count != MechanicBoardFactory.QueueMatrixSize)
                    {
                        errors.Add($"Queue block {i} row {y} must contain 5 cells.");
                        continue;
                    }

                    for (int x = 0; x < matrix[y].Count; x++)
                    {
                        int value = matrix[y][x];
                        // 1 is the original random-color occupancy marker.
                        // Values 2-7 are explicit Normal color variants, and
                        // value 8 is the editor/runtime compatibility encoding
                        // for explicit Normal variant 1 (yellow).
                        if (value < 0
                            || (value > 7 && value != MechanicBlockDefs.ExplicitFirstNormalColorQueueValue))
                        {
                            errors.Add($"Queue block {i} cell ({x},{y}) must be 0-7 or {MechanicBlockDefs.ExplicitFirstNormalColorQueueValue}.");
                        }

                        hasCell |= value > 0;
                    }
                }

                if (!hasCell)
                {
                    errors.Add($"Queue block {i} is empty.");
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;

namespace Grimatch
{
    public readonly struct BoardPosition : IEquatable<BoardPosition>
    {
        public BoardPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }
        public int Y { get; }

        public bool Equals(BoardPosition other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is BoardPosition other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (X * 397) ^ Y;
            }
        }
    }

    public sealed class MatchGroup
    {
        public MatchGroup(TileCategory category, List<BoardPosition> positions)
        {
            Category = category;
            Positions = positions;
        }

        public TileCategory Category { get; }
        public IReadOnlyList<BoardPosition> Positions { get; }
        public int Size => Positions.Count;
    }

    /// <summary>
    /// Owns the logical board. Coordinates use (0, 0) as the bottom-left cell.
    /// </summary>
    public sealed class BoardModel
    {
        private const int MaximumGenerationAttempts = 512;

        private readonly TileCategory?[,] cells;
        private readonly TileCategory[] categories;
        private readonly Random random;

        public BoardModel(int width, int height, int seed)
        {
            if (width < 3)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "Board width must be at least three.");
            }

            if (height < 3)
            {
                throw new ArgumentOutOfRangeException(nameof(height), "Board height must be at least three.");
            }

            Width = width;
            Height = height;
            cells = new TileCategory?[width, height];
            categories = (TileCategory[])Enum.GetValues(typeof(TileCategory));
            random = new Random(seed);
        }

        public int Width { get; }
        public int Height { get; }

        public TileCategory? GetCell(int x, int y)
        {
            ValidateCoordinates(x, y);
            return cells[x, y];
        }

        public bool AreAdjacent(BoardPosition first, BoardPosition second)
        {
            return Math.Abs(first.X - second.X) + Math.Abs(first.Y - second.Y) == 1;
        }

        public void GeneratePlayableBoard()
        {
            for (int attempt = 0; attempt < MaximumGenerationAttempts; attempt++)
            {
                FillWithoutStartingMatches();
                if (HasValidMove())
                {
                    return;
                }
            }

            throw new InvalidOperationException("Unable to generate a playable board.");
        }

        public void Swap(BoardPosition first, BoardPosition second)
        {
            ValidateCoordinates(first.X, first.Y);
            ValidateCoordinates(second.X, second.Y);

            if (!AreAdjacent(first, second))
            {
                throw new ArgumentException("Only adjacent tiles can be swapped.");
            }

            SwapUnchecked(first, second);
        }

        public List<MatchGroup> FindMatches()
        {
            List<MatchGroup> matches = new List<MatchGroup>();

            for (int y = 0; y < Height; y++)
            {
                int x = 0;
                while (x < Width)
                {
                    TileCategory? category = cells[x, y];
                    if (!category.HasValue)
                    {
                        x++;
                        continue;
                    }

                    int end = x + 1;
                    while (end < Width && cells[end, y] == category)
                    {
                        end++;
                    }

                    if (end - x >= 3)
                    {
                        List<BoardPosition> positions = new List<BoardPosition>(end - x);
                        for (int matchX = x; matchX < end; matchX++)
                        {
                            positions.Add(new BoardPosition(matchX, y));
                        }

                        matches.Add(new MatchGroup(category.Value, positions));
                    }

                    x = end;
                }
            }

            for (int x = 0; x < Width; x++)
            {
                int y = 0;
                while (y < Height)
                {
                    TileCategory? category = cells[x, y];
                    if (!category.HasValue)
                    {
                        y++;
                        continue;
                    }

                    int end = y + 1;
                    while (end < Height && cells[x, end] == category)
                    {
                        end++;
                    }

                    if (end - y >= 3)
                    {
                        List<BoardPosition> positions = new List<BoardPosition>(end - y);
                        for (int matchY = y; matchY < end; matchY++)
                        {
                            positions.Add(new BoardPosition(x, matchY));
                        }

                        matches.Add(new MatchGroup(category.Value, positions));
                    }

                    y = end;
                }
            }

            return matches;
        }

        public void ClearMatches(IReadOnlyList<MatchGroup> matches)
        {
            HashSet<BoardPosition> clearedPositions = new HashSet<BoardPosition>();

            for (int groupIndex = 0; groupIndex < matches.Count; groupIndex++)
            {
                IReadOnlyList<BoardPosition> positions = matches[groupIndex].Positions;
                for (int positionIndex = 0; positionIndex < positions.Count; positionIndex++)
                {
                    BoardPosition position = positions[positionIndex];
                    if (clearedPositions.Add(position))
                    {
                        cells[position.X, position.Y] = null;
                    }
                }
            }
        }

        public void CollapseAndRefill()
        {
            for (int x = 0; x < Width; x++)
            {
                int writeY = 0;
                for (int readY = 0; readY < Height; readY++)
                {
                    if (!cells[x, readY].HasValue)
                    {
                        continue;
                    }

                    cells[x, writeY] = cells[x, readY];
                    if (writeY != readY)
                    {
                        cells[x, readY] = null;
                    }

                    writeY++;
                }

                while (writeY < Height)
                {
                    cells[x, writeY] = RandomCategory();
                    writeY++;
                }
            }
        }

        public bool HasValidMove()
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    BoardPosition current = new BoardPosition(x, y);

                    if (x + 1 < Width && SwapWouldCreateMatch(current, new BoardPosition(x + 1, y)))
                    {
                        return true;
                    }

                    if (y + 1 < Height && SwapWouldCreateMatch(current, new BoardPosition(x, y + 1)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool EnsurePlayableBoard()
        {
            if (FindMatches().Count > 0)
            {
                throw new InvalidOperationException("The board must be stable before checking for valid moves.");
            }

            if (HasValidMove())
            {
                return false;
            }

            GeneratePlayableBoard();
            return true;
        }

        private bool SwapWouldCreateMatch(BoardPosition first, BoardPosition second)
        {
            SwapUnchecked(first, second);
            bool createsMatch = FindMatches().Count > 0;
            SwapUnchecked(first, second);
            return createsMatch;
        }

        private void FillWithoutStartingMatches()
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    List<TileCategory> candidates = new List<TileCategory>(categories.Length);
                    for (int categoryIndex = 0; categoryIndex < categories.Length; categoryIndex++)
                    {
                        TileCategory candidate = categories[categoryIndex];
                        if (!WouldCreateImmediateMatch(x, y, candidate))
                        {
                            candidates.Add(candidate);
                        }
                    }

                    cells[x, y] = candidates[random.Next(candidates.Count)];
                }
            }
        }

        private bool WouldCreateImmediateMatch(int x, int y, TileCategory candidate)
        {
            bool horizontalMatch = x >= 2 && cells[x - 1, y] == candidate && cells[x - 2, y] == candidate;
            bool verticalMatch = y >= 2 && cells[x, y - 1] == candidate && cells[x, y - 2] == candidate;
            return horizontalMatch || verticalMatch;
        }

        private TileCategory RandomCategory()
        {
            return categories[random.Next(categories.Length)];
        }

        private void SwapUnchecked(BoardPosition first, BoardPosition second)
        {
            TileCategory? temporary = cells[first.X, first.Y];
            cells[first.X, first.Y] = cells[second.X, second.Y];
            cells[second.X, second.Y] = temporary;
        }

        private void ValidateCoordinates(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height)
            {
                throw new ArgumentOutOfRangeException($"Board position ({x}, {y}) is outside the board.");
            }
        }
    }
}

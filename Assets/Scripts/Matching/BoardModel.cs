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

        public override string ToString()
        {
            return $"({X}, {Y})";
        }
    }

    public enum MatchOrientation
    {
        Horizontal,
        Vertical
    }

    public enum SpecialTileType
    {
        None,
        Bomb,
        Lightning,
        Lantern
    }

    public enum LightningDirection
    {
        None,
        Row,
        Column
    }

    public readonly struct SpecialTileData
    {
        public SpecialTileData(SpecialTileType type, LightningDirection lightningDirection = LightningDirection.None)
        {
            Type = type;
            LightningDirection = type == SpecialTileType.Lightning ? lightningDirection : LightningDirection.None;
        }

        public SpecialTileType Type { get; }
        public LightningDirection LightningDirection { get; }
        public bool IsSpecial => Type != SpecialTileType.None;
    }

    public enum TileModifierType
    {
        None,
        Cursed
    }

    public readonly struct TileModifierData
    {
        public TileModifierData(TileModifierType type)
        {
            Type = type;
        }

        public TileModifierType Type { get; }
        public bool IsCursed => Type == TileModifierType.Cursed;
    }

    public sealed class MatchGroup
    {
        public MatchGroup(TileCategory category, MatchOrientation orientation, List<BoardPosition> positions)
        {
            Category = category;
            Orientation = orientation;
            Positions = positions ?? throw new ArgumentNullException(nameof(positions));
        }

        public TileCategory Category { get; }
        public MatchOrientation Orientation { get; }
        public IReadOnlyList<BoardPosition> Positions { get; }
        public int Size => Positions.Count;

        public bool Contains(BoardPosition position)
        {
            for (int index = 0; index < Positions.Count; index++)
            {
                if (Positions[index].Equals(position))
                {
                    return true;
                }
            }

            return false;
        }
    }

    public readonly struct SpecialActivation
    {
        public SpecialActivation(BoardPosition position, SpecialTileData special)
        {
            Position = position;
            Special = special;
        }

        public BoardPosition Position { get; }
        public SpecialTileData Special { get; }
    }

    public sealed class SpecialResolution
    {
        public SpecialResolution(
            HashSet<BoardPosition> positionsToClear,
            List<SpecialActivation> activations,
            int lanternActivations,
            bool safetyLimitReached)
        {
            PositionsToClear = positionsToClear;
            Activations = activations;
            LanternActivations = lanternActivations;
            SafetyLimitReached = safetyLimitReached;
        }

        public HashSet<BoardPosition> PositionsToClear { get; }
        public IReadOnlyList<SpecialActivation> Activations { get; }
        public int LanternActivations { get; }
        public bool SafetyLimitReached { get; }
    }

    /// <summary>
    /// Owns the logical board. Coordinates use (0, 0) as the bottom-left cell.
    /// A special tile keeps an underlying category so it can participate in normal matches.
    /// </summary>
    public sealed class BoardModel
    {
        private const int MaximumGenerationAttempts = 512;

        private readonly TileCategory?[,] cells;
        private readonly SpecialTileData[,] specials;
        private readonly TileModifierData[,] modifiers;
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
            specials = new SpecialTileData[width, height];
            modifiers = new TileModifierData[width, height];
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

        public SpecialTileData GetSpecial(int x, int y)
        {
            ValidateCoordinates(x, y);
            return specials[x, y];
        }

        public TileModifierData GetModifier(int x, int y)
        {
            ValidateCoordinates(x, y);
            return modifiers[x, y];
        }

        public List<BoardPosition> ApplyRandomCurses(int requestedCount)
        {
            List<BoardPosition> candidates = new List<BoardPosition>();
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (cells[x, y].HasValue &&
                        !specials[x, y].IsSpecial &&
                        !modifiers[x, y].IsCursed)
                    {
                        candidates.Add(new BoardPosition(x, y));
                    }
                }
            }

            for (int index = candidates.Count - 1; index > 0; index--)
            {
                int swapIndex = random.Next(index + 1);
                BoardPosition temporary = candidates[index];
                candidates[index] = candidates[swapIndex];
                candidates[swapIndex] = temporary;
            }

            int appliedCount = Math.Min(Math.Max(0, requestedCount), candidates.Count);
            List<BoardPosition> cursedPositions = new List<BoardPosition>(appliedCount);
            for (int index = 0; index < appliedCount; index++)
            {
                BoardPosition position = candidates[index];
                modifiers[position.X, position.Y] = new TileModifierData(TileModifierType.Cursed);
                cursedPositions.Add(position);
            }

            return cursedPositions;
        }

        public int CountCursedTiles()
        {
            int count = 0;
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (modifiers[x, y].IsCursed)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        public int CountCursedTiles(IEnumerable<BoardPosition> positions)
        {
            if (positions == null)
            {
                throw new ArgumentNullException(nameof(positions));
            }

            HashSet<BoardPosition> uniquePositions = new HashSet<BoardPosition>();
            int count = 0;
            foreach (BoardPosition position in positions)
            {
                ValidateCoordinates(position.X, position.Y);
                if (uniquePositions.Add(position) && modifiers[position.X, position.Y].IsCursed)
                {
                    count++;
                }
            }

            return count;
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

                        matches.Add(new MatchGroup(category.Value, MatchOrientation.Horizontal, positions));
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

                        matches.Add(new MatchGroup(category.Value, MatchOrientation.Vertical, positions));
                    }

                    y = end;
                }
            }

            return matches;
        }

        public bool TryCreateSpecial(
            MatchGroup match,
            SpecialTileType specialType,
            BoardPosition? preferredPrimary,
            BoardPosition? preferredSecondary,
            ISet<BoardPosition> reservedPositions,
            out BoardPosition createdPosition)
        {
            if (match == null)
            {
                throw new ArgumentNullException(nameof(match));
            }

            if (specialType == SpecialTileType.None)
            {
                createdPosition = default;
                return false;
            }

            List<BoardPosition> candidates = new List<BoardPosition>(match.Positions.Count + 2);
            AddCandidateIfMatched(candidates, match, preferredPrimary);
            AddCandidateIfMatched(candidates, match, preferredSecondary);
            AddCandidate(candidates, match.Positions[match.Positions.Count / 2]);

            for (int index = 0; index < match.Positions.Count; index++)
            {
                AddCandidate(candidates, match.Positions[index]);
            }

            for (int index = 0; index < candidates.Count; index++)
            {
                BoardPosition candidate = candidates[index];
                if (!cells[candidate.X, candidate.Y].HasValue ||
                    specials[candidate.X, candidate.Y].IsSpecial)
                {
                    continue;
                }

                if (reservedPositions != null && reservedPositions.Contains(candidate))
                {
                    continue;
                }

                LightningDirection direction = LightningDirection.None;
                if (specialType == SpecialTileType.Lightning)
                {
                    direction = match.Orientation == MatchOrientation.Horizontal
                        ? LightningDirection.Row
                        : LightningDirection.Column;
                }

                specials[candidate.X, candidate.Y] = new SpecialTileData(specialType, direction);
                modifiers[candidate.X, candidate.Y] = default;
                createdPosition = candidate;
                return true;
            }

            createdPosition = default;
            return false;
        }

        public SpecialResolution ResolveSpecials(
            IEnumerable<BoardPosition> initialClearPositions,
            ISet<BoardPosition> protectedPositions,
            int bombRadius,
            int maximumActivations)
        {
            if (initialClearPositions == null)
            {
                throw new ArgumentNullException(nameof(initialClearPositions));
            }

            if (bombRadius < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bombRadius));
            }

            if (maximumActivations <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumActivations));
            }

            HashSet<BoardPosition> positionsToClear = new HashSet<BoardPosition>();
            Queue<BoardPosition> activationQueue = new Queue<BoardPosition>();

            foreach (BoardPosition position in initialClearPositions)
            {
                ValidateCoordinates(position.X, position.Y);
                if (protectedPositions != null && protectedPositions.Contains(position))
                {
                    continue;
                }

                positionsToClear.Add(position);
                if (specials[position.X, position.Y].IsSpecial)
                {
                    activationQueue.Enqueue(position);
                }
            }

            HashSet<BoardPosition> activatedPositions = new HashSet<BoardPosition>();
            List<SpecialActivation> activations = new List<SpecialActivation>();
            int lanternActivations = 0;

            while (activationQueue.Count > 0 && activations.Count < maximumActivations)
            {
                BoardPosition position = activationQueue.Dequeue();
                if (!activatedPositions.Add(position))
                {
                    continue;
                }

                SpecialTileData special = specials[position.X, position.Y];
                if (!special.IsSpecial)
                {
                    continue;
                }

                activations.Add(new SpecialActivation(position, special));
                if (special.Type == SpecialTileType.Lantern)
                {
                    lanternActivations++;
                }

                AddSpecialAffectedPositions(
                    position,
                    special,
                    bombRadius,
                    protectedPositions,
                    positionsToClear,
                    activationQueue,
                    activatedPositions);
            }

            return new SpecialResolution(
                positionsToClear,
                activations,
                lanternActivations,
                activationQueue.Count > 0);
        }

        public void ClearPositions(IEnumerable<BoardPosition> positions)
        {
            if (positions == null)
            {
                throw new ArgumentNullException(nameof(positions));
            }

            foreach (BoardPosition position in positions)
            {
                ValidateCoordinates(position.X, position.Y);
                cells[position.X, position.Y] = null;
                specials[position.X, position.Y] = default;
                modifiers[position.X, position.Y] = default;
            }
        }

        public void ClearMatches(IReadOnlyList<MatchGroup> matches)
        {
            if (matches == null)
            {
                throw new ArgumentNullException(nameof(matches));
            }

            HashSet<BoardPosition> clearedPositions = new HashSet<BoardPosition>();
            for (int groupIndex = 0; groupIndex < matches.Count; groupIndex++)
            {
                IReadOnlyList<BoardPosition> positions = matches[groupIndex].Positions;
                for (int positionIndex = 0; positionIndex < positions.Count; positionIndex++)
                {
                    clearedPositions.Add(positions[positionIndex]);
                }
            }

            ClearPositions(clearedPositions);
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
                        specials[x, readY] = default;
                        modifiers[x, readY] = default;
                        continue;
                    }

                    cells[x, writeY] = cells[x, readY];
                    specials[x, writeY] = specials[x, readY];
                    modifiers[x, writeY] = modifiers[x, readY];
                    if (writeY != readY)
                    {
                        cells[x, readY] = null;
                        specials[x, readY] = default;
                        modifiers[x, readY] = default;
                    }

                    writeY++;
                }

                while (writeY < Height)
                {
                    cells[x, writeY] = RandomCategory();
                    specials[x, writeY] = default;
                    modifiers[x, writeY] = default;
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

        private void AddSpecialAffectedPositions(
            BoardPosition origin,
            SpecialTileData special,
            int bombRadius,
            ISet<BoardPosition> protectedPositions,
            HashSet<BoardPosition> positionsToClear,
            Queue<BoardPosition> activationQueue,
            HashSet<BoardPosition> activatedPositions)
        {
            switch (special.Type)
            {
                case SpecialTileType.Bomb:
                    for (int y = origin.Y - bombRadius; y <= origin.Y + bombRadius; y++)
                    {
                        for (int x = origin.X - bombRadius; x <= origin.X + bombRadius; x++)
                        {
                            AddAffectedPosition(
                                new BoardPosition(x, y),
                                protectedPositions,
                                positionsToClear,
                                activationQueue,
                                activatedPositions);
                        }
                    }

                    break;
                case SpecialTileType.Lightning:
                    if (special.LightningDirection == LightningDirection.Column)
                    {
                        for (int y = 0; y < Height; y++)
                        {
                            AddAffectedPosition(
                                new BoardPosition(origin.X, y),
                                protectedPositions,
                                positionsToClear,
                                activationQueue,
                                activatedPositions);
                        }
                    }
                    else
                    {
                        for (int x = 0; x < Width; x++)
                        {
                            AddAffectedPosition(
                                new BoardPosition(x, origin.Y),
                                protectedPositions,
                                positionsToClear,
                                activationQueue,
                                activatedPositions);
                        }
                    }

                    break;
                case SpecialTileType.Lantern:
                    AddAffectedPosition(
                        origin,
                        protectedPositions,
                        positionsToClear,
                        activationQueue,
                        activatedPositions);
                    break;
            }
        }

        private void AddAffectedPosition(
            BoardPosition position,
            ISet<BoardPosition> protectedPositions,
            HashSet<BoardPosition> positionsToClear,
            Queue<BoardPosition> activationQueue,
            HashSet<BoardPosition> activatedPositions)
        {
            if (position.X < 0 || position.X >= Width || position.Y < 0 || position.Y >= Height)
            {
                return;
            }

            if (protectedPositions != null && protectedPositions.Contains(position))
            {
                return;
            }

            positionsToClear.Add(position);
            if (specials[position.X, position.Y].IsSpecial && !activatedPositions.Contains(position))
            {
                activationQueue.Enqueue(position);
            }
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
                    specials[x, y] = default;
                    modifiers[x, y] = default;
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
            TileCategory? temporaryCell = cells[first.X, first.Y];
            cells[first.X, first.Y] = cells[second.X, second.Y];
            cells[second.X, second.Y] = temporaryCell;

            SpecialTileData temporarySpecial = specials[first.X, first.Y];
            specials[first.X, first.Y] = specials[second.X, second.Y];
            specials[second.X, second.Y] = temporarySpecial;

            TileModifierData temporaryModifier = modifiers[first.X, first.Y];
            modifiers[first.X, first.Y] = modifiers[second.X, second.Y];
            modifiers[second.X, second.Y] = temporaryModifier;
        }

        private static void AddCandidateIfMatched(
            List<BoardPosition> candidates,
            MatchGroup match,
            BoardPosition? candidate)
        {
            if (candidate.HasValue && match.Contains(candidate.Value))
            {
                AddCandidate(candidates, candidate.Value);
            }
        }

        private static void AddCandidate(List<BoardPosition> candidates, BoardPosition candidate)
        {
            if (!candidates.Contains(candidate))
            {
                candidates.Add(candidate);
            }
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

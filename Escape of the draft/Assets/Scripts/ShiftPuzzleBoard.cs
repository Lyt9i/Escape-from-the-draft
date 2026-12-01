using System.Collections.Generic;
using UnityEngine;

public sealed class ShiftPuzzleBoard
{
    public const int TutorialLength = 5;
    private readonly List<bool[]> history = new List<bool[]>();
    private readonly List<int> inkCells = new List<int>();
    public IReadOnlyList<int> InkCells => inkCells;

    public int Columns { get; }
    public int Rows { get; }
    public int PlayerCell { get; private set; }
    public int DoorCell { get; private set; }
    public int StarCell { get; private set; }
    public int Moves { get; private set; }
    public int Par { get; private set; }
    public int OpeningSheet { get; private set; }

    private bool[] cells;
    private bool[] initialCells;

    public ShiftPuzzleBoard(int columns, int rows)
    {
        Columns = columns;
        Rows = rows;
    }

    public void Generate(int sheet, bool tutorial = false)
    {
        Moves = 0;
        history.Clear();

        OpeningSheet = tutorial && Columns == 6 && Rows == 6 && sheet >= 0 && sheet < TutorialLength ? sheet + 1 : 0;
        if (OpeningSheet != 0)
        {
            GenerateOpening();
            initialCells = Copy(cells);
            return;
        }
        if (sheet >= 20 && Columns == 6 && Rows == 6)
        {
            // Normally prepared across frames while the player is on sheet 20.
            foreach (var step in PrepareLateLayouts()) { }
            GenerateLateLayout(sheet);
            initialCells = Copy(cells);
            return;
        }
        int minimum = MinimumMoves(sheet);
        // Both gameplay scenes use 6x6. Preserve the existing shuffle for custom Inspector sizes.
        bool standardBoard = Columns == 6 && Rows == 6;
        int layouts = standardBoard ? 6 : 1;
        for (int i = 0; i < layouts; i++)
        {
            if (TryGenerateLayout(sheet, minimum, standardBoard))
            {
                initialCells = Copy(cells);
                return;
            }
        }
        UseReserveLayout(minimum);
        initialCells = Copy(cells);
    }

    private void GenerateOpening()
    {
        // Cell numbers run left to right from the bottom row. The first five pages
        // introduce the swipe, a detached corner, planning, then a fixed ink blot.
        switch (OpeningSheet)
        {
            case 1: SetOpeningLayout(12, 23, 15, 1, -1, 13, 14, 15, 20, 21); break;
            case 2: SetOpeningLayout(12, 29, 14, 2, -1, 1, 14, 19, 20, 26, 27, 31); break;
            case 3: SetOpeningLayout(12, 23, 15, 3, -1, 2, 8, 13, 15, 21); break;
            case 4: SetOpeningLayout(12, 23, 15, 3, 20, 7, 14, 17, 19, 21); break;
            case 5: SetOpeningLayout(18, 17, 21, 3, 14, 7, 13, 15, 20, 23); break;
        }
    }

    private void SetOpeningLayout(int player, int door, int star, int par, int ink, params int[] route)
    {
        PlayerCell = player;
        DoorCell = door;
        StarCell = star;
        Par = par;
        inkCells.Clear();
        if (ink >= 0)
            inkCells.Add(ink);
        cells = new bool[Columns * Rows];
        foreach (int cell in route)
            cells[cell] = true;
    }

    private static int MinimumMoves(int sheet)
    {
        if (sheet == 0) return 1;
        if (sheet == 1) return 2;
        if (sheet < 12) return 3;
        if (sheet < 19) return 4;
        return 5;
    }

    private struct LateLayout
    {
        public ulong tiles;
        public int star;
    }

    private readonly List<List<LateLayout>> lateLayouts = new List<List<LateLayout>>();
    public bool LateLayoutsReady { get; private set; }

    public IEnumerable<object> PrepareLateLayouts()
    {
        if (LateLayoutsReady || Columns != 6 || Rows != 6)
            yield break;

        // Five tiles are exactly enough to span opposite edges one row apart.
        // Every winning board therefore turns down once, in one of the six columns.
        var model = new ShiftPuzzleBoard(6, 6) { PlayerCell = 12, DoorCell = 23 };
        model.inkCells.Add(9);
        model.inkCells.Add(26);
        var search = new SolutionSearch(model);
        var visited = new HashSet<ulong>();
        var frontier = new List<LateLayout>();
        for (int pivot = 0; pivot < 6; pivot++)
        {
            ulong tiles = 0;
            for (int x = 1; x <= pivot; x++) tiles |= 1UL << model.Cell(x, 2);
            for (int x = pivot; x < 5; x++) tiles |= 1UL << model.Cell(x, 3);
            visited.Add(tiles);
            frontier.Add(new LateLayout { tiles = tiles, star = model.Cell(2, pivot >= 2 ? 2 : 3) });
        }

        lateLayouts.Clear();
        var timer = System.Diagnostics.Stopwatch.StartNew();
        ulong firstNeighbours = 0, secondNeighbours = 0;
        foreach (int cell in model.Neighbours(9)) firstNeighbours |= 1UL << cell;
        foreach (int cell in model.Neighbours(26)) secondNeighbours |= 1UL << cell;
        while (frontier.Count > 0)
        {
            var eligible = new List<LateLayout>();
            lateLayouts.Add(eligible);
            var next = new List<LateLayout>();
            foreach (LateLayout layout in frontier)
            {
                if ((layout.tiles & firstNeighbours) != 0 && (layout.tiles & secondNeighbours) != 0)
                    eligible.Add(layout);
                search.Expand(layout.tiles, layout.star, visited, next);
                if (timer.ElapsedMilliseconds >= 3)
                {
                    yield return null;
                    timer.Restart();
                }
            }
            frontier = next;
        }
        while (lateLayouts[lateLayouts.Count - 1].Count == 0)
            lateLayouts.RemoveAt(lateLayouts.Count - 1);
        LateLayoutsReady = true;
    }

    private void GenerateLateLayout(int sheet)
    {
        int minimum = Mathf.Min(6 + (sheet - 20) / 5, lateLayouts.Count - 1);
        Par = Random.Range(minimum, Mathf.Min(minimum + 1, lateLayouts.Count - 1) + 1);
        List<LateLayout> choices = lateLayouts[Par];
        LateLayout layout = choices[Random.Range(0, choices.Count)];
        bool flipX = Random.value < 0.5f;
        bool flipY = Random.value < 0.5f;
        PlayerCell = MirrorCell(flipX ? 23 : 12, flipX, flipY);
        DoorCell = MirrorCell(flipX ? 12 : 23, flipX, flipY);
        StarCell = MirrorCell(layout.star, flipX, flipY);
        inkCells.Clear();
        inkCells.Add(MirrorCell(9, flipX, flipY));
        inkCells.Add(MirrorCell(26, flipX, flipY));
        cells = new bool[36];
        for (int i = 0; i < cells.Length; i++)
            cells[MirrorCell(i, flipX, flipY)] = (layout.tiles & (1UL << i)) != 0;
    }

    private int MirrorCell(int cell, bool flipX, bool flipY)
    {
        int x = Column(cell), y = Row(cell);
        return Cell(flipX ? 5 - x : x, flipY ? 5 - y : y);
    }

    private bool TryGenerateLayout(int sheet, int minimum, bool standardBoard)
    {
        int playerRow = Random.Range(1, Rows - 1);
        int doorRow;

        do
        {
            doorRow = Random.Range(0, Rows);
        }
        while (doorRow == playerRow);

        PlayerCell = Cell(0, playerRow);
        DoorCell = Cell(Columns - 1, doorRow);

        int pivotColumn = Random.Range(2, Columns - 1);
        int starRow = Mathf.RoundToInt((playerRow + doorRow) * 0.5f);
        StarCell = Cell(pivotColumn, starRow);

        bool[] solvedCells = new bool[Columns * Rows];

        for (int column = 1; column <= pivotColumn; column++)
            solvedCells[Cell(column, playerRow)] = true;

        for (int row = Mathf.Min(playerRow, doorRow); row <= Mathf.Max(playerRow, doorRow); row++)
            solvedCells[Cell(pivotColumn, row)] = true;

        for (int column = pivotColumn; column < Columns - 1; column++)
            solvedCells[Cell(column, doorRow)] = true;

        inkCells.Clear();
        if (sheet >= (standardBoard ? 3 : 10))
        {
            var candidates = new List<int>();
            for (int column = 1; column < Columns - 1; column++)
                if (column != pivotColumn)
                    candidates.Add(column);

            int count = Mathf.Min(sheet >= 15 ? 2 : 1, candidates.Count);
            for (int i = 0; i < count; i++)
            {
                int pick = Random.Range(0, candidates.Count);
                int column = candidates[pick];
                int routeRow = column < pivotColumn ? playerRow : doorRow;
                int oppositeRow = column < pivotColumn ? doorRow : playerRow;
                int inkRow = routeRow + (oppositeRow > routeRow ? 1 : -1);
                inkCells.Add(Cell(column, inkRow));
                candidates.RemoveAt(pick);
            }
        }

        bool[] cleanRoute = standardBoard ? null : Copy(solvedCells);
        for (int i = 0; i < 3; i++)
        {
            int randomCell;

            do
            {
                randomCell = Random.Range(0, solvedCells.Length);
            }
            while (randomCell == PlayerCell || randomCell == DoorCell || IsInkCell(randomCell));

            solvedCells[randomCell] = true;
        }

        var search = standardBoard ? new SolutionSearch(this) : null;
        int attempts = standardBoard ? 12 : 100;
        int scrambleCount = standardBoard ? minimum + 1 : Mathf.Min(5, 2 + sheet / 3);
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            cells = Copy(solvedCells);
            if (standardBoard)
                search.Shuffle(cells, scrambleCount);
            else
            {
                for (int i = 0; i < scrambleCount; i++)
                {
                    bool shiftRow = Random.value > 0.5f;
                    int index = Random.Range(0, shiftRow ? Rows : Columns);
                    int direction = Random.value > 0.5f ? 1 : -1;
                    RotateLine(shiftRow, index, direction);
                }
            }

            if (!HasPath() && inkCells.TrueForAll(HasRouteNeighbour))
            {
                // Reversing the shuffle is a known solution, so only shorter solutions need testing.
                int moves = search == null ? scrambleCount : search.Shortest(cells, scrambleCount);
                if (standardBoard && moves < minimum)
                    continue;
                Par = moves;
                return true;
            }
        }

        if (standardBoard)
            return false;
        cells = cleanRoute;
        RotateLine(false, pivotColumn, doorRow > playerRow ? 1 : -1);
        Debug.Assert(!HasPath());
        Par = 1;
        return true;
    }

    private void UseReserveLayout(int minimum)
    {
        // Measured shortest solutions for each obstacle tier, used when the retry budget runs out.
        int[] route;
        if (inkCells.Count == 2)
        {
            PlayerCell = 24; DoorCell = 23; StarCell = 26; Par = 5;
            inkCells[0] = 27; inkCells[1] = 28;
            route = new[] { 12, 15, 25, 32, 33, 34, 35 };
        }
        else if (inkCells.Count == 1)
        {
            PlayerCell = 18; DoorCell = 11; StarCell = 16; Par = 4;
            inkCells[0] = 15;
            route = new[] { 2, 4, 10, 12, 16, 17, 20, 25, 26 };
        }
        else if (minimum == 3)
        {
            PlayerCell = 6; DoorCell = 5; StarCell = 3; Par = 3;
            route = new[] { 1, 3, 9, 10, 20, 32, 34 };
        }
        else
        {
            PlayerCell = 12; DoorCell = 23; StarCell = 15; Par = 2;
            route = new[] { 14, 15, 16, 21, 28 };
        }
        cells = new bool[Columns * Rows];
        foreach (int cell in route)
            cells[cell] = true;
    }

    // Search positions fit in 36 bits on the gameplay board. Each edge is one legal swipe.
    private sealed class SolutionSearch
    {
        private readonly Rotation[] rotations = new Rotation[24];
        private readonly ulong player;
        private readonly ulong door;
        private readonly ulong leftEdge;
        private readonly HashSet<ulong> visited = new HashSet<ulong>();
        private readonly Queue<ulong> queue = new Queue<ulong>();

        private sealed class Rotation
        {
            public ulong fixedCells;
            public ulong[] masks;
            public int[] offsets;

            public ulong Apply(ulong board)
            {
                ulong result = board & fixedCells;
                for (int i = 0; i < masks.Length; i++)
                {
                    ulong bits = board & masks[i];
                    int offset = offsets[i];
                    result |= offset > 0 ? bits << offset : bits >> -offset;
                }
                return result;
            }
        }

        public SolutionSearch(ShiftPuzzleBoard board)
        {
            player = 1UL << board.PlayerCell;
            door = 1UL << board.DoorCell;
            for (int row = 0; row < 6; row++)
                leftEdge |= 1UL << board.Cell(0, row);

            for (int i = 0; i < 12; i++)
            {
                List<int> line = board.MovableLine(i < 6, i % 6);
                ulong lineMask = 0;
                foreach (int cell in line)
                    lineMask |= 1UL << cell;

                for (int direction = -1; direction <= 1; direction += 2)
                {
                    var groups = new Dictionary<int, ulong>();
                    for (int j = 0; j < line.Count; j++)
                    {
                        int offset = line[Modulo(j + direction, line.Count)] - line[j];
                        groups.TryGetValue(offset, out ulong mask);
                        groups[offset] = mask | (1UL << line[j]);
                    }
                    var rotation = new Rotation { fixedCells = ~lineMask,
                        masks = new ulong[groups.Count], offsets = new int[groups.Count] };
                    int group = 0;
                    foreach (var pair in groups)
                    {
                        rotation.offsets[group] = pair.Key;
                        rotation.masks[group++] = pair.Value;
                    }
                    rotations[2 * i + (direction + 1) / 2] = rotation;
                }
            }
        }

        private static ulong Pack(bool[] cells)
        {
            ulong bits = 0;
            for (int i = 0; i < cells.Length; i++)
                if (cells[i])
                    bits |= 1UL << i;
            return bits;
        }

        public void Expand(ulong tiles, int star, HashSet<ulong> seen, List<LateLayout> next)
        {
            foreach (Rotation rotation in rotations)
            {
                ulong moved = rotation.Apply(tiles);
                if (seen.Add(moved))
                    next.Add(new LateLayout { tiles = moved, star = star });
            }
        }

        public void Shuffle(bool[] cells, int count)
        {
            ulong state = Pack(cells);
            ulong previous = state;
            for (int i = 0; i < count; i++)
            {
                int first = Random.Range(0, rotations.Length);
                for (int j = 0; j < rotations.Length; j++)
                {
                    ulong next = rotations[(first + j) % rotations.Length].Apply(state);
                    if (next == state || next == previous)
                        continue;
                    previous = state;
                    state = next;
                    break;
                }
            }
            for (int i = 0; i < cells.Length; i++)
                cells[i] = (state & (1UL << i)) != 0;
        }

        private bool Wins(ulong bits)
        {
            ulong passable = bits | door | player;
            ulong reached = player;
            while (true)
            {
                ulong neighbours = ((reached & ~leftEdge) >> 1) | ((reached << 1) & ~leftEdge)
                    | (reached >> 6) | (reached << 6);
                ulong next = reached | (neighbours & passable);
                if ((next & door) != 0)
                    return true;
                if (next == reached)
                    return false;
                reached = next;
            }
        }

        public int Shortest(bool[] cells, int knownSolution)
        {
            visited.Clear();
            queue.Clear();
            ulong start = Pack(cells);
            visited.Add(start);
            queue.Enqueue(start);
            for (int depth = 1; depth < knownSolution; depth++)
            {
                int count = queue.Count;
                for (int i = 0; i < count; i++)
                {
                    ulong state = queue.Dequeue();
                    foreach (Rotation rotation in rotations)
                    {
                        ulong next = rotation.Apply(state);
                        if (next == state || !visited.Add(next))
                            continue;
                        if (Wins(next))
                            return depth;
                        if (depth + 1 < knownSolution)
                            queue.Enqueue(next);
                    }
                }
            }
            return knownSolution;
        }
    }

    public bool TryShift(bool shiftRow, int index, int direction, Dictionary<int, int> destinations = null)
    {
        if (OpeningSheet == 1 && (!shiftRow || index != Row(DoorCell) || direction != 1))
            return false;
        if (direction != -1 && direction != 1)
            return false;

        int maximumIndex = shiftRow ? Rows : Columns;

        if (index < 0 || index >= maximumIndex)
            return false;

        bool[] beforeMove = Copy(cells);
        RotateLine(shiftRow, index, direction, destinations);

        if (AreEqual(beforeMove, cells))
            return false;

        history.Add(beforeMove);
        Moves++;
        return true;
    }

    public void Undo()
    {
        if (history.Count == 0)
            return;

        cells = history[history.Count - 1];
        history.RemoveAt(history.Count - 1);
        Moves--;
    }

    public void Reset()
    {
        cells = Copy(initialCells);
        history.Clear();
        Moves = 0;
    }

    public bool IsRouteCell(int cell)
    {
        return cells[cell];
    }

    public bool IsInkCell(int cell)
    {
        return inkCells.Contains(cell);
    }

    private bool HasRouteNeighbour(int cell)
    {
        foreach (int neighbour in Neighbours(cell))
            if (cells[neighbour] || neighbour == PlayerCell || neighbour == DoorCell)
                return true;

        return false;
    }

    public bool HasPath()
    {
        return FindPath() != null;
    }

    public List<int> FindPath()
    {
        int[] previous = new int[cells.Length];

        for (int i = 0; i < previous.Length; i++)
            previous[i] = -2;

        var queue = new Queue<int>();
        queue.Enqueue(PlayerCell);
        previous[PlayerCell] = -1;

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();

            if (current == DoorCell)
                break;

            foreach (int neighbour in Neighbours(current))
            {
                bool passable = neighbour == DoorCell || cells[neighbour];

                if (previous[neighbour] == -2 && passable)
                {
                    previous[neighbour] = current;
                    queue.Enqueue(neighbour);
                }
            }
        }

        if (previous[DoorCell] == -2)
            return null;

        var path = new List<int>();

        for (int cell = DoorCell; cell != -1; cell = previous[cell])
            path.Add(cell);

        path.Reverse();
        return path;
    }

    public IEnumerable<int> Neighbours(int cell)
    {
        int column = Column(cell);
        int row = Row(cell);

        if (row > 0)
            yield return Cell(column, row - 1);

        if (column < Columns - 1)
            yield return Cell(column + 1, row);

        if (row < Rows - 1)
            yield return Cell(column, row + 1);

        if (column > 0)
            yield return Cell(column - 1, row);
    }

    public int Cell(int column, int row)
    {
        return row * Columns + column;
    }

    public int Column(int cell)
    {
        return cell % Columns;
    }

    public int Row(int cell)
    {
        return cell / Columns;
    }

    private List<int> MovableLine(bool shiftRow, int index)
    {
        var line = new List<int>();
        int length = shiftRow ? Columns : Rows;

        for (int i = 0; i < length; i++)
        {
            int cell = shiftRow ? Cell(i, index) : Cell(index, i);

            if (cell != PlayerCell && cell != DoorCell && !IsInkCell(cell))
                line.Add(cell);
        }

        return line;
    }

    private void RotateLine(bool shiftRow, int index, int direction, Dictionary<int, int> destinations = null)
    {
        List<int> line = MovableLine(shiftRow, index);
        bool[] values = new bool[line.Count];

        for (int i = 0; i < line.Count; i++)
            values[i] = cells[line[i]];

        for (int i = 0; i < line.Count; i++)
        {
            int sourceIndex = Modulo(i - direction, line.Count);
            cells[line[i]] = values[sourceIndex];
            if (destinations != null)
                destinations[line[sourceIndex]] = line[i];
        }
    }

    private static bool[] Copy(bool[] source)
    {
        return (bool[])source.Clone();
    }

    private static bool AreEqual(bool[] first, bool[] second)
    {
        for (int i = 0; i < first.Length; i++)
        {
            if (first[i] != second[i])
                return false;
        }

        return true;
    }

    private static int Modulo(int value, int length)
    {
        return (value % length + length) % length;
    }
}

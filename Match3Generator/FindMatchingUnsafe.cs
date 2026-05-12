using System.Collections;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using MoreLinq;

namespace Match3Generator;

public unsafe class FindMatchingUnsafe
{
    private byte[] _counterArray = null!;
    private byte _empty;
    private int _defaultNumSwaps;
    private int _currentNumSwaps;
    private readonly int _row;
    private readonly int _column;

    // ReSharper disable once FieldCanBeMadeReadOnly.Local
    private MatchHashes<byte> _hashes;

    // ReSharper disable once FieldCanBeMadeReadOnly.Local
    private HashSet<(int row, int column)> _matches;
    private const int MatchMax = 3;
    private readonly int _rowMinusOne;
    private readonly int _boardSize;
    private readonly GridPoolUnsafe _gridPool;
    
    private readonly MovesPool _movesPool;
    private readonly Dictionary<Hash, int> _visited;
    private ShiftBounds _shiftBounds;
    private byte _l, _c, _r;
    private int _index0, _index1;
    
    private struct ShiftBounds
    {
        private int beginRow;
        private int beginColumn;
        private int endColumn;
        private const int max = 100;
        private const int min = 0;

        public int BeginRow
        {
            get => beginRow;
            set => beginRow = Math.Min(beginRow, value);
        }
        
        public int BeginColumn
        {
            get => beginColumn;
            set => beginColumn = Math.Min(beginColumn, value);
        }
        
        public int EndColumn
        {
            get => endColumn;
            set => endColumn = Math.Max(endColumn, value);
        }

        public ShiftBounds Init(Swap swap)
        {
            Clear();
            BeginRow = 0;
            BeginColumn = swap.FromColumn > swap.ToColumn ? swap.ToColumn : swap.FromColumn;
            EndColumn = swap.FromColumn > swap.ToColumn ? swap.FromColumn : swap.ToColumn;
            return this;
        }

        public void Clear()
        {
            beginRow = max;
            beginColumn = max;
            endColumn = min;
        }
    }

    public FindMatchingUnsafe(int row, int column, int defaultNumSwaps, params byte[] dictionary)
    {
        _row = row;
        _column = column;
        _defaultNumSwaps = defaultNumSwaps;
        _rowMinusOne = _row - 1;
        _boardSize = _column * _row;

        AddDictionary(dictionary);

        _hashes = new MatchHashes<byte>(_row, _column);
        _matches = new HashSet<(int, int)>(_boardSize);

        _gridPool = new GridPoolUnsafe(_defaultNumSwaps + 8, _row, _column);
        _movesPool = new MovesPool(1000);

        _visited = new Dictionary<Hash, int>();
        _visited.EnsureCapacity(10000);
    }

    private void AddDictionary(params byte[] dictionary)
    {
        _empty = dictionary[0];
        _counterArray = new byte[dictionary.Length];
    }

    public void ChangeSwaps(int swap)
    {
        _defaultNumSwaps = swap;
        _gridPool.EnsureCapacity(_defaultNumSwaps + 8);
    }

    public Moves? FindShortestMatchingSwaps(byte[,] grid)
    {
        _visited.Clear();
        _movesPool.Clear();
        _gridPool.Reset();
        _shiftBounds.Clear();
        _currentNumSwaps = _defaultNumSwaps;

        byte* pGridLocal;
        fixed (byte* pGrid = grid)
        {
            pGridLocal = _gridPool.Get(pGrid);
        }

        var moves = DFS(pGridLocal, _visited, _movesPool.Get(), Swap.Empty, 0, _row);

        return moves;
    }

    public Moves? FindShortestMatchingSwaps(byte[,]? grid, int from, int to)
    {
        _visited.Clear();
        _movesPool.Clear();
        _gridPool.Reset();
        _shiftBounds.Clear();
        _currentNumSwaps = _defaultNumSwaps;

        byte* pGridLocal;
        fixed (byte* pGrid = grid)
        {
            pGridLocal = _gridPool.Get(pGrid);
        }

        var moves = DFS(pGridLocal, _visited, _movesPool.Get(), Swap.Empty, from, to);

        return moves;
    }

    // ReSharper disable once InconsistentNaming
    private Moves? DFS(byte* pGrid, Dictionary<Hash, int> visited, Moves currentMoves, Swap prevSwap, int fromRow,
        int toRow)
    {
        //ShowPGrid(pGrid, $"Board:{currentMoves}");

        var hash = _hashes.CalculateHashStructUnsafe(pGrid);
        if (visited.TryGetValue(hash, out var visitedMovesCount))
        {
            var current = currentMoves.Count;
            if (visitedMovesCount > 0 && current > 0 && current > visitedMovesCount)
            {
                return null;
            }
        }

        while (HasMatches(pGrid))
        {
            Cleaning(pGrid, _matches);
            Shifting(pGrid, _shiftBounds);

            _matches.Clear();
            _shiftBounds.Clear();
        }

        if (IsEmptyBoard(pGrid))
        {
            _currentNumSwaps = currentMoves.Count;
            return currentMoves;
        }

        if (IsCompleted())
            return null;

        if (currentMoves.Count >= _currentNumSwaps)
            return null;

        StoreVisited(visited, hash, currentMoves);

        Moves? bestMoves = null;

        for (int i = fromRow; i < toRow; i++)
        {
            for (int j = 0; j < _column; j++)
            {
                if (prevSwap.EqualsFrom(i, j))
                    continue;

                Moves? result;
                Moves? nextMoves;
                byte* cloneGrid;
                
                var swapUp = new Swap(i, j, i + 1, j);
                if (CanUpSwap(pGrid, swapUp))
                {
                    cloneGrid = _gridPool.Get(pGrid);
                    SwapCells(cloneGrid, swapUp);
                    nextMoves = _movesPool.Get(currentMoves, swapUp);
                    result = DFS(cloneGrid, visited, nextMoves, swapUp, 0, _row);
                    if (result != null && (bestMoves == null || result.Count < bestMoves.Count))
                    {
                        _movesPool.Set(bestMoves);
                        bestMoves = _movesPool.Get(result);
                    }

                    _movesPool.Set(nextMoves);
                    _gridPool.Set();
                }

                var swapDown = new Swap(i, j, i - 1, j);
                if (CanSideAndDownSwap(pGrid, swapDown))
                {
                    cloneGrid = _gridPool.Get(pGrid);
                    SwapCells(cloneGrid, swapDown);
                    nextMoves = _movesPool.Get(currentMoves, swapDown);
                    result = DFS(cloneGrid, visited, nextMoves, swapDown, 0, _row);
                    if (result != null && (bestMoves == null || result.Count < bestMoves.Count))
                    {
                        _movesPool.Set(bestMoves);
                        bestMoves = _movesPool.Get(result);
                    }

                    _movesPool.Set(nextMoves);
                    _gridPool.Set();
                }

                var swapRight = new Swap(i, j, i, j + 1);
                if (CanSideAndDownSwap(pGrid, swapRight))
                {
                    cloneGrid = _gridPool.Get(pGrid);
                    SwapCells(cloneGrid, swapRight);
                    Shifting(cloneGrid, _shiftBounds.Init(swapRight));
                    
                    // ShiftingAfterSideSwap(cloneGrid, swapRight);
                    nextMoves = _movesPool.Get(currentMoves, swapRight);
                    result = DFS(cloneGrid, visited, nextMoves, swapRight, 0, _row);
                    if (result != null && (bestMoves == null || result.Count < bestMoves.Count))
                    {
                        _movesPool.Set(bestMoves);
                        bestMoves = _movesPool.Get(result);
                    }

                    _movesPool.Set(nextMoves);
                    _gridPool.Set();
                }

                var swapLeft = new Swap(i, j, i, j - 1);
                if (CanSideAndDownSwap(pGrid, swapLeft))
                {
                    cloneGrid = _gridPool.Get(pGrid);
                    SwapCells(cloneGrid, swapLeft);
                    Shifting(cloneGrid, _shiftBounds.Init(swapLeft));
                    
                    // ShiftingAfterSideSwap(cloneGrid, swapRight);
                    nextMoves = _movesPool.Get(currentMoves, swapLeft);
                    result = DFS(cloneGrid, visited, nextMoves, swapLeft, 0, _row);
                    if (result != null && (bestMoves == null || result.Count < bestMoves.Count))
                    {
                        _movesPool.Set(bestMoves);
                        bestMoves = _movesPool.Get(result);
                    }

                    _movesPool.Set(nextMoves);
                    _gridPool.Set();
                }
            }
        }

        return bestMoves;
    }

    private bool HasMatches(byte* pGrid)
    {
        HasHorizontalMatch(pGrid, _matches);
        HasVerticalMatch(pGrid, _matches);
        return _matches.Count > 0;
    }

    public bool ThereHorizontalMatch(byte[,] grid)
    {
        for (short i = 0; i < _row; i++)
        for (short j = 1; j < _column - 1; j++)
        {
            var symbol = grid[i, j];

            if (symbol.Equals(_empty))
                continue;

            if (symbol == grid[i, j - 1] && symbol == grid[i, j + 1])
                return true;
        }

        return false;
    }

    private void HasHorizontalMatch(byte* pGrid, HashSet<(int, int)> matches)
    {
        for (var i = 0; i < _row; i++)
        for (var j = 1; j < _column - 1; j++)
        {
            _c = pGrid[i * _column + j];

            if (_c == _empty)
                continue;

            _index0 = j - 1;
            _index1 = j + 1;
            _l = pGrid[i * _column + _index0];
            _r = pGrid[i * _column + _index1];
            
            if (((_l^_c) | (_c^_r) | (_c^_l)) == 0)
            {
                matches.UnionWith(new HashSet<(int, int)>{ (i, j), (i, _index0), (i, _index1)});
                
                _shiftBounds.BeginColumn = _index0;
                _shiftBounds.EndColumn = _index1;
                _shiftBounds.BeginRow = i;
            }
        }
    }

    private void HasVerticalMatch(byte* pGrid, HashSet<(int, int)> matches)
    {
        for (var j = 0; j < _column; j++)
        for (var i = 1; i < _row - 1; i++)
        {
            _c = pGrid[i * _column + j];

            if (_c == _empty)
                continue;

            _index0 = i - 1;
            _index1 = i + 1;
            _l = pGrid[_index0 * _column + j];
            _r = pGrid[_index1 * _column + j];

            if (((_l^_c) | (_c^_r) | (_r^_l)) == 0)
            //if (_l == _c && _c == _r)
            {
                matches.UnionWith(new HashSet<(int, int)>{ (i, j), (_index0, j), (_index1, j)});
                
                _shiftBounds.BeginColumn = j;
                _shiftBounds.EndColumn = j;
                _shiftBounds.BeginRow = _index0;
            }
        }
    }

    private void Cleaning(byte* pGrid, HashSet<(int, int)> matches)
    {
        foreach (var (i, j) in matches)
            pGrid[i * _column + j] = _empty;
    }

    private void ShiftingAfterSideSwap(byte* pGrid, Swap swap)
    {
        int i = swap.ToRow - 1;
        while (i >= 0 && pGrid[i * _column + swap.ToColumn] == _empty)
        {
            i--;
        }

        if(i < swap.ToRow - 1)
            SwapCells(pGrid, swap.ToRow, swap.ToColumn, i + 1, swap.ToColumn);
    }
    private void Shifting(byte* pGrid, ShiftBounds bounds)
    {
        for (int j = bounds.BeginColumn; j <= bounds.EndColumn; j++)
        {
            for (int i = bounds.BeginRow; i < _row; i++)
            {
                if (pGrid[i * _column + j] == _empty)
                {
                    var noEmptyRowIndex = i + 1;
                    while (noEmptyRowIndex < _row)
                    {
                        if (pGrid[noEmptyRowIndex * _column + j] != _empty)
                        {
                            SwapCells(pGrid, i, j, noEmptyRowIndex, j);
                            break;
                        }

                        noEmptyRowIndex++;
                    }

                    if (noEmptyRowIndex == _rowMinusOne) break;
                }
            }
        }
    }


    private void SwapCells(byte* pGrid, int fromRow, int fromColumn, int toRow, int toCol)
    {
        // ReSharper disable once SwapViaDeconstruction
        byte tmp = pGrid[fromRow * _column + fromColumn];
        pGrid[fromRow * _column + fromColumn] = pGrid[toRow * _column + toCol];
        pGrid[toRow * _column + toCol] = tmp;
    }

    private void SwapCells(byte* pGrid, Swap swap)
    {
        // ReSharper disable once SwapViaDeconstruction
        byte tmp = pGrid[swap.FromRow * _column + swap.FromColumn];
        pGrid[swap.FromRow * _column + swap.FromColumn] = pGrid[swap.ToRow * _column + swap.ToColumn];
        pGrid[swap.ToRow * _column + swap.ToColumn] = tmp;
    }

    private bool IsEmptyBoard(byte* pGrid)
    {
        Array.Clear(_counterArray, 0, _counterArray.Length);

        for (int i = 0; i < _boardSize; i++)
            _counterArray[pGrid[i]]++;

        return _counterArray[_empty] == _boardSize;
    }

    private bool IsCompleted()
    {
        return Array.TrueForAll(_counterArray, b => b < MatchMax);
    }

    private bool IsBounds(int row, int column)
    {
        return (uint)row < (uint)_row && (uint)column < (uint)_column;
    }

    private bool CanUpSwap(byte* pGrid, Swap swap)
    {
        if (!IsBounds(swap.ToRow, swap.ToColumn))
            return false;

        var fromValue = pGrid[swap.FromRow * _column + swap.FromColumn];
        var toValue = pGrid[swap.ToRow * _column + swap.ToColumn];

        return fromValue != _empty && toValue != _empty && fromValue != toValue;
    }

    private bool CanSideAndDownSwap(byte* pGrid, Swap swap)
    {
        var from = pGrid[swap.FromRow * _column + swap.FromColumn];

        if (!IsBounds(swap.ToRow, swap.ToColumn) || from == _empty)
            return false;

        return from != pGrid[swap.ToRow * _column + swap.ToColumn];
    }

    private void StoreVisited(Dictionary<Hash, int> visited, Hash hash, Moves moves)
    {
        visited[hash] = moves.Count;
    }

    public bool RunTest(byte[,]? gridOriginal, Moves moves, bool useShow = false)
    {
        var grid = gridOriginal?.Clone() as byte[,];

        fixed (byte* pGrid = grid)
        {
            if (useShow)
                ShowPGrid(pGrid, $"Original {moves}");

            foreach (var swap in moves.Swaps)
            {
                SwapCells(pGrid, swap);
                Shifting(pGrid, _shiftBounds.Init(swap));

                if (useShow) ShowPGrid(pGrid, "Swap and shift");

                while (HasMatches(pGrid))
                {
                    Cleaning(pGrid, _matches);
                    Shifting(pGrid, _shiftBounds);

                    if (useShow) ShowPGrid(pGrid, "Clean and shift");

                    _matches.Clear();
                    _shiftBounds.Clear();
                }
            }

            if (useShow) Console.WriteLine("-----------------------");

            for (int i = 0; i < _row; i++)
            for (int j = 0; j < _column; j++)
            {
                if (pGrid[i * _column + j] != _empty)
                    return false;
            }

            return true;
        }
    }

    private void ShowPGrid(byte* grid, string header)
    {
        var log = new StringBuilder();
        log.AppendLine(header);
        for (short i = 0; i < _row; i++)
        {
            log.Append('{');
            for (short j = 0; j < _column; j++)
            {
                log.Append(grid[i * _column + j]).Append(", ");
            }
            log.AppendLine("},");
        }
        Console.WriteLine(log);
    }

    public void ShowGrid(byte[,] grid, string header)
    {
        var log = new StringBuilder();
        log.AppendLine(header);
        for (short i = 0; i < _row; i++)
        {
            log.Append('{');
            for (short j = 0; j < _column; j++)
            {
                log.Append(grid[i, j]).Append(", ");
            }
            log.AppendLine("},");
        }

        Console.WriteLine(log);
    }
    public static void Test(int numberTest, int numberSwap)
    {
        var board = TestBoard.GetBoard(numberTest - 1);
        var findMatching = new FindMatchingUnsafe(
            board.value.GetLength(0),
            board.value.GetLength(1),
            numberSwap,
            board.dictionary);
        
        Moves? moves;
        using (Watch.Universal)
        {
            moves = findMatching.FindShortestMatchingSwaps(board.value);
        }

        Console.WriteLine($"Moves: {(moves is not null ? moves : "NO")}");
        Console.WriteLine($"Test: {(moves is not null ? findMatching.RunTest(board.value, moves) : "null")}");
        
        findMatching.Dispose();
    }

    private void Dispose()
    {
        _gridPool.Dispose();
    }
}

public class MovesPool
{
    // ReSharper disable once FieldCanBeMadeReadOnly.Local
    private Stack<Moves> _pool;
    private List<Moves> _all;
    private Queue<Moves> _movesPool;
    private int index;
    private readonly int _capacity;

    public MovesPool(int capacity)
    {
        _capacity = capacity;
        _all = new List<Moves>(Enumerable.Range(0, _capacity).Select(_ => new Moves()));
    }

    public void Clear()
    {
        index = 0;
        foreach (var moves in _all)
            moves.Clear();
        
        _pool = new Stack<Moves>(_all);
    }

    public Moves Get(Moves source)
    {
        var value = Get();
        value.Swaps.AddRange(source.Swaps);
        return value;
    }

    public Moves Get(Moves source, Swap swap)
    {
        var value = Get();
        value.Swaps.AddRange(source.Swaps);
        value.Swaps.Add(swap);

        return value;
    }

    public Moves Get()
    {
        if (_pool.Count == 0)
        {
            var add = Enumerable.Range(0, _capacity).Select(_ => new Moves());
            _all.AddRange(add);
            add.ForEach(m => _pool.Push(m));
        }

        return _pool.Pop();
    }

    public void Set(Moves? moves)
    {
        if (moves is null) return;

        moves.Clear();
        _pool.Push(moves);
    }
}
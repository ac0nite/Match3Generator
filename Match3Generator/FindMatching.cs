using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace Match3Generator;
public class FindMatching<T> where T : struct, IEquatable<T>
{
    private Dictionary<T,int> _counter;
    private T _empty;
    private int _defaultNumSwaps;
    private readonly int _row;
    private readonly int _column;
    // ReSharper disable once FieldCanBeMadeReadOnly.Local
    private MatchHashes<T> _hashes;
    // ReSharper disable once FieldCanBeMadeReadOnly.Local
    private HashSet<(int,int)> _matches;
    private T[] _dictionary;
    private const int MatchMax = 3;
    private readonly int _rowMinusOne;
    private readonly int _boardSize;
    private readonly GridPool<T> _gridPool;
    private int _currentNumSwaps;

    private int _iter = 1;
    
    public FindMatching(int row, int column, int defaultNumSwaps, params T[]? dictionary)
    {
        _row = row;
        _column = column;
        _defaultNumSwaps = defaultNumSwaps;
        _rowMinusOne = _row - 1;
        _boardSize = _column * _row;
        
        AddDictionary(dictionary);
        
        _hashes = new MatchHashes<T>(_row, _column);
        _matches = new HashSet<(int, int)>(_boardSize);
        
        _gridPool = new GridPool<T>(1000, _row, _column);
    }

    private void AddDictionary(params T[] dictionary)
    {
        _counter = new Dictionary<T, int>();
        for (var i = 0; i < dictionary.Length; i++)
            _counter[dictionary[i]] = 0;

        _empty = dictionary[0];
        
        _dictionary = dictionary.Clone() as T[];
    }
    public void ChangeSwaps(int swap)
    {
        _defaultNumSwaps = swap;
    }
    public  Moves? FindShortestMatchingSwaps(T[,] grid)
    {
        Dictionary<ulong, Moves> visited = new Dictionary<ulong, Moves>();
        visited.EnsureCapacity(1000);
        _currentNumSwaps = _defaultNumSwaps;
        return DFS(grid, visited, new Moves(), Swap.Empty, 0, _row);
    }
    
    public  Moves? FindShortestMatchingSwaps(T[,]? grid, int from, int to)
    {
        Dictionary<ulong, Moves> visited = new Dictionary<ulong, Moves>();
        visited.EnsureCapacity(1000);
        _currentNumSwaps = _defaultNumSwaps;
        return DFS(grid, visited, new Moves(), Swap.Empty, from, to);   
    }

    // ReSharper disable once InconsistentNaming
    private Moves? DFS(T[,] grid, Dictionary<ulong, Moves> visited, Moves currentMoves, Swap prevSwap, int fromRow, int toRow)
    {
        //ShowGrid(grid, $"[{_iter}] Board:{currentMoves}");
        _iter++;
        
        var hash = _hashes.CalculateHash(grid);
        if (visited.TryGetValue(hash, out var value))
        {
            var cache = value.Count;
            var current = currentMoves.Count;
            if (cache > 0 && current > 0 && current > cache)
            {
                return null;
            }
        }
        while (HasMatches(grid, _matches))
        {
            Cleaning(grid, _matches);
            Shifting(grid);
            _matches.Clear();
        }

        if (IsEmptyBoard(grid))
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
                if (prevSwap.EqualsFrom(i,j))
                    continue;
                
                Moves? result;
                
                var swapUp = new Swap(i, j, i + 1, j);
                if (CanUpSwap(grid, swapUp))
                {
                    var cloneGrid = Clone(grid);
                    SwapCells(cloneGrid, swapUp);
                        Shifting(cloneGrid);
                        var nextMoves = new Moves(currentMoves);
                        nextMoves.Swaps.Add(swapUp);
                        result = DFS(cloneGrid, visited, nextMoves, swapUp, 0, _row);
                        if (result != null && (bestMoves == null || result.Count < bestMoves.Count))
                            bestMoves = result;
                    
                        // _gridPool.Return(cloneGrid);
                }
                
                var swapDown = new Swap(i, j, i - 1, j);
                if (CanSideAndDownSwap(grid, swapDown))
                {
                    var cloneGrid = Clone(grid);
                    // var cloneGrid = _gridPool.Get(grid);
                    SwapCells(cloneGrid, swapDown);
                        Shifting(cloneGrid);
                        var nextMoves = new Moves(currentMoves);
                        nextMoves.Swaps.Add(swapDown);
                        result = DFS(cloneGrid, visited, nextMoves, swapDown, 0, _row);
                        //if (_isCompleted) return result;
                        if (result != null && (bestMoves == null || result.Count < bestMoves.Count))
                            bestMoves = result;
                    
                        // _gridPool.Return(cloneGrid);
                    }
                
                var swapRight = new Swap(i, j, i, j + 1);
                if (CanSideAndDownSwap(grid, swapRight))
                {
                    var cloneGrid = Clone(grid);
                    // var cloneGrid = _gridPool.Get(grid);
                    SwapCells(cloneGrid, swapRight);
                        Shifting(cloneGrid);
                        var nextMoves = new Moves(currentMoves);
                        nextMoves.Swaps.Add(swapRight);
                        result = DFS(cloneGrid, visited, nextMoves, swapRight,0,_row);
                        //if (_isCompleted) return result;
                        if (result != null && (bestMoves == null || result.Count < bestMoves.Count))
                            bestMoves = result;
                        // _gridPool.Return(cloneGrid);
                }
                
                var swapLeft = new Swap(i, j, i, j - 1);
                if (CanSideAndDownSwap(grid, swapLeft))
                {
                    var cloneGrid = Clone(grid);
                    // var cloneGrid = _gridPool.Get(grid);
                    SwapCells(cloneGrid, swapLeft);
                        Shifting(cloneGrid);
                        var nextMoves = new Moves(currentMoves);
                        nextMoves.Swaps.Add(swapLeft);
                        result = DFS(cloneGrid, visited, nextMoves, swapLeft,0,_row);
                        //if (_isCompleted) return result;
                        if (result != null && (bestMoves == null || result.Count < bestMoves.Count))
                            bestMoves = result;
                        // _gridPool.Return(cloneGrid);
                }
            }
        }

        return bestMoves;
    }
    private T[,] Clone(T[,] source)
    {
        var clone = new T[_row, _column];
        Array.Copy(source, clone, source.Length);
        return clone;
        //return (T[,]) source.Clone();
    }
    private bool HasMatches(T[,] grid, HashSet<(int, int)> matches)
    {
        for (var i = 0; i < _row; i++)
            for (var j = 0; j < _column; j++)
            {
                var symbol = grid[i, j];
        
                if (symbol.Equals(_empty))
                    continue;
        
                if (i > 0 && i + 1 < _row && symbol.Equals(grid[i - 1, j]) && symbol.Equals(grid[i + 1, j]))
                {
                    matches.Add((i - 1, j));
                    matches.Add((i, j));
                    matches.Add((i + 1, j));
                }
        
                if (j > 0 && j + 1 < _column && symbol.Equals(grid[i, j - 1]) && symbol.Equals(grid[i, j + 1]))
                {
                    matches.Add((i, j - 1));
                    matches.Add((i, j));
                    matches.Add((i, j + 1));
                }
            }

        return matches.Count > 0;
    }
    public bool ThereHorizontalMatch(T[,] grid)
    {
        T symbol;
        for (short i = 0; i < _row; i++)
        for (short j = 0; j < _column; j++)
        {
            symbol = grid[i, j];
        
            if (symbol.Equals(_empty))
                continue;

            // if (i - 1 >= 0 && i + 1 < _column && symbol.Equals(grid[i - 1, j]) && symbol.Equals(grid[i + 1, j]))
            //     return true;

            if (j - 1 >= 0 && j + 1 < _column && symbol.Equals(grid[i, j - 1]) && symbol.Equals(grid[i, j + 1]))
                return true;
        }

        return false;
    }
    private void Cleaning(T[,] grid, HashSet<(int, int)> matches)
    {
        foreach (var (i, j) in matches)
            grid[i ,j] = _empty;
    }
    
    private void Shifting(T[,] grid)
    {
        for (int i = 0; i < _row; i++)
        for (int j = 0; j < _column; j++)
        {
            if (i < _rowMinusOne && grid[i, j].Equals(_empty))
            {
                var r = i;
                while (r < _row)
                {
                    if (!grid[r, j].Equals(_empty))
                    {
                        SwapCells(grid, i, j, r, j);
                        break;
                    }
                    r++;
                }
            }
        }
    }
    
    
    private void SwapCells(T[,] grid, int row1, int col1, int row2, int col2)
    {
        (grid[row1, col1], grid[row2, col2]) = (grid[row2, col2], grid[row1, col1]);
    }
    private void SwapCells(T[,] grid, Swap swap)
    {
        (grid[swap.FromRow, swap.FromColumn], grid[swap.ToRow, swap.ToColumn]) = (grid[swap.ToRow, swap.ToColumn], grid[swap.FromRow, swap.FromColumn]);
    }
    public int CapacityBoard(T[,] grid)
    {
        var value = 0;
        for (int i = 0; i < _row; i++)
        for (int j = 0; j < _column; j++)
            if (!grid[i, j].Equals(_empty))
                value++;

        return value;
    }
    private bool IsEmptyBoard(T[,] grid)
    {
        foreach (var key in _dictionary)
            _counter[key] = 0;

        foreach (var value in grid)
            _counter[value]++;

        return _counter[_empty] == _boardSize;
    }
    private bool IsCompleted()
    {
        return _counter.Any(c => !c.Key.Equals(_empty) && c.Value is > 0 and < MatchMax);
    }
    private bool IsBounds(int row, int column)
    {
        //return (uint)row < (uint)_row && (uint)column < (uint)_column;
        return row >= 0 && row < _row && column >= 0 && column < _column;
    }
    private unsafe bool CanUpSwap(T[,] grid, Swap swap)
    {
        if (!IsBounds(swap.ToRow, swap.ToColumn))
            return false;
        
        T fromValue = grid[swap.FromRow , swap.FromColumn];
        T toValue = grid[swap.ToRow , swap.ToColumn];
        
        return !fromValue.Equals(_empty) && !toValue.Equals(_empty) && !fromValue.Equals(toValue);

        // if (IsBounds(swap.ToRow, swap.ToColumn) && !grid[swap.FromRow, swap.FromColumn].Equals(_empty))
        // {
        //     if (grid[swap.ToRow, swap.ToColumn].Equals(_empty) || grid[swap.FromRow, swap.FromColumn].Equals(grid[swap.ToRow, swap.ToColumn]))
        //         return false;
        //
        //     return true;
        // }
        //
        // return false;
    }
    private bool CanSideAndDownSwap(T[,] grid, Swap swap)
    {
        //ShowGrid(grid, $"CanSideAndDownSwap: {swap}");
        //var value = grid[swap.fromRow, swap.fromColumn];
        
        if (IsBounds(swap.ToRow, swap.ToColumn) && !grid[swap.FromRow , swap.FromColumn].Equals(_empty))
        {
            //var nextValue = grid[swap.toRow, swap.toColumn];

            if (grid[swap.FromRow , swap.FromColumn].Equals(grid[swap.ToRow , swap.ToColumn]))
                return false;

            return true;
        }

        return false;
    }
    private void StoreVisited(Dictionary<ulong, Moves> visited, ulong hash, Moves moves)
    {
        visited[hash] = new Moves(moves);
    }
    
    public bool RunTest(T[,]? gridOriginal, Moves moves, bool useShow = false)
    {
        var grid = Clone(gridOriginal);
    
        HashSet<(int, int)> matches = new HashSet<(int, int)>();
    
        if (useShow)
        {
            ShowGrid(gridOriginal, "Original");
            ShowMoves(moves);
        }
        
        foreach (var swap in moves.Swaps)
        {
            SwapCells(grid, swap);
            Shifting(grid);
            
            if(useShow) ShowGrid(grid, "Swap and shift");
    
            while (HasMatches(grid, matches))
            {
                Cleaning(grid, matches);
                Shifting(grid);
                
                if(useShow) ShowGrid(grid, "Clean and shift");
                
                matches.Clear();
            }
        }
        
        if(useShow) Console.WriteLine("-----------------------");
        
        for (int i = 0; i < _row; i++)
        for (int j = 0; j < _column; j++)
        {
            if (!grid[i, j].Equals(_empty))
               return false;
        }
    
        return true;
    }
    public void ShowGrid(T[,]? grid, string header)
    {
        var log = new StringBuilder();
        log.AppendLine(header);
        for (short i = 0; i < _row; i++)
        {
            log.Append('{');
            for (short j = 0; j < _column; j++)
            {
                log.Append(grid[i,j]).Append(", ");
            }
            log.AppendLine("},");
        }
        Console.WriteLine(log);
    }
    public void ShowMoves(Moves moves)
    {
        foreach (var swap in moves.Swaps)
        {
            Console.Write($"{swap} => ");
        }
        Console.WriteLine();
    }
    private void Log(string? message) => Console.Write(message);
    private void LogLine(string? message) => Console.WriteLine(message);

    public static void Test(int numberTest, int numberSwap)
    {
        var board = TestBoard.GetBoard(numberTest - 1);
        var findMatching = new FindMatching<byte>(
            board.value.GetLength(0),
            board.value.GetLength(1),
            numberSwap,
            board.dictionary);
        
        // findMatching.ShowGrid(board.value, "Original");
        Moves moves = new Moves();
        using (Watch.Universal)
        {
            moves = findMatching.FindShortestMatchingSwaps(board.value);   
        }
        
        Console.WriteLine($"Moves: {(moves is not null ? moves : "FAIL")}");
        Console.WriteLine($"Test: {(moves is not null ? findMatching.RunTest(board.value, moves) : "null")}");
        
        // if (moves is not null)
        // {
        //     Console.WriteLine(moves);
        //     findMatching.RunTest(board.value, moves, true);
        // }
        
        
        // var findMatchingThreads = new FindMatchingThreads<byte>(
        //     board.value.GetLength(0),
        //     board.value.GetLength(1),
        //     numberSwap,
        //     board.dictionary);
        //
        // using (Watch.Universal)
        // { 
        //     moves = findMatchingThreads.Find(board.value);
        // }
        // Console.WriteLine($"Moves: {moves is {Count: > 0}}");
    }
}

public class FindMatchingThreads<T> where T : struct, IEquatable<T>
{
    private readonly int _threads;
    private readonly List<FindMatching<T>> _finder;
    private List<Task<Moves>> _tasks;
    private readonly int _swapNumber;
    private const int _multiply = 2;

    public FindMatchingThreads(int row, int column, int numberSwaps, params T[]? dictionary)
    {
        _threads = row / _multiply;
        //_threads = 1;
        _finder = new List<FindMatching<T>>();
        for (var i = 0; i < _threads; i++)
        {
            _finder.Add(new FindMatching<T>(row, column, numberSwaps, dictionary));
        }
        
        _swapNumber = numberSwaps;
    }
    public Moves? Find(T[,] grid)
    {
        _tasks = new List<Task<Moves>>(_threads);
        for (int i = 0; i < _threads; i++)
        {
            var index = i;
            _tasks.Add(Task.Run(function: () =>
            {
                var from = index * _multiply;
                var to = from + _multiply;
                var number = _swapNumber;
                // Console.WriteLine($"[{index}] {from} => {to}");
                _finder[index].ChangeSwaps(number);
                return _finder[index].FindShortestMatchingSwaps(grid, from, to);
            })!);
        }

        Moves result = new Moves();
        while (_tasks.Count > 0)
        {
            Task.WhenAny(_tasks).ContinueWith(ContinuationAction).Wait();

            void ContinuationAction(Task<Task<Moves>> task)
            {
                var moves = task.Result.Result;
                
                //_finder.RemoveAt(_tasks.IndexOf(task.Result));

                //Console.WriteLine($"{moves is {Count: > 0}}");
                
                // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
                if (moves is not null)
                {
                    result = result.Count == 0 || moves.Count < result.Count ? moves : result;
                    
                    for (var i = 0; i < _finder.Count; i++)
                    {
                        _finder[i].ChangeSwaps(result.Count);
                    }
                }
                
                _tasks.Remove(task.Result);
            }
        }

        return result;
    }
}

public class GridPool<T> where T : struct
{
    private readonly Stack<T[,]> _pool;
    private readonly int _size;

    public GridPool(int capacity, int row, int column)
    {
        _pool = new Stack<T[,]>(capacity);
        for (var i = 0; i < capacity; i++)
            _pool.Push(new T[row, column]);
        
        _size = row * column;
    }

    public void Return(T[,] grid)
    {
        _pool.Push(grid);
    }

    public void Clear() => _pool.Clear();

    public T[,] Get(T[,] grid)
    {
        var value = _pool.Pop();
        Buffer.BlockCopy(grid, 0, value, 0, _size);
        return value;
    }
    
    public unsafe T[,] GetUnsafe(T* grid)
    {
        T[,] value = _pool.Pop();
        fixed (T* pValue = value)
        {
            Unsafe.CopyBlock(pValue, grid, (uint)_size);   
        }
        //Buffer.BlockCopy(grid, 0, value, 0, _size);
        return value;
    }
}
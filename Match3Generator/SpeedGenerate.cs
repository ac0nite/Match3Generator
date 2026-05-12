using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using Match3Generator;
using Newtonsoft.Json;

public class SpeedGenerate<T> where T : struct, IEquatable<T>
{
    private static int _fileIndex = 0;

    private static string _nameConfig;
    private static bool _threadsCompleted = false;
    
    private static object workerLockObject = new object();
    private static GeneratorConfig<T> _config;
    private static StringBuilder _log;
    private static ConcurrentQueue<int> _threadSwapsQueue;
    private static ApplicationConfig _applicationConfig;

    private static DataSolutions<T> _dataSolutions;

    private static string GetName(string configPath)
    {
        var splitPath = configPath.Split('\\', '.');
        return $"{splitPath[splitPath.Length - 2]}";
    }
    public static void Run(string configPath)
    {
        if (!File.Exists(configPath))
            throw new Exception($"File {configPath} not found!");

        _config = JsonConvert.DeserializeObject<GeneratorConfig<T>>(File.ReadAllText(configPath));
        _config.Validate();

        var applicationConfigFile = $"{Path.Combine(AppDomain.CurrentDomain.FriendlyName)}.json";
        if (!File.Exists(applicationConfigFile))
        {
            File.WriteAllText(applicationConfigFile, JsonConvert.SerializeObject(new ApplicationConfig()));
            throw new Exception($"Application config {applicationConfigFile} not found, but create empty config!");
        }
        else
        {
            _applicationConfig =
                JsonConvert.DeserializeObject<ApplicationConfig>(File.ReadAllText(applicationConfigFile));
            _applicationConfig.Validate();
        }
        
        Console.WriteLine($"Application config:\n {_applicationConfig}");
        Console.WriteLine($"Generate config:\n {_config}");

        _nameConfig = GetName(configPath);

        var Empty = _config.Empty;

        Stopwatch stopwatch = new Stopwatch();

        var allCombinations = CartesianProductSimple(_config.Dictionary, _config.Row);
        
        Console.WriteLine($"All combinations: {allCombinations.Count()}");
        //Show(allCombinations);

        Console.WriteLine($"Filtering...");
        var validCombinations = Filter(allCombinations, Empty, _config.EmptinessFromAbove);
        Console.WriteLine($"After filtering: {validCombinations.Count()}");

        if (_config.OnlyPairs)
        {
            validCombinations = FilterPair(validCombinations, Empty);
            Console.WriteLine($"After pairs filtering: {validCombinations.Count()}");
        }

        Show(validCombinations);
        
        Console.WriteLine($"Convert combinations to array ...");
        var validCombinationsArray = validCombinations.Select(v => v.ToArray()).ToArray();
        
        Console.WriteLine($"Getting indexes ...");
        var validCombinationsIndexes = validCombinations.Select((value, index) => index).ToArray();
        
        ulong counter = 0;

        _dataSolutions = new DataSolutions<T>()
        {
            Row = _config.Row,
            Column = _config.Column,
            Solutions = new Dictionary<int, List<int[]>>()
        };
        
        foreach (var pair in _config.Solutions)
        {
            _dataSolutions.Solutions.Add(pair.Key, new List<int[]>());
        }
        
        var mirroring = new Mirroring(LoadCombinations(_config.AsNew).ToList());
        _log = new StringBuilder();

        Console.WriteLine($"Run threads ...");
        
        //worked
        ConcurrentQueue<List<int[]>> queueData = new ConcurrentQueue<List<int[]>>();
        Thread[] threads = new Thread[_applicationConfig.Threads];
        _threadSwapsQueue = new ConcurrentQueue<int>(_dataSolutions.Solutions.Keys.Reverse());

        for (int i = 0; i < _applicationConfig.Threads; i++)
        {
            threads[i] = new Thread(new ParameterizedThreadStart(WorkerThread));
            // ReSharper disable once HeapView.BoxingAllocation
            threads[i].Start(new GenerateThreadData(
                validCombinationsArray,
                _config.Dictionary.ToArray(),
                queueData,
                _config.MinCapacity));
        }

        stopwatch.Restart();
        counter = 0;
        List<int[]> chunk = null;
        Random random = new Random(1);
        int maxRandomValue = validCombinationsIndexes.Length;
        int len = _config.Column;
        UInt64 combinationsMax = 0;
        try
        {
            combinationsMax = Convert.ToUInt64(Math.Pow(maxRandomValue, len) / 2 + ((float)maxRandomValue/2) * maxRandomValue);
        }
        catch (OverflowException e)
        {
            Console.WriteLine($"Max combinations overflow: {e.Message}");
            combinationsMax = UInt64.MaxValue - 1;
        }
        
        Console.WriteLine($"Combination max: {combinationsMax}");
        Console.WriteLine($"Combinations loaded: {mirroring.Count}");

        combinationsMax += 1;
        
        Console.WriteLine($"Run index pairs random ...");

        while (true)
        {
            if (chunk == null)
                chunk = new List<int[]>();

            var columnIndexes = new int[len];
            for (int i = 0; i < len; i++)
            {
                columnIndexes[i] = random.Next(maxRandomValue);
            }

            if (mirroring.IsMirror(columnIndexes))
            {
                if(mirroring.Count < combinationsMax)
                    continue;
                
                if(chunk.Count == 0)
                {
                    Console.WriteLine("Combination are over!");
                    break;
                }
            }

            chunk.Add(columnIndexes);
            
            if (chunk.Count >= _applicationConfig.ChunkLen || queueData.IsEmpty)
            {
                queueData.Enqueue(chunk);
                chunk = null;
            }
            
            counter++;

            if (queueData.Count > 20)
            {
                //lock (workerLockObject)
                {
                    if (IsCompleted())
                    {
                        if(chunk != null && chunk.Count > 0)
                            queueData.Enqueue(chunk);
                        
                        break;
                    }
                }

                //Console.WriteLine(_log.ToString());
                Thread.Sleep(_applicationConfig.CheckStatusDelay * 1000);
            }
        }

        while (!queueData.IsEmpty)
        {
            Thread.Sleep(1000);
        }
        _threadsCompleted = true;
        
        Console.WriteLine(_log.ToString());

        for (int i = 0; i < _applicationConfig.Threads; i++)
        {
            threads[i].Join();
        }

        IsCompleted();
        Console.WriteLine($"Result: {_log}");
        
        Console.WriteLine($"Все потоки завершили обработку данных. Обработано: {ThreadCounter}");
        
        stopwatch.Stop();
        Console.WriteLine($"All time: {stopwatch.Elapsed.TotalMinutes} All pairs: {counter} Mirror:{mirroring}");
        
        _dataSolutions.Combinations = validCombinationsArray;
        _dataSolutions.Dictionary = _config.Dictionary.ToArray();

        if (_dataSolutions.Solutions.All(s => !s.Value.Any()))
        {
            Console.WriteLine($"Solutions is empty!");
            return;
        }
        
        SaveSolutions(_config.AsNew);
        SaveCombinations(mirroring);
    }

    private static string GetSaveFile(string path, string name)
    {
        int index = 0;
        string fullPath = $"{path}\\{name}_{index}.json";

        while (File.Exists(fullPath))
        {
            index++;
            fullPath = $"{path}\\{name}_{index}.json";
        }

        return fullPath;
    }
    
    private static void DeleteSavedFile(string path, string name)
    {
        int index = 0;
        string fullPath = $"{path}\\{name}_{index}.json";

        while (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            index++;
            fullPath = $"{path}\\{name}_{index}.json";
        }
    }
    private static void SaveSolutions(bool deleteExistsFile = false)
    {
        if(deleteExistsFile) 
            DeleteSavedFile(_applicationConfig.GeneratorPath, $"generate_{_nameConfig}");
        
        string path = GetSaveFile(_applicationConfig.GeneratorPath, $"generate_{_nameConfig}");
        
        Console.WriteLine($"Save solutions ...");
        using (var stream = File.AppendText(path))
        {
            stream.Write(JsonConvert.SerializeObject(_dataSolutions));
        }
        Console.WriteLine($"Save solutions to {path}");
    }

    private static void SaveCombinations(Mirroring mirroring)
    {
        var index = 0;
        Console.WriteLine($"Save combinations ...");
        
        DeleteSavedFile(_applicationConfig.CombinationsPaths, $"combinations_{_nameConfig}");

        foreach (var value in mirroring.HashesEnumerable())
        {
            var path = GetSaveFile(_applicationConfig.CombinationsPaths, $"combinations_{_nameConfig}");

            using (var stream = File.AppendText(path))
            {
                stream.Write(JsonConvert.SerializeObject(value));
            }

            Console.WriteLine($"Combinations saved to {path}");
        }
    }

    private static IEnumerable<HashSet<Hash>?>? LoadCombinations(bool oldRemove = false)
    {
        if(oldRemove)
            DeleteSavedFile(_applicationConfig.CombinationsPaths, $"combinations_{_nameConfig}");
        
        var index = 0;
        Console.WriteLine($"Load combinations ...");
        while (true)
        {
            var path = $"{_applicationConfig.CombinationsPaths}\\combinations_{_nameConfig}_{index}.json";
            if (File.Exists(path))
            {
                yield return JsonConvert.DeserializeObject<HashSet<Hash>>(File.ReadAllText(path));
                index++;
            }
            else
            {
                yield break;
            }
        }
    }

    private static bool IsCompleted()
    {
        bool result = true;
        _log.Clear();
        foreach (var pair in _dataSolutions.Solutions)
        {
            if (pair.Value.Count < _config.Solutions[pair.Key] - 1)
                result = false;
            
            _log.Append($"[{pair.Key}]: {pair.Value.Count} ");
            Console.Title = _log.ToString();
        }

        return result;
    }

    public static void CreateEmptyConfig()
    {
        var emptyConfig = new GeneratorConfig<byte>()
        {
            Column = 5,
            Row = 5,
            Dictionary = new List<byte>() {0, 1, 2},
            Solutions = new Dictionary<int, int>()
            {
                {1, 0},
                {2, 0},
                {3, 0}
            },
            EmptinessFromAbove = 0,
            MinCapacity = 25
        };

        using (var stream = File.AppendText($"config_empty.json"))
        {
            stream.Write(JsonConvert.SerializeObject(emptyConfig));
        }
    }
    static void Show(IEnumerable<IEnumerable<T>> enumerable, string header = null)
    {
        if(header != null) 
            Console.WriteLine(header);
        
        foreach (var combination in enumerable)
        {
            Console.WriteLine(string.Join(" ", combination));
        }

        Console.WriteLine();
    }

    static ulong ConvertToUlong<T>(IEnumerable<T> element) => element.Aggregate((ulong)0, (current, value) => (current << 4) | Convert.ToUInt64(value));

    static IEnumerable<IEnumerable<T>> CartesianProductSimple<T>(IEnumerable<T> elements, int count)
    {
        IEnumerable<IEnumerable<T>> result = new[] { Enumerable.Empty<T>() };
        for (int i = 0; i < count; i++)
        {
            result = result.SelectMany(r => elements, (r, e) =>
            {
                return r.Concat(new[] {e});
            });
        }
        return result;
    }

    static IEnumerable<IEnumerable<T>> Filter<T>(IEnumerable<IEnumerable<T>> elements, T empty, int t = 0)
    {
        return elements.Where(element =>
        {
            var count = element.Count();
            var values = element.TakeLast(count).SkipWhile(value => !value.Equals(empty));
            if (values.TakeWhile(value => value.Equals(empty)).Count() != values.Count())
                return false;

            if (values.TakeWhile(value => value.Equals(empty)).Count() > t)
                return false;
                
            var pairs = element.Select((number, index) => new {Number = number, Index = index});

            if (pairs.Where((x, i) =>
                    i < count - 2 && !x.Number.Equals(empty) && Equals(x.Number, element.ElementAt(i + 1)) &&
                    Equals(x.Number, element.ElementAt(i + 2))).Any())
                return false;

            return true;
        });
    }

    static IEnumerable<IEnumerable<T>> FilterPair<T>(IEnumerable<IEnumerable<T>> elements, T empty)
    {
        return elements.Where(element =>
        {
            var enumerable = element as T[] ?? element.ToArray();
            var count = enumerable.Length;
            var pairs = enumerable.Select((number, index) => new {Number = number, Index = index});
            if (pairs.Where((x, i) =>
                    i < count - 1 && !x.Number.Equals(empty) && Equals(x.Number, enumerable.ElementAt(i + 1))).Any())
                return true;
            
            return false;
        });
    }

    public class GenerateThreadData
    {
        public byte[][] Combinations;
        public byte[] Dictionary;
        public ConcurrentQueue<List<int[]>> Data;
        public int MinCapacity;

        public GenerateThreadData(
            T[][]? combinations,
            T[] dictionary, 
            ConcurrentQueue<List<int[]>> data,
            int minCapacity)
        {
            Combinations = combinations.Clone() as byte[][];
            Dictionary = dictionary.Clone() as byte[];
            Data = data;
            MinCapacity = minCapacity;
        }

        public byte[,] GetBoard(int[] indexes, int row, int column)
        {
            byte[,] board = new byte[row, column];

            var c = 0;
            foreach (var index in indexes)
            {
                
                for (int j = 0; j < row; j++)
                {
                    board[j, c] = Combinations[index][j];
                }

                c++;
            }

            return board;
        }

        public bool IsMinimum(byte[,] board)
        {
            var capacity = 0;
            Array.Clear(Dictionary, 0, Dictionary.Length);
            foreach (var value in board)
                Dictionary[value]++;

            for (int i = 1; i < Dictionary.Length; i++)
            {
                if (Dictionary[i] <= 2)
                    return false;

                capacity += Dictionary[i];
            }

            if (capacity > MinCapacity)
                return false;
            
            return true;
        }

        public bool IsEmptyColumns(byte[,] board, byte empty, int column)
        {
            for (int i = 1; i < column - 1; i++)
            {
                if (!board[0, i - 1].Equals(empty) && board[0, i].Equals(empty) && !board[0, i + 1].Equals(empty))
                    return true;
            }
            
            return false;
        }
    }

    private static ulong ThreadCounter = 0;

    static void WorkerThread(object? obj)
    {
        GenerateThreadData threadData = (GenerateThreadData) obj;
        ulong counter = 0;
        byte Empty = threadData.Dictionary[0];
        var data = threadData.Data;
        List<int[]> chunk;
        FindMatchingUnsafe finder;
        int row, column;
        int currentSwaps = 0;
        
        row = _dataSolutions.Row;
        column = _dataSolutions.Column;
        
        finder = new FindMatchingUnsafe(
            row,
            column,
            currentSwaps,
            threadData.Dictionary);

        while (!_threadsCompleted)
        {
            while (data.TryDequeue(out chunk))
            {
                var chunkLen = chunk.Count;
                for (int i = 0; i < chunkLen; i++)
                {
                    var indexes = chunk[i];
                    var board = threadData.GetBoard(indexes, row, column);

                    if (threadData.IsEmptyColumns(board, Empty, column))
                        continue;

                    if(!threadData.IsMinimum(board))
                        continue;

                    if (finder.ThereHorizontalMatch(board))
                        continue;

                    _threadSwapsQueue.TryPeek(out currentSwaps);
                    finder.ChangeSwaps(currentSwaps);

                    if(_config.ShowResult) 
                        finder.ShowGrid(board, "Board:");

                    Moves? moves = null;
                    //using (Watch.Universal)
                    {
                        moves = finder.FindShortestMatchingSwaps(board);
                    }

                    if (_config.ShowResult)
                    {
                        var isFound = moves is {Count: > 0};
                        if(isFound) finder.ShowGrid(board, "Result:");
                        Console.WriteLine($"Swaps: {(isFound ? moves : "not found")}");
                    }

                    if (_config.UseTest && moves is {Count: > 0})
                    {
                        //Console.WriteLine($"Moves: {(moves is not null ? moves : "FAIL")}");
                        // Console.WriteLine($"Test: {(moves is not null ? finder.RunTest(board, moves) : "null")}");
                        finder.ShowGrid(board, $"Board:{moves} Test:{finder.RunTest(board, moves)}");
                        moves = finder.FindShortestMatchingSwaps(board);
                        // if (!finder.RunTest(board, moves))
                        // {
                        //     finder.ShowGrid(board, "Board (fail test):");
                        //     Console.WriteLine($"Swaps: {moves}");
                        // }
                        // var isFound = moves is {Count: > 0};
                        // if (isFound) Console.WriteLine($"Test:{(finder.RunTest(board, moves) ? "OK" : "FAIL")} Indexes: {string.Join(' ', indexes)}");
                    }

                    if (moves is {Count: > 0})
                    {
                        lock (workerLockObject)
                        {
                            var calculateSwap = moves.Count;
                            if (_dataSolutions.Solutions.TryGetValue(calculateSwap, out var solution))
                            {
                                solution.Add(indexes);
                            }

                            if (_config.ChangeSwap)
                            {
                                if (_dataSolutions.Solutions[currentSwaps].Count == _config.Solutions[currentSwaps])
                                {
                                    if (_threadSwapsQueue.Count > 1)
                                    {
                                        _threadSwapsQueue.TryDequeue(out currentSwaps);
                                        Console.WriteLine($"Change swap: {currentSwaps}");
                                    }
                                    else
                                    {
                                        Console.WriteLine($"Completed swap!");
                                    }
                                }   
                            }
                        }
                    }

                    counter++;
                }
            }
            //Console.WriteLine($"Thread:{Thread.CurrentThread.ManagedThreadId} Sleeping...");
            Thread.Sleep(1000);
        }


        lock (workerLockObject)
        {
            ThreadCounter += counter;   
        }
        
        Console.WriteLine($"Thread:{Thread.CurrentThread.ManagedThreadId} Counter:{counter}");
    }

    public static void Stopping()
    {
        _threadsCompleted = true;
    }
}
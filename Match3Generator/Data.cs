using System.Text;
using MoreLinq.Extensions;

namespace Match3Generator
{
    [Serializable]
    public class Data<T>
    {
        public T[] Dictionary = null!;
        public int Row;
        public int Column;
        public List<ulong[]> Boards = null!;
    }
    
    [Serializable]
    public class DataExtended<T>
    {
        public T[] Dictionary = null!;
        public int Row;
        public int Column;
        public Dictionary<ulong, ulong[]> Boards = null!;
    }
    
    [Serializable]
    public class DataSolutions<T>
    {
        public T[][]? Combinations;
        public T[]? Dictionary;
        public int Column;
        public int Row;
        public Dictionary<int, List<int[]>> Solutions = null!;
        
        public T[,] GetBoard(int[] indexes)
        {
            T[,] board = new T[Column, Row];
            for (int i = 0; i < Column; i++)
            {
                for (int j = 0; j < Row; j++)
                {
                    board[i, j] = Combinations![indexes[j]][i];
                }
            }

            return board;
        }

        public DataSolutions<T> Clone()
        {
            return new DataSolutions<T>()
            {
                Combinations = this.Combinations?.Clone() as T[][],
                Dictionary = this.Dictionary?.Clone() as T[],
                Column = this.Column,
                Row = this.Row
            };
        }
    }

    [Serializable]
    public struct GeneratorConfig<T>
    {
        public int Row;
        public int Column;
        public List<T> Dictionary;
        public Dictionary<int, int> Solutions;
        public int EmptinessFromAbove;
        public int MinCapacity;
        public bool OnlyPairs;
        public bool UseTest;
        public bool AsNew;
        public bool ChangeSwap;
        public bool ShowResult;

        public void Validate()
        {
            if (Row < 2 || Column < 2 ||
                MinCapacity < (Dictionary.Count - 1 ) * 3 - 1 ||
                Dictionary.Count < 2 ||
                Solutions.Count < 1 ||
                EmptinessFromAbove < 0
               )
                throw new Exception("No valid config!");
        }
        public T Empty => Dictionary[0];
        
        public override string ToString()
        {
            StringBuilder log = new StringBuilder();
            log.AppendLine($"{Row}x{Column}");
            Dictionary.ForEach(v => log.Append($"[{v}] "));
            log.AppendLine();
            Solutions.ForEach(pair => log.Append($"[{pair.Key}]:{pair.Value} "));
            log.AppendLine();

            return log.ToString();
        }
    }

    [Serializable]
    public struct ApplicationConfig
    {
        public int Threads;
        public string GeneratorPath;
        public string CombinationsPaths;
        public int CheckStatusDelay;
        public int ChunkLen;

        public void Validate()
        {
            if(Threads < 0 &&
               !Path.Exists(GeneratorPath) &&
               !Path.Exists(CombinationsPaths))
                throw new Exception("No valid config!");
        }

        public override string ToString()
        {
            return $" -Threads: {Threads}\n" +
                   $" -{GeneratorPath}\n" +
                   $" -{CombinationsPaths}\n";
        }
    }
}
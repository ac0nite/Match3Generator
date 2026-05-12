using System.Text;
using MoreLinq.Extensions;
using Newtonsoft.Json;

namespace Match3Generator
{
    [Serializable]
    public struct GeneratorConfig
    {
        public int Row;
        public int Column;
        public List<byte> Dictionary;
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
            var errors = new List<string>();

            if (Row < 2)
                errors.Add($"Row must be >= 2 (got {Row}).");

            if (Column < 2)
                errors.Add($"Column must be >= 2 (got {Column}).");

            if (Dictionary == null || Dictionary.Count < 2)
            {
                errors.Add("Dictionary must contain at least 2 elements (first one is treated as Empty).");
            }
            else
            {
                var minCapacity = (Dictionary.Count - 1) * 3 - 1;
                if (MinCapacity < minCapacity)
                    errors.Add($"MinCapacity must be >= {minCapacity} for Dictionary of size {Dictionary.Count} (got {MinCapacity}).");
            }

            if (Solutions == null || Solutions.Count < 1)
            {
                errors.Add("Solutions must contain at least 1 entry.");
            }
            else
            {
                foreach (var pair in Solutions)
                {
                    if (pair.Key < 1)
                        errors.Add($"Solutions key {pair.Key} must be >= 1 (number of swaps).");
                    if (pair.Value < 0)
                        errors.Add($"Solutions[{pair.Key}] count must be >= 0 (got {pair.Value}).");
                }
            }

            if (EmptinessFromAbove < 0)
                errors.Add($"EmptinessFromAbove must be >= 0 (got {EmptinessFromAbove}).");

            if (Row > 0 && EmptinessFromAbove >= Row)
                errors.Add($"EmptinessFromAbove must be < Row ({Row}) (got {EmptinessFromAbove}).");

            if (errors.Count > 0)
                throw new InvalidOperationException(
                    "Invalid GeneratorConfig:" + Environment.NewLine +
                    string.Join(Environment.NewLine, errors));
        }

        public static GeneratorConfig CreateDefault()
        {
            return new GeneratorConfig
            {
                Row = 5,
                Column = 5,
                Dictionary = new List<byte> { 0, 1, 2 },
                Solutions = new Dictionary<int, int>
                {
                    { 1, 0 },
                    { 2, 0 },
                    { 3, 0 }
                },
                EmptinessFromAbove = 0,
                MinCapacity = 25,
                OnlyPairs = false,
                UseTest = false,
                AsNew = false,
                ChangeSwap = false,
                ShowResult = false
            };
        }

        public static void CreateEmptyConfig(string path = "config_empty.json",
                                             GeneratorConfig? config = null)
        {
            var emptyConfig = config ?? CreateDefault();
            File.WriteAllText(path, JsonConvert.SerializeObject(emptyConfig, Formatting.Indented));
            Console.WriteLine($"Default generator config saved to {path}");
        }

        public byte Empty => Dictionary[0];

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
}

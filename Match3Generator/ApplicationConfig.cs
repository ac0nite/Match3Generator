using Newtonsoft.Json;

namespace Match3Generator
{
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
            var errors = new List<string>();

            if (Threads <= 0)
                errors.Add($"Threads must be > 0 (got {Threads}).");

            if (string.IsNullOrWhiteSpace(GeneratorPath))
                errors.Add("GeneratorPath is required.");
            else if (!Path.Exists(GeneratorPath))
                errors.Add($"GeneratorPath does not exist: {GeneratorPath}");

            if (string.IsNullOrWhiteSpace(CombinationsPaths))
                errors.Add("CombinationsPaths is required.");
            else if (!Path.Exists(CombinationsPaths))
                errors.Add($"CombinationsPaths does not exist: {CombinationsPaths}");

            if (CheckStatusDelay < 0)
                errors.Add($"CheckStatusDelay must be >= 0 (got {CheckStatusDelay}).");

            if (ChunkLen <= 0)
                errors.Add($"ChunkLen must be > 0 (got {ChunkLen}).");

            if (errors.Count > 0)
                throw new InvalidOperationException(
                    "Invalid ApplicationConfig:" + Environment.NewLine +
                    string.Join(Environment.NewLine, errors));
        }

        public static string DefaultPath =>
            Path.Combine(AppContext.BaseDirectory, "application_config.json");

        public static ApplicationConfig CreateDefault()
        {
            return new ApplicationConfig
            {
                Threads = Math.Max(1, Environment.ProcessorCount - 1),
                GeneratorPath = ".",
                CombinationsPaths = ".",
                CheckStatusDelay = 1,
                ChunkLen = 100
            };
        }

        public static void CreateEmptyConfig(string? path = null,
                                             ApplicationConfig? config = null)
        {
            var emptyConfig = config ?? CreateDefault();
            var targetPath = string.IsNullOrWhiteSpace(path) ? DefaultPath : path;
            File.WriteAllText(targetPath, JsonConvert.SerializeObject(emptyConfig, Formatting.Indented));
            Console.WriteLine($"Default application config saved to {targetPath}");
        }

        public override string ToString()
        {
            return $" -Threads: {Threads}\n" +
                   $" -{GeneratorPath}\n" +
                   $" -{CombinationsPaths}\n";
        }
    }
}

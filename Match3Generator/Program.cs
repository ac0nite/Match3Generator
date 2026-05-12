// See https://aka.ms/new-console-template for more information

using System.Diagnostics;
using Match3Generator;

Console.CancelKeyPress += (sender, args) =>
{
    args.Cancel = true;
    Console.WriteLine("Exit ...");
    SpeedGenerate.Stopping();
};

if (args.Length > 0)
{
    if (args[0] is "--init" or "-i")
    {
        var folder = args.Length > 1 ? args[1] : Directory.GetCurrentDirectory();
        CreateDefaultConfigs(folder);
        return 0;
    }

    if (TryToSpeedGenerateParamsParse(args, out var value))
    {
        SpeedGenerate.Run(value.Item1);
    }
}
else
{
    ShowHelp();
    //FindMatching<byte>.Test(7,4);
    
     FindMatchingUnsafe.Test(1, 4);
     // FindMatchingUnsafe.Test(2, 4);
     // FindMatchingUnsafe.Test(3, 4);
     // //FindMatchingUnsafe.Test(4, 5);
     //FindMatchingUnsafe.Test(7, 4);

    //SpeedGenerate.Run("D:\\Match3\\Config\\config_6x6_thread.json");
}

void ShowHelp()
{
    Console.WriteLine("HELP:");
    Console.WriteLine("  [config path<string>]                run generation with given generator config");
    Console.WriteLine("  --init|-i [folder]                   create default generator and application configs in [folder] (current dir if omitted)");
}

void CreateDefaultConfigs(string folder)
{
    if (!Directory.Exists(folder))
    {
        Directory.CreateDirectory(folder);
        Console.WriteLine($"Created folder: {folder}");
    }

    var generatorConfigPath = Path.Combine(folder, "config_default.json");

    GeneratorConfig.CreateEmptyConfig(generatorConfigPath);
    ApplicationConfig.CreateEmptyConfig();
}

bool TryToSpeedGenerateParamsParse(string[] args, out Tuple<string> value)
{
    string path = String.Empty;
    bool isParse = true;
    try
    {
        if(args.Length < 1)
            throw new Exception($"Few parameters!");
        
        Parser.TryToString(args[1], out path);
        if (!File.Exists(path))
            throw new Exception($"Param config file [{args[1]}] not found!");
    }
    catch (Exception e)
    {
        Console.WriteLine(e.Message);
        isParse = false;
    }
    finally
    {
        Debug.Assert(path != null, nameof(path) + " != null");
        value = new Tuple<string>(path);
    }
    
    return isParse;
}
return 0;
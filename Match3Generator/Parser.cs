namespace Match3Generator;

internal static class Parser
{
    public static bool TryToString(object arg, out string? value)
    {
        return TryToConvert<string>(arg, out value);
    }
    
    public static bool TryToInt(object arg, out int value)
    {
        return TryToConvert<int>(arg, out value);
    }
    
    public static bool TryToByte(object arg, out byte value)
    {
        return TryToConvert<byte>(arg, out value);
    }
    
    public static bool TryToBool(object arg, out bool value)
    {
        return TryToConvert<bool>(arg, out value);
    }
    
    public static bool TryToParamsByte(object[] args, out byte[] values)
    {
        values = new byte[args.Length];
        byte value = 0;
        for (int i = 0; i < args.Length; i++)
        {
            if (TryToByte(args[i], out value))
                values[i] = value;
            else
            {
                values = null;
                return false;
            }
        }

        return true;
    }

    private static bool TryToConvert<T>(object arg, out T? value)
    {
        value = default(T);
        try
        {
            value = (T)Convert.ChangeType(arg, typeof(T));
        }
        catch (Exception e)
        {
            Console.WriteLine($"Сonvert object:[{arg}] to type:[{typeof(T)}] failed!");
            return false;
        }
        return true;
    }
}
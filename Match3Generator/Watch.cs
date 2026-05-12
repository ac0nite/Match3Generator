using System.Diagnostics;

namespace Match3Generator;

public class Watch : IDisposable
{
    private readonly Stopwatch _stopWatch;
    private readonly Elapsed _elapsed;
    private enum Elapsed { Second, Millisecond, Microsecond, Nanosecond, Ticks, Universal }

    private Watch(Elapsed elapsed)
    {
        _elapsed = elapsed;
        _stopWatch = Stopwatch.StartNew();
    }
    public static Watch Seconds => new Watch(Elapsed.Second);
    public static Watch Milliseconds => new Watch(Elapsed.Millisecond);
    public static Watch Microseconds => new Watch(Elapsed.Microsecond);
    public static Watch Nanoseconds => new Watch(Elapsed.Nanosecond);
    public static Watch Ticks => new Watch(Elapsed.Ticks);
    public static Watch Universal => new Watch(Elapsed.Universal);
    
    private string Total => _elapsed switch
    {
        Elapsed.Second => $"{_stopWatch.Elapsed.TotalSeconds}s",
        Elapsed.Millisecond => $"{_stopWatch.Elapsed.TotalMilliseconds}ms",
        Elapsed.Microsecond => $"{_stopWatch.Elapsed.Microseconds}us",
        Elapsed.Nanosecond => $"{_stopWatch.Elapsed.TotalNanoseconds}ns",
        Elapsed.Ticks => $"{_stopWatch.ElapsedTicks}t",
        Elapsed.Universal => _stopWatch.Elapsed.ToString(),
        _ => string.Empty,
    };

    public void Dispose()
    {
        _stopWatch.Stop();
        Console.WriteLine($"Time: {Total}  Th:{Environment.CurrentManagedThreadId}");
    }
}
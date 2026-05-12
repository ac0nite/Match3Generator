using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Match3Generator;

public unsafe class GridPoolUnsafe : IDisposable
{
    private const nuint Alignment = 64;

    private byte* _pool;
    private int _poolSize;
    private readonly nuint _gridSizeByte;
    private int _index;
    private bool _disposed;

    public GridPoolUnsafe(int capacity, int row, int column)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));

        _poolSize = capacity;
        _gridSizeByte = (nuint)(row * column * sizeof(byte));
        nuint totalSize = (nuint)_poolSize * _gridSizeByte;
        _pool = (byte*)NativeMemory.AlignedAlloc(totalSize, Alignment);
    }

    public byte* Get(byte* grid)
    {
        AssertNotFull();

        byte* value = _pool + ((nuint)_index * _gridSizeByte);
        Unsafe.CopyBlockUnaligned(value, grid, (uint)_gridSizeByte);

        _index++;
        return value;
    }

    public void Set()
    {
        AssertNotEmpty();
        _index--;
    }

    public void Reset()
    {
        _index = 0;
    }

    public void EnsureCapacity(int capacity)
    {
        if (capacity <= _poolSize) return;

        nuint totalSize = (nuint)capacity * _gridSizeByte;
        var newPool = (byte*)NativeMemory.AlignedAlloc(totalSize, Alignment);
        NativeMemory.AlignedFree(_pool);
        _pool = newPool;
        _poolSize = capacity;
        _index = 0;
    }

    [Conditional("DEBUG")]
    private void AssertNotFull()
    {
        if (_index >= _poolSize)
            throw new InvalidOperationException($"GridPoolUnsafe overflow: capacity={_poolSize} exceeded.");
    }

    [Conditional("DEBUG")]
    private void AssertNotEmpty()
    {
        if (_index == 0)
            throw new InvalidOperationException("GridPoolUnsafe underflow: Set called more times than Get.");
    }

    public void Dispose()
    {
        DisposeCore();
        GC.SuppressFinalize(this);
    }

    ~GridPoolUnsafe()
    {
        DisposeCore();
    }

    private void DisposeCore()
    {
        if (_disposed) return;
        _disposed = true;

        if (_pool != null)
        {
            NativeMemory.AlignedFree(_pool);
            _pool = null;
        }
    }
}

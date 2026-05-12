using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Newtonsoft.Json;

namespace Match3Generator;

[Serializable]
public struct BoardMirrorHash
{
    public bool Equals(BoardMirrorHash other)
    {
        return General == other.General && Mirror == other.Mirror;
    }

    public override bool Equals(object? obj)
    {
        return obj is BoardMirrorHash other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(General, Mirror);
    }

    public ulong General;
    public ulong Mirror;

    public static bool operator==(BoardMirrorHash h1, BoardMirrorHash h2)
    {
        return h1.General == h2.Mirror || h1.Mirror == h2.General;
    }

    public static bool operator !=(BoardMirrorHash h1, BoardMirrorHash h2)
    {
        return !(h1 == h2);
    }
}

public unsafe class MatchHashes<T>
{
    private readonly Dictionary<int, List<BoardMirrorHash>?> _hashes;
    private readonly int _row;
    private readonly int _column;
    private BoardMirrorHash _calculateMirrorHash;
    private readonly MD5 _hashMD5;
    private readonly SHA256 _hashSha256;
    private byte[] _originalArray;
    private byte[] _reverseArray;
    private readonly int _arrayCapacity;
    private byte[] _hash;

    public MatchHashes(int row, int column)
    {
        _row = row;
        _column = column;
        _hashes = new Dictionary<int, List<BoardMirrorHash>?>();
        _hashMD5 = MD5.Create();
        _hashSha256 = SHA256.Create();
        _arrayCapacity = _row * _column;
        _originalArray = new byte[_arrayCapacity];
        _reverseArray = new byte[_arrayCapacity];
        _hash = new byte[_hashMD5.HashSize / 4];
    }

    public bool IsMirror(int capacity, T[,] grid)
    {
        _calculateMirrorHash = CalculateBoardHash(grid);

        if (_hashes.TryGetValue(capacity, out List<BoardMirrorHash>? value))
        {
            if (value.Any(b => b == _calculateMirrorHash))
            {
                return true;
            }
            else
            {
                _hashes[capacity].Add(_calculateMirrorHash);
            }
        }
        else
        {
            _hashes.Add(capacity, new List<BoardMirrorHash>(){_calculateMirrorHash});
        }
        return false;
    }
    private BoardMirrorHash CalculateBoardHash(T[,] grid)
    {
        Array.Clear(_originalArray);
        Array.Clear(_reverseArray);
        
        Buffer.BlockCopy(grid, 0, _originalArray, 0, _arrayCapacity);
        Buffer.BlockCopy(grid, 0, _reverseArray, 0, _arrayCapacity);
        
        for (int i = 0; i < _column; i++)
        {
            Array.Reverse(_reverseArray, i * _row, _row);
        }

        return new BoardMirrorHash()
        {
            General = BitConverter.ToUInt64(_hashMD5.ComputeHash(_originalArray), 0),
            Mirror = BitConverter.ToUInt64(_hashMD5.ComputeHash(_reverseArray), 0)
        };
    }

    public ulong CalculateHash(T[,] grid)
    {
        Buffer.BlockCopy(grid, 0, _originalArray, 0, _arrayCapacity);
        return BitConverter.ToUInt64(_hashSha256.ComputeHash(_originalArray), 0);
    }
    
    public ulong CalculateHashUnsafe(byte* pGrid)
    {
        Marshal.Copy((IntPtr)pGrid, _originalArray, 0, _arrayCapacity);
        _hashSha256.TryComputeHash(_originalArray, _hash, out _);

        return BitConverter.ToUInt64(_hash, 0);
    }
    
    public Hash CalculateHashStructUnsafe(byte* pGrid)
    {
        Marshal.Copy((IntPtr)pGrid, _originalArray, 0, _arrayCapacity);
        _hashSha256.TryComputeHash(_originalArray, _hash, out _);

        return new Hash(BitConverter.ToUInt64(_hash, 0));
    }

    public void Dispose()
    {
        _hashMD5.Dispose();
        _hashSha256.Dispose();
    }
}
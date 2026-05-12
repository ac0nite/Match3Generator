using System.Security.Cryptography;

namespace Match3Generator;

public class Mirroring
{
    public static readonly SHA256 HashSha256 = SHA256.Create();
    private readonly List<HashSet<Hash>?> _hashes;
    private int _blockHashesCount;
    private const int Capacity = 100000000;
    private ulong _counter = 0;

    public Mirroring(IReadOnlyCollection<HashSet<Hash>> values)
    {
        _hashes = new List<HashSet<Hash>?>();

        if (values.Count > 0)
        {
            _hashes.AddRange(values);
            for (int i = 0; i < values.Count; i++)
                _counter += (ulong)(_hashes[i]!.Count);
        }
        else
        {
            _hashes.Add(new HashSet<Hash>());
        }

        _blockHashesCount = _hashes.Count;
        
    }
    public bool IsMirror(params int[] values)
    {
        var hash = new Hash(values);
        if (IsThereHash(hash) || IsThereHash(new Hash(values.Reverse().ToArray())))
            return true;

        AddHash(hash);
        return false;
    }

    public Hash CalcHash(params int[] values) => new Hash(values);

    private bool IsThereHash(in Hash mirror)
    {
        for (int i = 0; i < _blockHashesCount; i++)
        {
            if (_hashes[i]!.Contains(mirror))
                return true;
        }

        return false;
    }

    private void AddHash(Hash hash)
    {
        if (_hashes[_blockHashesCount - 1]!.Count >= Capacity)
        {
            _hashes.Add(new HashSet<Hash>());
            _blockHashesCount = _hashes.Count;
        }

        _hashes[_blockHashesCount - 1]?.Add(hash);
        _counter++;
    }

    public override string ToString()
    {
        return $"Block:[{_blockHashesCount}] All:{_counter}";
    }

    public IEnumerable<HashSet<Hash>?> HashesEnumerable()
    {
        for (int i = 0; i < _blockHashesCount; i++)
        {
            yield return _hashes[i];
        }
    }

    public ulong Count => _counter;

    public void Dispose()
    {
        Console.WriteLine($"Block hashes: {_blockHashesCount}");
        for (int i = 0; i < _blockHashesCount; i++)
            _hashes[i]?.Clear();
        
        _hashes.Clear();
        HashSha256.Dispose();
    }
}
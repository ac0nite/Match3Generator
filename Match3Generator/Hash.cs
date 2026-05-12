namespace Match3Generator;

[Serializable]
public struct Hash
{
    public ulong Value;

    private int _hash;
    // public int[] Arr;
    public Hash(int[] value)
    {
        // Arr = value.Clone() as int[];
        var size = sizeof(int) * value.Length;
        var bytes = new byte[size];
        Buffer.BlockCopy(value, 0, bytes, 0, size);
        Value = BitConverter.ToUInt64(Mirroring.HashSha256.ComputeHash(bytes));
        _hash = (int)Value;
    }
    
    public Hash(ulong value)
    {
        Value = value;
        _hash = (int)value;
    }

    public override bool Equals(object? obj)
    {
        if (!(obj is Hash other))
            return false;

        return other.Value == Value;
    }

    public override int GetHashCode() => _hash;

    public static bool operator ==(Hash left, Hash right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Hash left, Hash right)
    {
        return !(left == right);
    }
}
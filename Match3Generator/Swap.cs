namespace Match3Generator;

public readonly struct Swap
{
    public readonly int FromRow;
    public readonly int FromColumn;
    public readonly int ToRow;
    public readonly int ToColumn;

    private bool Equals(Swap other)
    {
        return FromRow == other.FromRow && FromColumn == other.FromColumn && ToRow == other.ToRow && ToColumn == other.ToColumn;
    }

    public override bool Equals(object? obj)
    {
        return obj is Swap other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(FromRow, FromColumn, ToRow, ToColumn);
    }

    public Swap(int fromRow, int fromColumn, int toRow, int toColumn)
    {
        this.FromRow = fromRow; this.FromColumn = fromColumn;
        this.ToRow = toRow; this.ToColumn = toColumn;
    }

    public static bool operator ==(Swap value1, Swap value2)
    {
        return value1.FromRow == value2.FromRow && 
               value1.FromColumn == value2.FromColumn &&
               value1.ToRow == value2.ToRow &&
               value1.ToColumn == value2.ToColumn;
    }

    public static Swap Empty => new Swap(-1, -1, -1, -1);

    public static bool operator !=(Swap value1, Swap value2) => !(value1 == value2);

    public override string ToString() => $"[{FromRow},{FromColumn}]->[{ToRow},{ToColumn}]";

    public bool EqualsFrom(int fromColumn, int fromRow)
    {
        return this.FromRow == fromColumn && this.FromColumn == fromRow;
    }
}
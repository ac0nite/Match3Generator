namespace Match3Generator;

[Serializable]
public class BigHashSet<T>
{
    private List<HashSet<T>> _data;
    private int _blockCount;
    private const int Capacity = 1000000000;

    public BigHashSet()
    {
        _data = new List<HashSet<T>> { new HashSet<T>() };
        _blockCount = _data.Count;
    }

    public bool TryToContains(T value)
    {
        for (int i = 0; i < _blockCount; i++)
        {
            if (_data[i].Contains(value))
                return true;
        }

        AddValue(value);
        
        return false;
    }
    
    public bool TryToContains(T value, T reverseValue)
    {
        for (int i = 0; i < _blockCount; i++)
        {
            if (_data[i].Contains(value))
                return true;
        }

        AddValue(value);
        
        return false;
    }
    
    private void AddValue(T value)
    {
        if (_data[_blockCount - 1].Count >= Capacity)
        {
            _data.Add(new HashSet<T>());
            _blockCount = _data.Count;
        }

        _data[_blockCount - 1].Add(value);
    }
}
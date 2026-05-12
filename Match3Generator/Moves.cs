using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace Match3Generator;

public class Moves
{
    public List<Swap> Swaps;

    public Moves()
    {
        Swaps = new List<Swap>(5);
    }

    public Moves(Moves moves)
    {
        Swaps = new List<Swap>(5);
        Swaps.AddRange(moves.Swaps);
    }

    public override string ToString()
    {
        StringBuilder log = new StringBuilder();
        foreach (var swap in Swaps)
        {
            log.Append($"{swap} ");
        }

        return log.ToString();
    }

    public int Count => Swaps.Count;
    
    public void Clear()
    {
        Swaps.Clear();
    }

    public bool Compare(Moves moves)
    {
        if (moves.Swaps.Count != Swaps.Count)
            return false;
        
        for (var i = 0; i < Swaps.Count; i++)
        {
            if (Swaps[i] != moves.Swaps[i])
                return false;
        }

        return true;
    }
}
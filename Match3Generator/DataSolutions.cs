namespace Match3Generator
{
    [Serializable]
    public class DataSolutions
    {
        public byte[][]? Combinations;
        public byte[]? Dictionary;
        public int Column;
        public int Row;
        public Dictionary<int, List<int[]>> Solutions = null!;

        public byte[,] GetBoard(int[] indexes)
        {
            byte[,] board = new byte[Column, Row];
            for (int i = 0; i < Column; i++)
            {
                for (int j = 0; j < Row; j++)
                {
                    board[i, j] = Combinations![indexes[j]][i];
                }
            }

            return board;
        }

        public DataSolutions Clone()
        {
            return new DataSolutions()
            {
                Combinations = this.Combinations?.Clone() as byte[][],
                Dictionary = this.Dictionary?.Clone() as byte[],
                Column = this.Column,
                Row = this.Row
            };
        }
    }
}

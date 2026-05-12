namespace Match3Generator;

public class TestBoard
{
    public struct Board
    {
        public byte[] dictionary;
        public byte[,] value;
    }

    public static Board GetBoard(int index) => index < 0 || index >= boards.Length ? throw new ArgumentOutOfRangeException(nameof(index)) : boards[index];

    private static readonly Board[] boards = new Board[]
    {
        //1
        new Board 
        {
            dictionary = new byte[3] { 0, 1, 2 },
            value = new byte[,]
            {
                {1, 2, 1, 1},
                {1, 2, 1, 1},
                {2, 1, 2, 2},
                {1, 1, 0, 1},
                {1, 2, 0, 0},
                {0, 1, 0, 0}
            }
        },
        //2
        new Board
        {
            dictionary = new byte[3] { 0, 1, 2 },
            value = new byte[,]
            {
                {1, 2, 1, 1 },
                {1, 2, 1, 1 },
                {2, 1, 2, 2 },
                {1, 2, 1, 1 },
                {1, 1, 0, 0 }
            }
        },
        //3
        new Board
        {
            dictionary = new byte[3] { 0, 1, 2 },
            value = new byte[,]
            {
                {1, 0, 1, 2, 2 },
                {1, 0, 2, 0, 0 },
                {0, 0, 0, 0, 0 },
                {0, 0, 0, 0, 0 },
                {0, 0, 0, 0, 0 }
            }
        },
        //4 Решение 5 сдвигов
        new Board
        {
            dictionary = new byte[3] { 0, 1, 2 },
            value = new byte[,]
            {
                {2, 1, 1, 2, 1, 2}, //0
                {1, 2, 1, 2, 1, 1}, //1
                {2, 2, 0, 1, 2, 1}, //2
                {1, 1, 0, 0, 2, 2}, //3
                {1, 2, 0, 0, 1, 2}, //4
                {2, 1, 0, 0, 0, 1}  //5
            }
        },
        //5
        new Board
        {
            dictionary = new byte[] { 0, 1, 2, 3 },
            value = new byte[,]
            {
                {1,2,1},
                {1,2,1},
                {3,1,3},
                {1,3,1},
                {3,2,2},
                {2,3,1},
                {0,0,3}
            }
        },
        //6
        new Board
        {
            dictionary = new byte[] { 0, 1, 2 },
            value = new byte[,]
            {
                {1,1,2,1},
                {1,2,1,1},
                {2,0,2,2},
                {1,0,0,1}
            }
        },
        //7
        new Board
        {
            dictionary = new byte[] { 0, 1, 2, 3 },
            value = new byte[,]
            {
                {3, 2, 3, 3, 2 },
                {1, 2, 1, 1, 3 },
                {2, 1, 2, 2, 3 },
                {1, 3, 1, 1, 2 },
                {1, 2, 1, 1, 0 }
            }
        },
    };
}
using Match3Generator;
using Xunit;

namespace Match3Generator.Tests;

// Набор unit-тестов для GridPoolUnsafe.
// Проверяет корректность стек-аллокатора фиксированных по размеру гридов
// (LIFO семантика, копирование, реаллокация, освобождение нативной памяти).
public unsafe class GridPoolUnsafeTests
{
    // Размеры тестового грида: 3x4 = 12 байт на элемент пула.
    private const int Row = 3;
    private const int Column = 4;
    private const int GridSize = Row * Column;

    // Создаёт тестовый грид нужного размера, заполненный одним байтом.
    private static byte[] MakeGrid(byte fill)
    {
        var g = new byte[GridSize];
        for (int i = 0; i < GridSize; i++) g[i] = fill;
        return g;
    }

    // Конструктор должен валидировать ёмкость: 0 и отрицательные значения недопустимы.
    [Fact]
    public void Constructor_ThrowsOnNonPositiveCapacity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GridPoolUnsafe(0, Row, Column));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GridPoolUnsafe(-1, Row, Column));
    }

    // Get должен полностью скопировать содержимое исходного грида в выданный слот.
    [Fact]
    public void Get_CopiesGridContent()
    {
        using var pool = new GridPoolUnsafe(4, Row, Column);
        var src = MakeGrid(7);

        fixed (byte* pSrc = src)
        {
            byte* slot = pool.Get(pSrc);
            // Каждый байт слота должен совпадать с исходным значением.
            for (int i = 0; i < GridSize; i++)
                Assert.Equal((byte)7, slot[i]);
        }
    }

    // Последовательные вызовы Get должны возвращать разные слоты,
    // расположенные подряд в памяти с шагом GridSize.
    [Fact]
    public void Get_ReturnsDistinctSlotsPerCall()
    {
        using var pool = new GridPoolUnsafe(4, Row, Column);
        var src = MakeGrid(1);

        fixed (byte* pSrc = src)
        {
            byte* a = pool.Get(pSrc);
            byte* b = pool.Get(pSrc);
            byte* c = pool.Get(pSrc);

            // Указатели должны отличаться между собой.
            Assert.NotEqual((nint)a, (nint)b);
            Assert.NotEqual((nint)b, (nint)c);
            // Соседние слоты должны идти ровно через GridSize байт.
            Assert.Equal(GridSize, (int)(b - a));
            Assert.Equal(GridSize, (int)(c - b));
        }
    }

    // LIFO-семантика: после Set() следующий Get должен вернуть тот же слот,
    // что и был только что освобождён.
    [Fact]
    public void Set_DecrementsIndexSoNextGetReusesSlot()
    {
        using var pool = new GridPoolUnsafe(4, Row, Column);
        var src = MakeGrid(2);

        fixed (byte* pSrc = src)
        {
            byte* a = pool.Get(pSrc);
            pool.Set();             // освободили верхушку стека
            byte* b = pool.Get(pSrc);
            Assert.Equal((nint)a, (nint)b); // переиспользовался тот же адрес
        }
    }

    // Reset() возвращает индекс в начало пула — следующий Get отдаст самый первый слот.
    [Fact]
    public void Reset_ResetsIndexToZero()
    {
        using var pool = new GridPoolUnsafe(4, Row, Column);
        var src = MakeGrid(3);

        fixed (byte* pSrc = src)
        {
            byte* a = pool.Get(pSrc); // запомнили адрес самого первого слота
            pool.Get(pSrc);
            pool.Get(pSrc);

            pool.Reset();

            // После Reset Get должен снова вернуть нулевой слот.
            byte* afterReset = pool.Get(pSrc);
            Assert.Equal((nint)a, (nint)afterReset);
        }
    }

    // Запись в выданный слот не должна затрагивать исходный массив:
    // Get выполняет именно копирование, а не возврат указателя на исходные данные.
    [Fact]
    public void Get_DoesNotMutateSourceGrid()
    {
        using var pool = new GridPoolUnsafe(2, Row, Column);
        var src = MakeGrid(5);
        var copy = (byte[])src.Clone(); // эталонная копия для сравнения

        fixed (byte* pSrc = src)
        {
            byte* slot = pool.Get(pSrc);
            slot[0] = 99; // мутируем слот в пуле
        }

        // Исходный массив должен остаться неизменным.
        Assert.Equal(copy, src);
    }

    // EnsureCapacity с запросом меньше текущей ёмкости должен быть no-op:
    // никаких реаллокаций, адреса слотов остаются валидными.
    [Fact]
    public void EnsureCapacity_NoOpWhenWithinCapacity()
    {
        using var pool = new GridPoolUnsafe(4, Row, Column);
        var src = MakeGrid(1);

        fixed (byte* pSrc = src)
        {
            byte* a = pool.Get(pSrc);
            pool.EnsureCapacity(2); // меньше текущей ёмкости (4) — ничего не делаем
            pool.Set();
            byte* b = pool.Get(pSrc);
            // Адрес тот же — пул не перевыделялся.
            Assert.Equal((nint)a, (nint)b);
        }
    }

    // EnsureCapacity при увеличении должен реаллоцировать пул так,
    // чтобы стало возможно выдавать больше слотов, чем при создании.
    [Fact]
    public void EnsureCapacity_GrowsAndAllowsMoreGets()
    {
        using var pool = new GridPoolUnsafe(2, Row, Column);
        var src = MakeGrid(1);

        pool.EnsureCapacity(8); // выросли с 2 до 8

        fixed (byte* pSrc = src)
        {
            // Должны успешно получить 8 слотов без переполнения.
            for (int i = 0; i < 8; i++)
            {
                byte* slot = pool.Get(pSrc);
                Assert.True(slot != null);
            }
        }
    }

    // Повторный вызов Dispose не должен приводить к ошибке (двойному free нативной памяти).
    [Fact]
    public void Dispose_IsIdempotent()
    {
        var pool = new GridPoolUnsafe(2, Row, Column);
        pool.Dispose();
        pool.Dispose(); // второй раз — должно молча отработать
    }

    // Стресс-тест LIFO: 1000 циклов Get/Set должны стабильно возвращать один и тот же слот,
    // подтверждая отсутствие "дрейфа" индекса.
    [Fact]
    public void GetSet_ManySequentialCycles_ReuseSameSlot()
    {
        using var pool = new GridPoolUnsafe(4, Row, Column);
        var src = MakeGrid(9);

        fixed (byte* pSrc = src)
        {
            byte* first = pool.Get(pSrc);
            pool.Set();

            for (int i = 0; i < 1000; i++)
            {
                byte* slot = pool.Get(pSrc);
                // Каждая итерация должна выдавать тот же адрес, что и первый Get.
                Assert.Equal((nint)first, (nint)slot);
                pool.Set();
            }
        }
    }

// Проверки границ помечены [Conditional("DEBUG")] и в Release вырезаются компилятором,
// поэтому соответствующие тесты имеют смысл только в DEBUG-сборке.
#if DEBUG
    // Попытка выйти за пределы ёмкости пула должна бросить InvalidOperationException.
    [Fact]
    public void Get_OverflowThrows_InDebug()
    {
        using var pool = new GridPoolUnsafe(2, Row, Column);
        var src = MakeGrid(0);

        bool thrown = false;
        fixed (byte* pSrc = src)
        {
            pool.Get(pSrc); // 1
            pool.Get(pSrc); // 2 — ёмкость исчерпана
            // try/catch вместо Assert.Throws, т.к. лямбда не может захватывать byte*.
            try { pool.Get(pSrc); }
            catch (InvalidOperationException) { thrown = true; }
        }
        Assert.True(thrown);
    }

    // Set на пустом пуле должен бросить InvalidOperationException (underflow).
    [Fact]
    public void Set_UnderflowThrows_InDebug()
    {
        using var pool = new GridPoolUnsafe(2, Row, Column);
        Assert.Throws<InvalidOperationException>(() => pool.Set());
    }
#endif
}

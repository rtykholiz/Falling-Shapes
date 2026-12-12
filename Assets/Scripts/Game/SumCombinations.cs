using System.Collections.Generic;

// Способи скласти суму з чисел рівня. Порядок — від найлегшого: менше об'єктів,
// потім менше різних чисел, потім більші числа спершу (4 = 2 + 2 або 3 + 1 або 2 + 1 + 1)
public static class SumCombinations
{
    // Група — це щонайменше два об'єкти
    private const int MinParts = 2;

    public static List<int[]> Find(IReadOnlyList<int> numbers, int sum, int maxCount)
    {
        var result = new List<int[]>();
        int[] values = PositiveDescending(numbers);
        if (values.Length == 0 || maxCount <= 0) return result;

        int maxParts = sum / values[values.Length - 1];
        var sameLength = new List<int[]>();
        for (int parts = MinParts; parts <= maxParts && result.Count < maxCount; parts++)
        {
            sameLength.Clear();
            Collect(values, sum, new int[parts], 0, 0, sameLength);
            sameLength.Sort(Compare);
            for (int i = 0; i < sameLength.Count && result.Count < maxCount; i++)
                result.Add(sameLength[i]);
        }

        return result;
    }

    // Числа не зростають, тому кожен набір знаходиться один раз
    private static void Collect(int[] values, int remaining, int[] buffer, int depth, int startIndex, List<int[]> output)
    {
        if (depth == buffer.Length)
        {
            if (remaining == 0) output.Add((int[])buffer.Clone());
            return;
        }

        int slotsLeft = buffer.Length - depth;
        for (int i = startIndex; i < values.Length; i++)
        {
            int value = values[i];
            if (value > remaining) continue;
            // Далі числа лише менші — суму вже не набрати
            if (value * slotsLeft < remaining) break;

            buffer[depth] = value;
            Collect(values, remaining - value, buffer, depth + 1, i, output);
        }
    }

    private static int[] PositiveDescending(IReadOnlyList<int> numbers)
    {
        var values = new List<int>();
        if (numbers == null) return values.ToArray();

        foreach (int number in numbers)
        {
            if (number > 0 && !values.Contains(number)) values.Add(number);
        }

        values.Sort((a, b) => b.CompareTo(a));
        return values.ToArray();
    }

    private static int Compare(int[] a, int[] b)
    {
        int byDistinct = CountDistinct(a).CompareTo(CountDistinct(b));
        if (byDistinct != 0) return byDistinct;

        for (int i = 0; i < a.Length; i++)
        {
            if (a[i] != b[i]) return b[i].CompareTo(a[i]);
        }

        return 0;
    }

    // Масив відсортований, тож різні числа — це місця, де значення змінюється
    private static int CountDistinct(int[] sorted)
    {
        int count = 1;
        for (int i = 1; i < sorted.Length; i++)
        {
            if (sorted[i] != sorted[i - 1]) count++;
        }

        return count;
    }
}

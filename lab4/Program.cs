using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;

class ParallelForTask6
{
    // Глобальная сумма, разделяемая между потоками
    private static double _globalSum;

    // Замок критической секции
    private static readonly object SumLock = new object();

    static void Main()
    {
        string filePath = @"C:\Users\timur\OneDrive\Desktop\points.txt";

        if (!File.Exists(filePath))
        {
            Console.WriteLine($"Файл {filePath} не найден.");
            return;
        }

        var points = File.ReadLines(filePath)
                         .Select(ParsePoint)
                         .Where(p => p.HasValue)
                         .Select(p => p.Value)
                         .ToList();

        if (points.Count == 0)
        {
            Console.WriteLine("Файл не содержит корректных точек.");
            return;
        }

        Stopwatch sw = Stopwatch.StartNew();

        _globalSum = 0.0;

        // ---- Распараллеливание цикла ----
        // Каждый поток копит локальную сумму (thread-local),
        // в глобальную попадает один раз в конце — через критическую секцию.
        Parallel.For(
            0,
            points.Count,
            () => 0.0,                          // localInit: локальная сумма потока
            (i, state, localSum) =>             // body: накапливаем в локальную
            {
                Vector3 p = points[i];
                localSum += p.X + p.Y + p.Z;
                return localSum;
            },
            localSum =>                         // localFinally: критическая секция
            {
                lock (SumLock)
                {
                    _globalSum += localSum;
                }
            });

        // Формула задачи 6: (Σx + Σy + Σz) / (3N)
        double result = _globalSum / (3.0 * points.Count);

        sw.Stop();

        Console.WriteLine($"Точек обработано: {points.Count}");
        Console.WriteLine($"(Σx + Σy + Σz) / (3N) = {result:F6}");
        Console.WriteLine($"Время работы алгоритма: {sw.Elapsed.TotalMilliseconds:F2} мс");
    }

    // Парсинг с InvariantCulture — иначе на русской локали
    // числа через точку (как их пишет генератор) не распарсятся.
    static Vector3? ParsePoint(string line)
    {
        var parts = line.Split(new[] { ' ', '\t', ';', ',' },
                               StringSplitOptions.RemoveEmptyEntries);
        var ci = CultureInfo.InvariantCulture;

        if (parts.Length >= 3 &&
            float.TryParse(parts[0], NumberStyles.Float, ci, out float x) &&
            float.TryParse(parts[1], NumberStyles.Float, ci, out float y) &&
            float.TryParse(parts[2], NumberStyles.Float, ci, out float z))
        {
            return new Vector3(x, y, z);
        }
        return null;
    }
}
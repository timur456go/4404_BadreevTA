using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;

class FunctionalDecompositionTask6
{
    private static double _globalSum;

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

        Task tX = Task.Run(() => SumCoordinate(points, p => (double)p.X));
        Task tY = Task.Run(() => SumCoordinate(points, p => (double)p.Y));
        Task tZ = Task.Run(() => SumCoordinate(points, p => (double)p.Z));

        Task.WaitAll(tX, tY, tZ);

        double result = _globalSum / (3.0 * points.Count);

        sw.Stop();

        Console.WriteLine($"Точек обработано: {points.Count}");
        Console.WriteLine($"(Σx + Σy + Σz) / (3N) = {result:F6}");
        Console.WriteLine($"Время работы алгоритма: {sw.Elapsed.TotalMilliseconds:F2} мс");
    }

    private static void SumCoordinate(List<Vector3> points, Func<Vector3, double> selector)
    {
        double local = 0.0;
        foreach (var p in points)
            local += selector(p);

        //Критическая секция
        lock (SumLock)
        {
            _globalSum += local;
        }
    }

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

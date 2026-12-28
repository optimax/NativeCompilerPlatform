// A numeric loop (tools\CSpeed, README.md), as numeric.c: the Mandelbrot set's iterations in doubles over a grid of
// Size by Size points of [-1.5, 0.5] x [-1, 1], at most Limit for a point, added up.
using System;

static class Program
{
    const int Size = 640, Limit = 400;

    static ulong Iterations(int size, int limit)
    {
        ulong total = 0;
        for (int y = 0; y < size; y++)
        {
            double ci = 2.0 * y / size - 1.0;
            for (int x = 0; x < size; x++)
            {
                double cr = 2.0 * x / size - 1.5;
                double zr = 0.0, zi = 0.0;
                int n = 0;
                while (n < limit)
                {
                    double zr2 = zr * zr, zi2 = zi * zi;
                    if (zr2 + zi2 > 4.0) break;
                    zi = 2.0 * zr * zi + ci;
                    zr = zr2 - zi2 + cr;
                    n++;
                }
                total += (ulong)n;
            }
        }
        return total;
    }

    static int Main()
    {
        Bench.Start();
        ulong checksum = Iterations(Size, Limit);
        Bench.Report(checksum);
        return 0;
    }
}

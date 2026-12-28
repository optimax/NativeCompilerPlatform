// A numeric loop (tools\CSpeed, README.md), as numeric.cs: the Mandelbrot set's iterations in doubles over a grid of
// Size by Size points of [-1.5, 0.5] x [-1, 1], at most Limit for a point, added up.
#include "bench.h"

enum { Size = 640, Limit = 400 };

static u64 iterations(int size, int limit)
{
    u64 total = 0;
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
            total += (u64)n;
        }
    }
    return total;
}

void start(void)
{
    bench_start();
    u64 checksum = iterations(Size, Limit);
    bench_report(checksum);
}

// LINQ's numeric operators (TO-DO "Native C#: LINQ's Other Operators"): the overloads of Sum, Average, Min and Max that
// .NET 10's System.Linq.Enumerable has beside those of Enumerable.cs, of floats, doubles, decimals and nullables, as .NET
// computes them: integer sums checked, a float's sum and average in a double, a nullable's nulls passed over (a sum of
// none is 0, an average or an extreme of none null), and NaN less than every number, so that Max is NaN only where all
// are and Min is NaN as soon as one is. Written by a script (the work's scratch gennumbers.py), each of a sequence of
// the numbers and of a selector's numbers.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    static partial class StaticEnumerableMembers
    {
        public static float Sum(IEnumerable<float> source)
        {
            Check(source, "source");
            double sum = 0;
            foreach (var item in source) sum = sum + item;
            return (float)sum;
        }

        public static float Sum<TSource>(IEnumerable<TSource> source, Func<TSource, float> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            double sum = 0;
            foreach (var item in source) sum = sum + selector(item);
            return (float)sum;
        }

        public static double Sum(IEnumerable<double> source)
        {
            Check(source, "source");
            double sum = 0;
            foreach (var item in source) sum = sum + item;
            return sum;
        }

        public static double Sum<TSource>(IEnumerable<TSource> source, Func<TSource, double> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            double sum = 0;
            foreach (var item in source) sum = sum + selector(item);
            return sum;
        }

        public static decimal Sum(IEnumerable<decimal> source)
        {
            Check(source, "source");
            decimal sum = 0;
            foreach (var item in source) sum = sum + item;
            return sum;
        }

        public static decimal Sum<TSource>(IEnumerable<TSource> source, Func<TSource, decimal> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            decimal sum = 0;
            foreach (var item in source) sum = sum + selector(item);
            return sum;
        }

        public static int? Sum(IEnumerable<int?> source)
        {
            Check(source, "source");
            int sum = 0;
            foreach (var item in source)
            {
                var value = item;
                if (value.HasValue) sum = Plus(sum, value.GetValueOrDefault());
            }
            return sum;
        }

        public static int? Sum<TSource>(IEnumerable<TSource> source, Func<TSource, int?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            int sum = 0;
            foreach (var item in source)
            {
                var value = selector(item);
                if (value.HasValue) sum = Plus(sum, value.GetValueOrDefault());
            }
            return sum;
        }

        public static long? Sum(IEnumerable<long?> source)
        {
            Check(source, "source");
            long sum = 0;
            foreach (var item in source)
            {
                var value = item;
                if (value.HasValue) sum = Plus(sum, value.GetValueOrDefault());
            }
            return sum;
        }

        public static long? Sum<TSource>(IEnumerable<TSource> source, Func<TSource, long?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            long sum = 0;
            foreach (var item in source)
            {
                var value = selector(item);
                if (value.HasValue) sum = Plus(sum, value.GetValueOrDefault());
            }
            return sum;
        }

        public static float? Sum(IEnumerable<float?> source)
        {
            Check(source, "source");
            double sum = 0;
            foreach (var item in source)
            {
                var value = item;
                if (value.HasValue) sum = sum + value.GetValueOrDefault();
            }
            return (float)sum;
        }

        public static float? Sum<TSource>(IEnumerable<TSource> source, Func<TSource, float?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            double sum = 0;
            foreach (var item in source)
            {
                var value = selector(item);
                if (value.HasValue) sum = sum + value.GetValueOrDefault();
            }
            return (float)sum;
        }

        public static double? Sum(IEnumerable<double?> source)
        {
            Check(source, "source");
            double sum = 0;
            foreach (var item in source)
            {
                var value = item;
                if (value.HasValue) sum = sum + value.GetValueOrDefault();
            }
            return sum;
        }

        public static double? Sum<TSource>(IEnumerable<TSource> source, Func<TSource, double?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            double sum = 0;
            foreach (var item in source)
            {
                var value = selector(item);
                if (value.HasValue) sum = sum + value.GetValueOrDefault();
            }
            return sum;
        }

        public static decimal? Sum(IEnumerable<decimal?> source)
        {
            Check(source, "source");
            decimal sum = 0;
            foreach (var item in source)
            {
                var value = item;
                if (value.HasValue) sum = sum + value.GetValueOrDefault();
            }
            return sum;
        }

        public static decimal? Sum<TSource>(IEnumerable<TSource> source, Func<TSource, decimal?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            decimal sum = 0;
            foreach (var item in source)
            {
                var value = selector(item);
                if (value.HasValue) sum = sum + value.GetValueOrDefault();
            }
            return sum;
        }

        public static long Sum<TSource>(IEnumerable<TSource> source, Func<TSource, long> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            long sum = 0;
            foreach (var item in source) sum = Plus(sum, selector(item));
            return sum;
        }

        public static double? Average(IEnumerable<int?> source)
        {
            Check(source, "source");
            long sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                var value = item;
                if (!value.HasValue) continue;
                sum = Plus(sum, (long)value.GetValueOrDefault());
                count++;
            }
            return count == 0 ? null : (double)sum / count;
        }

        public static double? Average<TSource>(IEnumerable<TSource> source, Func<TSource, int?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            long sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                var value = selector(item);
                if (!value.HasValue) continue;
                sum = Plus(sum, (long)value.GetValueOrDefault());
                count++;
            }
            return count == 0 ? null : (double)sum / count;
        }

        public static double? Average(IEnumerable<long?> source)
        {
            Check(source, "source");
            long sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                var value = item;
                if (!value.HasValue) continue;
                sum = Plus(sum, value.GetValueOrDefault());
                count++;
            }
            return count == 0 ? null : (double)sum / count;
        }

        public static double? Average<TSource>(IEnumerable<TSource> source, Func<TSource, long?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            long sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                var value = selector(item);
                if (!value.HasValue) continue;
                sum = Plus(sum, value.GetValueOrDefault());
                count++;
            }
            return count == 0 ? null : (double)sum / count;
        }

        public static float? Average(IEnumerable<float?> source)
        {
            Check(source, "source");
            double sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                var value = item;
                if (!value.HasValue) continue;
                sum = sum + value.GetValueOrDefault();
                count++;
            }
            return count == 0 ? null : (float)(sum / count);
        }

        public static float? Average<TSource>(IEnumerable<TSource> source, Func<TSource, float?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            double sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                var value = selector(item);
                if (!value.HasValue) continue;
                sum = sum + value.GetValueOrDefault();
                count++;
            }
            return count == 0 ? null : (float)(sum / count);
        }

        public static double? Average(IEnumerable<double?> source)
        {
            Check(source, "source");
            double sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                var value = item;
                if (!value.HasValue) continue;
                sum = sum + value.GetValueOrDefault();
                count++;
            }
            return count == 0 ? null : sum / count;
        }

        public static double? Average<TSource>(IEnumerable<TSource> source, Func<TSource, double?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            double sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                var value = selector(item);
                if (!value.HasValue) continue;
                sum = sum + value.GetValueOrDefault();
                count++;
            }
            return count == 0 ? null : sum / count;
        }

        public static decimal? Average(IEnumerable<decimal?> source)
        {
            Check(source, "source");
            decimal sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                var value = item;
                if (!value.HasValue) continue;
                sum = sum + value.GetValueOrDefault();
                count++;
            }
            return count == 0 ? null : sum / count;
        }

        public static decimal? Average<TSource>(IEnumerable<TSource> source, Func<TSource, decimal?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            decimal sum = 0;
            long count = 0;
            foreach (var item in source)
            {
                var value = selector(item);
                if (!value.HasValue) continue;
                sum = sum + value.GetValueOrDefault();
                count++;
            }
            return count == 0 ? null : sum / count;
        }

        public static float Max(IEnumerable<float> source)
        {
            Check(source, "source");
            bool found = false;
            float extreme = 0;
            foreach (var item in source)
            {
                float value = item;
                if (!found || value > extreme || float.IsNaN(extreme)) extreme = value;
                found = true;
            }
            if (!found) throw NoElements();
            return extreme;
        }

        public static float Max<TSource>(IEnumerable<TSource> source, Func<TSource, float> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            float extreme = 0;
            foreach (var item in source)
            {
                float value = selector(item);
                if (!found || value > extreme || float.IsNaN(extreme)) extreme = value;
                found = true;
            }
            if (!found) throw NoElements();
            return extreme;
        }

        public static double Max(IEnumerable<double> source)
        {
            Check(source, "source");
            bool found = false;
            double extreme = 0;
            foreach (var item in source)
            {
                double value = item;
                if (!found || value > extreme || double.IsNaN(extreme)) extreme = value;
                found = true;
            }
            if (!found) throw NoElements();
            return extreme;
        }

        public static double Max<TSource>(IEnumerable<TSource> source, Func<TSource, double> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            double extreme = 0;
            foreach (var item in source)
            {
                double value = selector(item);
                if (!found || value > extreme || double.IsNaN(extreme)) extreme = value;
                found = true;
            }
            if (!found) throw NoElements();
            return extreme;
        }

        public static decimal Max(IEnumerable<decimal> source)
        {
            Check(source, "source");
            bool found = false;
            decimal extreme = 0;
            foreach (var item in source)
            {
                decimal value = item;
                if (!found || value > extreme) extreme = value;
                found = true;
            }
            if (!found) throw NoElements();
            return extreme;
        }

        public static decimal Max<TSource>(IEnumerable<TSource> source, Func<TSource, decimal> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            decimal extreme = 0;
            foreach (var item in source)
            {
                decimal value = selector(item);
                if (!found || value > extreme) extreme = value;
                found = true;
            }
            if (!found) throw NoElements();
            return extreme;
        }

        public static int? Max(IEnumerable<int?> source)
        {
            Check(source, "source");
            bool found = false;
            int extreme = 0;
            foreach (var item in source)
            {
                var held = item;
                if (!held.HasValue) continue;
                int value = held.GetValueOrDefault();
                if (!found || value > extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (int?)null;
        }

        public static int? Max<TSource>(IEnumerable<TSource> source, Func<TSource, int?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            int extreme = 0;
            foreach (var item in source)
            {
                var held = selector(item);
                if (!held.HasValue) continue;
                int value = held.GetValueOrDefault();
                if (!found || value > extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (int?)null;
        }

        public static long? Max(IEnumerable<long?> source)
        {
            Check(source, "source");
            bool found = false;
            long extreme = 0;
            foreach (var item in source)
            {
                var held = item;
                if (!held.HasValue) continue;
                long value = held.GetValueOrDefault();
                if (!found || value > extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (long?)null;
        }

        public static long? Max<TSource>(IEnumerable<TSource> source, Func<TSource, long?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            long extreme = 0;
            foreach (var item in source)
            {
                var held = selector(item);
                if (!held.HasValue) continue;
                long value = held.GetValueOrDefault();
                if (!found || value > extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (long?)null;
        }

        public static float? Max(IEnumerable<float?> source)
        {
            Check(source, "source");
            bool found = false;
            float extreme = 0;
            foreach (var item in source)
            {
                var held = item;
                if (!held.HasValue) continue;
                float value = held.GetValueOrDefault();
                if (!found || value > extreme || float.IsNaN(extreme)) extreme = value;
                found = true;
            }
            return found ? extreme : (float?)null;
        }

        public static float? Max<TSource>(IEnumerable<TSource> source, Func<TSource, float?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            float extreme = 0;
            foreach (var item in source)
            {
                var held = selector(item);
                if (!held.HasValue) continue;
                float value = held.GetValueOrDefault();
                if (!found || value > extreme || float.IsNaN(extreme)) extreme = value;
                found = true;
            }
            return found ? extreme : (float?)null;
        }

        public static double? Max(IEnumerable<double?> source)
        {
            Check(source, "source");
            bool found = false;
            double extreme = 0;
            foreach (var item in source)
            {
                var held = item;
                if (!held.HasValue) continue;
                double value = held.GetValueOrDefault();
                if (!found || value > extreme || double.IsNaN(extreme)) extreme = value;
                found = true;
            }
            return found ? extreme : (double?)null;
        }

        public static double? Max<TSource>(IEnumerable<TSource> source, Func<TSource, double?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            double extreme = 0;
            foreach (var item in source)
            {
                var held = selector(item);
                if (!held.HasValue) continue;
                double value = held.GetValueOrDefault();
                if (!found || value > extreme || double.IsNaN(extreme)) extreme = value;
                found = true;
            }
            return found ? extreme : (double?)null;
        }

        public static decimal? Max(IEnumerable<decimal?> source)
        {
            Check(source, "source");
            bool found = false;
            decimal extreme = 0;
            foreach (var item in source)
            {
                var held = item;
                if (!held.HasValue) continue;
                decimal value = held.GetValueOrDefault();
                if (!found || value > extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (decimal?)null;
        }

        public static decimal? Max<TSource>(IEnumerable<TSource> source, Func<TSource, decimal?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            decimal extreme = 0;
            foreach (var item in source)
            {
                var held = selector(item);
                if (!held.HasValue) continue;
                decimal value = held.GetValueOrDefault();
                if (!found || value > extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (decimal?)null;
        }

        public static float Min(IEnumerable<float> source)
        {
            Check(source, "source");
            bool found = false;
            float extreme = 0;
            foreach (var item in source)
            {
                float value = item;
                if (float.IsNaN(value)) return value;
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            if (!found) throw NoElements();
            return extreme;
        }

        public static float Min<TSource>(IEnumerable<TSource> source, Func<TSource, float> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            float extreme = 0;
            foreach (var item in source)
            {
                float value = selector(item);
                if (float.IsNaN(value)) return value;
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            if (!found) throw NoElements();
            return extreme;
        }

        public static double Min(IEnumerable<double> source)
        {
            Check(source, "source");
            bool found = false;
            double extreme = 0;
            foreach (var item in source)
            {
                double value = item;
                if (double.IsNaN(value)) return value;
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            if (!found) throw NoElements();
            return extreme;
        }

        public static double Min<TSource>(IEnumerable<TSource> source, Func<TSource, double> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            double extreme = 0;
            foreach (var item in source)
            {
                double value = selector(item);
                if (double.IsNaN(value)) return value;
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            if (!found) throw NoElements();
            return extreme;
        }

        public static decimal Min(IEnumerable<decimal> source)
        {
            Check(source, "source");
            bool found = false;
            decimal extreme = 0;
            foreach (var item in source)
            {
                decimal value = item;
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            if (!found) throw NoElements();
            return extreme;
        }

        public static decimal Min<TSource>(IEnumerable<TSource> source, Func<TSource, decimal> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            decimal extreme = 0;
            foreach (var item in source)
            {
                decimal value = selector(item);
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            if (!found) throw NoElements();
            return extreme;
        }

        public static int? Min(IEnumerable<int?> source)
        {
            Check(source, "source");
            bool found = false;
            int extreme = 0;
            foreach (var item in source)
            {
                var held = item;
                if (!held.HasValue) continue;
                int value = held.GetValueOrDefault();
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (int?)null;
        }

        public static int? Min<TSource>(IEnumerable<TSource> source, Func<TSource, int?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            int extreme = 0;
            foreach (var item in source)
            {
                var held = selector(item);
                if (!held.HasValue) continue;
                int value = held.GetValueOrDefault();
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (int?)null;
        }

        public static long? Min(IEnumerable<long?> source)
        {
            Check(source, "source");
            bool found = false;
            long extreme = 0;
            foreach (var item in source)
            {
                var held = item;
                if (!held.HasValue) continue;
                long value = held.GetValueOrDefault();
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (long?)null;
        }

        public static long? Min<TSource>(IEnumerable<TSource> source, Func<TSource, long?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            long extreme = 0;
            foreach (var item in source)
            {
                var held = selector(item);
                if (!held.HasValue) continue;
                long value = held.GetValueOrDefault();
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (long?)null;
        }

        public static float? Min(IEnumerable<float?> source)
        {
            Check(source, "source");
            bool found = false;
            float extreme = 0;
            foreach (var item in source)
            {
                var held = item;
                if (!held.HasValue) continue;
                float value = held.GetValueOrDefault();
                if (float.IsNaN(value)) return value;
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (float?)null;
        }

        public static float? Min<TSource>(IEnumerable<TSource> source, Func<TSource, float?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            float extreme = 0;
            foreach (var item in source)
            {
                var held = selector(item);
                if (!held.HasValue) continue;
                float value = held.GetValueOrDefault();
                if (float.IsNaN(value)) return value;
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (float?)null;
        }

        public static double? Min(IEnumerable<double?> source)
        {
            Check(source, "source");
            bool found = false;
            double extreme = 0;
            foreach (var item in source)
            {
                var held = item;
                if (!held.HasValue) continue;
                double value = held.GetValueOrDefault();
                if (double.IsNaN(value)) return value;
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (double?)null;
        }

        public static double? Min<TSource>(IEnumerable<TSource> source, Func<TSource, double?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            double extreme = 0;
            foreach (var item in source)
            {
                var held = selector(item);
                if (!held.HasValue) continue;
                double value = held.GetValueOrDefault();
                if (double.IsNaN(value)) return value;
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (double?)null;
        }

        public static decimal? Min(IEnumerable<decimal?> source)
        {
            Check(source, "source");
            bool found = false;
            decimal extreme = 0;
            foreach (var item in source)
            {
                var held = item;
                if (!held.HasValue) continue;
                decimal value = held.GetValueOrDefault();
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (decimal?)null;
        }

        public static decimal? Min<TSource>(IEnumerable<TSource> source, Func<TSource, decimal?> selector)
        {
            Check(source, "source");
            Check(selector, "selector");
            bool found = false;
            decimal extreme = 0;
            foreach (var item in source)
            {
                var held = selector(item);
                if (!held.HasValue) continue;
                decimal value = held.GetValueOrDefault();
                if (!found || value < extreme) extreme = value;
                found = true;
            }
            return found ? extreme : (decimal?)null;
        }

        public static TSource? Max<TSource>(IEnumerable<TSource> source) => Extreme(source, static x => x, null, true);

        public static TSource? Max<TSource>(IEnumerable<TSource> source, IComparer<TSource>? comparer) => Extreme(source, static x => x, comparer, true);

        public static TSource? Min<TSource>(IEnumerable<TSource> source) => Extreme(source, static x => x, null, false);

        public static TSource? Min<TSource>(IEnumerable<TSource> source, IComparer<TSource>? comparer) => Extreme(source, static x => x, comparer, false);

    }
}

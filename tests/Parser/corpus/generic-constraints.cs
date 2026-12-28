using System;
using System.Collections.Generic;
using System.Numerics;

namespace Corpus.Generics;

public interface IShape<TSelf> where TSelf : IShape<TSelf>
{
    static abstract TSelf Unit { get; }
    double Area { get; }
}

public static class Algorithms
{
    public static T Sum<T>(IEnumerable<T> values) where T : INumber<T>
    {
        T total = T.Zero;
        foreach (var v in values) total += v;
        return total;
    }

    public static TOut Map<TIn, TOut>(TIn value, Func<TIn, TOut> f)
        where TIn : notnull
        where TOut : class, new() => f(value) ?? new TOut();

    public static void Unmanaged<T>(Span<T> span) where T : unmanaged { }

    public static Dictionary<TKey, List<TValue>> Group<TKey, TValue>(IEnumerable<(TKey Key, TValue Value)> pairs)
        where TKey : notnull
    {
        var groups = new Dictionary<TKey, List<TValue>>();
        foreach (var (key, value) in pairs)
            (groups.TryGetValue(key, out var list) ? list : groups[key] = new List<TValue>()).Add(value);
        return groups;
    }
}

public interface IProducer<out T> { T Produce(); }
public interface IConsumer<in T> { void Consume(T item); }

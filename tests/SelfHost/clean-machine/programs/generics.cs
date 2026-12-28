// Generics, interfaces, a dictionary, async and await on the thread pool, and ICU's collation from Windows' icu.dll.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
static class Program
{
    interface IShape { double Area { get; } }
    sealed class Square(double side) : IShape { public double Area => side * side; }
    sealed class Rectangle(double width, double height) : IShape { public double Area => width * height; }
    sealed class Bag<T> where T : IShape
    {
        readonly List<T> items = [];
        public void Add(T item) => items.Add(item);
        public double Total() => items.Sum(i => i.Area);
    }
    static async Task<int> CountAsync(IEnumerable<string> words)
    {
        await Task.Yield();
        return await Task.Run(() => words.Count(w => w.Length > 3));
    }
    static int Main()
    {
        var bag = new Bag<IShape>();
        bag.Add(new Square(3));
        bag.Add(new Rectangle(2, 5));
        var counts = new Dictionary<char, int>();
        foreach (var c in "native compiler") counts[c] = counts.GetValueOrDefault(c) + 1;
        var words = new[] { "zebra", "Apple", "apple", "Äpfel", "mango" };
        // The words' positions in their order by the invariant culture, so that the output is ASCII in any console's code page.
        var sorted = words.ToArray();
        Array.Sort(sorted, (a, b) => string.Compare(a, b, StringComparison.InvariantCulture));
        Console.WriteLine(bag.Total() + " " + counts['e'] + " " + string.Join(",", sorted.Select(w => Array.IndexOf(words, w))) + " " + CountAsync(words).Result);
        return 0;
    }
}

namespace Corpus.Ambiguous;

public class A { public static int operator -(A a) => 0; }

public static class Ambiguities
{
    static bool F(bool x) => x;
    static bool F(bool x, bool y) => x && y;
    static bool G<T, U>(int x) => x > 0;

    public static void Cases(int a, int b, A c, object o)
    {
        // A generic invocation, not two comparisons.
        var g = F(G<A, A>(7));
        // Two comparisons: (a < b, a > 7).
        var two = F(a < b, a > 7);
        // A cast followed by unary minus, and a parenthesized expression.
        var cast = (int)-b;
        var paren = (a) - b;
        // A conditional, not a nullable type.
        var conditional = o is A ? a : b;
        // A lambda and a parenthesized tuple.
        System.Func<int, int> lambda = (x) => x + 1;
        var tuple = (a, b);
        // A deconstruction, then a declaration with a nullable type.
        (int p, int q) = tuple;
        A? maybe = null;
        // Generic name in an `is` pattern versus comparisons.
        var check = o is System.Collections.Generic.List<int> list && list.Count > 0;
    }
}

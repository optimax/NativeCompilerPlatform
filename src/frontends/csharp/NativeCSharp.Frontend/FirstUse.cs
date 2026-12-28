// C#'s type initialization on first use (TO-DO "M5: The Parser Natively"): the static initialization of a type runs
// before its first static member is used or its first object made, not at start in source order, which is Delphi's
// unit initialization and the platform's default. A module tells the platform which initializers may run on first
// use (Module.FirstUseInitializers) and where each is needed (EnsureInitialized): just before a statement that uses
// a static field, a static method or accessor, or a constructor of the type, inside the branch or loop that holds the
// statement, once on each path, and not in the type's static functions and constructors, which run only after it is
// initialized. A generic type's are its instantiations', named by their type arguments. The build chooses (the driver's
// InitializeOnFirstUse); at start, the statements do nothing.
using System.Collections.Immutable;
using NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

static class FirstUse
{
    /// <summary>
    /// The types with initializers: their initializers and type parameters (none for a type that is not generic) by the
    /// types' HNIR names, the types of their static functions and constructors by the functions' names, and the types of
    /// their static fields by the globals' names.
    /// </summary>
    public sealed record Types(IReadOnlyDictionary<string, string> Initializers, IReadOnlyDictionary<string, ImmutableArray<string>> TypeParameters,
        IReadOnlyDictionary<string, string> StaticOwners, IReadOnlyDictionary<string, string> GlobalOwners);

    /// <summary>The function with an EnsureInitialized before each statement that first uses, on its path, a type with an initializer.</summary>
    public static Function Ensured(Function f, Types types)
    {
        if (f.IsAbstract || f.ImportLibrary is not null) return f;
        // A type's static functions and constructors run only after it is initialized: their callers ensure it (a
        // derived constructor by its call of the base's). Its instance methods may not: an object of a derived class,
        // made without the base's initialization, calls them (Roslyn's CSharpSyntaxNode reads its static cache so).
        var own = f.Kind is FunctionKind.Static or FunctionKind.Constructor ? f.Owner ?? types.StaticOwners.GetValueOrDefault(f.Name) : null;

        // The initializers a statement needs for itself: its expressions', but not its blocks', which get their own. A
        // use names its type's arguments first (a call's are its owner's, then its own).
        List<EnsureInitialized> Needed(Stmt s)
        {
            var needed = new List<EnsureInitialized>();
            void Use(string? type, ImmutableArray<HType> arguments)
            {
                if (type is null || !types.Initializers.TryGetValue(type, out var initializer) || initializer == f.Name) return;
                var parameters = types.TypeParameters.GetValueOrDefault(type, []);
                if (arguments.Length < parameters.Length) return;
                ImmutableArray<HType> ownArguments = [.. arguments.Take(parameters.Length)];
                // Its own type, as its own functions name it: initialized before they run.
                if (type == own && ownArguments.Select(a => (a as TypeParameterType)?.Name).SequenceEqual(parameters)) return;
                var ensure = new EnsureInitialized(initializer) { Span = s.Span, TypeArguments = ownArguments };
                if (!needed.Any(n => Key(n) == Key(ensure))) needed.Add(ensure);
            }
            Visit(s, node =>
            {
                switch (node)
                {
                    case GlobalRef g: Use(types.GlobalOwners.GetValueOrDefault(g.Name), g.TypeArguments); break;
                    case Call c: Use(types.StaticOwners.GetValueOrDefault(c.Function), c.TypeArguments); break;
                    case MakeDelegate d: Use(types.StaticOwners.GetValueOrDefault(d.Function), d.TypeArguments); break;
                    case New n: Use(n.Class, n.TypeArguments); break;
                }
            });
            return needed;
        }

        // A block's statements, each after the initializers it needs that no earlier statement on its path ensured.
        Block InBlock(Block b, HashSet<string> ensuredBefore)
        {
            var ensured = new HashSet<string>(ensuredBefore, StringComparer.Ordinal);
            var statements = new List<Stmt>();
            foreach (var s in b.Statements)
            {
                foreach (var ensure in Needed(s))
                    if (ensured.Add(Key(ensure))) statements.Add(ensure);
                statements.Add(s switch
                {
                    Block inner => InBlock(inner, ensured),
                    If i => i with { Then = InBlock(i.Then, ensured), Else = i.Else is null ? null : InBlock(i.Else, ensured) },
                    While w => w with { Body = InBlock(w.Body, ensured), Step = w.Step is null ? null : InBlock(w.Step, ensured) },
                    BreakableBlock bb => bb with { Body = InBlock(bb.Body, ensured) },
                    Try t => t with
                    {
                        Body = InBlock(t.Body, ensured),
                        Catches = [.. t.Catches.Select(c => c with { Body = InBlock(c.Body, ensured) })],
                        Finally = t.Finally is null ? null : InBlock(t.Finally, ensured),
                    },
                    _ => s,
                });
            }
            return b with { Statements = [.. statements] };
        }

        return f with { Body = InBlock(f.Body, new HashSet<string>(StringComparer.Ordinal)) };
    }

    /// <summary>An initializer's instantiation, as a set of those ensured compares them.</summary>
    static string Key(EnsureInitialized e) => e.TypeArguments.IsEmpty ? e.Initializer : e.Initializer + "[" + string.Join(", ", e.TypeArguments) + "]";

    /// <summary>
    /// Each expression, statement and other node of an HNIR tree, its types excepted, through HNIR's walk (Nodes.AddChildren,
    /// TO-DO "Self-Hosting: HNIR's Nodes Without Reflection"), depth first, each node before its children; below
    /// <paramref name="top"/>, not into blocks, but for those of a cleanup in a sequence expression (a try with only a finally,
    /// around an initializer: TO-DO "Native C#: An Initializer That Throws Frees What It Made"), which run with the
    /// expression. Its nodes wait on a stack of its own, not in an iterator per node, which natively the compiler never frees
    /// (TO-DO "Self-Hosting: The Compiler's Memory").
    /// </summary>
    static void Visit(object top, Action<object> visit)
    {
        var pending = new List<object> { top };
        var children = new List<object>();
        while (pending.Count > 0)
        {
            var node = pending[^1];
            pending.RemoveAt(pending.Count - 1);
            if (node is Block && node != top) continue;
            visit(node);
            children.Clear();
            // A try below the top is in an expression: a statement's own are reached through the blocks, which are left out.
            if (node is Try cleanup && node != top)
            {
                foreach (var statement in cleanup.Body.Statements) children.Add(statement);
                if (cleanup.Finally is { } final) foreach (var statement in final.Statements) children.Add(statement);
            }
            else Nodes.AddChildren(node, children);
            for (int i = children.Count - 1; i >= 0; i--) pending.Add(children[i]);
        }
    }
}

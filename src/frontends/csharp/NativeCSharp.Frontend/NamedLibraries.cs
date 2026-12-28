// C# libraries given a module's name (TO-DO "Native C#: Two C# Libraries of One Name, Told Apart by NAME= and extern alias";
// Documents/architecture/pascal-csharp-across-draft.md, section 6.3, its question 5's C# half; nlib-v1-draft.md, section 4, rule
// 4). A C# library named by -r NAME=file.nlib (or --reference) is seen under the root namespace NAME, as a Pascal unit of a named
// module is, and through extern alias NAME; with NAME::: its C# view's documents are placed under the namespace NAME (ViewText),
// and the names of its declarations are mapped back to its code's (Named: each C# display they are made of, without the root
// before its own types), so that a client calls the library's own functions. Where another C# library of the build or the
// program declares a type of one of its types' names (two vendors' libraries that declare Awesome.Text.Greeter), the named
// library's own names take its module's prefix in its code and in its declarations' names by the platform's rule for one of two
// libraries of one name (NlibOwnNames: VendorA::Awesome.Text.Greeter, wherever one of its types begins a name within a name;
// Renamed), as a Pascal unit of one name from two modules does (DeclaredViews.Codes), so that the join keeps each one's own
// classes, functions and globals.
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;

namespace NativeCSharp.Frontend;

public sealed partial class CSharpFrontend
{
    /// <summary>
    /// The trees of the views of the C# libraries a build names the modules of, each with its library (NamedView), while Compile
    /// runs such a build; null at other times (NamedLibraries.Of).
    /// </summary>
    [ThreadStatic] static Dictionary<SyntaxTree, NamedView>? t_namedTrees;

    /// <summary>
    /// A C# library a build names the module of, as its declarations' names need it: its root namespace; its own types as its code
    /// names them, without their type arguments (Paths: Awesome.Text.Greeter, Awesome.Text.Box), which a display has the root
    /// before where it names one of them (NamedLibraries.Stripped), known once the build has bound its view; and where its own
    /// names take its module's prefix (Library.Prefix), the platform's rule for them (Names).
    /// </summary>
    sealed class NamedView(string root)
    {
        public string Root { get; } = root;
        public HashSet<string> Paths { get; } = new(StringComparer.Ordinal);
        public NlibOwnNames? Names { get; set; }
    }

    /// <summary>
    /// A name made of a symbol's C# display (display) as the code of the C# library the symbol is declared in names it, where the
    /// build names that library's module (NamedLibraries.Named); the display itself for any other symbol. The native core's names
    /// of a library's enum's ToString take it.
    /// </summary>
    internal static string LibraryName(ISymbol symbol, string display) => NamedLibraries.Of(symbol) is { } named ? NamedLibraries.Named(display, named) : display;

    static class NamedLibraries
    {
        /// <summary>
        /// The named C# library whose view declares a symbol's definition (t_namedTrees), a member by its type, so that what the
        /// compiler declares of it (an auto-property's field, a record's members) is the library's too; null for any other symbol.
        /// </summary>
        public static NamedView? Of(ISymbol symbol)
        {
            if (t_namedTrees is not { } trees) return null;
            var definition = symbol.OriginalDefinition;
            if (definition is ITypeParameterSymbol or INamespaceSymbol) return null;
            if ((definition as INamedTypeSymbol ?? definition.ContainingType) is not { } type) return null;
            foreach (var location in type.OriginalDefinition.Locations)
                if (location.SourceTree is { } tree && trees.TryGetValue(tree, out var named)) return named;
            return null;
        }

        /// <summary>
        /// A name made of a named library's symbol's C# display, as the library's code names it: without the root before its own
        /// types (Stripped), and by the platform's rule under the prefix where it has one (NamedView.Names).
        /// </summary>
        public static string Named(string display, NamedView named) => named.Names?.Renamed(Stripped(display, named)) ?? Stripped(display, named);

        /// <summary>
        /// A C# display as a named library's own build made it: each `root.` that begins a name in it (at its start, or after a
        /// character no name has, such as `(`, `,`, `&lt;` or a space) and is followed by one of the library's own types (Paths)
        /// taken out, once, so that `VendorA.Awesome.Text.Greeter.Use(VendorA.Awesome.Text.Point)` is
        /// `Awesome.Text.Greeter.Use(Awesome.Text.Point)`; a type of another library of the module, or of .NET, keeps its root.
        /// </summary>
        public static string Stripped(string display, NamedView named)
        {
            var prefix = named.Root + ".";
            int at = display.IndexOf(prefix, StringComparison.Ordinal);
            if (at < 0) return display;
            var text = new StringBuilder(display.Length);
            int copied = 0;
            for (; at >= 0; at = display.IndexOf(prefix, at + 1, StringComparison.Ordinal))
            {
                if (at > 0 && InName(display[at - 1]) || !OwnAt(display, at + prefix.Length, named.Paths)) continue;
                text.Append(display, copied, at - copied);
                copied = at + prefix.Length;
            }
            text.Append(display, copied, display.Length - copied);
            return text.ToString();
        }

        /// <summary>Whether one of a library's own types (paths) is at a place of a display, ending a name there.</summary>
        static bool OwnAt(string display, int at, HashSet<string> paths)
        {
            foreach (var path in paths)
                if (string.CompareOrdinal(display, at, path, 0, path.Length) == 0
                    && (at + path.Length == display.Length || !(char.IsLetterOrDigit(display[at + path.Length]) || display[at + path.Length] == '_')))
                    return true;
            return false;
        }

        /// <summary>A name without the root at its start: a named library's own type's or namespace's, as its own build named it.</summary>
        static string Unrooted(string name, string root) => name.StartsWith(root + ".", StringComparison.Ordinal) ? name.Substring(root.Length + 1) : name;

        /// <summary>A type's name without its type arguments: its path (NamedView.Paths).</summary>
        public static string PathOf(string name) => name.IndexOf('<') is var open and >= 0 ? name.Substring(0, open) : name;

        /// <summary>Whether a character is part of a dotted name in a C# display: a letter, a digit, _, a dot, @, ` or $.</summary>
        static bool InName(char c) => char.IsLetterOrDigit(c) || c is '_' or '.' or '@' or '`' or '$';

        /// <summary>
        /// The types trees declare, each by its namespace, the types it is nested in and its name, with its number of type parameters
        /// where it has some (Awesome.Text.Box`1), as written: what tells whether two modules declare a type of one name.
        /// </summary>
        public static HashSet<string> TypeKeys(IEnumerable<SyntaxTree> trees)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var tree in trees)
                foreach (var node in tree.GetRoot().DescendantNodes(n => n is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax or TypeDeclarationSyntax))
                    if (node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax) keys.Add(Key(node));
            return keys;

            static string Key(SyntaxNode type)
            {
                var parts = new List<string>();
                for (var n = type; n is not null; n = n.Parent)
                    switch (n)
                    {
                        case TypeDeclarationSyntax t:
                            parts.Insert(0, t.Identifier.ValueText + (t.TypeParameterList is { Parameters.Count: > 0 } p ? "`" + p.Parameters.Count : ""));
                            break;
                        case BaseTypeDeclarationSyntax t:
                            parts.Insert(0, t.Identifier.ValueText);
                            break;
                        case DelegateDeclarationSyntax d:
                            parts.Insert(0, d.Identifier.ValueText + (d.TypeParameterList is { Parameters.Count: > 0 } q ? "`" + q.Parameters.Count : ""));
                            break;
                        case BaseNamespaceDeclarationSyntax ns:
                            parts.Insert(0, DottedName(ns.Name));
                            break;
                    }
                return string.Join(".", parts);
            }

            // A namespace declaration's name as its parts and dots (A.B.C), by the syntax's own members: the Roslyn ncs's native build
            // extracts has no DescendantTokens on a name.
            static string DottedName(NameSyntax name) => name switch
            {
                QualifiedNameSyntax q => DottedName(q.Left) + "." + q.Right.Identifier.ValueText,
                SimpleNameSyntax s => s.Identifier.ValueText,
                _ => name.ToString(),
            };
        }

        /// <summary>The first names of what a library's view declares at its top: each namespace's first part, and each type in the global namespace.</summary>
        public static HashSet<string> TopNames(IEnumerable<SyntaxTree> trees)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var tree in trees)
                foreach (var member in ((CompilationUnitSyntax)tree.GetRoot()).Members)
                    switch (member)
                    {
                        case BaseNamespaceDeclarationSyntax ns:
                            names.Add(FirstName(ns.Name));
                            break;
                        case BaseTypeDeclarationSyntax type:
                            names.Add(type.Identifier.ValueText);
                            break;
                        case DelegateDeclarationSyntax d:
                            names.Add(d.Identifier.ValueText);
                            break;
                    }
            return names;

            static string FirstName(NameSyntax name) => name switch
            {
                QualifiedNameSyntax q => FirstName(q.Left),
                AliasQualifiedNameSyntax a => a.Name.Identifier.ValueText,
                SimpleNameSyntax s => s.Identifier.ValueText,
                _ => name.ToString(),
            };
        }

        /// <summary>
        /// A C# library's view document as a build binds it: each extern alias of a module the build names (aliases) taken as that
        /// module's root namespace, as in the program's documents (DeclaredViews.Aliased); and where the build names the library's own
        /// module (root), the document under the namespace root: its using directives but the global ones moved into that namespace,
        /// so that they find the library's namespaces there first, as its own build did; a file-scoped namespace made a block in it;
        /// `global::` before one of the library's top names (topNames) written `global::root.`; its extern aliases and global using
        /// directives, and its assembly's attributes, before it. The document as it is where nothing changes.
        /// </summary>
        public static string ViewText(SyntaxTree tree, string text, string root, IReadOnlySet<string> topNames, HashSet<string> aliases, CSharpParseOptions options)
        {
            var (aliased, _) = DeclaredViews.Aliased(tree, text, aliases);
            if (root.Length == 0) return aliased;
            if (!ReferenceEquals(aliased, text)) tree = CSharpSyntaxTree.ParseText(aliased, options, tree.FilePath);
            text = aliased;
            // global:: before a name the library declares at its top: that name under the root.
            var globals = tree.GetRoot().DescendantNodes().OfType<AliasQualifiedNameSyntax>()
                .Where(q => q.Alias.Identifier.ValueText == "global" && topNames.Contains(q.Name.Identifier.ValueText)).Select(q => q.Name.SpanStart).OrderDescending().ToList();
            if (globals.Count > 0)
            {
                var written = new StringBuilder(text);
                foreach (var at in globals) written.Insert(at, root + ".");
                text = written.ToString();
                tree = CSharpSyntaxTree.ParseText(text, options, tree.FilePath);
            }
            var unit = (CompilationUnitSyntax)tree.GetRoot();
            if (unit.Members.Count == 0) return text;
            var membersStart = unit.Members[0].FullSpan.Start;
            var body = text.Substring(membersStart);
            // A file-scoped namespace cannot be within another: the same namespace as a block, to the document's end.
            if (unit.Members[0] is FileScopedNamespaceDeclarationSyntax fileScoped)
            {
                int semicolon = fileScoped.SemicolonToken.SpanStart - membersStart;
                body = body.Substring(0, semicolon) + "{" + body.Substring(semicolon + 1) + "\n}";
            }
            // The using directives but the global ones, which come after those, move into the root namespace.
            var moved = unit.Usings.Where(u => !u.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword)).ToList();
            var head = text.Substring(0, membersStart);
            var usings = "";
            if (moved.Count > 0)
            {
                int from = moved[0].SpanStart, to = moved[^1].FullSpan.End;
                usings = text.Substring(from, to - from);
                head = text.Substring(0, from) + text.Substring(to, membersStart - to);
            }
            return head + "namespace " + root + "\n{\n" + usings + "\n" + body + "\n}\n";
        }

        /// <summary>
        /// What a named library's view declares, bound: each type as the library's code names it (its C# display without the root)
        /// with its runtime name likewise; and for NC0006 (DeclaredViews.Unrooted), its namespaces and their parents, each with the
        /// names it declares directly (its types' and its namespaces' next parts), and its types in no namespace of its own.
        /// </summary>
        public static (List<(string Name, string RuntimeName)> Types, Dictionary<string, HashSet<string>> Namespaces, HashSet<string> Globals) Declared(Compilation compilation,
            IEnumerable<SyntaxTree> trees, string root)
        {
            var types = new List<(string Name, string RuntimeName)>();
            var namespaces = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            var globals = new HashSet<string>(StringComparer.Ordinal);
            var seen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            foreach (var tree in trees)
            {
                var model = compilation.GetSemanticModel(tree);
                foreach (var node in tree.GetRoot().DescendantNodes(n => n is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax or TypeDeclarationSyntax))
                {
                    if (node is not (BaseTypeDeclarationSyntax or DelegateDeclarationSyntax) || model.GetDeclaredSymbol(node) is not INamedTypeSymbol type || !seen.Add(type)) continue;
                    types.Add((Unrooted(type.ToDisplayString(Names), root), Unrooted(Lowering.MadeRuntimeName(type), root)));
                    if (type.ContainingType is not null || type.ContainingNamespace is not { IsGlobalNamespace: false } ns) continue;
                    // Its namespace without the root, and each of its parents, each declaring its next part.
                    var name = ns.ToDisplayString();
                    if (name == root)
                    {
                        globals.Add(type.Name);
                        continue;
                    }
                    var parts = Unrooted(name, root).Split('.');
                    for (int i = 1; i <= parts.Length; i++)
                    {
                        var key = string.Join(".", parts.Take(i));
                        if (!namespaces.TryGetValue(key, out var declared)) namespaces[key] = declared = new HashSet<string>(StringComparer.Ordinal);
                        declared.Add(i < parts.Length ? parts[i] : type.Name);
                    }
                }
            }
            return (types, namespaces, globals);
        }

        /// <summary>
        /// A library whose own names take its module's prefix (Library.Prefix), its code and lowering renamed by the platform's rule
        /// (rule: NlibOwnNames, whose stems are its types as its code names them and their runtime names; HnirRenaming): each name
        /// its code defines that the rule changes (its types', their members', and every name derived from one of them: nested
        /// types, iterators, closures, enum helpers, `$default:` bodies, explicit implementations, generic instances over them),
        /// and its types' runtime names, which name its enums in the code and its types at run time, where they are defined and
        /// wherever they are used; the tables of its lowering likewise. A name its code shares with the core's (shared) keeps it,
        /// and so does a whole-program function (wholeProgram), which the join merges, and a name a string constant of its own code
        /// holds (HnirRenaming.Constants), but a runtime name of its types, which its code gives as a constant where it is the
        /// type's name (an enum's, to the core's EnumInfo); the whole program's functions compare its types' runtime names, and
        /// their constants are renamed with them.
        /// </summary>
        public static Library Renamed(Library library, NlibOwnNames rule, IReadOnlyCollection<(string Name, string RuntimeName)> types, IReadOnlySet<string>? shared,
            IReadOnlySet<string> wholeProgram)
        {
            var runtimeNames = new HashSet<string>(types.Select(t => t.RuntimeName), StringComparer.Ordinal);
            var code = library.Code;
            var map = rule.Map(code, NlibOwnNames.Defined(code).Concat(types.Select(t => t.Name)).Concat(runtimeNames), shared, wholeProgram, runtimeNames);
            string Renaming(string name) => map.TryGetValue(name, out var renamed) ? renamed : name;
            var lowered = new LoweredTrees { MakesThreads = library.Lowered.MakesThreads };
            foreach (var (name, initializer) in library.Lowered.GenericInitializers) lowered.GenericInitializers[Renaming(name)] = Renaming(initializer);
            foreach (var (global, owner) in library.Lowered.GlobalOwners) lowered.GlobalOwners[Renaming(global)] = Renaming(owner);
            foreach (var (name, initializer) in library.Lowered.TypeInitializers) lowered.TypeInitializers[Renaming(name)] = Renaming(initializer);
            foreach (var type in library.Lowered.InitializedTypes) lowered.InitializedTypes.Add(new InitializedType(Renaming(type.Name), [.. type.StaticMembers.Select(Renaming)], type.TypeParameters));
            lowered.Diagnostics.AddRange(library.Lowered.Diagnostics);
            return library with { Code = HnirRenaming.Rename(code, map), Lowered = lowered, LoweredInterfaces = [.. library.LoweredInterfaces.Select(Renaming)] };
        }
    }
}

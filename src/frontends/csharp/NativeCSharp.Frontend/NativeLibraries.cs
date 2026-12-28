// Native libraries in Native C# (Documents/architecture/nlib-v1-draft.md, sections 4 and 5; TO-DO "Modules: C# Declarations
// From a .nlib"): a library's sources written as a .nlib, and the .nlibs a build binds against and joins. A C# library's
// .nlib holds:
// - the code (platform): the library's own lowering made complete code, with the core's definitions of what it uses, which
//   the platform joins as any library's (CSharpFrontend.Completed; the driver draft's slice 7,
//   Documents/architecture/native-compiler-platform-driver-draft.md, section 4);
// - the declarations (platform): its public surface in the platform's terms (NlibDeclarations), for every language;
// - the symbols (platform): the names its code defines, those of its public surface exported;
// - the C# view (view, native-csharp): its sources with every body replaced by `throw null`, comments and inactive code
//   removed and every declaration kept, which a client binds as --declare binds another module's sources (TO-DO's
//   question, the user's answer (a)), so that every C# declaration crosses as C# wrote it;
// - the C# lowering (lowering, native-csharp): what a C# program that joins the code needs of its lowering besides HNIR.
// A library names the native core it was built against and the libraries its own code binds to (Used), each by its
// declarations' hash, and the references it was built against by name; a build refuses one whose dependencies' declarations
// or references are not the build's (NC0003), naming both modules and both hashes (the draft's section 8). A change in a
// dependency's code alone leaves the library valid (rule 1), and a library that another uses privately is not a dependency
// of that one's clients (rule 2).
// A client's use of what a library does not make public, or a partial part added to a library's type, is NC0005: the
// view is bound in the client's compilation, where C#'s internal would be visible.
using System.Collections.Immutable;
using System.Security.Cryptography;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;

namespace NativeCSharp.Frontend;

public sealed partial class CSharpFrontend : ILibraryWording
{
    /// <summary>
    /// C#'s words for a library the platform refuses (the driver draft's slice 4, Documents/architecture/
    /// native-compiler-platform-driver-draft.md, section 4): NC0003, with the
    /// texts the C# frontend gave when it read its libraries itself: a file not found or not read "cannot be read", with why; the
    /// container's refusal in the reader's words, which name the file; a library of a name given before it by that one's path, and
    /// for a library of another language, which a build takes from two modules (a unit of one name from two modules: the "Across"
    /// draft's section 6.3), and for a C# library too (TO-DO "Native C#: Two C# Libraries of One Name, Told Apart by NAME= and
    /// extern alias"; NamedLibraries), how to name the module each is from.
    /// </summary>
    public FrontendDiagnostic Refused(LibraryRefusal refusal) => new("NC0003", Severity.Error, refusal.Problem switch
    {
        LibraryProblem.NotFound or LibraryProblem.Unreadable => $"the library '{refusal.Path}' cannot be read: {refusal.Message}",
        LibraryProblem.Twin when refusal.Twin is { } twin && refusal.Library is { } library => $"the library '{refusal.Path}' has the name of '{twin.Path}', '{library.Manifest.Name}'"
            + $", from one module, {library.ModuleName}: to use both, name the module each is from (-r NAME=file.nlib)",
        LibraryProblem.Capabilities => $"the library '{refusal.Path}' needs the platform capabilities {string.Join(", ", refusal.Lacking)}, which this platform lacks",
        _ => refusal.Message,
    }, null);

    /// <summary>
    /// C#'s words for a conflict the platform's join meets (Documents/architecture/native-compiler-platform-driver-draft.md, its
    /// slices 5 and 7 in section 4), NC0003 as its libraries' other refusals: a library's or the core's code, by its file,
    /// that defines a name otherwise than the program or the code joined before it.
    /// </summary>
    public FrontendDiagnostic Conflicting(NlibJoinConflict conflict) =>
        new("NC0003", Severity.Error, $"the library '{conflict.Part}' defines {conflict.Name} otherwise than the program or a library joined before it", null);

    /// <summary>Whether a declaration is visible outside its module (NativeLibraries.Visible), for the lowering's declarations.</summary>
    internal static bool NativeLibrariesVisible(ISymbol symbol) => NativeLibraries.Visible(symbol);

    /// <summary>The language ID of a C# library's .nlib (NativeLibraries.Language), for the lowering's declarations.</summary>
    internal const string NativeLibrariesLanguage = NativeLibraries.Language;

    /// <summary>
    /// A library read for a build: its file, its manifest, its C# view's documents, its complete code, which the platform joins
    /// (the driver draft's slice 7, Documents/architecture/native-compiler-platform-driver-draft.md, section 4), what of its
    /// lowering a program's first use and entry need (its types' initializers, whether it makes threads, its warnings), and the
    /// interfaces its own lowering defines, which a program counts again (Part).
    /// </summary>
    sealed record Library(string Path, NlibManifest Manifest, ImmutableArray<SourceDocument> View, Module Code, LoweredTrees Lowered, ImmutableArray<string> LoweredInterfaces)
    {
        /// <summary>The root namespace its view is under, the module the build names it from (-r NAME=file.nlib); "" for none (NamedLibraries).</summary>
        public string Root { get; init; } = "";

        /// <summary>The prefix its own names take in its code and in its declarations' names, where another module of the build declares types of its types' names; "" for none (NamedLibraries.Renamed).</summary>
        public string Prefix { get; init; } = "";

        /// <summary>The library's neutral declarations section, for generated views of other languages' libraries that name its types.</summary>
        public byte[]? DeclarationBytes { get; init; }
    }

    static class NativeLibraries
    {
        public const string Language = "native-csharp";
        /// <summary>The C# frontend's own section: what joining the code needs besides HNIR.</summary>
        public const string LoweringSection = "lowering";
        /// <summary>The name of the native core among a library's dependencies.</summary>
        public const string Core = "NativeCore";
        /// <summary>A client's use of what a library keeps to itself.</summary>
        public const string Hidden = "NC0005";

        /// <summary>
        /// The library's .nlib written: its documents' trees and models, its lowering and its complete code, the libraries its code
        /// binds to (Used), C#'s or another language's, each by its name (DeclaredViews.DependencyName) and declarations' hash, and
        /// the declarations' hash of the native core's .nlib it was built against (NativeCoreLibrary), whose code its code names.
        /// Its manifest, or null where the file cannot be written.
        /// </summary>
        public static NlibManifest? Write(string path, FrontendOptions options, IEnumerable<string> references, FrontendDescriptor descriptor,
            ImmutableArray<SemanticModel> models, LoweredTrees lowered, Completion completed, IReadOnlyList<NlibDependency> used, string coreDeclarations)
        {
            var written = Make(System.IO.Path.GetFileNameWithoutExtension(path), options.NlibVersion ?? "0.0", options.Defines, references, descriptor, models, lowered, completed,
                [new NlibDependency(Core, coreDeclarations), .. used], options.LibraryImage ?? "",
                target: options.Target.IsUniversal ? "" : options.Target.Platform, pointerSize: options.Target.PointerSize);
            try
            {
                File.WriteAllBytes(path, written.Bytes);
                return written.Manifest;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        /// <summary>
        /// A module's .nlib, a library's or the native core's (NativeCoreLibrary, `core`): its complete code (Completed), the C# view
        /// and lowering, the declarations of its trees' models, the core's with the .NET types its code implements, the symbols its
        /// code defines, and a manifest with these dependencies.
        /// </summary>
        public static NlibWritten Make(string name, string version, ImmutableArray<string> defines, IEnumerable<string> references, FrontendDescriptor descriptor,
            ImmutableArray<SemanticModel> models, LoweredTrees lowered, Completion completed, ImmutableArray<NlibDependency> dependencies, string image = "", bool core = false,
            string target = "", int pointerSize = 0)
        {
            var types = Declarations(models, core ? completed.Code : null);
            var exported = new HashSet<string>(StringComparer.Ordinal);
            foreach (var type in types)
            {
                exported.Add(type.HnirName);
                foreach (var member in type.Members)
                {
                    exported.Add(member.HnirName);
                    exported.UnionWith(member.Accessors.Where(a => a.Length > 0));
                    // A constructor's maker, the core's String's New (ImplementedDeclarations).
                    if (member.Maker.Length > 0) exported.Add(member.Maker);
                }
            }
            // Its code with the source files its spans name (Documents/architecture/native-debug-info-v1-draft.md, section 4.3), so that
            // it keeps its lines wherever it is joined: a document of its trees from the tree's text, any other from its file.
            var texts = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var model in models) texts.TryAdd(model.SyntaxTree.FilePath, model.SyntaxTree.GetText().ToString());
            var code = SourceFiles.Complete(completed.Code with { Name = name }, document => SourceFiles.Read(document, texts.TryGetValue(document, out var text) ? text : null));
            var symbols = ImmutableArray.CreateBuilder<NlibSymbol>();
            symbols.AddRange(code.Classes.Select(c => new NlibSymbol(c.Name, NlibSymbolKind.Class, exported.Contains(c.Name))));
            symbols.AddRange(code.Structs.Select(s => new NlibSymbol(s.Name, NlibSymbolKind.Struct, exported.Contains(s.Name))));
            symbols.AddRange(code.Interfaces.Select(i => new NlibSymbol(i.Name, NlibSymbolKind.Interface, exported.Contains(i.Name))));
            symbols.AddRange(code.Functions.Select(f => new NlibSymbol(f.Name, NlibSymbolKind.Function, exported.Contains(f.Name))));
            symbols.AddRange(code.Globals.Select(g => new NlibSymbol(g.Name, NlibSymbolKind.Global, exported.Contains(g.Name))));
            var manifest = new NlibManifest
            {
                Name = name,
                Version = version,
                LanguageId = Language,
                Dialect = descriptor.Dialect,
                LanguageVersion = "14",
                ContractVersion = descriptor.Contract.ToString(),
                Capabilities = [.. descriptor.Requires],
                Target = target,
                PointerSize = pointerSize,
                Defines = defines,
                References = [.. references.Select(r => System.IO.Path.GetFileName(r))],
                Dependencies = dependencies,
                // A library built as a DLL: its clients import its code, and depend on its public surface's layout.
                Image = image,
                LayoutHash = image.Length > 0 ? NlibLayout.Hash(code, exported, pointerSize == 0 ? 8 : pointerSize) : "",
            };
            NlibSection[] sections =
            [
                new(Nlib.Declarations, Nlib.Platform, NlibDeclarations.Write(types)),
                new(Nlib.View, Language, WriteView([.. models.Select(m => (m.SyntaxTree.FilePath, View(m)))])),
                new(Nlib.Symbols, Nlib.Platform, NlibDeclarations.WriteSymbols(symbols.ToImmutable())),
                new(LoweringSection, Language, WriteLowering(lowered, completed.LoweredInterfaces)),
                new(Nlib.Code, Nlib.Platform, HnirBinary.Write(code)),
            ];
            return Nlib.Write(manifest, sections);
        }

        /// <summary>
        /// A library for a build that binds against it, as the platform read it (LibrarySet; the driver draft's slice 4,
        /// section 4), after the libraries before it, by their files, modules ("" for none) and manifests, of C# or another
        /// language, which it may depend on; null, with NC0003, where it is not C#'s, was
        /// built against other references than the build's, or against declarations of the native core or of a library that are
        /// not the build's (the draft's section 8): a library records each by its declarations' hash, so a change in their code
        /// alone leaves it valid; or where a section it needs cannot be read. What the platform refuses, a file not found or not
        /// read, the container's refusals and a twin, C# words (Refused). The correctly rounded math library (CoreMath.nlib), which
        /// names no core and was built against the runtime pack alone, is the build's where it is the one of the declarations' hash
        /// the build's core records (mathDeclarations; Documents/architecture/core-math-library-v1-draft.md, section 7).
        /// </summary>
        public static Library? Read(NlibLibrary read, string coreDeclarations, string mathDeclarations, IEnumerable<string> references,
            IReadOnlyList<(string Path, string Module, NlibManifest Manifest)> before, ImmutableArray<FrontendDiagnostic>.Builder diagnostics)
        {
            var path = read.Path;
            Library? Refused(string message)
            {
                diagnostics.Add(new FrontendDiagnostic("NC0003", Severity.Error, $"the library '{path}' {message}", null));
                return null;
            }
            try
            {
                var manifest = read.Manifest;
                if (manifest.LanguageId != Language) return Refused($"is a library of {manifest.LanguageId}, which Native C# does not bind yet");
                var math = manifest.Name == CoreMathLibrary.Name && !manifest.Dependencies.Any(d => d.Name == Core);
                if (math && manifest.DeclarationsHash != mathDeclarations)
                    return Refused($"('{manifest.Name}') has the declarations {manifest.DeclarationsHash}, and this build's '{Core}' was built against the correctly rounded math library of "
                        + $"{(mathDeclarations.Length > 0 ? mathDeclarations : "none")}: name the {CoreMathLibrary.FileName} written beside the core (ncs --emit-core)");
                var names = references.Select(r => System.IO.Path.GetFileName(r)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
                if (!math && !manifest.References.Order(StringComparer.Ordinal).SequenceEqual(names))
                    return Refused($"('{manifest.Name}') was built against the references {string.Join(", ", manifest.References)}, not this build's, {string.Join(", ", names)}");
                if (!math && !manifest.Dependencies.Any(d => d.Name == Core)) return Refused("does not name the native core it was built against");
                foreach (var dependency in math ? [] : manifest.Dependencies)
                {
                    if (dependency.Name == Core)
                    {
                        if (dependency.Hash != coreDeclarations)
                            return Refused($"('{manifest.Name}') was built against the declarations {dependency.Hash} of '{Core}', and this build's '{Core}' has {coreDeclarations}: build '{manifest.Name}' again");
                        continue;
                    }
                    // A dependency recorded under a module (Prefix::Name, a prefixed C# library or DeclaredViews.DependencyName) is
                    // met only by a library the build names under that module before it (-r Prefix=file.nlib), since this library's
                    // code names that dependency's own names under that prefix and the build renames a library's code under its
                    // module's prefix only when it is named from that module (TO-DO "Native C#: A Dependency on a Named Module's
                    // Library Met Only by a Library of That Module").
                    var separator = dependency.Name.IndexOf("::", StringComparison.Ordinal);
                    var module = separator < 0 ? null : dependency.Name.Substring(0, separator);
                    var unitName = separator < 0 ? dependency.Name : dependency.Name.Substring(separator + 2);
                    var found = before.FirstOrDefault(l => l.Manifest.Name == unitName && (module is null || l.Module == module) && l.Manifest.DeclarationsHash == dependency.Hash);
                    if (found.Manifest is null) found = before.FirstOrDefault(l => l.Manifest.Name == unitName && (module is null || l.Module == module));
                    if (found.Manifest is null)
                        return Refused(module is null
                            ? $"needs the library '{dependency.Name}', which the build does not name before it"
                            : $"needs the library '{dependency.Name}', which the build does not name under the module {module} before it (-r {module}=file.nlib)");
                    if (found.Manifest.DeclarationsHash != dependency.Hash)
                        return Refused($"('{manifest.Name}') was built against the declarations {dependency.Hash} of '{dependency.Name}', and the build's '{dependency.Name}' ('{found.Path}') has {found.Manifest.DeclarationsHash}: build '{manifest.Name}' again against it");
                }
                if (read.Section(Nlib.View, Language) is not { } view || read.Section(LoweringSection, Language) is not { } lowering || read.Section(Nlib.Code) is not { } code)
                    return Refused("has no C# view, C# lowering or code");
                if (Lowered(lowering) is not var (lowered, loweredInterfaces))
                    return Refused($"('{manifest.Name}') was built by an earlier Native C# compiler, whose code the platform cannot join as it is: build '{manifest.Name}' again");
                return new Library(path, manifest, ReadView(view), HnirBinary.ReadModule(code), lowered, loweredInterfaces)
                {
                    Root = read.Module ?? "",
                    DeclarationBytes = read.Section(Nlib.Declarations),
                };
            }
            catch (NlibException e)
            {
                diagnostics.Add(new FrontendDiagnostic("NC0003", Severity.Error, e.Message, null));
                return null;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or InvalidCastException or IndexOutOfRangeException
                or ArgumentOutOfRangeException)
            {
                return Refused("cannot be read: " + e.Message);
            }
        }

        static byte[] WriteView(ImmutableArray<(string Path, string Text)> documents)
        {
            var w = new HnirBinary.Writer();
            w.Int(documents.Length);
            foreach (var (path, text) in documents)
            {
                w.String(path);
                w.String(text);
            }
            return w.ToArray();
        }

        public static ImmutableArray<SourceDocument> ReadView(byte[] bytes)
        {
            var r = new HnirBinary.Reader(bytes);
            var documents = ImmutableArray.CreateBuilder<SourceDocument>();
            for (int i = r.Int(); i > 0; i--)
            {
                var path = r.String();
                documents.Add(new SourceDocument(path, r.String()));
            }
            if (!r.AtEnd) throw new InvalidDataException("the C# view has bytes after its end");
            return documents.ToImmutable();
        }

        /// <summary>
        /// The C# lowering section's form: since the driver draft's slice 7 (Documents/architecture/native-compiler-platform-driver-draft.md,
        /// section 4), a .nlib's code is complete platform code, and the section has only what a program that joins it needs of
        /// C#'s besides; a .nlib of the earlier form, whose code the old join completed with the program's, is built again.
        /// </summary>
        const string LoweringForm = "native-csharp lowering, complete code 1";

        /// <summary>
        /// What a program that joins the code needs of its C# lowering besides HNIR: its types' initializers, for the program's
        /// first use; the interfaces its own lowering defines, which the program counts again (Part); whether it makes threads,
        /// for the program's entry; and the lowering's warnings, which a build that joins it reports as a build of all the
        /// sources would.
        /// </summary>
        static byte[] WriteLowering(LoweredTrees lowered, ImmutableArray<string> loweredInterfaces)
        {
            var w = new HnirBinary.Writer();
            w.String(LoweringForm);
            foreach (var map in new[] { lowered.GenericInitializers, lowered.GlobalOwners, lowered.TypeInitializers })
            {
                w.Int(map.Count);
                foreach (var (name, value) in map)
                {
                    w.String(name);
                    w.String(value);
                }
            }
            w.Int(lowered.InitializedTypes.Count);
            foreach (var type in lowered.InitializedTypes)
            {
                w.String(type.Name);
                w.Array(type.StaticMembers, w.String);
                w.Array(type.TypeParameters, w.String);
            }
            w.Array(loweredInterfaces, w.String);
            w.Bool(lowered.MakesThreads);
            PrecompiledCore.Diagnostics(w, lowered.Diagnostics.ToImmutable());
            return w.ToArray();
        }

        /// <summary>
        /// A .nlib's C# lowering (WriteLowering): its maps, initialized types, threads and warnings, and the interfaces its own
        /// lowering defines; null where it is of the earlier form (LoweringForm) or cannot be read as this one.
        /// </summary>
        public static (LoweredTrees Lowered, ImmutableArray<string> LoweredInterfaces)? Lowered(byte[] lowering)
        {
            try
            {
                var r = new HnirBinary.Reader(lowering);
                if (r.String() != LoweringForm) return null;
                var lowered = new LoweredTrees();
                foreach (var map in new[] { lowered.GenericInitializers, lowered.GlobalOwners, lowered.TypeInitializers })
                    for (int i = r.Int(); i > 0; i--) map[r.String()] = r.String();
                for (int i = r.Int(); i > 0; i--)
                {
                    var name = r.String();
                    var members = r.Array(r.String);
                    lowered.InitializedTypes.Add(new InitializedType(name, members, r.Array(r.String)));
                }
                var loweredInterfaces = r.Array(r.String);
                lowered.MakesThreads = r.Bool();
                lowered.Diagnostics.AddRange(PrecompiledCore.Diagnostics(r));
                return r.AtEnd ? (lowered, loweredInterfaces) : null;
            }
            catch (Exception e) when (e is InvalidDataException or IndexOutOfRangeException or ArgumentOutOfRangeException or InvalidOperationException
                or OverflowException or ArgumentException)
            {
                return null;
            }
        }

        /// <summary>
        /// A tree as the C# view has it: every body `throw null`, comments and inactive code removed, every declaration kept;
        /// the body of a method or getter that returns an enumerator something keeps `throw null!` (DeclarationsOnly).
        /// </summary>
        public static string View(SemanticModel model) => new DeclarationsOnly(model).Visit(model.SyntaxTree.GetRoot())!.ToFullString();

        /// <summary>
        /// The public surface of the library's trees: its types visible outside it, and their members visible outside it. For the
        /// native core (`coreCode`, its complete code), first the .NET types its code implements and its source does not declare
        /// (Lowering.ImplementedDeclarations), so that another language's view has System.Object as every class's root.
        /// </summary>
        static ImmutableArray<NlibType> Declarations(ImmutableArray<SemanticModel> models, Module? coreCode)
        {
            var types = ImmutableArray.CreateBuilder<NlibType>();
            if (coreCode is not null && !models.IsEmpty)
            {
                var implementing = new Lowering(models[0], ImmutableArray.CreateBuilder<FrontendDiagnostic>(), new HashSet<string>(StringComparer.Ordinal));
                types.AddRange(implementing.ImplementedDeclarations(models[0].SyntaxTree.GetRoot(), coreCode));
            }
            var seen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            foreach (var model in models)
            {
                var lowering = new Lowering(model, ImmutableArray.CreateBuilder<FrontendDiagnostic>(), new HashSet<string>(StringComparer.Ordinal));
                foreach (var node in model.SyntaxTree.GetRoot().DescendantNodes().Where(n => n is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax))
                    if (model.GetDeclaredSymbol(node) is INamedTypeSymbol type && Visible(type) && seen.Add(type) && lowering.Declaration(type, node) is { } declared)
                        types.Add(declared);
            }
            return types.ToImmutable();
        }

        /// <summary>
        /// The libraries whose declarations a library's own trees bind to (the draft's section 8): those that declare a symbol its
        /// sources name or use, or a type of one (its type arguments, element type, containing type, base class and interfaces,
        /// a member's type, parameters and result, the members a foreach, an await, a collection initializer or a deconstruction
        /// calls), and so those a library exposes in what the trees use of it. A library the build was given but whose
        /// declarations the trees reach only through another's private use is not among them, so that a change of its
        /// declarations, which makes that other library stale, does not reach this one (rule 2). Each by its manifest, a C#
        /// library's view or one generated of another language's declarations (DeclaredViews) telling which it is.
        /// </summary>
        public static HashSet<NlibManifest> Used(IEnumerable<SemanticModel> models, IReadOnlyDictionary<SyntaxTree, NlibManifest> views)
        {
            var used = new HashSet<NlibManifest>();
            var seen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            foreach (var model in models)
                foreach (var node in model.SyntaxTree.GetRoot().DescendantNodes())
                    switch (node)
                    {
                        case ExpressionSyntax expression:
                            var info = model.GetSymbolInfo(expression);
                            Add(info.Symbol);
                            foreach (var candidate in info.CandidateSymbols) Add(candidate);
                            var type = model.GetTypeInfo(expression);
                            Add(type.Type);
                            Add(type.ConvertedType);
                            Add(model.GetConversion(expression).MethodSymbol);
                            if (expression is AwaitExpressionSyntax awaited)
                            {
                                var awaiting = model.GetAwaitExpressionInfo(awaited);
                                Add(awaiting.GetAwaiterMethod);
                                Add(awaiting.IsCompletedProperty);
                                Add(awaiting.GetResultMethod);
                            }
                            if (expression.Parent is InitializerExpressionSyntax initializer && initializer.IsKind(SyntaxKind.CollectionInitializerExpression))
                                Add(model.GetCollectionInitializerSymbolInfo(expression).Symbol);
                            if (expression is AssignmentExpressionSyntax { Left: TupleExpressionSyntax or DeclarationExpressionSyntax } deconstructed)
                                Deconstruction(model.GetDeconstructionInfo(deconstructed));
                            break;
                        case CommonForEachStatementSyntax loop:
                            var each = model.GetForEachStatementInfo(loop);
                            Add(each.GetEnumeratorMethod);
                            Add(each.MoveNextMethod);
                            Add(each.CurrentProperty);
                            Add(each.DisposeMethod);
                            Add(each.ElementType);
                            if (loop is ForEachVariableStatementSyntax variables) Deconstruction(model.GetDeconstructionInfo(variables));
                            break;
                        case MemberDeclarationSyntax or LocalFunctionStatementSyntax:
                            Add(model.GetDeclaredSymbol(node));
                            break;
                    }
            return used;

            void Deconstruction(DeconstructionInfo info)
            {
                Add(info.Method);
                Add(info.Conversion?.MethodSymbol);
                foreach (var nested in info.Nested) Deconstruction(nested);
            }

            void Add(ISymbol? symbol)
            {
                // A namespace (the global namespace of `global::`, or a namespace two libraries share) declares no type or member
                // of its own; its DeclaringSyntaxReferences span every tree that declares it, which would falsely record unused libraries.
                if (symbol is null or INamespaceSymbol || !seen.Add(symbol)) return;
                foreach (var reference in symbol.OriginalDefinition.DeclaringSyntaxReferences)
                    if (views.TryGetValue(reference.SyntaxTree, out var library)) used.Add(library);
                switch (symbol)
                {
                    case IArrayTypeSymbol array:
                        Add(array.ElementType);
                        break;
                    case IPointerTypeSymbol pointer:
                        Add(pointer.PointedAtType);
                        break;
                    case IFunctionPointerTypeSymbol function:
                        Add(function.Signature);
                        break;
                    case INamedTypeSymbol named:
                        foreach (var argument in named.TypeArguments) Add(argument);
                        Add(named.ContainingType);
                        Add(named.BaseType);
                        foreach (var implemented in named.Interfaces) Add(implemented);
                        Add(named.DelegateInvokeMethod);
                        break;
                    case ITypeParameterSymbol parameter:
                        foreach (var constraint in parameter.ConstraintTypes) Add(constraint);
                        break;
                    case IMethodSymbol method:
                        Add(method.ContainingType);
                        Add(method.ReturnType);
                        foreach (var parameter in method.Parameters) Add(parameter.Type);
                        foreach (var argument in method.TypeArguments) Add(argument);
                        Add(method.OverriddenMethod);
                        break;
                    case IPropertySymbol property:
                        Add(property.ContainingType);
                        Add(property.Type);
                        foreach (var parameter in property.Parameters) Add(parameter.Type);
                        Add(property.OverriddenProperty);
                        break;
                    case IFieldSymbol field:
                        Add(field.ContainingType);
                        Add(field.Type);
                        break;
                    case IEventSymbol @event:
                        Add(@event.ContainingType);
                        Add(@event.Type);
                        break;
                    case ILocalSymbol local:
                        Add(local.Type);
                        break;
                    case IParameterSymbol parameter:
                        Add(parameter.Type);
                        break;
                }
            }
        }

        /// <summary>Whether a declaration is visible outside its module: public or protected, and so is each type it is in.</summary>
        public static bool Visible(ISymbol symbol)
        {
            for (var s = symbol; s is not null and not INamespaceSymbol; s = s.ContainingSymbol)
                if (s.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal)) return false;
            return true;
        }

        /// <summary>
        /// NC0005 where a client's tree uses what a library keeps to itself (internal, private protected or private, or protected
        /// outside a derived type), or adds a partial part to a library's type: in C# a library's internals are another
        /// assembly's, while the client binds the library's view in its own compilation.
        /// </summary>
        public static void CheckUses(SemanticModel model, HashSet<SyntaxTree> views, ImmutableArray<FrontendDiagnostic>.Builder diagnostics)
        {
            bool InView(ISymbol s) => s.OriginalDefinition.DeclaringSyntaxReferences.Any(r => views.Contains(r.SyntaxTree));
            var root = model.SyntaxTree.GetRoot();
            var reported = new HashSet<(ISymbol, int)>();
            foreach (var node in root.DescendantNodes())
            {
                if (node is BaseTypeDeclarationSyntax declaration)
                {
                    if (model.GetDeclaredSymbol(declaration) is { } declared && InView(declared))
                        diagnostics.Add(new FrontendDiagnostic(Hidden, Severity.Error,
                            $"the type '{declared.ToDisplayString()}' is a library's: a program cannot declare a part of it", Span(declaration.Identifier.GetLocation())));
                    continue;
                }
                // A qualified name's, a member access's or a call's symbol is its name's, checked there.
                if (node is MemberAccessExpressionSyntax or QualifiedNameSyntax or AliasQualifiedNameSyntax or MemberBindingExpressionSyntax or InvocationExpressionSyntax) continue;
                if (node is not (ExpressionSyntax or ConstructorInitializerSyntax or AttributeSyntax or PrimaryConstructorBaseTypeSyntax)) continue;
                Check(model.GetSymbolInfo(node).Symbol, node);
                if (node is ExpressionSyntax expression && model.GetConversion(expression).MethodSymbol is { } conversion) Check(conversion, node);
            }

            void Check(ISymbol? symbol, SyntaxNode node)
            {
                if (symbol is not (INamedTypeSymbol or IMethodSymbol or IFieldSymbol or IPropertySymbol or IEventSymbol) || !InView(symbol)) return;
                var from = model.GetEnclosingSymbol(node.SpanStart);
                var within = from as INamedTypeSymbol ?? from?.ContainingType;
                for (var s = symbol.OriginalDefinition; s is not null and not INamespaceSymbol; s = s.ContainingSymbol)
                {
                    var allowed = s.DeclaredAccessibility switch
                    {
                        Accessibility.Public => true,
                        Accessibility.Protected or Accessibility.ProtectedOrInternal => Derives(within, s.ContainingType),
                        _ => s is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor && constructor.IsImplicitlyDeclared && Visible(constructor.ContainingType),
                    };
                    if (allowed) continue;
                    if (reported.Add((symbol.OriginalDefinition, node.SpanStart)))
                        diagnostics.Add(new FrontendDiagnostic(Hidden, Severity.Error,
                            $"'{symbol.OriginalDefinition.ToDisplayString()}' is not visible outside the library that declares it", Span(node.GetLocation())));
                    return;
                }
            }

            static bool Derives(INamedTypeSymbol? type, INamedTypeSymbol? from)
            {
                if (from is null) return false;
                for (var t = type; t is not null; t = t.ContainingType)
                    for (var b = t; b is not null; b = b.BaseType)
                        if (SymbolEqualityComparer.Default.Equals(b.OriginalDefinition, from.OriginalDefinition)) return true;
                return false;
            }
        }
    }

    /// <summary>
    /// A tree's declarations without their bodies (NativeLibraries.View): each method's, constructor's, operator's and
    /// accessor's body `=> throw null`, but an accessor's that uses C# 14's field, whose backing field the view keeps
    /// (`=> field`, `=> field = value`); initializers kept, since a struct's field initializers give it a constructor and a
    /// constant's value is its client's; comments and inactive code removed, and directives but #nullable, since the
    /// client's defines are not the library's. The one thing a client's lowering learns from a body it cannot see, whether a
    /// method or getter returns an object something keeps (Lowering.ReturnsKept, which a GetEnumerator's return of it needs),
    /// the body says, as the library's own lowering finds it, wherever the result could be an enumerator: `throw null!` for
    /// one that does, `throw null` for one that does not; and a getter's of C# 14's field, `field` or `true ? field : field`.
    /// </summary>
    sealed class DeclarationsOnly(SemanticModel model) : CSharpSyntaxRewriter(visitIntoStructuredTrivia: false)
    {
        static ArrowExpressionClauseSyntax Arrow(string body) => SyntaxFactory.ArrowExpressionClause(
            SyntaxFactory.Token(SyntaxFactory.TriviaList(), SyntaxKind.EqualsGreaterThanToken, SyntaxFactory.TriviaList(SyntaxFactory.Space)),
            SyntaxFactory.ParseExpression(body));

        static SyntaxToken Semicolon(SyntaxTriviaList trailing) => SyntaxFactory.Token(SyntaxFactory.TriviaList(), SyntaxKind.SemicolonToken, trailing);

        static bool UsesField(SyntaxNode node) => node.DescendantNodes().Any(n => n.IsKind(SyntaxKind.FieldExpression));

        /// <summary>Whether a method's or getter's result could be an enumerator: object, an interface, a type parameter, or a type that implements IEnumerator.</summary>
        static bool MayEnumerate(ITypeSymbol type) =>
            type.SpecialType == SpecialType.System_Object || type.TypeKind is TypeKind.Interface or TypeKind.TypeParameter
            || type.AllInterfaces.Any(i => i.OriginalDefinition.SpecialType is SpecialType.System_Collections_IEnumerator or SpecialType.System_Collections_Generic_IEnumerator_T);

        /// <summary>Whether a method or getter returns an object something keeps, as its body says (Lowering.ReturnsKept); false where its result cannot be an enumerator.</summary>
        bool ReturnsKept(IMethodSymbol? method) => method is { ReturnsVoid: false } && MayEnumerate(method.ReturnType)
            && Lowering.ReturnsKept(model.Compilation, method, new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default));

        /// <summary>A body's replacement: `throw null`, or `throw null!` where the member returns something kept.</summary>
        string Thrown(IMethodSymbol? method) => ReturnsKept(method) ? "throw null!" : "throw null";

        T Stripped<T>(T node) where T : BaseMethodDeclarationSyntax =>
            node.Body is null && node.ExpressionBody is null ? node
                : (T)node.WithBody(null).WithExpressionBody(Arrow(Thrown(node is MethodDeclarationSyntax ? model.GetDeclaredSymbol(node) as IMethodSymbol : null)))
                    .WithSemicolonToken(Semicolon(node.GetTrailingTrivia()));

        public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node) => base.VisitMethodDeclaration(Stripped(node));
        public override SyntaxNode? VisitConstructorDeclaration(ConstructorDeclarationSyntax node) => base.VisitConstructorDeclaration(Stripped(node));
        public override SyntaxNode? VisitDestructorDeclaration(DestructorDeclarationSyntax node) => base.VisitDestructorDeclaration(Stripped(node));
        public override SyntaxNode? VisitOperatorDeclaration(OperatorDeclarationSyntax node) => base.VisitOperatorDeclaration(Stripped(node));
        public override SyntaxNode? VisitConversionOperatorDeclaration(ConversionOperatorDeclarationSyntax node) => base.VisitConversionOperatorDeclaration(Stripped(node));

        public override SyntaxNode? VisitAccessorDeclaration(AccessorDeclarationSyntax node)
        {
            if (node.Body is null && node.ExpressionBody is null) return base.VisitAccessorDeclaration(node);
            var getter = node.IsKind(SyntaxKind.GetAccessorDeclaration) ? model.GetDeclaredSymbol(node) as IMethodSymbol : null;
            var body = !UsesField(node) ? Thrown(getter) : getter is null ? "field = value" : Field(getter);
            return base.VisitAccessorDeclaration(node.WithBody(null).WithExpressionBody(Arrow(body)).WithSemicolonToken(Semicolon(node.GetTrailingTrivia())));
        }

        /// <summary>A getter's of C# 14's field: `field`, which something keeps, or `true ? field : field` where the getter's own body returns what nothing keeps.</summary>
        string Field(IMethodSymbol? getter) => getter is { ReturnsVoid: false } && MayEnumerate(getter.ReturnType) && !ReturnsKept(getter) ? "true ? field : field" : "field";

        public override SyntaxNode? VisitPropertyDeclaration(PropertyDeclarationSyntax node)
        {
            if (node.ExpressionBody is not { } body) return base.VisitPropertyDeclaration(node);
            var getter = (model.GetDeclaredSymbol(node) as IPropertySymbol)?.GetMethod;
            return base.VisitPropertyDeclaration(node.WithExpressionBody(Arrow(UsesField(body) ? Field(getter) : Thrown(getter))));
        }

        public override SyntaxNode? VisitIndexerDeclaration(IndexerDeclarationSyntax node) =>
            base.VisitIndexerDeclaration(node.ExpressionBody is null ? node : node.WithExpressionBody(Arrow(Thrown((model.GetDeclaredSymbol(node) as IPropertySymbol)?.GetMethod))));

        public override SyntaxTrivia VisitTrivia(SyntaxTrivia trivia) => trivia.Kind() switch
        {
            SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia => SyntaxFactory.Space,
            SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia => SyntaxFactory.LineFeed,
            SyntaxKind.DisabledTextTrivia or SyntaxKind.IfDirectiveTrivia or SyntaxKind.ElifDirectiveTrivia or SyntaxKind.ElseDirectiveTrivia
                or SyntaxKind.EndIfDirectiveTrivia or SyntaxKind.RegionDirectiveTrivia or SyntaxKind.EndRegionDirectiveTrivia or SyntaxKind.PragmaWarningDirectiveTrivia
                or SyntaxKind.PragmaChecksumDirectiveTrivia or SyntaxKind.DefineDirectiveTrivia or SyntaxKind.UndefDirectiveTrivia or SyntaxKind.LineDirectiveTrivia
                or SyntaxKind.LineSpanDirectiveTrivia or SyntaxKind.ErrorDirectiveTrivia or SyntaxKind.WarningDirectiveTrivia => default,
            _ => trivia,
        };
    }
}

sealed partial class Lowering
{
    /// <summary>
    /// A type's declaration in the platform's terms (NlibDeclarations), with its members visible outside the module; null
    /// for a type whose base or underlying type has no HNIR type. A member whose types have none is left out: no language
    /// could bind it (the draft's section 4). For a .NET type the core's code implements (ImplementedDeclarations),
    /// `implemented` gives each method's or accessor's HNIR name, the function the core's code defines for it, or null where
    /// it defines none, and a member without one is left out, as are its events and its fields but its constants and the static
    /// fields the core reads through a getter (NativeCore.StaticFieldImplementation), which are properties of that getter;
    /// String.Empty, which the lowering writes as "" at each use, is the constant it is; and a base of System.ValueType, which
    /// no code has a type of, is the ValueType those declarations declare (System.Enum's).
    /// </summary>
    internal NlibType? Declaration(INamedTypeSymbol type, SyntaxNode at, Func<IMethodSymbol, string?>? implemented = null)
    {
        var failures = diagnostics.Count;
        HType? Mapped(ITypeSymbol t)
        {
            var before = diagnostics.Count;
            var mapped = Type(t, at);
            if (diagnostics.Count != before) return null;
            // An enumeration keeps its identity in the declarations, its integer in the code, so that another language sees its type; so
            // does a view's distinct type, by its HNIR name (the across draft's section 6.14).
            return (t is INamedTypeSymbol { TypeKind: TypeKind.Enum } || Distinct(t) is not null) && mapped is PrimitiveType underlying ? new EnumType(ClassName(t), underlying) : mapped;
        }
        var kind = type.TypeKind switch
        {
            TypeKind.Struct => NlibTypeKind.Struct,
            TypeKind.Interface => NlibTypeKind.Interface,
            TypeKind.Enum => NlibTypeKind.Enum,
            TypeKind.Delegate => NlibTypeKind.Delegate,
            _ => NlibTypeKind.Class,
        };
        HType? baseType = null, underlying = null;
        if (kind == NlibTypeKind.Class && type.BaseType is { SpecialType: not SpecialType.System_Object } b
            && (baseType = implemented is not null && b.SpecialType == SpecialType.System_ValueType ? new ClassType(ClassName(b)) : Mapped(b)) is null) return null;
        if (type.EnumUnderlyingType is { } u && (underlying = Mapped(u)) is null) return null;
        var members = ImmutableArray.CreateBuilder<NlibMember>();
        foreach (var member in type.GetMembers())
        {
            if (!CSharpFrontend.NativeLibrariesVisible(member) || member.IsImplicitlyDeclared && member is not IMethodSymbol { MethodKind: MethodKind.Constructor }) continue;
            if (Member(member) is { } declared) members.Add(declared);
        }
        if (kind == NlibTypeKind.Delegate && type.DelegateInvokeMethod is { } invoke && Signature(invoke) is var (result, parameters) && result is not null && !parameters.IsDefault)
            members.Add(new NlibMember(NlibMemberKind.Method, "Invoke", "", NlibModifiers.None, result) { Parameters = parameters });
        diagnostics.Count = failures;
        var container = type.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() : "";
        var name = type.Name;
        for (var outer = type.ContainingType; outer is not null; outer = outer.ContainingType) name = outer.Name + "." + name;
        return new NlibType(kind, container, name, ClassName(type), Modifiers(type))
        {
            TypeParameters = [.. type.TypeParameters.Select(Parameter)],
            Base = baseType,
            Interfaces = [.. type.Interfaces.Where(i => CSharpFrontend.NativeLibrariesVisible(i)).Select(i => Mapped(i)).OfType<HType>()],
            Underlying = underlying,
            // A ref struct lives on the stack only, which no other language's type can promise (the draft's section 4).
            Only = type.IsRefLikeType ? new NlibLanguageOnly(CSharpFrontend.NativeLibrariesLanguage, "a ref struct") : null,
            Members = members.ToImmutable(),
            // An interface declared with [Guid] that is not COM's, by its GUID, as its code's InterfaceDef.Guid (Com.cs).
            Guid = kind == NlibTypeKind.Interface ? InterfaceGuidOf(type) : null,
        };

        NlibMember? Member(ISymbol member)
        {
            switch (member)
            {
                case IMethodSymbol { MethodKind: MethodKind.Ordinary or MethodKind.Constructor or MethodKind.Destructor or MethodKind.UserDefinedOperator or MethodKind.Conversion } m:
                    var function = implemented is null ? CSharpFrontend.NameOf(m) : implemented(m);
                    if (function is null || Signature(m) is not ({ } result, { IsDefault: false } parameters)) return null;
                    var memberKind = m.MethodKind switch
                    {
                        MethodKind.Constructor => NlibMemberKind.Constructor,
                        MethodKind.Destructor => NlibMemberKind.Destructor,
                        MethodKind.UserDefinedOperator => NlibMemberKind.Operator,
                        MethodKind.Conversion => NlibMemberKind.Conversion,
                        _ => NlibMemberKind.Method,
                    };
                    // A constructor the core implements by a static function that gives the new value (NativeCore.Implementation's New, String's),
                    // which no client calls on an object it made, is that function as its maker.
                    var maker = implemented is not null && memberKind == NlibMemberKind.Constructor && function != CSharpFrontend.NameOf(m) ? function : "";
                    return new NlibMember(memberKind, m.Name, maker.Length > 0 ? "" : function, Modifiers(m), result)
                        { TypeParameters = [.. m.TypeParameters.Select(Parameter)], Parameters = parameters, Maker = maker };
                case IFieldSymbol { AssociatedSymbol: null } f:
                    if (implemented is not null && !f.IsConst)
                    {
                        if (!f.IsStatic || Mapped(f.Type) is not { } staticType) return null;
                        if (f is { Name: "Empty", ContainingType.SpecialType: SpecialType.System_String })
                            return new NlibMember(NlibMemberKind.Constant, f.Name, GlobalName(f), Modifiers(f) & ~NlibModifiers.ReadOnly, staticType) { Value = "" };
                        return NativeCore.StaticFieldImplementation(f, model.Compilation) is { } read && implemented(read) is { } reader
                            ? new NlibMember(NlibMemberKind.Property, f.Name, "", Modifiers(f) & ~NlibModifiers.ReadOnly, staticType) { Accessors = [reader, ""] } : null;
                    }
                    if (Mapped(f.Type) is not { } fieldType) return null;
                    if (f.IsConst) return new NlibMember(NlibMemberKind.Constant, f.Name, f.IsStatic ? GlobalName(f) : f.Name, Modifiers(f), fieldType) { Value = f.ConstantValue };
                    return new NlibMember(NlibMemberKind.Field, f.Name, f.IsStatic ? GlobalName(f) : f.Name, Modifiers(f), fieldType);
                case IPropertySymbol p:
                    if (Mapped(p.Type) is not { } propertyType) return null;
                    var indices = ImmutableArray.CreateBuilder<NlibParameter>();
                    foreach (var parameter in p.Parameters)
                    {
                        if (Mapped(parameter.Type) is not { } indexType) return null;
                        indices.Add(Declared(parameter, indexType));
                    }
                    var getter = Accessor(p.GetMethod);
                    var setter = Accessor(p.SetMethod);
                    if (implemented is not null && getter.Length == 0 && setter.Length == 0) return null;
                    return new NlibMember(NlibMemberKind.Property, p.Name, "", Modifiers(p) | (p.IsIndexer ? NlibModifiers.Default : NlibModifiers.None), propertyType)
                    {
                        Parameters = indices.ToImmutable(),
                        Accessors = [getter, setter],
                    };
                case IEventSymbol e:
                    if (implemented is not null || Mapped(e.Type) is not { } eventType) return null;
                    // Expose add/remove accessors for both field-like and custom events so Pascal CSharpViews projects
                    // Add<Event>/Remove<Event> uniformly (gui-framework-v1.md, Prereq P4).
                    if (e.AddMethod is { } add)
                        return new NlibMember(NlibMemberKind.Event, e.Name, e.AddMethod.IsImplicitlyDeclared ? (e.IsStatic ? GlobalName(e) : e.Name) : "", Modifiers(e), eventType)
                            { Accessors = [CSharpFrontend.NameOf(add), e.RemoveMethod is { } remove ? CSharpFrontend.NameOf(remove) : ""] };
                    return new NlibMember(NlibMemberKind.Event, e.Name, e.IsStatic ? GlobalName(e) : e.Name, Modifiers(e), eventType);
                default:
                    return null;
            }
        }

        (HType? Result, ImmutableArray<NlibParameter> Parameters) Signature(IMethodSymbol m)
        {
            var result = m.MethodKind is MethodKind.Constructor or MethodKind.Destructor ? HType.Void : Mapped(m.ReturnType);
            var parameters = ImmutableArray.CreateBuilder<NlibParameter>();
            foreach (var parameter in m.Parameters)
            {
                if (Mapped(parameter.Type) is not { } parameterType) return (null, default);
                parameters.Add(Declared(parameter, parameterType));
            }
            return (result, parameters.ToImmutable());
        }

        // A property's accessor's HNIR name, "" for one it has not or that is not visible, or that the core's code defines no function for.
        string Accessor(IMethodSymbol? accessor) =>
            accessor is not null && CSharpFrontend.NativeLibrariesVisible(accessor) ? (implemented is null ? CSharpFrontend.NameOf(accessor) : implemented(accessor) ?? "") : "";
    }

    /// <summary>The value types whose values are an HNIR type of their own, and string, which the core's declarations declare as types (ImplementedDeclarations).</summary>
    static readonly SpecialType[] ValueSpecialTypes =
    [
        SpecialType.System_String, SpecialType.System_Boolean, SpecialType.System_Char, SpecialType.System_SByte, SpecialType.System_Byte, SpecialType.System_Int16,
        SpecialType.System_UInt16, SpecialType.System_Int32, SpecialType.System_UInt32, SpecialType.System_Int64, SpecialType.System_UInt64, SpecialType.System_Single,
        SpecialType.System_Double, SpecialType.System_IntPtr, SpecialType.System_UIntPtr,
    ];

    /// <summary>
    /// The .NET types the core's code implements and its source does not declare, as the core's declarations give them, before
    /// the types of its source (Documents/architecture/pascal-csharp-across-draft.md, 8.10, "The core's declarations of the .NET
    /// types its code implements"; TO-DO "Modules: The Core's Declarations Declare the .NET Types Its Code Implements" and "Modules:
    /// The Core's Declarations of .NET's Members, Array and Interfaces"). Each member is named by the function the core's code
    /// (`code`) defines for it: a value type's override of object's method by its value method, as the lowering calls it
    /// (NativeCore.ValueMethodName); another by its own, as System.Object's constructor and virtual methods and an interface's
    /// slots are, else by the core's implementation of it (NativeCore.Implementation), which takes an instance member's receiver
    /// first, a String or a primitive value by value; a member with none is left out. So: System.Object, the root, its HNIR name the core's root class
    /// (`object`, Module.RootClass), with its constructor, ToString, Equals and GetHashCode; String and the primitive types, named by
    /// their runtime names (`System.Int32`), since no code defines a type of them, each with the HNIR type its values are as its
    /// underlying type (`i32`, `string`) and the members the core implements, without the interfaces they list; Math, a static class
    /// of the members the core implements; Array, ValueType and Enum, classes no code defines either, whose values are objects
    /// (an array, a box), with the members the core implements; and the .NET interfaces the core's code defines without its source
    /// declaring them (NativeCore.DeclaredInterfaces), each where the code has it, its methods named by their slots. A class's base
    /// where it is System.Object stays none, as the format reads it (NlibType.Base).
    /// </summary>
    internal ImmutableArray<NlibType> ImplementedDeclarations(SyntaxNode at, Module code)
    {
        var compilation = model.Compilation;
        var defined = new HashSet<string>(code.Functions.Select(f => f.Name), StringComparer.Ordinal);
        var types = ImmutableArray.CreateBuilder<NlibType>();
        string? Implemented(IMethodSymbol m)
        {
            // String's or a primitive type's override of object's method: its value method, as the lowering calls it (NativeCore.ValueMethodName).
            if (NativeCore.ValueTypeOf(m.ContainingType) is { } valueType && NativeCore.ObjectMethodOf(m) is { } objectMethod
                && NativeCore.ValueMethodName(valueType, objectMethod) is { } valueMethod && defined.Contains(valueMethod))
                return valueMethod;
            var own = CSharpFrontend.NameOf(m);
            if (defined.Contains(own)) return own;
            var implementation = NativeCore.Implementation(m, compilation);
            return implementation is { IsExtern: false } && defined.Contains(CSharpFrontend.NameOf(implementation)) ? CSharpFrontend.NameOf(implementation) : null;
        }
        void Add(INamedTypeSymbol? type, HType? values = null)
        {
            if (type is null || type.Locations.Any(l => l.IsInSource) || Declaration(type, at, Implemented) is not { } declared) return;
            // An interface has no GUID, as the core's code defines none for it (NativeCore.For), whatever .NET's [Guid] says (IEnumerable's).
            types.Add(values is not null ? declared with { HnirName = MadeRuntimeName(type), Underlying = values, Interfaces = [] }
                : declared.Kind == NlibTypeKind.Interface ? declared with { Guid = null } : declared);
        }
        Add(compilation.GetSpecialType(SpecialType.System_Object));
        foreach (var special in ValueSpecialTypes)
        {
            var type = compilation.GetSpecialType(special);
            var before = diagnostics.Count;
            var values = Type(type, at);
            if (diagnostics.Count != before)
            {
                diagnostics.Count = before;
                continue;
            }
            Add(type, values);
        }
        Add(compilation.GetTypeByMetadataName("System.Math"));
        foreach (var special in new[] { SpecialType.System_Array, SpecialType.System_ValueType, SpecialType.System_Enum }) Add(compilation.GetSpecialType(special));
        var interfaces = new HashSet<string>(code.Interfaces.Select(i => i.Name), StringComparer.Ordinal);
        foreach (var listed in NativeCore.DeclaredInterfaces(compilation))
            if (interfaces.Contains(ClassName(listed))) Add(listed);
        return types.ToImmutable();
    }

    /// <summary>
    /// A parameter's declaration: its passing, params, and its default where it has one the platform has a constant of (an
    /// enumeration's as its underlying integer, as C# gives it; a [DateTimeConstant]'s is left to the C# view).
    /// </summary>
    static NlibParameter Declared(IParameterSymbol parameter, HType type)
    {
        var value = parameter.HasExplicitDefaultValue ? parameter.ExplicitDefaultValue : null;
        var hasDefault = parameter.HasExplicitDefaultValue && value is null or bool or char or sbyte or byte or short or ushort or int or uint or long or ulong
            or float or double or string or decimal;
        return new NlibParameter(parameter.Name, type, Passing(parameter.RefKind)) { Params = parameter.IsParams, HasDefault = hasDefault, Default = hasDefault ? value : null };
    }

    static NlibPassing Passing(RefKind kind) => kind switch
    {
        RefKind.Ref => NlibPassing.Ref,
        RefKind.Out => NlibPassing.Out,
        RefKind.In or RefKind.RefReadOnlyParameter => NlibPassing.In,
        _ => NlibPassing.Value,
    };

    static NlibTypeParameter Parameter(ITypeParameterSymbol p)
    {
        var constraints = new List<string>();
        if (p.HasReferenceTypeConstraint) constraints.Add("class");
        if (p.HasUnmanagedTypeConstraint) constraints.Add("unmanaged");
        else if (p.HasValueTypeConstraint) constraints.Add("struct");
        if (p.HasNotNullConstraint) constraints.Add("notnull");
        constraints.AddRange(p.ConstraintTypes.Select(t => t is INamedTypeSymbol ? ClassName(t) : t.ToDisplayString(CSharpFrontend.Names)));
        if (p.HasConstructorConstraint) constraints.Add("new()");
        return new NlibTypeParameter(p.Name, [.. constraints]);
    }

    static NlibModifiers Modifiers(ISymbol s)
    {
        var modifiers = NlibModifiers.None;
        if (s.IsStatic) modifiers |= NlibModifiers.Static;
        if (s.IsAbstract && s is not INamedTypeSymbol { TypeKind: TypeKind.Interface }) modifiers |= NlibModifiers.Abstract;
        if (s.IsVirtual) modifiers |= NlibModifiers.Virtual;
        if (s.IsOverride) modifiers |= NlibModifiers.Override;
        if (s.IsSealed && s is not INamedTypeSymbol { TypeKind: TypeKind.Struct or TypeKind.Enum or TypeKind.Delegate }) modifiers |= NlibModifiers.Sealed;
        // A class no other module can derive from (the across draft's 8.10, item 10): one with an abstract member that no class of its
        // chain overrides and the declarations do not list (internal abstract, private protected abstract), as C#'s CS0534 refuses.
        else if (s is INamedTypeSymbol { TypeKind: TypeKind.Class, IsAbstract: true } type && HasUnlistedAbstract(type)) modifiers |= NlibModifiers.Sealed;
        if (s.DeclaredAccessibility is Accessibility.Protected or Accessibility.ProtectedOrInternal) modifiers |= NlibModifiers.Protected;
        if (s is IFieldSymbol { IsReadOnly: true } or INamedTypeSymbol { IsReadOnly: true }) modifiers |= NlibModifiers.ReadOnly;
        if (s is INamedTypeSymbol { TypeKind: TypeKind.Class, IsStatic: false } countedClass && Lowering.IsCountedClass(countedClass)) modifiers |= NlibModifiers.Counted;
        return modifiers;
    }

    /// <summary>
    /// Whether a class has an abstract method, property or event, its own or a base's, that no class from it to that base overrides
    /// and that is not visible outside its module: a class of another module could not implement it.
    /// </summary>
    static bool HasUnlistedAbstract(INamedTypeSymbol type)
    {
        var overridden = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        for (var t = type; t is not null; t = t.BaseType)
            foreach (var member in t.GetMembers())
            {
                if (member is not (IMethodSymbol or IPropertySymbol or IEventSymbol)) continue;
                if (member.IsAbstract && !overridden.Contains(member.OriginalDefinition) && !CSharpFrontend.NativeLibrariesVisible(member)) return true;
                if (member.IsOverride)
                    for (var o = Overridden(member); o is not null; o = Overridden(o)) overridden.Add(o.OriginalDefinition);
            }
        return false;

        static ISymbol? Overridden(ISymbol member) => member switch
        {
            IMethodSymbol m => m.OverriddenMethod,
            IPropertySymbol p => p.OverriddenProperty,
            IEventSymbol e => e.OverriddenEvent,
            _ => null,
        };
    }
}

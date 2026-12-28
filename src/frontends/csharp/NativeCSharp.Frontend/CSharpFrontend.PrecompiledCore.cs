// The C# frontend's precompiled native core (CSharpFrontend.cs, NativeCoreLibrary.cs).
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

public sealed partial class CSharpFrontend
{
    /// <summary>
    /// A module's own lowering kept in a file (TO-DO "Self-Hosting: Stage 2"; ncs --emit-module and --module): written in HNIR's
    /// bytes (HnirBinary) by the module's build and read by the build that joins it. The native core's lowering is NativeCore.nlib's
    /// (NativeCoreLibrary; TO-DO "Modules: The Native Core as a .nlib"), no longer kept here.
    /// </summary>
    static class PrecompiledCore
    {
        const string Format = "NativeCompiler precompiled core, format 3";

        /// <summary>A module's own lowering, written by its build (TO-DO "Self-Hosting: Stage 2"); null where it cannot be read whole.</summary>
        public static LoweredTrees? ReadModule(string path) => ReadFrom(path, ModuleIdentity);

        /// <summary>A module's own lowering written to its file; false where it cannot be.</summary>
        public static bool WriteModule(string path, LoweredTrees lowered) => WriteTo(path, ModuleIdentity, lowered);

        /// <summary>A module file's identity: a module is the build's to match with its sources, as ncs's command line names them.</summary>
        const string ModuleIdentity = "module";

        static LoweredTrees? ReadFrom(string path, string identity)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var reader = new HnirBinary.Reader(File.ReadAllBytes(path));
                if (reader.String() != Format || reader.String() != identity) return null;
                var lowered = new LoweredTrees { Errors = Diagnostics(reader) };
                for (int i = reader.Int(); i > 0; i--) lowered.Classes.Add((ClassDef)reader.Node());
                for (int i = reader.Int(); i > 0; i--) lowered.Structs.Add((StructDef)reader.Node());
                for (int i = reader.Int(); i > 0; i--) lowered.Interfaces.Add((InterfaceDef)reader.Node());
                for (int i = reader.Int(); i > 0; i--) lowered.Functions.Add((Function)reader.Node());
                for (int i = reader.Int(); i > 0; i--) lowered.Globals.Add((Global)reader.Node());
                for (int i = reader.Int(); i > 0; i--) lowered.Initializers.Add(reader.String());
                foreach (var map in new[] { lowered.GenericInitializers, lowered.GlobalOwners, lowered.TypeInitializers })
                    for (int i = reader.Int(); i > 0; i--) map[reader.String()] = reader.String();
                for (int i = reader.Int(); i > 0; i--)
                {
                    var name = reader.String();
                    var members = reader.Array(reader.String);
                    lowered.InitializedTypes.Add(new InitializedType(name, members, reader.Array(reader.String)));
                }
                for (int i = reader.Int(); i > 0; i--) lowered.Core.Add(reader.String());
                lowered.MakesThreads = reader.Bool();
                lowered.Diagnostics.AddRange(Diagnostics(reader));
                return reader.String() == identity && reader.AtEnd ? lowered : null;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or InvalidOperationException or InvalidCastException
                or ArgumentOutOfRangeException or IndexOutOfRangeException)
            {
                return null;
            }
        }

        public static ImmutableArray<FrontendDiagnostic> Diagnostics(HnirBinary.Reader reader) =>
            reader.Array(() => new FrontendDiagnostic(reader.String(), (Severity)reader.Int(), reader.String(), reader.Span()));

        static bool WriteTo(string path, string identity, LoweredTrees lowered)
        {
            var writer = new HnirBinary.Writer();
            writer.String(Format);
            writer.String(identity);
            Diagnostics(writer, lowered.Errors);
            void Nodes<T>(ImmutableArray<T>.Builder items)
            {
                writer.Int(items.Count);
                foreach (var item in items) writer.Node(item);
            }
            Nodes(lowered.Classes);
            Nodes(lowered.Structs);
            Nodes(lowered.Interfaces);
            Nodes(lowered.Functions);
            Nodes(lowered.Globals);
            writer.Int(lowered.Initializers.Count);
            foreach (var initializer in lowered.Initializers) writer.String(initializer);
            foreach (var map in new[] { lowered.GenericInitializers, lowered.GlobalOwners, lowered.TypeInitializers })
            {
                writer.Int(map.Count);
                foreach (var (name, value) in map)
                {
                    writer.String(name);
                    writer.String(value);
                }
            }
            writer.Int(lowered.InitializedTypes.Count);
            foreach (var type in lowered.InitializedTypes)
            {
                writer.String(type.Name);
                writer.Array(type.StaticMembers, writer.String);
                writer.Array(type.TypeParameters, writer.String);
            }
            writer.Int(lowered.Core.Count);
            foreach (var name in lowered.Core.Order(StringComparer.Ordinal)) writer.String(name);
            writer.Bool(lowered.MakesThreads);
            Diagnostics(writer, lowered.Diagnostics.ToImmutable());
            writer.String(identity);
            try
            {
                if (Path.GetDirectoryName(Path.GetFullPath(path)) is { } folder) Directory.CreateDirectory(folder);
                File.WriteAllBytes(path, writer.ToArray());
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
        }

        public static void Diagnostics(HnirBinary.Writer writer, ImmutableArray<FrontendDiagnostic> diagnostics) =>
            writer.Array(diagnostics, d =>
            {
                writer.String(d.Id);
                writer.Int((int)d.Severity);
                writer.String(d.Message);
                writer.Span(d.Span);
            });
    }

    static int s_roslynWarmed;

    /// <summary>
    /// Populates Roslyn static caches whose outer container lives on the heap (arrays) while elements are non-counted
    /// classes — notably IndexedTypeParameterSymbol.s_parameterPool — outside any region before the first build runs.
    /// Without this, a build that loads a prebuilt NativeCore.nlib populates those static arrays inside its frontend
    /// region; freeing that region nulls the elements while keeping Length &gt; 0, causing slice 2 of --platform
    /// macos-universal (or a --repeat build) to see null type parameters (compiler-ownership-v1-draft.md, section 6).
    /// </summary>
    static void WarmRoslynStatics()
    {
        if (System.Threading.Volatile.Read(ref s_roslynWarmed) != 0) return;
        Lasting(() =>
        {
            if (System.Threading.Interlocked.Exchange(ref s_roslynWarmed, 1) != 0) return 0;
            const string warmup = "class _W { void F<T0,T1,T2,T3,T4,T5,T6,T7,T8,T9,T10,T11,T12,T13,T14,T15,T16,T17,T18,T19,T20,T21,T22,T23,T24,T25,T26,T27,T28,T29,T30,T31>(T0 a) {} void F<T0,T1,T2,T3,T4,T5,T6,T7,T8,T9,T10,T11,T12,T13,T14,T15,T16,T17,T18,T19,T20,T21,T22,T23,T24,T25,T26,T27,T28,T29,T30,T31>(T0[] a) {} }";
            var tree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(
                warmup, new Microsoft.CodeAnalysis.CSharp.CSharpParseOptions(Microsoft.CodeAnalysis.CSharp.LanguageVersion.CSharp14));
            var comp = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create(
                "_warmup", [tree],
                options: new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary, concurrentBuild: false));
            _ = comp.GetDiagnostics();
            return 0;
        });
    }

    /// <summary>
    /// What outlives a build, made with no region current (TO-DO "Self-Hosting: Who Frees Roslyn's Objects (M10)",
    /// Documents/architecture/compiler-ownership-v1-draft.md): natively a region's free would take it otherwise, and clear
    /// the static that keeps it while what records it stays; on the CLR, where there are no regions, as it is.
    /// </summary>
    static T Lasting<T>(Func<T> make)
    {
        var region = NativeRegions.Current();
        NativeRegions.Use(0);
        try { return make(); }
        finally { NativeRegions.Use(region); }
    }
}

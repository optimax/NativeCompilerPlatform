// A library (TO-DO-PAS "Native Pascal: Libraries"): a `library` compiled to a DLL that any program loads, through the
// platform's DLLs (TO-DO "Platform: DLLs Loaded by Any Program"). Its units' initializers and its block run when the DLL is
// loaded ($libraryStart, the last initializer), its units' finalizers when it is unloaded (Lowerer.ClassConstructors.cs,
// PlaceUnitParts), and System's _DllNotify, which calls DllProc, at a thread's start and end and before the finalizers.
// Each routine its exports clause names is exported by its name, by
// `name 'X'`, by `index N`, or both, its function as the platform exports it, as Windows x64 passes its parameters and
// result: integers, characters, Booleans, reals, enumerations, pointers (PChar among them) by value, and a var, out or
// const parameter of one of those by its address; a string, a record, an object or an array is refused (NP0001), as the
// platform exports only primitives and pointers. System's IsLibrary is true in a library, and HInstance is the image's
// module handle (the DLL's in a library, the executable's in a program), set by $init.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>Lowering a library: no entry point; its block an initializer of the DLL.</summary>
    bool libraryMode;
    /// <summary>The routines the exports clauses name, with the name and the ordinal each is exported by.</summary>
    readonly List<(RoutineSymbol Routine, string? Name, int Ordinal, SyntaxNode At)> exportedRoutines = [];
    /// <summary>The library's block, and the initializer that runs it (not $attach, the platform's DllMain's own).</summary>
    const string LibraryBlockName = "$library", StartName = "$libraryStart";

    /// <summary>
    /// System's HInstance set to the image's handle in $init, and IsLibrary true in a library: where a global of System is one
    /// of them. Of System's .nlib (FromLibrary), HInstance is set by System's own initializer, in the same image.
    /// </summary>
    Const? SystemGlobal(Symbol symbol, string name, HType lowered)
    {
        if (symbol.Unit != compilation.System || symbol is not VariableSymbol) return null;
        if (string.Equals(symbol.Name, "HInstance", StringComparison.OrdinalIgnoreCase) && !FromLibrary(symbol))
        {
            initContext ??= new FunctionContext(null);
            initStatements.Add(new Assign(new GlobalRef(name), new H.Convert(new SystemValue(SystemValueKind.ImageBase), lowered)));
            return null;
        }
        if (libraryMode && string.Equals(symbol.Name, "IsLibrary", StringComparison.OrdinalIgnoreCase)) return new Const(true, HType.Bool);
        return null;
    }

    /// <summary>
    /// A library's System.IsLibrary made by this build, though only the run-time library's code may read it: True from the
    /// start, or set by $init where System is given as a .nlib (GlobalOf).
    /// </summary>
    void LibraryFlag()
    {
        foreach (var symbol in compilation.System.Interface.Find("IsLibrary") ?? [])
            if (symbol is VariableSymbol variable) GlobalOf(variable, variable.Type, InitialValue(variable), null);
    }

    /// <summary>The routines a library's exports clauses name, each lowered: its name, `name 'X'` and `index N` read.</summary>
    void LowerExports(ProgramSyntax syntax)
    {
        foreach (var section in syntax.Declarations.OfType<ExportsSectionSyntax>())
            foreach (var item in section.Items)
            {
                if (compilation.GetSymbol(item.Name) is not RoutineSymbol routine || routine.Intrinsic != Intrinsic.None)
                {
                    Refuse(item.Name, "an export of what is not a routine of the program or its units");
                    continue;
                }
                if (item.Parameters is { } list && ExportedOverload(routine, list) is { } chosen) routine = chosen;
                string? name = routine.Name;
                int ordinal = 0;
                foreach (var specifier in item.Specifiers)
                {
                    if (specifier.Keyword.Text.Equals("resident", StringComparison.OrdinalIgnoreCase)) continue;
                    if (specifier.Values.Count != 1) continue;
                    if (specifier.Keyword.Text.Equals("name", StringComparison.OrdinalIgnoreCase)) name = StringConstant(specifier.Values[0]);
                    else if (specifier.Keyword.Text.Equals("index", StringComparison.OrdinalIgnoreCase))
                    {
                        var value = compilation.GetConstantValue(specifier.Values[0]);
                        long index = value is long given ? given : 0;
                        if (index >= 1 && index <= 65535) ordinal = (int)index;
                        else Refuse(specifier.Values[0], "an exported routine's index outside 1 to 65535");
                    }
                }
                FunctionOf(routine);
                exportedRoutines.Add((routine, name, ordinal, item));
            }
    }

    /// <summary>Among a routine's overloads, the one whose parameters an export item lists, by their number and their types' names.</summary>
    static RoutineSymbol? ExportedOverload(RoutineSymbol routine, ParameterListSyntax list)
    {
        IEnumerable<Symbol> named = routine.Container switch
        {
            UnitSymbol unit => [.. unit.Interface.Find(routine.Name) ?? [], .. unit.Implementation.Find(routine.Name) ?? []],
            _ => [],
        };
        var types = new List<string>();
        foreach (var parameter in list.Parameters)
            foreach (var _ in parameter.Names) types.Add(parameter.Type?.ToString() ?? "");
        foreach (var symbol in named)
        {
            if (symbol is not RoutineSymbol candidate || candidate.Parameters.Count != types.Count) continue;
            bool same = true;
            for (int i = 0; i < types.Count && same; i++)
                same = candidate.Parameters[i].Type is { } type && string.Equals(TypeRelations.DisplayName(type), types[i], StringComparison.OrdinalIgnoreCase);
            if (same) return candidate;
        }
        return null;
    }

    /// <summary>
    /// The exports: each exported routine's function itself, which the platform exports as Windows x64 calls it (its var,
    /// out and const parameters taken by reference as their addresses, a Boolean as a byte), where its parameters and its
    /// result are primitives or pointers, or records of uncounted values taken by reference (RecordByAddress); a routine
    /// with another is refused.
    /// </summary>
    ImmutableArray<Export> FinishExports()
    {
        var exports = ImmutableArray.CreateBuilder<Export>();
        var byName = functions.ToDictionary(function => function.Name, StringComparer.Ordinal);
        foreach (var (routine, name, ordinal, at) in exportedRoutines)
        {
            if (!byName.TryGetValue(FunctionOf(routine), out var target)) continue;
            if (target.Parameters.FirstOrDefault(parameter => !Native(parameter.Type) && !RecordByAddress(parameter)) is { } other)
                Refuse(at, $"an exported routine's parameter of this type ({other.Name}: {other.Type})");
            else if (target.Return is not VoidType && !Native(target.Return))
                Refuse(at, $"an exported routine's result of this type ({target.Return})");
            else
            {
                var cc = NativeCallingConvention(routine);
                if (cc != CallConvention.Default)
                {
                    var wrapperName = "$export." + target.Name;
                    if (!byName.ContainsKey(wrapperName))
                    {
                        var call = new H.Call(target.Name, [.. target.Parameters.Select(p => (Expr)new ParamRef(p.Name))]) { Span = target.Span };
                        var body = target.Return is VoidType ? H.Block.Of(new ExprStmt(call)) : H.Block.Of(new Return(call));
                        var wrapper = new Function(wrapperName, FunctionKind.Static, null, target.Parameters, target.Return, [], body)
                        {
                            Span = target.Span,
                            CallingConvention = cc,
                        };
                        functions.Add(wrapper);
                        byName[wrapperName] = wrapper;
                    }
                    exports.Add(new Export(wrapperName, name, ordinal));
                }
                else exports.Add(new Export(target.Name, name, ordinal));
            }
        }
        return exports.ToImmutable();
    }

    /// <summary>Whether an exported routine passes a value of a type as Windows x64 does: a primitive or a pointer.</summary>
    static bool Native(HType type) => type is PrimitiveType or PointerType;

    /// <summary>
    /// Whether an exported routine's parameter is a record its function takes by reference (a var or out one, one declared
    /// const [Ref], a const one Delphi passes as the caller's variable: Lowerer.ConstReferences.cs) holding nothing counted,
    /// whose address the platform passes as Windows x64 code passes it, as dcc64 37.0 exports it (TO-DO-PAS "Native Pascal:
    /// exports and Method Code of By-Reference Records").
    /// </summary>
    bool RecordByAddress(Parameter parameter) => parameter.ByRef && parameter.Type is StructType && !HoldsCounted(parameter.Type);

    /// <summary>
    /// A library's block, lowered as a program's main block is ($main, then $library), and $libraryStart, the DLL's
    /// initializer after its units', which runs it when the DLL is loaded.
    /// </summary>
    string FinishLibraryBlock()
    {
        int index = functions.FindIndex(function => function.Name == EntryName);
        functions[index] = functions[index] with { Name = LibraryBlockName };
        functions.Add(new Function(StartName, FunctionKind.Static, null, [], HType.Void, [], H.Block.Of(new ExprStmt(new H.Call(LibraryBlockName, [])))));
        return StartName;
    }
}

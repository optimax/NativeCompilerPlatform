// Declarations and function definitions (6.7, 6.9): the symbols of a unit, and which of the program's functions and objects they are.
using System.Collections.Immutable;
using NativeC.Caesar.Syntax;
using NativeCompiler.Hnir;

namespace NativeC.Frontend;

internal sealed partial class Lowerer
{
    void Declare(BlockItemSyntax item)
    {
        if (item is StaticAssertSyntax assertion) { Assert(assertion); return; }
        if (item is not VariableDeclarationSyntax syntax) return;
        var said = Specifiers(syntax.Specifiers, alone: syntax.Declarators.Count == 0);
        for (int i = 0; i < syntax.Declarators.Count; i++)
        {
            var declarator = syntax.Declarators[i];
            var (name, type) = Declared(declarator.Declarator, said.Type);
            // Caesar has reported a name that is missing.
            if (name is null) continue;
            if (said.Storage == Storage.Typedef)
            {
                if (declarator.Initializer is not null) Error(DiagnosticIds.BadInitializer, "a typedef has no value", declarator);
                Enter(name, new Symbol(name.ValueText, SymbolKind.Typedef, type));
            }
            else if (IsWrong(type)) Enter(name, new Symbol(name.ValueText, SymbolKind.Object, unknown));
            else if (type.Kind == CKind.Function)
            {
                if (declarator.Initializer is not null) Error(DiagnosticIds.BadInitializer, "a function has no initializer", declarator);
                DeclareFunction(name, type, said);
            }
            else DeclareObject(name, type, said, declarator);
        }
    }

    // Puts a name in the innermost scope, where it may be again only as the same thing.
    void Enter(SyntaxToken name, Symbol symbol)
    {
        if (scopes[^1].Names.TryGetValue(symbol.Name, out var before) && !IsWrong(before.Type) && !IsWrong(symbol.Type))
        {
            bool same = before.Kind == symbol.Kind && symbol.Kind != SymbolKind.EnumConstant && CType.Compatible(before.Type, symbol.Type)
                && (symbol.Kind == SymbolKind.Typedef || symbol.Linked is not null && ReferenceEquals(before.Linked, symbol.Linked));
            if (!same) { Error(DiagnosticIds.Redefined, $"'{symbol.Name}' is declared again, as {Described(symbol)} after {Described(before)}", name); return; }
        }
        scopes[^1].Names[symbol.Name] = symbol;
    }

    static string Described(Symbol symbol) => symbol.Kind switch
    {
        SymbolKind.Typedef => $"a name of the type '{symbol.Type}'",
        SymbolKind.EnumConstant => "an enumeration's constant",
        SymbolKind.Function => $"the function '{symbol.Type}'",
        _ => $"an object of the type '{symbol.Type}'",
    };

    // The program's function or object that a declaration names (6.2.2): a static one is the unit's own, an extern one what an
    // earlier declaration in scope made it, any other the program's of that name.
    Linked Link(string name, Specified said, bool isFunction)
    {
        var before = Find(name)?.Linked;
        if (before is not null && (IsFileScope || said.Storage == Storage.Extern || isFunction) && (said.Storage != Storage.Static || !before.IsExternal)) return before;
        // An inline function that is not extern is a definition for its unit alone (6.7.4, 7).
        return said.Storage == Storage.Static || said.Inline && said.Storage != Storage.Extern ? program.Internal(name) : program.External(name);
    }

    // Two declarations of one function or object have compatible types, in one unit and in several.
    bool Agree(Linked entity, CType type, SyntaxToken name)
    {
        if (entity.Type.Kind == CKind.Void) entity.Type = type;
        else if (!CType.Compatible(entity.Type, type)) { Error(DiagnosticIds.Redefined, $"'{entity.Name}' is declared as '{type}' and elsewhere as '{entity.Type}'", name); return false; }
        else entity.Type = CType.Composite(entity.Type, type);
        return true;
    }

    Linked DeclareFunction(SyntaxToken name, CType type, Specified said)
    {
        var entity = Link(name.ValueText, said, isFunction: true);
        // A declaration that disagrees with an earlier one is reported once, and the earlier one stays.
        if (!Agree(entity, type, name)) return entity;
        if (said.Import is { } import) entity.Import = (import.Library, import.Name ?? name.ValueText);
        if (said.Math is not null) entity.MathName = said.Math;
        Enter(name, new Symbol(name.ValueText, SymbolKind.Function, entity.Type) { Linked = entity });
        return entity;
    }

    void DeclareObject(SyntaxToken name, CType type, Specified said, InitDeclaratorSyntax syntax)
    {
        var value = syntax.Initializer;
        if (type.Kind == CKind.Void) { Error(DiagnosticIds.Incomplete, $"'{name.ValueText}' cannot be of the type 'void'", name); type = unknown; }
        if (value is not null && !IsWrong(type)) type = Measured(type, value);
        if (IsWrong(type)) { Enter(name, new Symbol(name.ValueText, SymbolKind.Object, unknown)); return; }
        if (said.Alignment > layout.AlignmentOf(type)) Error(DiagnosticIds.NotSupported, "_Alignas of a variable is not supported yet: of a struct's member it is", syntax);
        bool isStatic = IsFileScope || said.Storage is Storage.Static or Storage.Extern;
        if (isStatic)
        {
            bool shared = IsFileScope || said.Storage == Storage.Extern;
            var entity = shared ? Link(name.ValueText, said, isFunction: false) : program.Internal(name.ValueText);
            if (!Agree(entity, type, name)) return;
            Enter(name, new Symbol(name.ValueText, SymbolKind.Object, entity.Type) { Linked = entity });
            entity.IsThreadLocal |= said.ThreadLocal;
            if (value is not null)
            {
                if (said.Storage == Storage.Extern && !IsFileScope) Error(DiagnosticIds.BadInitializer, $"'{name.ValueText}' is extern in a block, where it has no initializer", syntax);
                if (entity.IsDefined) { Error(DiagnosticIds.Redefined, $"'{name.ValueText}' is defined twice", name); return; }
                entity.IsDefined = true;
                FillStatic(entity, type, value);
                // HNIR gives each thread's copy a number to start with, or zeros: not a block's bytes, nor an address.
                if (entity.IsThreadLocal && (entity.Relocations.Count > 0 || type.IsAggregate && Array.Exists(entity.Data!, b => b != 0)))
                    Error(DiagnosticIds.NotSupported, "an initializer of a _Thread_local object other than a number or zeros is not supported yet", syntax);
                else if (entity.IsThreadLocal && type.IsAggregate) entity.Data = null;
                return;
            }
            if (said.Storage == Storage.Extern) return;
            if (shared) entity.IsTentative = true;
            else entity.IsDefined = true;
            // A tentative definition may still be completed (6.9.2, 5: int a[]; is one element); a static one of a block not.
            if (!type.IsComplete && !(shared && type.Kind == CKind.Array)) Error(DiagnosticIds.Incomplete, $"'{name.ValueText}' is of the incomplete type '{type}'", name);
            return;
        }
        if (!type.IsComplete) { Error(DiagnosticIds.Incomplete, $"'{name.ValueText}' is of the incomplete type '{type}'", name); type = unknown; }
        if (IsWrong(type)) { Enter(name, new Symbol(name.ValueText, SymbolKind.Object, unknown)); return; }
        var local = NewLocal(name.ValueText, StorageOf(type), new VariableDebug(name.ValueText, SpanOf(name.Location), null));
        Enter(name, new Symbol(name.ValueText, SymbolKind.Object, type) { Local = local });
        if (value is not null) FillAutomatic(new Operand { Type = type, IsPlace = true, Node = local }, value, syntax);
    }

    void LowerFunction(FunctionDefinitionSyntax syntax)
    {
        var said = Specifiers(syntax.Specifiers);
        parameters = null;
        var (name, type) = Declared(syntax.Declarator, said.Type);
        if (name is null || IsWrong(type) || type.Kind != CKind.Function) return;
        var named = parameters!;
        // An old-style definition's parameters are of the types declared after them, passed promoted.
        bool old = !type.HasPrototype && named.Count > 0;
        if (old)
        {
            PushScope();
            for (int i = 0; i < syntax.ParameterDeclarations.Count; i++)
            {
                var declaration = syntax.ParameterDeclarations[i];
                var declared = Specifiers(declaration.Specifiers).Type;
                for (int k = 0; k < declaration.Declarators.Count; k++)
                {
                    var (parameter, own) = Declared(declaration.Declarators[k].Declarator, declared);
                    int at = named.FindIndex(p => p.Name?.ValueText == parameter?.ValueText);
                    if (at < 0) Error(DiagnosticIds.Undeclared, $"'{parameter?.ValueText}' is not one of the parameters", declaration.Declarators[k]);
                    else named[at] = (named[at].Name, Adjusted(own));
                }
            }
            PopScope();
            type = CType.Function(type.Element!, named.Select(p => p.Type).ToArray(), false, false);
        }
        else if (!type.HasPrototype) type = CType.Function(type.Element!, [], false, true);
        var entity = DeclareFunction(name, type, said);
        if (entity.IsDefined && isLibrary) return;
        if (entity.IsDefined) { Error(DiagnosticIds.Redefined, $"'{entity.Name}' is defined twice", name); return; }
        entity.IsDefined = true;
        if (type.Element!.Kind != CKind.Void && !type.Element.IsComplete) { Error(DiagnosticIds.Incomplete, $"'{entity.Name}' returns the incomplete type '{type.Element}'", name); return; }
        function = entity;
        code = new();
        locals.Clear();
        localNames.Clear();
        namedLabels.Clear();
        (labels, temporaries, reachable) = (0, 0, true);
        var own2 = ImmutableArray.CreateBuilder<Parameter>();
        PushScope();
        for (int i = 0; i < named.Count; i++)
        {
            var (parameter, declared) = named[i];
            if (parameter is null) Error(DiagnosticIds.BadType, $"parameter {i + 1} of '{entity.Name}' needs a name", syntax.Declarator);
            if (!IsWrong(declared) && !declared.IsComplete) { Error(DiagnosticIds.Incomplete, $"parameter {i + 1} is of the incomplete type '{declared}'", syntax.Declarator); declared = unknown; }
            if (parameter is null || IsWrong(declared)) { own2.Add(new Parameter("$" + i, HType.I32)); if (parameter is not null) Enter(parameter, new Symbol(parameter.ValueText, SymbolKind.Object, unknown)); continue; }
            var passed = old ? declared.Kind == CKind.Float ? CType.Double : Promoted(declared) : declared;
            var unique = localNames.Add(parameter.ValueText) ? parameter.ValueText : parameter.ValueText + "." + ++temporaries;
            own2.Add(new Parameter(unique, StorageOf(passed)) { Debug = new VariableDebug(parameter.ValueText, SpanOf(parameter.Location), null) });
            Expr place = new ParamRef(unique);
            if (old && layout.Scalar(passed) != layout.Scalar(declared))
            {
                var narrowed = NewLocal(parameter.ValueText, StorageOf(declared));
                Emit(new Assign(narrowed, Converted(Value(passed, place), declared, syntax.Declarator).Node!));
                place = narrowed;
            }
            Enter(parameter, new Symbol(parameter.ValueText, SymbolKind.Object, declared) { Local = place });
        }
        if (type.IsVariadic) own2.Add(new Parameter(UnnamedArguments, Nodes.VoidPointer));
        LowerBlock(syntax.Body, ownScope: false);
        PopScope();
        foreach (var label in namedLabels)
            if (!label.Value.IsDefined) Error(DiagnosticIds.BadStatement, $"the label '{label.Key}' is not in '{entity.Name}'", label.Value.Used!);
        var returns = type.Element.Kind == CKind.Void ? HType.Void : StorageOf(type.Element);
        // The end of a function that returns a value is undefined to reach, but main's, which returns 0 (5.1.2.2.3).
        if (reachable) code.Add(new Return(returns is VoidType ? null : entity.Name == "main" ? Nodes.Int(0) : new Default(returns)));
        entity.Function = new Function(entity.HnirName, FunctionKind.Static, null, own2.ToImmutable(), returns, [.. locals], new Block([.. code]))
        {
            Span = SpanOf(name.Location), NullPointersFault = true,
        };
        function = null;
    }
}

// [Weak] and [Unsafe] interface references (TO-DO-PAS "Native Pascal: Interface Delegation and Weak References"). A
// variable or a class's field of an interface type marked [Weak] or [Unsafe] holds its reference's object, as TObject's
// (SlotType), which the lifetime lowering does not count: a read is the object converted back to the interface (HNIR's
// checked conversion, nil as nil), which counts where it is stored, and an assignment stores the value's object. A
// [Weak] one is set through the System unit's _WeakAssign, which keeps its place with its object, and _WeakClear sets the
// places of an object to nil when it is freed ($free, Lowerer.Classes.cs); a [Weak] local's place is given up when its
// routine ends (a finally), a [Weak] field's when its object is freed, by its class's HNIR destructor, which HNIR's Free runs
// (Documents/architecture/object-model-v1-draft.md, section 4.8). Neither may be passed by reference or have its
// address taken (a place that could be written uncounted or outlive its registration), nor be a record's field (which
// assignment would copy without registering).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The [Weak] fields of each class the program names, which $free gives up before the object is freed.</summary>
    readonly List<(string Class, string Field)> weakFields = [];
    bool weakUsed;

    /// <summary>Whether a variable or field of an interface type is [Weak] or [Unsafe] (weak: [Weak]).</summary>
    static bool IsUncounted(Symbol symbol, out bool weak)
    {
        weak = false;
        var type = symbol switch { VariableSymbol variable => variable.Type, FieldSymbol field => field.Type, _ => null };
        if (!IsInterfaceType(type) || symbol.Declaration is not VarDeclarationSyntax declaration) return false;
        bool uncounted = false;
        foreach (var list in declaration.Attributes)
            foreach (var attribute in list.Attributes)
            {
                var name = NameText(attribute.Name);
                if (name.Equals("Weak", StringComparison.OrdinalIgnoreCase) || name.Equals("WeakAttribute", StringComparison.OrdinalIgnoreCase)) uncounted = weak = true;
                else if (name.Equals("Unsafe", StringComparison.OrdinalIgnoreCase) || name.Equals("UnsafeAttribute", StringComparison.OrdinalIgnoreCase)) uncounted = true;
            }
        return uncounted;
    }

    /// <summary>The HNIR type of a variable's or field's place: TObject's for a [Weak] or [Unsafe] reference, its type's otherwise.</summary>
    HType SlotType(Symbol symbol, TypeSymbol? type, SyntaxNode? at)
    {
        if (!IsUncounted(symbol, out bool weak)) return Lower(type, at);
        if (symbol is FieldSymbol field && RecordOwner(field) is not null)
        {
            Refuse(at, "a [Weak] or [Unsafe] field of a record");
            return Lower(type, at);
        }
        if (weak && !weakUsed)
        {
            // Lowered now: the classes' destructors, which call _WeakAssign, are written after every other function.
            weakUsed = true;
            SystemFunction("_WeakAssign");
        }
        return Lower(ObjectType, at);
    }

    /// <summary>A [Weak] or [Unsafe] reference read: its object as the interface, nil as nil.</summary>
    Expr ReadUncounted(Expr slot, TypeSymbol? type, SyntaxNode at) => new H.Convert(slot, Lower(type, at)) { Span = SpanOf(at) };

    /// <summary>The variable or field an assignment sets, where it is a [Weak] or [Unsafe] reference; null otherwise.</summary>
    Symbol? UncountedTarget(ExpressionSyntax target) =>
        SymbolOf(target) is (VariableSymbol or FieldSymbol) and var symbol && IsUncounted(symbol, out _) ? symbol : null;

    /// <summary>X := V for a [Weak] or [Unsafe] reference X: V's object stored, a [Weak] one through _WeakAssign.</summary>
    Stmt AssignUncounted(AssignmentStatementSyntax assignment, Symbol symbol)
    {
        IsUncounted(symbol, out bool weak);
        var type = symbol is VariableSymbol variable ? variable.Type : ((FieldSymbol)symbol).Type;
        var place = symbol is VariableSymbol named ? Variable(named, assignment.Target) : FieldAccess(assignment.Target, (FieldSymbol)symbol);
        Expr value = new H.Convert(LowerTo(assignment.Value, type), Lower(ObjectType, assignment));
        return weak
            ? new ExprStmt(new H.Call(SystemFunction("_WeakAssign"), [new H.AddressOf(place), value])) { Span = SpanOf(assignment) }
            : new Assign(place, value) { Span = SpanOf(assignment) };
    }

    /// <summary>A [Weak] reference's place given up: _WeakAssign with nil, so that freeing its object no longer writes it.</summary>
    Stmt ReleaseWeak(Expr place) => new ExprStmt(new H.Call(SystemFunction("_WeakAssign"), [new H.AddressOf(place), new H.Convert(NullConstant, Lower(ObjectType, null))]));

    /// <summary>
    /// The destructor of each class with [Weak] fields of its own, once every function is lowered: an HNIR destructor
    /// (&lt;class&gt;.$destructor) that gives the fields up, which HNIR's Free runs from the object's class to its base's, before
    /// it releases the class's counted fields (Documents/architecture/object-model-v1-draft.md, section 4.8), after $free's
    /// _WeakClear has set the [Weak] references to the object to nil (Lowerer.Classes.cs' FreeFunction).
    /// </summary>
    void FinishFree()
    {
        foreach (var group in weakFields.GroupBy(weak => weak.Class))
        {
            var self = classDefinitions.TryGetValue(group.Key, out var definition) && !definition.TypeParameters.IsEmpty
                ? new ClassType(group.Key) { TypeArguments = [.. definition.TypeParameters.Select(parameter => (HType)new TypeParameterType(parameter.Name))] }
                : new ClassType(group.Key);
            functions.Add(new Function(group.Key + ".$destructor", FunctionKind.Destructor, group.Key, [new Parameter("Self", self)], HType.Void, [],
                new H.Block([.. group.Select(weak => ReleaseWeak(new FieldRef(new ParamRef("Self"), group.Key, weak.Field)))])));
        }
    }
}

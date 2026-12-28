// Interface parameters counted as dcc64 37.0 counts them (TO-DO-PAS "Native Pascal: Interface Parameters Counted as dcc64
// Counts Them", its probes): inside a routine, the object behind a const interface parameter has the caller's count; a value
// one has one more while the routine runs where the routine names the parameter (calls it, compares it, passes it, copies
// it, assigns it, takes its address, captures it, or calls inherited, which may pass it), none where it never does. That
// holds for COM interfaces and Native Pascal ones alike, and for a routine called directly, as a virtual method, through an
// interface, a method pointer or a reference to a procedure. The callee's hold: a value parameter the routine names gets an
// assignment to itself at its start that never runs (HeldParameter, LowerBody), which makes the platform's lifetime
// lowering own it from its entry to its end, as it owns a parameter the body assigns, passes by reference or whose address
// it takes, so that those are held once, not twice, and with no store's retain and release on entry (TO-DO-PAS "Native
// Pascal: A Value Interface Parameter Counted Once at Entry as dcc64's"). A parameter that only nested routines capture is
// held the same way, by the routine itself, its frame holding its address (Lowerer.Closures.cs' CapturedByAddress), as
// Delphi's nested routine reads its caller's parameter in place: the frame's address alone no longer makes the platform own
// it where nothing writes through it (TO-DO "Platform: A Parameter's Address Taken Without Holding It"; TO-DO-PAS "Native
// Pascal: A Value Interface Parameter Captured by Address Held as dcc64 Holds It"); one an
// anonymous method captures is held besides its frame's copy, as dcc64 counts both. The caller's side: the platform
// retains a read of a global, an object's field, an element, a record's field or a var parameter for the expression it is
// in, so that a call cannot release what the expression uses; given to a value parameter, that read is borrowed instead
// (BorrowedArgument), as dcc64 passes it, since the routine holds the parameter from its start where it uses it at all. A
// const parameter's is borrowed too, held by neither, as dcc64 passes it (TO-DO-PAS "Native Pascal: A Global Given to a
// Const Parameter Without the Caller's Retain"), so that a routine that replaces what holds it may free the object under
// the parameter, as Delphi's may.
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// Whether a routine holds a parameter for its call (LowerBody): a value parameter of an interface type, not one taken by
    /// reference (Lowerer.ConstReferences.cs), that the routine's body or a routine nested in it names, one only nested routines
    /// capture too: their frame takes its address (Lowerer.Closures.cs' CapturedByAddress), which makes the platform own it only
    /// where something may write through the address, so that one they only read is held here, as dcc64 37.0 holds it.
    /// </summary>
    bool HoldsInterfaceParameter(ParameterSymbol parameter, SyntaxNode body)
    {
        if (parameter.Modifier != ParameterModifier.Value || referencedParameters.Contains(parameter) || !IsInterfaceType(parameter.Type)) return false;
        return NamesParameter(body, parameter);
    }

    /// <summary>
    /// The statement at a routine's start that holds a value parameter of an interface type for the call (HoldsInterfaceParameter):
    /// an assignment of the parameter to itself that never runs (if False), which the platform's lifetime lowering finds, so
    /// that it owns the parameter from its entry to its end, retained on entry and released after the locals, counted once, as
    /// dcc64 37.0 counts it (TO-DO-PAS "Native Pascal: A Value Interface Parameter Counted Once at Entry as dcc64's"), also where
    /// the body assigns it, takes its address or gives it to a var parameter. The assignment run on entry, as it was before,
    /// retained the parameter once more and released it again, a pair more on entry, COM and Native Pascal interfaces alike.
    /// A long string's or a byte string's value parameter is held so too (Lowerer.Strings.cs' HoldsStringParameter).
    /// </summary>
    Stmt HeldParameter(string name, SyntaxNode? at) =>
        new If(new Const(false, HType.Bool), H.Block.Of(new Assign(new ParamRef(name), new ParamRef(name)) { Span = SpanOf(at) }), null);

    /// <summary>
    /// Whether a routine's syntax names a parameter: an identifier of it outside a parameter's declaration (an anonymous
    /// method's syntax holds its parameters') that is not folded away (FoldedAway), or an inherited call, which may pass it on.
    /// </summary>
    bool NamesParameter(SyntaxNode body, ParameterSymbol parameter)
    {
        foreach (var node in body.DescendantNodes<SyntaxNode>())
            switch (node)
            {
                case InheritedExpressionSyntax:
                    return true;
                case IdentifierNameSyntax name when name.FirstAncestorOrSelf<ParameterSyntax>() is null
                    && (ReferenceEquals(SymbolAt(name), parameter) || ReferenceEquals(compilation.GetSymbol(name), parameter)) && !FoldedAway(name):
                    return true;
            }
        return false;
    }

    /// <summary>
    /// Whether a name is read by no code: inside the argument of SizeOf (SizeOf(A), SizeOf(A.X), of a generic routine's A: T
    /// too), or of Length, High or Low where the call is a constant (of a static array, an ordinal, a short string's High),
    /// which dcc64 37.0 folds without reading the variable, so that a value parameter named only there is neither copied nor
    /// held, as one never named (its probes; TO-DO-PAS "Native Pascal: A Managed Record's Value Parameter Named Only in
    /// SizeOf, as dcc64").
    /// </summary>
    bool FoldedAway(IdentifierNameSyntax name)
    {
        for (SyntaxNode? node = name.Parent; node is not null; node = node.Parent)
            if (node is ArgumentListSyntax { Parent: InvocationExpressionSyntax call } && SymbolOf(call.Expression) is RoutineSymbol { Intrinsic: var intrinsic }
                && (intrinsic == Intrinsic.SizeOf || intrinsic is Intrinsic.Length or Intrinsic.High or Intrinsic.Low && compilation.GetConstantValue(call) is not null))
                return true;
        return false;
    }

    /// <summary>
    /// A value parameter's argument of an interface type that the platform would retain for the call (RetainedRead), the
    /// interface converted to the parameter's or not: read through its place's address, borrowed, as dcc64 passes it, the
    /// routine holding it from its start where it uses it (HoldsInterfaceParameter). A record's or a static array's of the
    /// parameter's own type whose release runs code, in a place (a global, a local or a parameter, its address taken or not,
    /// an element, a field): read through the place's address too, borrowed, as dcc64 37.0 passes it by reference, the
    /// routine copying it at its start where it names it, so that its counted parts are not counted once more for the call
    /// (TO-DO-PAS "Native Pascal: A Value Record or Static Array Argument Counted Once More by the Caller"). A const
    /// parameter's argument that is the caller's hidden local an expanded inline routine writes, borrowed too
    /// (Lowerer.InlineCalls.cs' ExpandedLocalRead). A long string's or a byte string's given to a value or a const parameter
    /// of one, borrowed too, as dcc64 37.0 passes it, its routine holding a value parameter it names (Lowerer.Strings.cs'
    /// HoldsStringParameter) and a const one not at all. An interface's or a dynamic array's given to a const parameter of
    /// one, borrowed too, as dcc64 37.0 passes it, uncounted, a global's, a field's, an element's or a var parameter's alike,
    /// so that a routine that replaces what holds it may free it under the parameter, as Delphi's may (TO-DO-PAS "Native
    /// Pascal: A Global Given to a Const Parameter Without the Caller's Retain"). Any other argument as it was lowered.
    /// </summary>
    Expr BorrowedArgument(ParameterSymbol parameter, ExpressionSyntax argument, Expr lowered)
    {
        // A template's argument of a type parameter of values, by its argument's kind (Lowerer.Templates.cs).
        if (ValuedParameter(parameter.Type) is { } valued) return TemplateBorrowed(parameter, argument, lowered, valued);
        if (parameter.Modifier == ParameterModifier.Const && !PassedByReference(parameter) && ExpandedLocalRead(argument, lowered) is { } local) return local;
        if (parameter.Modifier is ParameterModifier.Value or ParameterModifier.Const && !PassedByReference(parameter) && IsCountedText(parameter.Type)
            && IsCountedText(TypeOf(argument)))
            return lowered is LocalRef && SymbolAt(argument) is VariableSymbol { VariableKind: VariableKind.Local } addressed && AddressTakenLocal(addressed)
                ? new Deref(new H.AddressOf(lowered)) { Span = lowered.Span } : BorrowedRead(lowered, argument);
        if (parameter.Modifier == ParameterModifier.Const && !PassedByReference(parameter) && TypeOf(argument) is { } constGiven
            && (IsInterfaceType(parameter.Type) && IsInterfaceType(constGiven) || IsDynamicArrayType(parameter.Type) && IsDynamicArrayType(constGiven)))
            return BorrowedRead(lowered, argument);
        if (parameter.Modifier != ParameterModifier.Value || PassedByReference(parameter)) return lowered;
        if (parameter.Type is { } copied && TypeRelations.Root(copied).TypeKind is TypeKind.Record or TypeKind.Array && !IsManaged(copied) && ReleaseRunsCode(copied)
            && TypeOf(argument) is { } given && (given == copied || TypeRelations.SameType(copied, given)) && Addressable(lowered))
            return new Deref(new H.AddressOf(lowered)) { Span = lowered.Span };
        if (!IsInterfaceType(parameter.Type) || !IsInterfaceType(TypeOf(argument))) return lowered;
        return BorrowedRead(lowered, argument);
    }

    /// <summary>Whether a type is a dynamic array's.</summary>
    static bool IsDynamicArrayType(TypeSymbol? type) => type is not null && TypeRelations.Root(type).TypeKind == TypeKind.DynamicArray;

    /// <summary>
    /// Whether a local variable's address is taken in its routine (@L, Addr(L)), so that the platform's lifetime lowering
    /// retains a read of it for the expression it is in, as a global's; a long string's or a byte string's given to a value or
    /// a const parameter is then read through its address, borrowed (BorrowedArgument), as dcc64 37.0 passes it, holding
    /// nothing for a const parameter (TO-DO-PAS "Native Pascal: What Section 16, Item 155 Still Lists of String Counts, as
    /// dcc64", its probes: P := @T; then TakeConst(T), StringRefCount 2 inside of a T shared once).
    /// </summary>
    bool AddressTakenLocal(VariableSymbol local)
    {
        if (local.Declaration?.FirstAncestorOrSelf<RoutineBodySyntax>() is not { } body) return false;
        foreach (var node in body.DescendantNodes<SyntaxNode>())
        {
            var operand = node switch
            {
                AddressOfExpressionSyntax address => address.Operand,
                InvocationExpressionSyntax { Arguments.Arguments: [var only] } call
                    when compilation.GetSymbol(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Addr } => only.Expression,
                _ => null,
            };
            if (operand is not null && WithoutParentheses(operand) is IdentifierNameSyntax name && ReferenceEquals(compilation.GetSymbol(name), local))
                return true;
        }
        return false;
    }

    /// <summary>
    /// A read of an interface that the platform would retain for the expression it is in (RetainedRead), converted to
    /// another interface or not: read through its place's address, borrowed; any other as it was lowered. A value
    /// parameter's argument (BorrowedArgument), and the reference an interface's method is called on (Lowerer.Interfaces.cs'
    /// InterfaceCall), which dcc64 37.0 does not count for the call (TO-DO-PAS "Native Pascal: An Interface's Method Called
    /// Through a Global or a Field Counted as dcc64's").
    /// </summary>
    Expr BorrowedRead(Expr lowered, ExpressionSyntax syntax)
    {
        if (lowered is H.Convert converted && RetainedRead(converted.Value, syntax))
            return converted with { Value = new Deref(new H.AddressOf(converted.Value)) { Span = converted.Value.Span } };
        return RetainedRead(lowered, syntax) ? new Deref(new H.AddressOf(lowered)) { Span = lowered.Span } : lowered;
    }

    /// <summary>
    /// Whether the platform's lifetime lowering retains a read of a place for the expression it is in: a global, an element,
    /// an object's field, a record's field in a place, or a parameter taken by reference (a var, an out or a [Ref] one).
    /// </summary>
    bool RetainedRead(Expr place, ExpressionSyntax argument) => place switch
    {
        GlobalRef or ArrayElement => true,
        FieldRef field when !structs.ContainsKey(field.Class) => true,
        FieldRef field => Addressable(field.Instance),
        ParamRef => SymbolAt(argument) is ParameterSymbol passed && (passed.Modifier is ParameterModifier.Var or ParameterModifier.Out || referencedParameters.Contains(passed)),
        _ => false,
    };

    /// <summary>Whether an expression is a place whose address can be taken: a variable, an element, a field of one, or a pointer's target.</summary>
    bool Addressable(Expr place) => place switch
    {
        LocalRef or ParamRef or GlobalRef or ArrayElement or Deref => true,
        FieldRef field when !structs.ContainsKey(field.Class) => true,
        FieldRef field => Addressable(field.Instance),
        _ => false,
    };
}

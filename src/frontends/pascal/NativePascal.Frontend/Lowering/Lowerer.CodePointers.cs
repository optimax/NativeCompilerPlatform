// A procedural type of native code laid out as Delphi's (TO-DO-PAS "Native Pascal: A Procedural Type Laid Out as a Code
// Pointer"). Delphi's plain procedural value is the address of a routine's code, 8 bytes, and Windows reads the hooks of
// its records so (Winapi.CommDlg's lpfnHook, Winapi.RichEdit's TEditStream.pfnCallback, packed as Windows' headers pack
// it). A record's field of a plain procedural type declared with a calling convention (stdcall, cdecl, pascal, winapi, as
// the Windows units declare their callbacks) whose parameters and result native code passes (integers, characters,
// Booleans, reals, pointers, var and out parameters, and as Delphi's Win64 code passes them records, static arrays, sets,
// Currencies, Comps, objects, strings, dynamic arrays, interfaces, procedural values, variants, open arrays and such
// results: TO-DO-PAS "Native Pascal: Code Pointers of Record Parameters" and "Native Pascal: The Address of a Routine of
// Strings and Interfaces", Lowerer.NativeDelegates.cs) is such a code pointer, a void*, in a record packed or not
// (IsCodeField): a routine assigned to it, or @ and its name, is its thunk's address (Lowerer.RoutineAddresses.cs), nil is
// nil, a Pointer (THook(P), @R.Hook := P, GetProcAddress) its bits, another such field its code; read as a value and
// called, it is the delegate that calls the code (Lowerer.NativeDelegates.cs); Assigned, = nil and comparisons with
// another such field or a routine compare the code; @R.Hook is the code, @@R.Hook the field's address. Every other
// procedural value (a variable, a parameter, a field of a type without a convention, of a method pointer or a reference to
// a routine) stays the platform's delegate, which holds what a variable may: a nested routine bound to its frame, a method,
// an exception raised through the call. A plain procedural value made at run time stored in such a field (R.Hook := P) is
// the code it holds, as @P gives it (Lowerer.Procedural.cs' PlainCode: its routine's thunk, or the address a delegate of
// native code was made of; TO-DO-PAS "Native Pascal: A Run-Time Procedural Value Stored in a Native Code Field"). Such a
// field given to a routine's or a procedural value's var or out parameter of its type goes through a temporary of the
// delegate, stored back as code after the call (CodeFieldArgument; TO-DO-PAS "Native Pascal: A Code Field Given to a
// Procedural Value's var Parameter"); a routine of the program's called through the field from Pascal is called through a
// delegate of its own code (CodeFieldValue), so an exception that leaves it goes to the caller, as Delphi's (TO-DO-PAS
// "Native Pascal: Procedural Variables Beside Code Pointers"); Windows calls it through its thunk, whose handler ends the
// program for an exception, as one that leaves a callback of Windows' does.
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>Whether each plain procedural type (by its root) is one of native code, which a record's field holds as a code pointer.</summary>
    readonly Dictionary<TypeSymbol, bool> codeTypes = [];

    /// <summary>Whether a field is a record's field of a procedural type of native code, a code pointer (IsCodeType).</summary>
    bool IsCodeField(FieldSymbol field) =>
        !field.IsClassVar && field.Container is TypeSymbol owner && TypeRelations.Root(owner).TypeKind == TypeKind.Record && IsCodeType(field.Type);

    /// <summary>
    /// Whether a type is a plain procedural type declared with a calling convention, stdcall, cdecl, pascal or winapi (not
    /// register, Pascal's own, nor safecall, which changes the signature), whose parameters and result a thunk and a delegate
    /// of native code both pass as Delphi's Win64 code passes them (NativeSignature): integers, characters, Booleans, reals
    /// and pointers by value, records, static arrays, sets, Currencies and Comps of uncounted values by value or const, as
    /// the integer of their bytes or their address, and such a record's result (TO-DO-PAS "Native Pascal: Code Pointers of
    /// Record Parameters"), objects, strings, dynamic arrays, interfaces, procedural values, variants and records holding
    /// counted references, open arrays and their results (TO-DO-PAS "Native Pascal: The Address of a Routine of Strings and
    /// Interfaces"), anything by reference.
    /// </summary>
    bool IsCodeType(TypeSymbol? type)
    {
        if (!IsPlainProcedural(type)) return false;
        var root = TypeRelations.Root(type!);
        if (codeTypes.TryGetValue(root, out var known)) return known;
        bool code = root.Signature is { Declaration: ProceduralTypeSyntax syntax }
            && syntax.Directives.Any(directive => directive.Keyword.Text.ToLowerInvariant() is "stdcall" or "cdecl" or "pascal" or "winapi")
            && Lower(root, syntax) is DelegateType lowered && NativeSignature(root, lowered) is not null;
        codeTypes[root] = code;
        return code;
    }

    /// <summary>The code field an expression names (R.Hook, Hook in a with statement or a method), without parentheses; null for any other.</summary>
    FieldSymbol? CodeFieldOf(ExpressionSyntax expression) =>
        WithoutParentheses(expression) is (IdentifierNameSyntax or MemberAccessExpressionSyntax) and var named && SymbolOf(named) is FieldSymbol field
        && IsCodeField(field) ? field : null;

    /// <summary>The code a code field holds where an expression is one, or @ of one (R.Hook, @R.Hook): its place's void*; null for any other.</summary>
    Expr? CodeOf(ExpressionSyntax expression)
    {
        var named = WithoutParentheses(expression);
        if (named is AddressOfExpressionSyntax { OperatorToken.Kind: SyntaxKind.AtToken } address) named = WithoutParentheses(address.Operand);
        return CodeFieldOf(named) is { } field ? FieldAccess(named, field) : null;
    }

    /// <summary>A code field read as a value of its type (CodeDelegate).</summary>
    Expr CodeFieldValue(Expr code, FieldSymbol field, SyntaxNode at) => CodeDelegate(code, field.Type!, at);

    /// <summary>
    /// A routine's code as a value of a plain procedural type, a code field's read as a value or the code a routine's address
    /// is given for a plain procedural parameter (Lowerer.RoutineAddresses.cs' AddressThunk): where the code is a routine's
    /// address that System recorded (a routine of the program's or of a unit's), a delegate of the routine as a variable
    /// holds it, made of the code System's _RoutineDelegateCode gives, so that a call calls the routine as a variable's call
    /// does and an exception that leaves it goes to the caller, as Delphi's (TO-DO-PAS "Native Pascal: Procedural Variables
    /// Beside Code Pointers"); else the delegate that calls the code (Windows', GetProcAddress's), nil for nil.
    /// </summary>
    Expr CodeDelegate(Expr code, TypeSymbol procedural, SyntaxNode at)
    {
        TakeProceduralCodes(at);
        var type = Lower(procedural, at);
        return Once(code, CodePointer, held => Once(SystemCall("_RoutineDelegateCode", held), CodePointer, own =>
            new Conditional(new Binary(BinaryOp.Ne, own, new Const(null, HType.Null)), new DelegateOf(own, new H.Convert(NullConstant, VoidPointer), type),
                NativeDelegate(held, procedural, at)) { Span = SpanOf(at) }));
    }

    /// <summary>
    /// A code field given to a var or an out parameter of its type, Delphi's place of the code (TO-DO-PAS "Native Pascal:
    /// Procedural Variables Beside Code Pointers"): a temporary of the type's delegate given the field's value before the
    /// call (CodeFieldValue), passed in the field's stead, and its code stored in the field after it (PlainCode, as R.Hook
    /// := P stores it), the field's place taken once.
    /// </summary>
    Expr CodeFieldArgument(ExpressionSyntax argument, FieldSymbol field, CallWrites writes)
    {
        var delegateType = Lower(field.Type!, argument);
        var slot = new LocalRef(Temporary("codeplace", new PointerType(CodePointer)));
        var temporary = new LocalRef(Temporary("code", delegateType));
        writes.Before.Add(new Assign(slot, new H.AddressOf(FieldAccess(WithoutParentheses(argument), field))));
        writes.Before.Add(new Assign(temporary, CodeFieldValue(new Deref(slot), field, argument)));
        writes.After.Add(new Assign(new Deref(slot), new H.Convert(PlainCode(temporary, delegateType, argument), CodePointer)));
        writes.After.Add(new Assign(temporary, new H.Convert(NullConstant, delegateType)));
        return temporary;
    }

    /// <summary>
    /// The code a value of a plain procedural type gives native code: nil as nil, a routine named (or @ and its name) as its
    /// thunk's address, the code of a code field, the bits of a Pointer cast to the type or of an untyped Pointer, the code a
    /// procedural value made at run time holds (PlainCode); null for any other value.
    /// </summary>
    Expr? CodeValue(ExpressionSyntax value, TypeSymbol type)
    {
        if (compilation.GetConstantValue(value) is NilValue) return new H.Convert(NullConstant, CodePointer);
        if (CodeOf(value) is { } code) return code;
        var named = WithoutParentheses(value);
        if (named is AddressOfExpressionSyntax address) named = WithoutParentheses(address.Operand);
        if (named is not InvocationExpressionSyntax && SymbolOf(named) is RoutineSymbol { Intrinsic: Intrinsic.None } routine
            && TypeRelations.Root(type).Signature is { } signature && OverloadOf(routine, signature, named) is { } chosen)
            return RoutineAddress(chosen, value, null);
        // THook(P): the Pointer's bits.
        if (named is InvocationExpressionSyntax { Arguments.Arguments: [var argument] } cast && SymbolOf(cast.Expression) is TypeSymbol castType
            && IsPlainProcedural(castType) && TypeOf(argument.Expression) is { } castFrom && TypeRelations.Root(castFrom).TypeKind == TypeKind.Pointer)
            return Coerce(LowerExpression(argument.Expression), castFrom, CodePointer, value);
        // An untyped Pointer, R.Hook := GetProcAddress(…).
        if (TypeOf(value) is { } untyped && TypeRelations.Root(untyped) is { TypeKind: TypeKind.Pointer, ElementType: null })
            return Coerce(LowerExpression(value), untyped, CodePointer, value);
        // A plain procedural value made at run time (R.Hook := P, a parameter's, an element's, a function's result): the code
        // it holds, as @P gives it (Lowerer.Procedural.cs' PlainCode), its routine's thunk or the address a delegate of
        // native code was made of (TO-DO-PAS "Native Pascal: A Run-Time Procedural Value Stored in a Native Code Field").
        if (TypeOf(value) is { } procedural && IsPlainProcedural(procedural))
            return new H.Convert(PlainCode(LowerExpression(value), Lower(procedural, value), value), CodePointer) { Span = SpanOf(value) };
        return null;
    }

    /// <summary>The code a code field is given: CodeValue's, refused for a procedural value made at run time.</summary>
    Expr StoredCode(ExpressionSyntax value, TypeSymbol type) =>
        CodeValue(value, type) ?? Refused(value, "a procedural value made at run time stored in a field of a procedural type of native code");

    /// <summary>R.Hook := V, or @R.Hook := P, of a code field: its code stored; null for another assignment.</summary>
    Stmt? AssignCode(AssignmentStatementSyntax assignment)
    {
        var target = WithoutParentheses(assignment.Target);
        bool address = target is AddressOfExpressionSyntax;
        if (target is AddressOfExpressionSyntax { Operand: var operand }) target = WithoutParentheses(operand);
        if (CodeFieldOf(target) is not { } field) return null;
        var code = address ? LowerTo(assignment.Value, SystemType("Pointer")) : StoredCode(assignment.Value, field.Type!);
        return new Assign(FieldAccess(target, field), code) { Span = SpanOf(assignment) };
    }

    /// <summary>
    /// A comparison of a code field (@R.Hook = nil, @R.Hook &lt;&gt; @S.Hook, @R.Hook = @Show, @R.Hook = P) with nil, another
    /// code field, a routine named or a pointer: their code compared, as Delphi compares the addresses; null where neither
    /// operand is a code field, the other operand is another procedural value, or Delphi calls an operand (a function's
    /// field without @, which the binder marks as called: Binder.Called).
    /// </summary>
    Expr? CodeFieldComparison(BinaryOp kind, BinaryExpressionSyntax binary)
    {
        if (compilation.GetImplicitCall(binary.Left) is not null || compilation.GetImplicitCall(binary.Right) is not null) return null;
        var left = CodeOf(binary.Left);
        var right = CodeOf(binary.Right);
        if (left is null && right is null) return null;
        var other = left is null ? binary.Left : binary.Right;
        if (compilation.GetConstantValue(other) is NilValue) return new Binary(kind, left ?? right!, new Const(null, HType.Null)) { Span = SpanOf(binary) };
        var field = CodeFieldOf(left is null ? WithoutAddress(binary.Right) : WithoutAddress(binary.Left))!;
        var named = WithoutAddress(other);
        var code = left is not null && right is not null ? right
            : named is not InvocationExpressionSyntax && SymbolOf(named) is RoutineSymbol ? CodeValue(other, field.Type!)
            : ProceduralOperand(other) is null && TypeOf(other) is { } pointer && TypeRelations.Root(pointer).TypeKind == TypeKind.Pointer
                ? Coerce(LowerExpression(other), pointer, CodePointer, other)
            : null;
        if (code is null) return null;
        return new Binary(kind, left ?? code, right ?? code) { Span = SpanOf(binary) };
    }

    /// <summary>An expression without the parentheses around it and an @ before it.</summary>
    static ExpressionSyntax WithoutAddress(ExpressionSyntax expression)
    {
        var inner = WithoutParentheses(expression);
        return inner is AddressOfExpressionSyntax address ? WithoutParentheses(address.Operand) : inner;
    }
}

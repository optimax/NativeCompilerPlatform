// Calls (TO-DO-PAS "Native Pascal: Expressions, Overloads and Conversions"): a routine's call, a method's, a procedural
// value's; the overload chosen among a name's routines by its arguments. Each argument costs what its conversion to its
// parameter costs (Symbols\Conversions.cs): a var or out argument must be a variable of the identical type, an open
// array takes an array of its elements' type, a bracketed list of them or a single one, array of const any list, a
// procedural parameter a routine of its signature, and a parameter left out its default; an integer constant beyond an
// integer parameter's type is taken after every other conversion, cut to the type with W1012, as dcc64 37.0 passes it
// (TO-DO-PAS "Native Pascal: W1012 for an Integer Constant Beyond Every Overload's Range"). A generic routine called without
// type arguments is its instance for those its arguments give, not a candidate where they break its constraints. The
// overload no other beats is chosen (Beats: by the worst kind of its conversions, then by their classes, then by the
// conversions themselves, as dcc64 37.0 ranks them), of several such that rank alike the nearest class's method (Best),
// then a routine rather than a generic routine's instance, as DCC's (TInterlocked.CompareExchange(O, O, O) of a TObject
// calls its TObject overload, not its generic one's instance for TObject); E2251 where that leaves several, the first of
// them then the call's, as dcc64 37.0 goes on. An argument
// beyond the most parameters the routines have is E2034, and the call resolved without it, as dcc64 37.0 resolves it
// (TO-DO-PAS "Native Pascal: E2034 for Too Many Arguments"). Where no overload takes the arguments: E2250, one routine
// declared overload alone too (Overloaded), or for a routine that is not overloaded each wrong argument's error (E2010,
// E2033, E2036, E2192, E2197, E1012), argument by argument after its own diagnostics, then its count's (E2035), through
// dcc64's flood control (ResolveAlone; Binder.cs, Flood).
// A parameter or argument of a type the binder cannot know (a type
// parameter's, a generic type's) takes anything, and nothing is reported on it.
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Lowering;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

/// <summary>An argument as bound: its expression, and a bracketed list's elements one by one (an open array's, a set's).</summary>
internal readonly record struct Argument(ExpressionSyntax Syntax, ExpressionInfo Info, List<ExpressionInfo>? Elements)
{
    /// <summary>The diagnostics reported while it was bound, held until the call reports them with its checks (Binder.Release).</summary>
    public List<HeldDiagnostic>? Held { get; init; }
}

/// <summary>
/// A diagnostic held (Binder.Holding), with where dcc64 37.0's reading of the source had got to when it found it, a position
/// in its source; an E2251's related methods' lines (E2494), which dcc64 gives where its flood control leaves the E2251 out
/// (Binder.Pass). One of a CountOnly above 0 is no diagnostic to report, but errors dcc64 counts toward its limit there
/// (Binder.CountAt). A FloodLine of 0 or more is the line its flood control counts it on, at FloodColumn, where that is not
/// its position's: a true constant's E2004, on its name's line at the column of the token after its value, a class's or a
/// record's constant's at its name's (Binder's AfterConstantValue).
/// </summary>
internal readonly record struct HeldDiagnostic(AsterDiagnostic Diagnostic, int Position, IReadOnlyList<AsterDiagnostic>? Related = null,
    int CountOnly = 0, int FloodLine = -1, int FloodColumn = 0);

internal enum ArgumentError { None, Incompatible, VarTypes, VariableRequired, Range, ConstElement, NotEnough, Guid, OpenConstant, OpenVariable }

/// <summary>What a procedure's call or a routine's name is where a value is wanted (Binder.ProcedureValueOf).</summary>
internal enum ProcedureValue { None, NoValue, NotEnough }

internal sealed partial class Binder
{
    /// <summary>Whether a routine's name is a method pointer's value: a method's or a class method's that is not static.</summary>
    static bool IsMethodValue(RoutineSymbol routine) => routine.Container is TypeSymbol && !routine.IsStatic;

    /// <summary>
    /// Whether an operand of @ or Addr names a method that is not static through a value (an object, Self, a class
    /// reference, a record, a with statement's object, its bare name in a method), which dcc64 37.0 refuses wherever it
    /// goes (E2036); named through its type (@TFoo.Method) it is the method's code (TO-DO-PAS "Native Pascal: E2036 for an
    /// Object's Method's Address Given to a Procedural Parameter").
    /// </summary>
    bool MethodNamedThroughValue(ExpressionSyntax operand, ExpressionInfo info) =>
        !info.IsError && info.Candidates is { } methods && methods.Any(IsMethodValue)
        && operand is IdentifierNameSyntax or MemberAccessExpressionSyntax && !NamedThroughType(operand);

    /// <summary>
    /// dcc64 37.0's error for an operand of @ or Addr that names a System routine whose address it takes not (TO-DO-PAS
    /// "Native Pascal: @ of a System Routine or a Type and @ as No Use, as dcc64", its probes): E2036 for Eof, Eoln, SeekEof,
    /// SeekEoln, Write, WriteLn, Read, ReadLn, Exit, Halt, RunError, Pi and ReturnAddress (@Eof, @System.WriteLn, Addr(Pi),
    /// @Eof + 1 E2036 alone), E2078 for Fail; null for any other operand. Those that want their parentheses are
    /// FunctionWithoutArguments' and IntrinsicProcedureWithoutArguments'.
    /// </summary>
    Func<SourceText, TextSpan, AsterDiagnostic>? SystemRoutineAddressError(ExpressionSyntax operand, ExpressionInfo info)
    {
        if (info.IsError || operand is not (IdentifierNameSyntax or MemberAccessExpressionSyntax) || info.Symbol is not RoutineSymbol routine) return null;
        if (routine.Intrinsic == Intrinsic.Fail) return BindingErrors.FailOutsideObjectConstructor;
        return routine.Intrinsic is Intrinsic.Eof or Intrinsic.Eoln or Intrinsic.SeekEof or Intrinsic.SeekEoln or Intrinsic.Write or Intrinsic.WriteLn
                or Intrinsic.Read or Intrinsic.ReadLn or Intrinsic.Exit or Intrinsic.Halt or Intrinsic.RunError or Intrinsic.Pi
            || routine.Intrinsic == Intrinsic.None && routine.Container == compilation.System && routine.Name.Equals("ReturnAddress", StringComparison.OrdinalIgnoreCase)
            ? BindingErrors.VariableRequired : null;
    }

    /// <summary>
    /// dcc64 37.0's error for an operand of @ or Addr that is a routine's name in parentheses (@(Q), @(O.M), Addr((Q))),
    /// which it reads as the routine's call (TO-DO-PAS "Native Pascal: @ of a Parenthesized Method and of a Helper's
    /// Method"): E2035 where none of its overloads is called without arguments, which for a routine of source the
    /// parentheses' binding has reported first, E2250 for overloads (Binder.Bodies.cs, BindExpressionCore); E2076 where
    /// the one that is, is an instance method named through its type (TFoo.M, TRec.M); else E2036, a call being no
    /// variable. A procedural value in
    /// parentheses (@(P), @(M), Addr((F))) is its call too (TO-DO-PAS "Native Pascal: A Procedural Variable Beside an
    /// Operator as dcc64"): E2035 for one of parameters, else E2036, but none where that call gives a plain procedural value
    /// or a method pointer (ResultCalledInParentheses). Null for any other operand.
    /// </summary>
    Func<SourceText, TextSpan, AsterDiagnostic>? ParenthesizedRoutineError(ExpressionSyntax operand, ExpressionInfo info)
    {
        if (info.IsError || operand is not ParenthesizedExpressionSyntax) return null;
        if (ResultCalledInParentheses(operand, info)) return null;
        if (info.ParenthesizedRoutines is null && ProceduralValueSignature(operand, info) is { } signature)
            return signature.Parameters.Count > 0 ? BindingErrors.NotEnoughParameters : BindingErrors.VariableRequired;
        if (info.ParenthesizedRoutines is not { } routines) return null;
        if (routines.FirstOrDefault(routine => RequiredParameters(routine) == 0) is not { } called) return BindingErrors.NotEnoughParameters;
        if (IsMethodValue(called) && !called.IsClassMethod && called.RoutineKind != RoutineKind.Constructor && NamedThroughType(WithoutParentheses(operand)))
            return BindingErrors.InstanceMethodThroughType;
        return ProceduralResultInParentheses(operand, info) ? null : BindingErrors.VariableRequired;
    }

    /// <summary>
    /// Whether an operand of @ or Addr is a function's result of a plain procedural type or a method pointer in parentheses,
    /// its name or its call (@(GetP), @(GetP()), Addr((GetN)), @(TFoo.CGetP)), which dcc64 37.0 takes as the code the result
    /// holds, as @P of a variable (TO-DO-PAS "Native Pascal: @ of a Parenthesized Function of a Procedural Result"): not a
    /// method's named through a value or by its bare name (@(O.GetP), E2036 as @O.M is), nor a reference to a routine's
    /// result (@(GetR), E2036).
    /// </summary>
    bool ProceduralResultInParentheses(ExpressionSyntax operand, ExpressionInfo info)
    {
        if (operand is ParenthesizedExpressionSyntax && compilation.GetImplicitCall(operand) is not null) return true;
        if (info.IsError || operand is not ParenthesizedExpressionSyntax || info.Type is not { } type
            || TypeRelations.Root(type) is not { TypeKind: TypeKind.Procedural, IsReference: false }) return false;
        var inner = WithoutParentheses(operand);
        var callee = inner is InvocationExpressionSyntax { Expression: var named } ? WithoutParentheses(named) : inner;
        var calleeSymbol = inner is InvocationExpressionSyntax ? compilation.GetSymbol(callee is MemberAccessExpressionSyntax member ? member.Name : callee) : null;
        // @(FP()), @(FPX(1)), @(RP()) of a procedural value's call: its result's code (TO-DO-PAS "Native Pascal: @(FP) of a
        // Function Variable's Procedural Result").
        if (inner is InvocationExpressionSyntax && calleeSymbol is not (RoutineSymbol or TypeSymbol) && compilation.GetType(callee) is { } calleeType
            && TypeRelations.Root(calleeType).TypeKind == TypeKind.Procedural) return true;
        var called = inner is InvocationExpressionSyntax ? calleeSymbol as RoutineSymbol : info.ParenthesizedRoutines?.FirstOrDefault(routine => RequiredParameters(routine) == 0);
        if (called is not { ReturnType: not null, Intrinsic: Intrinsic.None } || called.RoutineKind == RoutineKind.Constructor) return false;
        return !(IsMethodValue(called) && (callee is not MemberAccessExpressionSyntax || !NamedThroughType(callee)));
    }

    /// <summary>
    /// Whether an operand of @ or Addr is a procedural value in parentheses whose call without arguments gives a plain
    /// procedural value or a method pointer, which dcc64 37.0 calls and takes the code of (TO-DO-PAS "Native Pascal: @(FP) of
    /// a Function Variable's Procedural Result"): a variable's, a field's or a parameter's of a function type (@(FP),
    /// Addr((FP)), @(RP) of a reference to one, @(FPD) of defaults only), and a method's result named through a value or by
    /// its bare name (@(O.GetGP), @(O.GetFP())), which is called first, as it is wherever it gives a value. The call is
    /// marked for the lowering (PascalCompilation.GetImplicitCall; Lowerer.MethodPointers.cs' ResultCode), the operand's
    /// type recorded as the result's.
    /// </summary>
    bool ResultCalledInParentheses(ExpressionSyntax operand, ExpressionInfo info)
    {
        if (info.IsError || operand is not ParenthesizedExpressionSyntax || info.Type is not { } type) return false;
        if (compilation.GetImplicitCall(operand) is not null) return true;
        RoutineSymbol? signature;
        if (info.ParenthesizedRoutines is null) signature = ProceduralValueSignature(operand, info);
        else
        {
            var named = WithoutParentheses(operand);
            signature = info.ParenthesizedRoutines.FirstOrDefault(routine => RequiredParameters(routine) == 0) is { } called && IsMethodValue(called)
                && (named is not MemberAccessExpressionSyntax || !NamedThroughType(named))
                && TypeRelations.Root(type) is { TypeKind: TypeKind.Procedural, Signature: { } result } ? result : null;
        }
        if (signature is null || RequiredParameters(signature) > 0 || signature.ReturnType is not { } code
            || TypeRelations.Root(code) is not { TypeKind: TypeKind.Procedural, IsReference: false }) return false;
        compilation.MarkImplicitCall(operand, type);
        compilation.Record(operand, code, null);
        return true;
    }

    /// <summary>
    /// dcc64 37.0's error for a routine given to a procedural type, null where the type takes it (TO-DO-PAS "Native Pascal:
    /// E2009 for Procedural Values of Another Signature" and "Native Pascal: E2010 for a Method's Procedural Result
    /// Assigned"): the first of these that differs, in dcc64's order: the calling convention (E2009), the result (E2010,
    /// naming a method 'Procedure of object', a routine and an instance method named through its type, TFoo.Click,
    /// 'Procedure', so that F := O.GetF of a method's procedural result is E2010), a method against a regular routine (E2009,
    /// the type's kind named first), the parameters' count, a default one's included, or their modifiers (E2009 'Parameter
    /// lists differ'), an instance method named through its type to a method pointer or a reference (E2010 'Procedure'),
    /// then the parameters' types (E2010). A reference to type takes a method and a routine alike, and reports each other
    /// difference as E2010. A precompiled unit's routine named 'Procedure' is named by its unit and its name instead
    /// (PrecompiledName: F := Randomize 'TFunc0' and 'Randomize', M := TObject.Free 'TMeth' and 'TObject.Free'). A type of
    /// no name of its own (F: function: Integer, M: procedure(A: Integer) of object) is named as a value of it is, 'Procedure'
    /// or 'Procedure of object', and an E2010 for a result or a parameter names the first results' or parameters' types that
    /// differ, as ProceduralTypeError's does (F := GiveS 'Integer' and 'string', F := NoResult 'Integer' and 'procedure,
    /// untyped pointer or untyped parameter'; TO-DO-PAS "Native Pascal: E2010's Procedure for a Procedural Type, and a
    /// Constant String's Character Given to an Untyped Parameter, as dcc64", its probes).
    /// </summary>
    Func<SourceText, TextSpan, AsterDiagnostic>? ProceduralValueError(TypeSymbol target, RoutineSymbol routine, bool throughType)
    {
        var procedural = TypeRelations.Root(target);
        if (procedural.Signature is not { } signature) return null;
        bool method = IsMethodValue(routine);
        bool instanceThroughType = method && throughType && !routine.IsClassMethod;
        bool anonymous = target.Name.Length == 0 && !procedural.IsReference;
        var name = anonymous ? TypeRelations.MessageName(target) : TypeRelations.DisplayName(target);
        var routineName = RoutineValueName(routine, throughType);
        Func<SourceText, TextSpan, AsterDiagnostic> incompatible = (s, t) => BindingErrors.IncompatibleTypes(s, t, name, routineName);
        Func<SourceText, TextSpan, AsterDiagnostic> Differ(string reason) =>
            procedural.IsReference ? incompatible : (s, t) => BindingErrors.IncompatibleProcedural(s, t, reason);
        Func<SourceText, TextSpan, AsterDiagnostic> Parts(TypeSymbol? a, TypeSymbol? b) => anonymous ? ProceduralPartsError(a, b) : incompatible;
        if (DeclaredConvention(signature) is { } expected && DeclaredConvention(routine) is { } given && expected != given)
            return Differ("Calling conventions differ");
        if (!TypeRelations.SameOverloadType(signature.ReturnType, routine.ReturnType)) return Parts(signature.ReturnType, routine.ReturnType);
        if (!procedural.IsReference && procedural.IsMethodPointer != method)
            return Differ(procedural.IsMethodPointer ? "method pointer and regular procedure" : "regular procedure and method pointer");
        if (signature.Parameters.Count != routine.Parameters.Count || signature.Arity != routine.Arity) return Differ("Parameter lists differ");
        for (int i = 0; i < signature.Parameters.Count; i++)
        {
            var x = signature.Parameters[i].Modifier;
            var y = routine.Parameters[i].Modifier;
            if (x != y && !(x is ParameterModifier.Const or ParameterModifier.ConstRef && y is ParameterModifier.Const or ParameterModifier.ConstRef))
                return Differ("Parameter lists differ");
        }
        // NativeInt as Int64 and NativeUInt as UInt64, a TArray<NativeInt>'s result as a TArray<Int64>'s too (TypeRelations.
        // SameOverload, SameOverloadType), as dcc64 37.0 takes them on Win64 (TO-DO-PAS "Native Pascal: NativeInt as Int64 in
        // Signatures"), which the lowering gives through a thunk where the two delegates differ (Lowerer.Procedural.cs'
        // Win64Thunk; TO-DO-PAS "Native Pascal: A Routine Given to a Procedural Type That Names NativeInt's Other Type").
        // A parameter's type that differs comes before an instance method named through its type, as dcc64 reports a type of
        // no name of its own (M := TC.TakeS 'Integer' and 'string'), where both are the same E2010 of a named one.
        bool same = TypeRelations.SameOverload(signature, routine);
        for (int i = 0; !same && i < signature.Parameters.Count; i++)
            if (!TypeRelations.SameOverloadType(signature.Parameters[i].Type, routine.Parameters[i].Type))
                return Parts(signature.Parameters[i].Type, routine.Parameters[i].Type);
        if (instanceThroughType && (procedural.IsMethodPointer || procedural.IsReference)) return incompatible;
        return same ? null : incompatible;
    }

    /// <summary>
    /// dcc64 37.0's E2010 for a procedural type of no name of its own against a routine or a procedural value of another
    /// signature: the first results' or parameters' types that differ, an open array's elements, no result and an untyped
    /// parameter 'procedure, untyped pointer or untyped parameter' (ProceduralValueError, ProceduralTypeError).
    /// </summary>
    static Func<SourceText, TextSpan, AsterDiagnostic> ProceduralPartsError(TypeSymbol? a, TypeSymbol? b)
    {
        if (a is { TypeKind: TypeKind.OpenArray, ElementType: var elementA } && b is { TypeKind: TypeKind.OpenArray, ElementType: var elementB })
            (a, b) = (elementA, elementB);
        static string Part(TypeSymbol? type) => type is null ? "procedure, untyped pointer or untyped parameter" : TypeRelations.MessageName(type);
        string first = Part(a), second = Part(b);
        return (s, t) => BindingErrors.IncompatibleTypes(s, t, first, second);
    }

    /// <summary>
    /// dcc64 37.0's error for a procedural value given to a procedural type (P1 := P2, A[0] := P2, TakeP(P2)), null where the
    /// type takes it, or where either is no procedural type or the value is a reference given to a plain one (TO-DO-PAS
    /// "Native Pascal: A Procedural Value of Another Signature, E2010 Naming Its Parameter Types or E2009, as dcc64", its
    /// probes): the first of these that differs, in ProceduralValueError's order: the calling convention (E2009, PS := PI of
    /// a stdcall one, of two named types too), the result (E2010), a method pointer against a regular procedure (E2009, the
    /// type's kind named first), the parameters' count or their modifiers (E2009 'Parameter lists differ', a named type
    /// beside one of no name too), then the parameters' types (E2010). Where neither type has a name of its own, an E2010
    /// names the first results or parameters' types that differ (FI := FB, PI := PB 'Integer' and 'Byte', an open array's
    /// elements, no result and an untyped parameter 'procedure, untyped pointer or untyped parameter'); where either has
    /// one, the two types ('TPI' and 'Procedure'). A reference to type reports each difference as E2010 naming the two types.
    /// </summary>
    Func<SourceText, TextSpan, AsterDiagnostic>? ProceduralTypeError(TypeSymbol target, TypeSymbol value)
    {
        var x = TypeRelations.Root(target);
        var y = TypeRelations.Root(value);
        if (x is not { TypeKind: TypeKind.Procedural, Signature: { } expected } || y is not { TypeKind: TypeKind.Procedural, Signature: { } given }
            || y.IsReference && !x.IsReference)
            return null;
        string targetName = TypeRelations.MessageName(target), valueName = TypeRelations.MessageName(value);
        Func<SourceText, TextSpan, AsterDiagnostic> incompatible = (s, t) => BindingErrors.IncompatibleTypes(s, t, targetName, valueName);
        Func<SourceText, TextSpan, AsterDiagnostic> Differ(string reason) =>
            x.IsReference ? incompatible : (s, t) => BindingErrors.IncompatibleProcedural(s, t, reason);
        bool named = target.Name.Length > 0 || value.Name.Length > 0;
        Func<SourceText, TextSpan, AsterDiagnostic> Parts(TypeSymbol? a, TypeSymbol? b) => named || x.IsReference ? incompatible : ProceduralPartsError(a, b);
        if (DeclaredConvention(expected) is { } wanted && DeclaredConvention(given) is { } has && wanted != has) return Differ("Calling conventions differ");
        if (!TypeRelations.PassesAlike(expected.ReturnType, given.ReturnType)) return Parts(expected.ReturnType, given.ReturnType);
        if (!x.IsReference && x.IsMethodPointer != y.IsMethodPointer)
            return Differ(x.IsMethodPointer ? "method pointer and regular procedure" : "regular procedure and method pointer");
        if (expected.Parameters.Count != given.Parameters.Count || expected.Arity != given.Arity) return Differ("Parameter lists differ");
        for (int i = 0; i < expected.Parameters.Count; i++)
        {
            var a = expected.Parameters[i].Modifier;
            var b = given.Parameters[i].Modifier;
            if (a != b && !(a is ParameterModifier.Const or ParameterModifier.ConstRef && b is ParameterModifier.Const or ParameterModifier.ConstRef))
                return Differ("Parameter lists differ");
        }
        for (int i = 0; i < expected.Parameters.Count; i++)
            if (!TypeRelations.PassesAlike(expected.Parameters[i].Type, given.Parameters[i].Type)) return Parts(expected.Parameters[i].Type, given.Parameters[i].Type);
        return null;
    }

    /// <summary>
    /// A routine's name given as a value, as dcc64 37.0 names it in E2010 (ProceduralValueError, Binder.Generics.cs'
    /// Incompatible): a method's 'Procedure of object', but an instance method's named through its type, a precompiled unit's
    /// routine by its name (PrecompiledName: 'Randomize', 'TObject.Create'), any other 'Procedure', a function's too.
    /// </summary>
    string RoutineValueName(RoutineSymbol routine, bool throughType)
    {
        bool method = IsMethodValue(routine);
        return method && !(throughType && !routine.IsClassMethod) ? "Procedure of object" : PrecompiledName(routine) ?? "Procedure";
    }

    /// <summary>
    /// The first routine an argument names by its name alone, not called (TakeF(Five), TakeF(O.M)), else null: a call, a
    /// parenthesized name (its call) and @'s operand name none.
    /// </summary>
    static RoutineSymbol? NamedRoutine(Argument argument) =>
        argument.Info.Candidates is [var first, ..] && argument.Syntax is not (InvocationExpressionSyntax or ParenthesizedExpressionSyntax)
        && WithoutParentheses(argument.Syntax) is not AddressOfExpressionSyntax ? first : null;

    /// <summary>
    /// The overloads of a routine's name a procedural type takes one of: a method's those of the type that declares the first
    /// found, not its ancestors', which its call without parentheses takes too (M := B.Get of TB's Get(N) beside TA's Get is
    /// dcc64 37.0's E2010 'TGetter' and 'Procedure of object', where S := B.Get calls TA's; TO-DO-PAS "Native Pascal: An
    /// Overloaded Routine Named Without Parentheses Where Its First Overload Takes Parameters"); a standalone routine's all,
    /// a used unit's too.
    /// </summary>
    static List<RoutineSymbol> ProceduralCandidates(IReadOnlyList<RoutineSymbol> candidates)
    {
        var taken = new List<RoutineSymbol>();
        var nearest = candidates.Count > 0 ? candidates[0].Container as TypeSymbol : null;
        foreach (var routine in candidates)
            if (nearest is null || routine.Container == nearest) taken.Add(routine);
        return taken;
    }

    /// <summary>
    /// dcc64 37.0's error for an argument that names routines a procedural parameter takes none of (ProceduralValueError, of
    /// the first), else null; a routine's address is an untyped Pointer.
    /// </summary>
    Func<SourceText, TextSpan, AsterDiagnostic>? ProceduralArgumentError(TypeSymbol parameter, Argument argument) =>
        argument.Info.Candidates is [var first, ..] && argument.Syntax is not InvocationExpressionSyntax
        && WithoutParentheses(argument.Syntax) is not AddressOfExpressionSyntax
        && TypeRelations.Root(parameter) is { TypeKind: TypeKind.Procedural, Signature: not null }
            ? ProceduralValueError(parameter, first, NamedThroughType(WithoutParentheses(argument.Syntax))) : null;

    /// <summary>
    /// dcc64 37.0's E2094 for a nested routine's name that a plain procedural type takes, a routine Delphi gives no procedural
    /// value (TO-DO-PAS "Native Pascal: E2094 for a Nested Routine Given as a Procedural Value"): F := Local, FF := InM in a
    /// method, Result := L2 of a function of TF, TakeF(Local), TakeFs([Local]) of an open array of TF, AP := [LocalP] of a
    /// TArray&lt;TP&gt;; a reference to type takes it (RF := Local, TakeRF(Local)), with E2555 at the outermost routine's end
    /// (NestedRoutineCaptured), @Local is an untyped Pointer, (Local) its call. Null for any other value, and where the type takes none of the routines (ProceduralValueError's).
    /// </summary>
    Func<SourceText, TextSpan, AsterDiagnostic>? NestedRoutineError(TypeSymbol target, ExpressionSyntax syntax, ExpressionInfo info)
    {
        if (info.IsError || info.Candidates is not { } routines || syntax is not IdentifierNameSyntax
            || TypeRelations.Root(target) is not { TypeKind: TypeKind.Procedural, Signature: not null, IsReference: false })
            return null;
        var taken = ProceduralCandidates(routines).FirstOrDefault(routine => ProceduralValueError(target, routine, false) is null);
        if (taken?.Container is not RoutineSymbol) return null;
        var name = taken.Name;
        return (s, t) => BindingErrors.LocalRoutineAssigned(s, t, name);
    }

    /// <summary>
    /// A nested routine's name a reference to type takes (RF := Local, TakeRF(Local), TakeRFs([Local])): E2555 for it at the
    /// end of the outermost routine around it, whether or not it uses what is around it, the first so once, where no error
    /// has been reported then (EndOfRoutine), as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2555 for a Nested Routine
    /// Given to a reference to Type"); a record's method, for the variable the place it is named on starts with
    /// (Binder.Bodies.cs' RecordMethodCaptured). Nothing for any other value, or where the type takes none of the routines.
    /// </summary>
    void NestedRoutineCaptured(TypeSymbol target, ExpressionSyntax syntax, ExpressionInfo info)
    {
        if (info.IsError || info.Candidates is not { } routines
            || TypeRelations.Root(target) is not { TypeKind: TypeKind.Procedural, Signature: not null, IsReference: true })
            return;
        var taken = ProceduralCandidates(routines).FirstOrDefault(routine => ProceduralValueError(target, routine, false) is null);
        if (taken is null) return;
        if (syntax is not IdentifierNameSyntax || taken.Container is not RoutineSymbol around)
        {
            RecordMethodCaptured(syntax, taken);
            return;
        }
        while (around.Container is RoutineSymbol outer) around = outer;
        capturedAtEnd.TryAdd(around, taken.Name);
    }

    /// <summary>
    /// E2094 for a nested routine's name given to a procedural parameter of the routine a call chose (NestedRoutineError),
    /// E2555 at its outermost routine's end for one given to a reference to type (NestedRoutineCaptured).
    /// </summary>
    void NestedRoutineArgument(ParameterSymbol parameter, Argument argument)
    {
        if (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out || parameter.Type is not { } target) return;
        if (NestedRoutineError(target, argument.Syntax, argument.Info) is { } nested) ReportArgument(argument.Syntax, nested);
        else NestedRoutineCaptured(target, argument.Syntax, argument.Info);
    }

    /// <summary>How many parameters a call must give: those before the first with a default.</summary>
    static int RequiredParameters(RoutineSymbol routine)
    {
        int count = 0;
        foreach (var parameter in routine.Parameters)
        {
            if (parameter.DefaultValue is not null) break;
            count++;
        }
        return count;
    }

    /// <summary>
    /// Whether a value is nil given to a type parameter that takes no nil, one of no class, constructor, class's or
    /// interface's constraint (a TBox&lt;T&gt;'s T, a record's T), which dcc64 37.0 refuses, E2010 'T' and 'Pointer' (TO-DO-PAS
    /// "Native Pascal: E2010 for nil Given to a Result of an Unconstrained Type Parameter", its probes: Result := nil, L :=
    /// nil, F := nil, Put(nil) in a TBox&lt;T&gt;'s method), though npas takes any other value given to one (IsOpenType).
    /// </summary>
    static bool NilRefusedBy(TypeSymbol? target, ExpressionInfo value) =>
        target is { TypeKind: TypeKind.TypeParameter, BaseType: null, Interfaces.Count: 0 } parameter
        && (parameter.Constraints & (TypeConstraints.Class | TypeConstraints.Constructor)) == 0
        && value.Type is { } type && TypeRelations.Root(type).TypeKind == TypeKind.Nil;

    /// <summary>
    /// Whether a type is a type parameter of the generic routine or type whose body is being bound, or of one around it (a
    /// TBox&lt;T&gt;'s T in its methods, a generic method's own T, an enclosing routine's in an anonymous method); not one that a
    /// member of another generic type keeps unsubstituted.
    /// </summary>
    bool IsOwnTypeParameter(TypeSymbol? type)
    {
        if (type is not { TypeKind: TypeKind.TypeParameter }) return false;
        for (Symbol? current = routineBeingBound; current is not null; current = current.Container)
            if (current is RoutineSymbol routine && routine.TypeParameters.Contains(type) || current is TypeSymbol owner && owner.TypeParameters.Contains(type))
                return true;
        return false;
    }

    /// <summary>Whether a type parameter is one of the class constraint, a class's or interfaces', which takes nil (NilRefusedBy).</summary>
    static bool IsReferenceConstrained(TypeSymbol parameter) =>
        parameter.Constraints.HasFlag(TypeConstraints.Class) || parameter.BaseType is not null || parameter.Interfaces.Count > 0;

    /// <summary>
    /// Whether a type parameter takes a value of a type given it in a generic body, as dcc64 37.0 checks it (TO-DO-PAS "Native
    /// Pascal: Values Given to a Type Parameter in a Generic Body, as dcc64", its probes): one of the class constraint, a
    /// class's or interfaces' an untyped Pointer alone (nil too, NilRefusedBy), not an object, an interface nor a typed
    /// pointer; one of the record constraint an ordinal's, a real's, a set's and a record's, not a string's, an array's, a
    /// pointer's, a procedural value's or a Variant's; one of the constructor constraint alone any but a record's and an
    /// interface's; an unconstrained one none (TObject as a constraint, E2510, leaves one so).
    /// </summary>
    static bool TypeParameterTakes(TypeSymbol parameter, TypeKind kind, TypeSymbol? type)
    {
        if (IsReferenceConstrained(parameter)) return kind == TypeKind.Pointer && type is { ElementType: null };
        if (parameter.Constraints.HasFlag(TypeConstraints.Record))
            return kind is TypeKind.Integer or TypeKind.Char or TypeKind.Boolean or TypeKind.Enumeration or TypeKind.Subrange or TypeKind.Real
                or TypeKind.Set or TypeKind.Record;
        return parameter.Constraints.HasFlag(TypeConstraints.Constructor) && kind is not (TypeKind.Record or TypeKind.Interface);
    }

    /// <summary>
    /// The name dcc64 37.0 gives in E2010 a value assigned in a generic body to a value of its own type parameter that does
    /// not take it (TypeParameterTakes; L := 0, Result := 'a', F := O of a TBox&lt;T&gt;'s T, CheckValueFor), null where it is
    /// taken or npas does not know the value's type: a bracketed list and a procedure's call 'procedure, untyped pointer or
    /// untyped parameter', whatever the constraint; a procedure's name or a procedural value of a procedure as
    /// ProcedureNamedAlone names it ('Procedure', 'Procedure of object', 'TProcV'), which the constructor constraint alone
    /// takes; a function's name or procedural value as its call's result; any other value as ValueTypeName names it
    /// ('Integer', 'string', 'Double', 'class of TBase'). nil is NilRefusedBy's.
    /// </summary>
    string? TypeParameterRefusal(TypeSymbol target, ExpressionInfo value, SyntaxNode at)
    {
        if (value.IsError || at is not ExpressionSyntax syntax || !IsOwnTypeParameter(target)) return null;
        if (WithoutParentheses(syntax) is SetConstructorSyntax || value.IsProcedureCall) return ProcedureValueName;
        if (ProcedureNamedAlone(syntax, value) is { } procedureName)
            return target.Constraints.HasFlag(TypeConstraints.Constructor) && !IsReferenceConstrained(target) ? null : procedureName;
        if (ProcedureValueOf(syntax, value) != ProcedureValue.None) return null;
        var given = ClassNameReference(value) ?? (value.IsType ? null : CallableResult(syntax, value) ?? value.Type);
        if (given is null || IsOpenType(given) || TypeRelations.Root(given) is { TypeKind: TypeKind.Nil } || TypeParameterTakes(target, TypeRelations.Root(given).TypeKind, TypeRelations.Root(given)))
            return null;
        return ClassNameReference(value) is not null || CallableResult(syntax, value) is not null ? TypeRelations.MessageName(given) : ValueTypeName(syntax, value);
    }

    /// <summary>
    /// Whether an argument given in a generic body to a parameter of the body's own type parameter is one the type parameter
    /// does not take (Put(0) of a TBox&lt;T&gt;'s Put(X: T) in its method, One&lt;T&gt;(0) in a generic method's; TypeParameterTakes),
    /// as dcc64 37.0 refuses it, E2010 as IncompatibleArgument names it: a bracketed list a set's value ('Set'); a procedure's
    /// name, call or procedural value whatever the constraint ('procedure, untyped pointer or untyped parameter'); a
    /// function's name or procedural value its call's result. Not a generic routine's own type parameter, which its call's
    /// arguments give, nor nil (NilRefusedBy).
    /// </summary>
    bool TypeParameterArgumentRefused(ParameterSymbol parameter, TypeSymbol target, Argument argument)
    {
        var info = argument.Info;
        if (info.IsError || !IsOwnTypeParameter(target) || parameter.Container is RoutineSymbol { TypeParameters: var own } && own.Contains(target)) return false;
        if (argument.Elements is not null && WithoutParentheses(argument.Syntax) is SetConstructorSyntax)
            return !TypeParameterTakes(target, TypeKind.Set, null);
        if (ProcedureValueOf(argument.Syntax, info) is var procedure && procedure == ProcedureValue.NoValue) return true;
        if (procedure != ProcedureValue.None) return false;
        var given = ClassNameReference(info) ?? (info.IsType ? null : CallableResult(argument.Syntax, info) ?? info.Type);
        return given is not null && !IsOpenType(given) && TypeRelations.Root(given) is var root && root.TypeKind != TypeKind.Nil
            && !TypeParameterTakes(target, root.TypeKind, root);
    }

    /// <summary>A type the binder cannot know: a type parameter's, a generic type's (its instantiations are not types yet), or one made of them.</summary>
    static bool IsOpenType(TypeSymbol? type, int depth = 0)
    {
        if (type is null || depth > 8) return true;
        if (type.TypeKind is TypeKind.TypeParameter or TypeKind.Error || type.Arity > 0) return true;
        // A generic instance's anonymous pointer to its type argument (^T of a TBox<Integer>, Substitute's copy), which keeps
        // its definition as its container, is open only where its target is, as dcc64 37.0 checks what is given it (TO-DO-PAS
        // "Native Pascal: E2010 for a Value Given to a Generic Instance's Field of a Pointer to Its Type Parameter").
        if (type.Container is TypeSymbol { Arity: > 0 } && type is not { TypeKind: TypeKind.Pointer, SubstitutedFrom: not null }) return true;
        if (type.TypeKind is TypeKind.Array or TypeKind.DynamicArray or TypeKind.OpenArray or TypeKind.Set or TypeKind.Pointer
            && type.ElementType is { } element && IsOpenType(element, depth + 1)) return true;
        return false;
    }

    /// <summary>
    /// Whether an expression is a variable, which a var or out argument, @ and an assignment need: a variable, a field, a
    /// parameter other than a const one, a typed constant under {$J+}, an element, a dereferenced pointer, a variable's
    /// typecast to a type of its size, @F of a procedural variable. A value an operator, a call, a literal or a constructor makes is none, as dcc64 37.0
    /// takes it (TakeVar(X + 1), TakeVar(Abs(X)), TakeVar(@X) and TakeVar(Byte(I)) are its E2197; TO-DO-PAS "Native
    /// Pascal: E2197 for a Constant Object Given as a var Argument"). A name the binder knows nothing of is taken to be a
    /// variable.
    /// </summary>
    bool IsVariable(ExpressionSyntax syntax, ExpressionInfo info)
    {
        switch (syntax)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                return IsVariable(parenthesized.Expression, info);
            case DereferenceExpressionSyntax:
                return true;
            case IndexExpressionSyntax index:
                // A property's value indexed is none, but an element of a dynamic array it holds, which the array reaches
                // (C.A[1] of a property of TArray<Integer>, L[0][0] of a TList<TArray<Integer>>: its value's element, not the
                // array property given its indexes; Binder.IndexesProperty), as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal:
                // An Element Assigned Through a Dynamic Array Property").
                return NamedSymbol(index.Expression) is not PropertySymbol property
                    || !(property.Parameters.Count > 0 && IndexesProperty(index))
                        && compilation.GetType(index.Expression) is { } held && TypeRelations.Root(held).TypeKind == TypeKind.DynamicArray;
            case AddressOfExpressionSyntax address:
                // @F of a procedural variable is the variable seen as a Pointer (@F := P, TakeVar(@F), Inc(PByte(@F))), as
                // dcc64 37.0 takes it; any other address is a value (@I := P is its E2064, TakeVar(@X) its E2197), @R of a
                // reference to a routine's variable among them, its address (TO-DO-PAS "Native Pascal: @ of a Reference-to
                // Variable as Its Address").
                return address.Operand is IdentifierNameSyntax or MemberAccessExpressionSyntax or IndexExpressionSyntax or DereferenceExpressionSyntax
                    && compilation.GetType(address.Operand) is { } addressed && TypeRelations.Root(addressed) is { TypeKind: TypeKind.Procedural, IsReference: false }
                    && IsVariable(address.Operand, new ExpressionInfo(compilation.GetSymbol(address.Operand is MemberAccessExpressionSyntax member ? member.Name : address.Operand), addressed, false, null));
            case BinaryExpressionSyntax or UnaryExpressionSyntax or LiteralExpressionSyntax or ControlCharacterSyntax
                or SetConstructorSyntax or ArrayConstantSyntax or RecordConstantSyntax or ConditionalExpressionSyntax or AnonymousMethodExpressionSyntax
                or RangeExpressionSyntax:
                return false;
            case InvocationExpressionSyntax invocation:
                // A variable's typecast, T(X) of a type of X's size, is the variable; a call's result is none, and so is a
                // typecast to another size, a value converted, but a record's or a static array's, which is E2089 already.
                return invocation.Arguments.Arguments is [{ Expression: var inner }] && IsTypecastCallee(invocation.Expression)
                    && info.Symbol is null && !info.IsConstant
                    && (inner is IdentifierNameSyntax or MemberAccessExpressionSyntax or IndexExpressionSyntax or DereferenceExpressionSyntax
                        || inner is AddressOfExpressionSyntax && IsVariable(inner, ExpressionInfo.OfValue(compilation.GetType(inner))))
                    && (SizedAlike(info.Type, compilation.GetType(inner)) || info.Type is { } cast && TypeRelations.Root(cast).TypeKind is TypeKind.Record or TypeKind.Array);
            // inherited M's call (BindInherited) is none (@inherited M and @inherited F E2036, as dcc64 37.0 reports them).
            case InheritedExpressionSyntax when info.IsProcedureCall || info.IsCallResult:
                return false;
        }
        return info.Symbol switch
        {
            VariableSymbol variable => OverlayWritable(variable),
            FieldSymbol => true,
            ParameterSymbol parameter => parameter.Modifier is not (ParameterModifier.Const or ParameterModifier.ConstRef) || loopWritten.Contains(parameter),
            ConstantSymbol { IsTyped: true } constant => constant.Declaration?.FirstToken()?.Settings.IsOn('J') == true,
            null => !info.IsConstant && !info.IsType && info.Unit is null && info.Candidates is null,
            _ => false,
        };
    }

    /// <summary>
    /// Whether an untyped const parameter takes a value, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2036 for an
    /// Expression Given to an Untyped Const Parameter"; ArgumentCost's E2036 for any other): a variable (IsVariable), a
    /// parameter, a const one too, a typed constant whatever {$J}, a string constant of more than one character ('abc',
    /// 'ab' + 'c'), a set constant, a standalone routine's name, a property a field reads, a variable's typecast to a type
    /// of its size but between an integer and a real (Cardinal(I), Word(Ch), NativeInt(P)), or of an integer of 4 bytes at
    /// most, a character or a reference to a narrower integer or character (Byte(I), Char(W), Integer(P)). Not an
    /// operator's value, a number's, a character's, an enumeration's or a Boolean's constant, nil, an address, a call, a
    /// method's name, a property a method reads, a class's name, a typecast that widens (Int64(I), Pointer(I)), converts
    /// (Single(I), Double(I64), Boolean(I)) or narrows an 8-byte integer (Integer(I64)), nor one of what is no variable.
    /// </summary>
    bool UntypedConstTakes(ExpressionSyntax syntax, ExpressionInfo info, List<ExpressionInfo>? elements = null)
    {
        if (info.IsError) return true;
        if (info.IsConstant) return info.Value is string or SetValue;
        var inner = WithoutParentheses(syntax);
        // A bracketed list of constants is a set constant ([1, 2], []).
        if (inner is SetConstructorSyntax) return elements is not null && elements.All(element => element.IsConstant || element.IsError);
        switch (info.Symbol)
        {
            case ParameterSymbol or ConstantSymbol { IsTyped: true }:
                return true;
            case PropertySymbol property:
                return property.Reader is FieldSymbol;
        }
        if (inner is IdentifierNameSyntax or MemberAccessExpressionSyntax && info.Candidates is { Count: > 0 } routines)
            return routines.All(routine => routine.Container is not TypeSymbol && routine.Intrinsic == Intrinsic.None);
        if (inner is InvocationExpressionSyntax { Arguments.Arguments: [{ Expression: var operand }] } invocation
            && IsTypecastCallee(invocation.Expression))
        {
            var place = WithoutParentheses(operand);
            if (place is not (IdentifierNameSyntax or MemberAccessExpressionSyntax or IndexExpressionSyntax or DereferenceExpressionSyntax)
                || info.Type is not { } cast || compilation.GetType(place) is not { } from
                || !UntypedConstTakes(place, new ExpressionInfo(NamedSymbol(place), from, false, null))) return false;
            var (to, source) = (TypeRelations.Root(cast), TypeRelations.Root(from));
            if (to.TypeKind == TypeKind.Real || source.TypeKind == TypeKind.Real)
                return to.TypeKind == source.TypeKind && Conversions.TypecastSize(cast) == Conversions.TypecastSize(from);
            if (SizedAlike(cast, from) || to.TypeKind is TypeKind.Record or TypeKind.Array) return true;
            return to.TypeKind is TypeKind.Integer or TypeKind.Char && Conversions.TypecastSize(cast) < Conversions.TypecastSize(from)
                && (source.TypeKind is TypeKind.Char or TypeKind.Pointer or TypeKind.Class or TypeKind.ClassReference
                    || source.TypeKind == TypeKind.Integer && Conversions.TypecastSize(from) <= 4);
        }
        return IsVariable(syntax, info);
    }

    /// <summary>
    /// dcc64 37.0's error for a value assigned to a property whose writer takes its value as a var or out parameter (E2282
    /// at the declaration), null where the writer can be given it (TO-DO-PAS "Native Pascal: E2036 for a Property Whose
    /// Setter Takes a var Value", its probes). Taken: what an untyped const parameter takes of a value that is no constant
    /// (a variable, a parameter, a const one too, a typed constant whatever {$J}, a property a field reads, a variable's
    /// typecast; UntypedConstTakes) of the property's type, or of a class, a class reference, an interface or a pointer
    /// where the property is one of these (a TA given to a TObject, a Pointer to a TObject); a string constant, a
    /// character's too, given to a string, a set constant to a set. A function's name without parentheses is E2010 naming
    /// the property's type and 'Procedure of object' for a method's, 'Procedure' for a routine's, a static class method's or
    /// an instance method's named through its type (A.GetI, F). Anything else is E2036: a number's, a character's, a
    /// Boolean's or a real's constant elsewhere, nil, an address, an operator's value, a call's result, a property a method
    /// reads, a value of another type that the assignment converts (a Byte or a Cardinal to an Integer, an AnsiString to a
    /// string), and any value of a property of an enumeration type (TE, a subrange of it; Boolean's not).
    /// </summary>
    Func<SourceText, TextSpan, AsterDiagnostic>? VarWriterError(TypeSymbol propertyType, ExpressionSyntax syntax, ExpressionInfo value)
    {
        if (value.IsError) return null;
        var target = TypeRelations.Root(propertyType);
        if (syntax is IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax && value.Candidates is [var routine, ..]
            && value.Symbol is RoutineSymbol { Intrinsic: Intrinsic.None } && routine.ReturnType is not null && routine.RoutineKind != RoutineKind.Constructor)
        {
            bool throughType = !routine.IsClassMethod && NamedThroughType(syntax);
            var routineName = IsMethodValue(routine) && !throughType ? "Procedure of object" : PrecompiledName(routine) ?? "Procedure";
            var typeName = TypeRelations.MessageName(propertyType);
            return (s, t) => BindingErrors.IncompatibleTypes(s, t, typeName, routineName);
        }
        if (target.TypeKind == TypeKind.Enumeration) return BindingErrors.VariableRequired;
        if (value.IsConstant)
            return (value.Value is string or char ? target.TypeKind == TypeKind.String : value.Value is SetValue && target.TypeKind == TypeKind.Set)
                ? null : BindingErrors.VariableRequired;
        if (value.Type is not { } type || !UntypedConstTakes(syntax, value)) return BindingErrors.VariableRequired;
        static bool Reference(TypeSymbol root) => root.TypeKind is TypeKind.Class or TypeKind.ClassReference or TypeKind.Interface or TypeKind.Pointer;
        return TypeRelations.SameType(type, propertyType) || Reference(target) && Reference(TypeRelations.Root(type)) ? null : BindingErrors.VariableRequired;
    }

    /// <summary>
    /// Whether an expression may be written, which an assignment, a var or out argument and Inc's, Dec's and the like need:
    /// a variable (IsVariable) that is not part of a value that is none (PartWritable; TO-DO-PAS "Native Pascal: Writing a
    /// Field of What Is Not a Variable"). @ takes any variable's address, a part of a const parameter's too. An assignment's
    /// target (target) may name a part of its function's Result by the function's name. Slice(A, Count) given to a var open
    /// array is written where A is (Binder.Intrinsics.cs' BindSlice). A variable in parentheses is a value, which no write
    /// takes ((I) := 3 and Inc((I)) E2064, SetI((I)) of a var parameter E2197), as dcc64 37.0 takes it (TO-DO-PAS "Native
    /// Pascal: A Variable in Parentheses Where dcc64 Wants a Variable", its probes); its value's object's field, dynamic
    /// array's element and pointer's target may be written ((O).F, (D)[0], (P)^), its record's field, static array's element
    /// or string's character not (Writable). A name reported undeclared that a System routine takes as an Integer's variable
    /// (ExpressionInfo.IsUndeclaredTaken), its call too, may be written, in parentheses or after not not, as dcc64 37.0 takes it (Inc(Foo),
    /// Inc(Foo(1)) and Val(S, Foo(1), C) nothing; Inc((Foo)) E2064, FillChar((Foo), 2, 0) E2197).
    /// </summary>
    bool IsWritable(ExpressionSyntax syntax, ExpressionInfo info, bool target = false) =>
        info.IsUndeclaredTaken ? syntax is IdentifierNameSyntax or InvocationExpressionSyntax
        : syntax is InvocationExpressionSyntax { Arguments.Arguments: [{ Expression: var sliced }, _] } slice
        && NamedSymbol(slice.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Slice }
            ? IsWritable(sliced, new ExpressionInfo(NamedSymbol(sliced), compilation.GetType(sliced), false, null))
            : syntax is not ParenthesizedExpressionSyntax && IsVariable(syntax, info) && PartWritable(syntax, target);

    /// <summary>
    /// Whether what holds a place lets it be written, as dcc64 decides (E2064): a record's field (or its property that a
    /// field writes), a static or open array's element and a string's character are written only where the record, array
    /// or string is a variable itself (Writable), not a function's result, a const parameter, a property's value, a value a
    /// class operator converts, or a typecast of one; an object's field, a dynamic array's element and a pointer's target
    /// are written wherever they are reached from. A typecast is written where its operand is, unless a class operator
    /// makes it (as the lowering's ConversionOperator chooses). In an assignment's target (target), a function's name in
    /// its own body is its Result where the name begins the target's designator, not in parentheses, a typecast or a with
    /// statement's object, as dcc64 takes it.
    /// </summary>
    bool PartWritable(ExpressionSyntax place, bool target)
    {
        switch (place)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                return PartWritable(parenthesized.Expression, false);
            case MemberAccessExpressionSyntax access when compilation.GetSymbol(access.Name) is FieldSymbol { IsClassVar: false } or PropertySymbol { Writer: FieldSymbol }:
                return !HoldsParts(access.Expression) || Writable(access.Expression, target);
            case IdentifierNameSyntax name when compilation.GetWith(name) is { } with
                && compilation.GetSymbol(name) is FieldSymbol { IsClassVar: false } or PropertySymbol { Writer: FieldSymbol }:
                // A member named bare in a with statement: of its object.
                return !HoldsParts(with) || Writable(with, false);
            case IndexExpressionSyntax index when compilation.GetType(index.Expression) is { } indexed
                && TypeRelations.Root(indexed).TypeKind is TypeKind.Array or TypeKind.OpenArray or TypeKind.ArrayOfConst or TypeKind.String:
                return Writable(index.Expression, target);
            case InvocationExpressionSyntax { Arguments.Arguments: [var argument] } typecast when TypecastTo(typecast) is { } type:
                return !(compilation.GetType(argument.Expression) is { } from && (Lowerer.ConversionOperator(from, type, typecast: true) is not null || ConvertsValue(from, type)))
                    && Writable(argument.Expression, false);
        }
        return true;
    }

    /// <summary>
    /// Whether a typecast converts its operand's value rather than reading its bits, which makes no variable, as dcc64 37.0
    /// takes it (E2064, E2197 for a var argument; TO-DO-PAS "Native Pascal: A Typecast of a Function's Result to a Record"):
    /// an integer to a real (Single(I) := 1), an ordinal to an ordinal of another size (Byte(I) := 5, Inc(Byte(I))).
    /// </summary>
    static bool ConvertsValue(TypeSymbol from, TypeSymbol to)
    {
        var (source, target) = (TypeRelations.Root(from).TypeKind, TypeRelations.Root(to).TypeKind);
        if (target == TypeKind.Real) return source == TypeKind.Integer;
        static bool Ordinal(TypeKind kind) => kind is TypeKind.Integer or TypeKind.Boolean or TypeKind.Char or TypeKind.Enumeration;
        return Ordinal(source) && Ordinal(target) && TypeLayout.Of(from).Size is { } size && TypeLayout.Of(to).Size is { } other && size != other;
    }

    /// <summary>Whether a value holds the parts named through it in itself: a record does; an object, a pointer or an interface reaches them.</summary>
    bool HoldsParts(ExpressionSyntax value) => compilation.GetType(value) is { } type && TypeRelations.Root(type).TypeKind == TypeKind.Record;

    /// <summary>
    /// Whether a record, array or string whose part is written is a variable: a variable, a parameter other than a const
    /// one, a typed constant under {$J+}, a function's name in its own body in an assignment's target (its Result), a
    /// pointer's target, a field, element or typecast of one (PartWritable); not a call's result, a property's value, a
    /// constant, or a variable in parentheses, a value ((R).X := 1, (S)[1] := 'x', with (R) do X := 1 E2064, as dcc64 37.0
    /// takes them; IsWritable). A name the binder knows nothing of is taken to be a variable.
    /// </summary>
    bool Writable(ExpressionSyntax value, bool target)
    {
        switch (value)
        {
            case ParenthesizedExpressionSyntax:
                return false;
            case DereferenceExpressionSyntax:
                return true;
            case IndexExpressionSyntax index:
                // An array property's value, a default one's too (an object's, an interface's, a record's), is none; its value
                // indexed again is that value's element (L[0][0]; IndexesProperty).
                if (NamedSymbol(index.Expression) is PropertySymbol { Parameters.Count: > 0 } && IndexesProperty(index)) return false;
                if (compilation.GetType(index.Expression) is { } indexed && TypeRelations.Root(indexed).TypeKind is TypeKind.Class or TypeKind.Interface or TypeKind.Record)
                    return false;
                return PartWritable(index, target);
            case InvocationExpressionSyntax invocation:
                // A variable's typecast, as IsVariable takes it; a call's result is none.
                return invocation.Arguments.Arguments is [{ Expression: IdentifierNameSyntax or MemberAccessExpressionSyntax or IndexExpressionSyntax or DereferenceExpressionSyntax or AddressOfExpressionSyntax }]
                    && TypecastTo(invocation) is not null && PartWritable(invocation, false);
            case AddressOfExpressionSyntax address:
                // @F of a procedural variable, as IsVariable takes it (PByte(@F) that Inc takes).
                return IsVariable(address, ExpressionInfo.Unknown) && Writable(address.Operand, false);
            case IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax:
                // A function's procedural value that its context calls (Called): the call's result.
                if (compilation.GetImplicitCall(value) is not null) return false;
                return NamedSymbol(value) switch
                {
                    null => true,
                    VariableSymbol variable => OverlayWritable(variable),
                    FieldSymbol => PartWritable(value, target),
                    ParameterSymbol parameter => parameter.Modifier is not (ParameterModifier.Const or ParameterModifier.ConstRef) || loopWritten.Contains(parameter),
                    ConstantSymbol { IsTyped: true } constant => constant.Declaration?.FirstToken()?.Settings.IsOn('J') == true,
                    RoutineSymbol routine => target && value is IdentifierNameSyntax && IsOwnResult(routine),
                    _ => false,
                };
        }
        return false;
    }

    /// <summary>
    /// Whether a variable may be written: an absolute one where what it overlays may be (VariableSymbol.Overlays), not a const
    /// parameter nor a typed constant under {$J-}, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: absolute Over a Variable of
    /// Another Type or a Local", its probes: E2064, E2197); any other variable.
    /// </summary>
    bool OverlayWritable(VariableSymbol variable) => variable.Overlays switch
    {
        VariableSymbol overlaid => OverlayWritable(overlaid),
        ParameterSymbol parameter => parameter.Modifier is not (ParameterModifier.Const or ParameterModifier.ConstRef) || loopWritten.Contains(parameter),
        ConstantSymbol constant => constant.Declaration?.FirstToken()?.Settings.IsOn('J') == true,
        _ => true,
    };

    /// <summary>Whether an invocation's callee is a type, which makes it a typecast: a type's name, or a type the syntax writes (string).</summary>
    bool IsTypecastCallee(ExpressionSyntax callee) => callee is TypeSyntax and not NameSyntax || NamedSymbol(callee) is TypeSymbol;

    /// <summary>
    /// Whether two types have one size, as a typecast of a variable to stay the variable needs; true where either is not
    /// known, and for an interface and an integer that a typecast takes, of Delphi's interface size (IInterface(N) := I,
    /// NativeInt(I) := 0, as dcc64 37.0 takes them; TO-DO-PAS "Native Pascal: Typecasts Between Ordinals and Objects"), or a
    /// pointer (IInterface(P) := I; TO-DO-PAS "Native Pascal: An Interface Cast to or From an 8-Byte Integer"); a method
    /// pointer of Delphi's size, TMethod's (Conversions.TypecastSize: TMethod(E) of a method pointer variable).
    /// </summary>
    static bool SizedAlike(TypeSymbol? a, TypeSymbol? b) =>
        a is null || b is null || Conversions.TypecastSize(a) is not { } left || Conversions.TypecastSize(b) is not { } right
        || left == right
        || (TypeRelations.Root(a).TypeKind, TypeRelations.Root(b).TypeKind) is (TypeKind.Interface, TypeKind.Integer or TypeKind.Pointer)
            or (TypeKind.Integer or TypeKind.Pointer, TypeKind.Interface) && Conversions.IsExplicit(a, b);

    /// <summary>The symbol a name, or a member access's name, is bound to.</summary>
    Symbol? NamedSymbol(ExpressionSyntax name) => compilation.GetSymbol(name is MemberAccessExpressionSyntax access ? access.Name : name);

    /// <summary>
    /// The type a typecast T(X) names, string(X)'s too (string(X)[1] := 'J' of an untyped var parameter, as dcc64 37.0 writes
    /// it; TO-DO-PAS "Native Pascal: string(X) of an Untyped Parameter, as dcc64"); null for a call.
    /// </summary>
    TypeSymbol? TypecastTo(InvocationExpressionSyntax invocation) =>
        NamedSymbol(invocation.Expression) as TypeSymbol ?? (invocation.Expression is StringTypeSyntax ? compilation.GetType(invocation) : null);

    /// <summary>
    /// Whether a function's name is its Result where it is named: in the function's body, or in a routine nested in it, as
    /// Delphi takes MakeRec.X := 1 in MakeRec's body.
    /// </summary>
    bool IsOwnResult(RoutineSymbol routine)
    {
        for (var current = routineBeingBound; current is not null; current = current.Container as RoutineSymbol)
            if (current.ReturnType is not null && string.Equals(current.Name, routine.Name, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>The routine whose body is being bound, the innermost; null outside routines.</summary>
    RoutineSymbol? routineBeingBound;

    /// <summary>
    /// Whether @ takes a property, as Delphi's does (TO-DO-PAS "Native Pascal: Addresses of Properties and Ancestors'
    /// Overloads of Bare Names"): one that reads a field, the field's address (P := @A.Tag); one of a procedural type, its
    /// value's code (@FClient.OnClick = @Action.OnExecute in Vcl.Menus), read by a field or a getter.
    /// </summary>
    static bool AddressableProperty(ExpressionInfo info) =>
        info.Symbol is PropertySymbol { Parameters.Count: 0 } property
        && (property.Reader is FieldSymbol && property.IndexSpecifier is null
            || property.Type is { } type && TypeRelations.Root(type).TypeKind == TypeKind.Procedural);

    /// <summary>
    /// Whether @ takes an element of a static array that a property a field reads holds, a row or a record of it too (@C.SA[1],
    /// @C.A2[1, 1], @C.RS[1], @(C.SA[2])), as dcc64 37.0 takes its address, though it writes none (C.SA[1] := 5 E2064); not
    /// of a property a method reads (@C.MSA[1] E2036). (TO-DO-PAS "Native Pascal: @ of an Element of a Static Array Property".)
    /// </summary>
    bool AddressableElement(ExpressionSyntax operand)
    {
        var inner = WithoutParentheses(operand);
        while (inner is IndexExpressionSyntax index)
        {
            var indexed = WithoutParentheses(index.Expression);
            if (compilation.GetType(indexed) is not { } held || TypeRelations.Root(held).TypeKind != TypeKind.Array) return false;
            if (NamedSymbol(indexed) is PropertySymbol property)
                return property is { Parameters.Count: 0, Reader: FieldSymbol, IndexSpecifier: null };
            inner = indexed;
        }
        return false;
    }

    /// <summary>
    /// Whether a var or out parameter's type is in error (an undeclared type's name, the binder's type of no name in error:
    /// var X: TMissing, or an open array of one) and a variable of a known type is given to it, which dcc64 37.0 refuses
    /// (TO-DO-PAS "Native Pascal: E2033 Naming 'erroneous type' for a Parameter of an Undeclared Type", its probes): E2033
    /// 'erroneous type and Integer', for an open array E2010 'array of erroneous type' and 'array of Integer'.
    /// </summary>
    static bool ErroneousVarType(TypeSymbol formal, TypeSymbol? actual)
    {
        var erroneous = formal.TypeKind == TypeKind.OpenArray ? formal.ElementType : formal;
        return erroneous is { TypeKind: TypeKind.Error, Name: "?" } && actual is not null && !IsOpenType(actual);
    }

    /// <summary>
    /// Whether a variable, a field or a parameter of an undeclared type, named alone, is given to a var or out parameter of
    /// a known type (TakeI(L) of an L: TMissing), which dcc64 37.0 refuses with E2033 'Integer and erroneous type' (TO-DO-PAS
    /// "Native Pascal: E2033 Naming 'erroneous type' for a Parameter of an Undeclared Type", its probes); not where both are
    /// in error. So a name reported undeclared (Undeclared), its index and its call (TakeI(Foo), TakeI(Foo[1]), TakeI(Foo(1))
    /// E2033 'Integer and erroneous type'), in parentheses E2197 (UndeclaredInParentheses), as dcc64 37.0 refuses them
    /// (TO-DO-PAS "Native Pascal: A Second Error Beside an Undeclared Name's Uses, as dcc64", its probes); nothing given to an
    /// untyped or an open array var parameter.
    /// </summary>
    static bool ErroneousVariable(ParameterSymbol parameter, Argument argument) =>
        parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out && parameter.Type is { } formal && !IsOpenType(formal)
        && formal.TypeKind is not (TypeKind.OpenArray or TypeKind.ArrayOfConst) && !formal.IsOpenString
        && (WithoutParentheses(argument.Syntax) is IdentifierNameSyntax
            && (argument.Info.Symbol switch { VariableSymbol v => v.Type, FieldSymbol f => f.Type, ParameterSymbol p => p.Type, _ => null })
                is { TypeKind: TypeKind.Error, Name: "?" }
            || argument.Info.Type == undeclaredType
                && WithoutParentheses(argument.Syntax) is IdentifierNameSyntax or IndexExpressionSyntax or InvocationExpressionSyntax);

    /// <summary>Whether an argument is a name reported undeclared, its index or its call, in parentheses (ErroneousVariable): E2197 given to a var or out parameter.</summary>
    static bool UndeclaredInParentheses(Argument argument) =>
        argument.Info.Type == undeclaredType && argument.Syntax is ParenthesizedExpressionSyntax;

    /// <summary>
    /// What a value of an open type costs to a parameter (ArgumentCost): a generic class's own type in its body (Self of a
    /// TBox&lt;T&gt;'s method, a variable or a field of TBox&lt;T&gt;) its conversion as an object's, as dcc64 37.0 ranks it
    /// among overloads, but to an ancestor made of a type parameter (TBase&lt;T&gt;) 50, as to an open type, after TObject
    /// (N(Self) of overloads of TObject and TBase&lt;T&gt; takes TObject's); where it does not convert, nothing among overloads
    /// (E2010's error), 50 for a routine that is not overloaded, as any other open value (a type parameter's) costs.
    /// </summary>
    static long OpenClassCost(TypeSymbol target, ExpressionInfo info, bool amongOverloads, ref ArgumentError error)
    {
        if (info.Type is not { TypeKind: TypeKind.Class, Arity: > 0 } openClass) return 50;
        var conversion = ValueConversion(target, info, openClass);
        if (conversion.IsImplicit) return NamesTypeParameter(target, 0) ? 50 : conversion.Cost;
        if (!amongOverloads) return 50;
        error = ArgumentError.Incompatible;
        return -1;

        static bool NamesTypeParameter(TypeSymbol type, int depth) =>
            depth < 16 && (type.TypeKind == TypeKind.TypeParameter || type.TypeArguments.Any(argument => NamesTypeParameter(argument, depth + 1))
                || type.Container is TypeSymbol outer && NamesTypeParameter(outer, depth + 1));
    }

    /// <summary>
    /// What a value of a type parameter costs to a parameter among overloads (ArgumentCost): a value's of its class constraint
    /// (TObject's for class) where that converts, else one of its interfaces' plus 50, after any class's; nothing where neither
    /// converts, an unconstrained type parameter's, a record or a constructor one's too (E2250 where no overload takes it).
    /// So of overloads of a string and a TObject FValue: T of a TCBox&lt;T: class&gt; takes the TObject's, of TObject and
    /// TPersistent a TPBox&lt;T: TPersistent&gt;'s the TPersistent's, of IInterface and TObject a T: class, IInterface's the
    /// TObject's and a T: IInterface's the IInterface's, as dcc64 37.0 chooses in the generic's body, whatever its instances'
    /// type arguments are (TO-DO-PAS "Native Pascal: A Class-Constrained Type Parameter's Value Among Overloads, as dcc64", its
    /// probes).
    /// </summary>
    long ConstrainedCost(ParameterSymbol parameter, Argument argument, TypeSymbol typeParameter, out ArgumentError error)
    {
        var constraint = typeParameter.BaseType ?? (typeParameter.Constraints.HasFlag(TypeConstraints.Class) ? SystemType("TObject") : null);
        if (constraint is not null && ArgumentCost(parameter, argument with { Info = ExpressionInfo.OfValue(constraint) }, out error, true) is >= 0 and var cost)
            return cost;
        long best = -1;
        foreach (var listed in typeParameter.Interfaces)
            if (ArgumentCost(parameter, argument with { Info = ExpressionInfo.OfValue(listed) }, out _, true) is >= 0 and var listedCost && (best < 0 || listedCost < best))
                best = listedCost;
        error = best < 0 ? ArgumentError.Incompatible : ArgumentError.None;
        return best < 0 ? -1 : best + 50;
    }

    /// <summary>What passing an argument to a parameter costs; -1 where it cannot be passed, with the error why.</summary>
    /// <summary>
    /// Whether a parameter is the const Instance: TObject of one of SysUtils' two Supports of an object, with and without out,
    /// and a type is a class not under TObject below C#'s System.Object (a C# class's, or a Pascal class's derived from one),
    /// whose object it takes (the across draft's sections 8.6 and 8.11, items 6 and 18): SysUtils' .nlib is built without the
    /// core and cannot name System.Object, and they read the object only through GetInterface, a descriptor service. No other
    /// routine takes such an object for a TObject; System.Object's value itself, which may hold a string or a box, is not taken.
    /// </summary>
    internal static bool TakenForObject(ParameterSymbol parameter, TypeSymbol? type) =>
        type is not null && TypeRelations.Root(type) is { TypeKind: TypeKind.Class } given && (given.Unit?.View is not null || TypeRelations.HasCSharpAncestor(given))
        && !given.IsValuesRoot
        && parameter is { Modifier: ParameterModifier.Const, Type: { } declared } && parameter.Container is RoutineSymbol { Name: var name } supports
        && string.Equals(name, "Supports", StringComparison.OrdinalIgnoreCase) && supports.Parameters.Count is 2 or 3 && supports.Parameters[0] == parameter
        && supports.Unit is { View: null, Name: var unit } && string.Equals(unit, "System.SysUtils", StringComparison.OrdinalIgnoreCase)
        && TypeRelations.Root(declared) is { TypeKind: TypeKind.Class, Name: "TObject", Unit: { View: null, Name: "System" } } tobject
        && !TypeRelations.DescendsFrom(given, tobject);

    long ArgumentCost(ParameterSymbol parameter, Argument argument, out ArgumentError error, bool amongOverloads = false)
    {
        error = ArgumentError.None;
        var info = argument.Info;
        if (info.IsError)
        {
            // TakeI(L) of an L of an undeclared type to a var or out parameter of a known type: E2033 naming 'erroneous type'
            // (ErroneousVarType); TakeI((Foo)) of a name reported undeclared E2197 (ErroneousVariable).
            if (!ErroneousVariable(parameter, argument)) return 50;
            error = UndeclaredInParentheses(argument) ? ArgumentError.VariableRequired : ArgumentError.VarTypes;
            return -1;
        }
        // An interface type's name given to a TGUID parameter or to an untyped one: its GUID, as dcc64 37.0 passes it, before
        // another overload's parameter (TakeOver(IFoo) of overloads of TGUID and Pointer takes TGUID's); to a var or an out one
        // E2197, but E2232 for an interface without a GUID, as for any other, once the call's routine is chosen (GuidArgument).
        if (InterfaceNamed(info) is { } guidOf && (parameter.Type is null || IsGuidType(parameter.Type)))
        {
            if (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out && !LacksGuid(guidOf))
            {
                error = ArgumentError.VariableRequired;
                return -1;
            }
            return parameter.Type is null ? 1 : 0;
        }
        if (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out)
        {
            // An open string takes any short string variable, as dcc64 37.0 passes it; a constant is its E2192, a call's result
            // E2036, another value E2197, a variable of another type E2010 naming 'OpenString' (TO-DO-PAS "Native Pascal: A var
            // ShortString Parameter as an Open String").
            if (parameter.Type is { IsOpenString: true })
            {
                if (!IsWritable(argument.Syntax, info))
                {
                    error = info.IsConstant ? ArgumentError.OpenConstant : IsCallResult(argument.Syntax) ? ArgumentError.OpenVariable : ArgumentError.VariableRequired;
                    return -1;
                }
                if (IsOpenType(info.Type)) return 50;
                if (info.Type is { } given && TypeRelations.IsShortString(given)) return TypeRelations.Root(given).MaxLength == 255 ? 0 : 1;
                error = ArgumentError.Incompatible;
                return -1;
            }
            if (!IsWritable(argument.Syntax, info))
            {
                error = parameter.Type is { TypeKind: TypeKind.OpenArray } open ? OpenArgumentError(open, argument, ArgumentError.VariableRequired) : ArgumentError.VariableRequired;
                return -1;
            }
            if (parameter.Type is null) return 1;
            // An untyped parameter's value (IsUntypedValue) to a var or out parameter of a type: E2033 naming it as dcc64 37.0
            // does (TakeVarInt(X), ReportWrongArgument), to an open array E2010 (OpenArgumentError).
            if (IsUntypedValue(info))
            {
                error = parameter.Type.TypeKind == TypeKind.OpenArray ? ArgumentError.Incompatible : ArgumentError.VarTypes;
                return -1;
            }
            // TakeV(I) of a var X: TMissing, TakeArr(A) of a var X: array of TMissing (ErroneousVarType).
            if (ErroneousVarType(parameter.Type, info.Type))
            {
                error = parameter.Type.TypeKind == TypeKind.OpenArray ? ArgumentError.Incompatible : ArgumentError.VarTypes;
                return -1;
            }
            if (IsOpenType(parameter.Type) || IsOpenType(info.Type)) return 50;
            if (info.Type == parameter.Type || TypeRelations.SameType(parameter.Type, info.Type) || info.Type is not null && TypeRelations.SameDynamicArray(parameter.Type, info.Type)) return 0;
            // A NativeInt variable to a var or out Int64 and back, NativeUInt and UInt64 too, one type to dcc64 37.0 on Win64
            // (TypeRelations.IsWin64Identical; TO-DO-PAS "Native Pascal: NativeInt as Int64 for var Parameters, Arrays and
            // Overloads, as dcc64's"): its place's address converted (Lowerer.Objects.cs' Win64Place).
            if (TypeRelations.IsWin64Identical(parameter.Type, info.Type)) return 0;
            // An old-style object type's var parameter takes a descendant's variable, as dcc64 37.0 passes it (Binder.Objects.cs).
            if (TypeRelations.IsObjectDescendant(info.Type, parameter.Type)) return 1;
            if (parameter.Type.TypeKind == TypeKind.OpenArray && OpenArrayCost(parameter.Type, argument) is >= 0 and var openCost) return openCost;
            // An open array's argument of another type is dcc64 37.0's E2010, not E2033 (OpenArgumentError).
            error = parameter.Type.TypeKind == TypeKind.OpenArray ? OpenArgumentError(parameter.Type, argument, ArgumentError.Incompatible) : ArgumentError.VarTypes;
            return -1;
        }
        var target = parameter.Type;
        // An object of a C# class to SysUtils' Supports of an object (TakenForObject), as to an ancestor's class.
        if (TakenForObject(parameter, info.Type)) return 2;
        // An untyped const parameter takes what UntypedConstTakes says, E2036 for any other value (ArgumentError.OpenVariable's);
        // a value parameter whose type is missing (E2067) takes any, the call's other errors reported as dcc64 37.0 reports them.
        if (target is null && parameter.Modifier is ParameterModifier.Const or ParameterModifier.ConstRef
            && !UntypedConstTakes(argument.Syntax, info, argument.Elements))
        {
            error = ArgumentError.OpenVariable;
            return -1;
        }
        // Put(nil) of a TBox<T>'s method's parameter of T: E2010 (NilRefusedBy), a generic routine's own T aside, which its
        // call's arguments give.
        if (target is { Container: TypeSymbol } && NilRefusedBy(target, info))
        {
            error = ArgumentError.Incompatible;
            return -1;
        }
        // Put(0) of a TBox<T>'s method's parameter of T, in its body: E2010 'T' and 'Integer' (TypeParameterArgumentRefused).
        if (target is { TypeKind: TypeKind.TypeParameter } && TypeParameterArgumentRefused(parameter, target, argument))
        {
            error = ArgumentError.Incompatible;
            return -1;
        }
        // Self given to its generic class's own type (M(Self) of overloads of TObject and TBox<T>) is the identity, which dcc64
        // 37.0 takes before TObject; another open type, an open ancestor's (TBase<T>) too, costs 50, after TObject's.
        if (target is { TypeKind: TypeKind.Class, Arity: > 0 } && info.Type == target) return 0;
        if (target is null || IsOpenType(target)) return target is null ? 1 : 50;
        if (target.TypeKind is TypeKind.OpenArray or TypeKind.ArrayOfConst)
        {
            // A bracketed list with a range is none among overloads (Take([1..2]) of overloads of a set and an open array takes
            // the set's, of two open arrays E2250, as dcc64 37.0 chooses); alone it is dcc64's E2029 (ForceError).
            if (amongOverloads && argument.Elements is not null && WithoutParentheses(argument.Syntax) is SetConstructorSyntax ranged && HasRange(ranged))
            {
                error = ArgumentError.Incompatible;
                return -1;
            }
            var cost = OpenArrayCost(target, argument);
            if (cost < 0)
                error = target.TypeKind == TypeKind.ArrayOfConst && argument.Elements is { } constants && BadConstElement(constants) >= 0
                    ? ArgumentError.ConstElement : OpenArgumentError(target, argument, ArgumentError.Incompatible);
            return cost;
        }
        if (argument.Elements is { } elements)
        {
            var root = TypeRelations.Root(target);
            var element = root.TypeKind is TypeKind.Set or TypeKind.DynamicArray ? root.ElementType : null;
            // A record whose class operator Implicit takes the list as a set (TakeFlags([tfLeft]) of an operator from a set), at
            // an operator's level (ElementRank's 4).
            if (element is null && root.TypeKind == TypeKind.Record && SetListOperator(target, elements) is not null) return ListRank(40, 0);
            // One with a range is a set, which no dynamic array takes (E2010 'TArray<Integer>' and 'Set'; BindRangedList).
            if (root.TypeKind == TypeKind.DynamicArray && WithoutParentheses(argument.Syntax) is SetConstructorSyntax ranged && HasRange(ranged)) element = null;
            if (element is null)
            {
                error = ArgumentError.Incompatible;
                return -1;
            }
            // A set's list with an error of its own (TakeSet([V]), TakeSet([1, V]): E2001 and E2010; ListReported, its diagnostics
            // left out here); among overloads a set of integers takes a Variant or an integer of 8 bytes all the same, as
            // dcc64 37.0 ranks it (ListCost), reporting its errors where it is chosen (ArgumentsCalled: T([V]) of overloads of a
            // set of Byte and an open array of Integer E2001). A name reported undeclared in a set's list is taken as a value
            // (UndeclaredElementsTaken: TakeSet([Foo]) E2010 'TS' and 'Set').
            var listed = elements;
            if (root.TypeKind == TypeKind.Set && WithoutParentheses(argument.Syntax) is SetConstructorSyntax setList)
            {
                listed = UndeclaredElementsTaken(setList, elements);
                bool wide = amongOverloads && IsIntegerType(element);
                quiet++;
                if (wide) wideElementsFit++;
                bool wrongList = ListReported(setList, listed, out _);
                if (wide) wideElementsFit--;
                quiet--;
                if (wrongList)
                {
                    error = ArgumentError.Incompatible;
                    return -1;
                }
            }
            return ListCost(root, element, argument, listed, amongOverloads, out error);
        }
        // An anonymous method passed to a reference to type of its signature (Binder.Bodies.cs, AnonymousFits), or to a record
        // whose class operator Implicit from one takes it, which dcc64 37.0 converts (TakeRR(procedure begin end);
        // ProceduralImplicit, recorded by ArgumentsCalled), costing as an operator does (OperatorCost).
        if (WithoutParentheses(argument.Syntax) is AnonymousMethodExpressionSyntax anonymous)
        {
            if (AnonymousFits(anonymous, target)) return 0;
            if (ProceduralImplicit(target, argument.Syntax, info) is not null) return 60;
            error = ArgumentError.Incompatible;
            return -1;
        }
        // A routine's name passed to a procedural parameter is the routine, not its call; to a reference to type it costs
        // more, so that of Delphi's overloads of a method pointer and a reference to procedure (TThread.Synchronize) a
        // routine's name takes the method pointer's (TO-DO-PAS "Native Pascal: Threads"); a method to a plain procedural
        // type, or a standalone routine to a method pointer, is not taken (ProceduralValueError, as dcc64 37.0 refuses it), so
        // that of overloads of both each takes its own (TO-DO-PAS "Native Pascal: Methods as Arguments of Overloaded Routines").
        // A procedure's call given to a procedural parameter (Take(M()), Take(inherited M)): no value, E2010 naming it as dcc64
        // 37.0 does (IncompatibleArgument; TO-DO-PAS "Native Pascal: inherited M of a Procedure as Its Call Without a Value").
        if (info.IsProcedureCall && KeepsProceduralValue(target))
        {
            error = ArgumentError.Incompatible;
            return -1;
        }
        if (TypeRelations.Root(target) is { TypeKind: TypeKind.Procedural, Signature: not null } procedural && info.Candidates is { } routines
            && argument.Syntax is not InvocationExpressionSyntax)
        {
            bool throughType = NamedThroughType(WithoutParentheses(argument.Syntax));
            foreach (var routine in ProceduralCandidates(routines))
                if (ProceduralValueError(target, routine, throughType) is null) return procedural.IsReference ? 2 : 1;
            // Not its call either (CheckValueFor); a routine's address is an untyped Pointer, which a plain procedural type takes.
            if (WithoutParentheses(argument.Syntax) is not AddressOfExpressionSyntax || procedural.IsReference || info.Type is null)
            {
                error = ArgumentError.Incompatible;
                return -1;
            }
        }
        // A procedure's value named alone given to a dynamic array's parameter, which dcc64 37.0 does not call (TakeDyn(PB),
        // TakeDyn(O.M0)): E2010 naming it (ProcedureNamedAlone, IncompatibleArgument), not E2035 nor a procedure's E2010.
        if (TypeRelations.Root(target).TypeKind == TypeKind.DynamicArray && ProcedureNamedAlone(argument.Syntax, info) is not null)
        {
            error = ArgumentError.Incompatible;
            return -1;
        }
        // A routine's name that no overload calls without arguments is not a value of its result's type (C.Upper where
        // Upper takes S): E2035 for a routine that is not overloaded; of overloads, the one whose parameter takes the
        // routine (TO-DO-PAS "Native Pascal: Methods as Arguments of Overloaded Routines").
        if (info.Candidates is { } named && WithoutParentheses(argument.Syntax) is IdentifierNameSyntax or MemberAccessExpressionSyntax
            && named.All(routine => RequiredParameters(routine) > 0))
        {
            error = ArgumentError.NotEnough;
            return -1;
        }
        // A procedure's call or name, or a procedural value, that gives no value of the parameter's type (Take(Q), TakeV(PV)):
        // E2010 naming it as dcc64 37.0 does (IncompatibleArgument), E2035 for one of parameters (ProcedureValueOf).
        if (!KeepsProceduralValue(target) && ProcedureValueOf(argument.Syntax, info) is not ProcedureValue.None and var procedure)
        {
            error = procedure == ProcedureValue.NotEnough ? ArgumentError.NotEnough : ArgumentError.Incompatible;
            return -1;
        }
        // A class's name costs as a value of class of the class (ClassNameReference) does, so that of overloads of TClass, class
        // of TBase and class of TChild, TChild takes the last and TBase the second, as dcc64 37.0 chooses.
        if (ClassNameReference(info) is { } reference) info = ExpressionInfo.OfValue(reference);
        if (info.IsType) return 50;
        // Self, or another value of a generic class's own type, in its body (TBox<T>), costs as an object of a class does, so
        // that of overloads of a string and a TObject it takes the TObject's, of TObject and its ancestor TBase the TBase's,
        // of Pointer and Variant the Pointer's, as dcc64 37.0 chooses (TO-DO-PAS "Native Pascal: A Real Constant and a
        // Generic Class's Self Among Overloads, as dcc64"); among overloads a type it does not convert to takes nothing, a
        // routine that is not overloaded is left to take it as any other open value (OpenClassCost).
        // A value of a type parameter among overloads costs as its constraints' (ConstrainedCost).
        if (amongOverloads && info.Type is { TypeKind: TypeKind.TypeParameter } typeParameter) return ConstrainedCost(parameter, argument, typeParameter, out error);
        if (IsOpenType(info.Type)) return OpenClassCost(target, info, amongOverloads, ref error);
        // A procedural value of another calling convention or signature (TakeP(PS), TakeM(PI)): not taken, as dcc64 37.0
        // refuses it (ProceduralTypeError).
        if (ProceduralTypeError(target, info.Type!) is not null)
        {
            error = ArgumentError.Incompatible;
            return -1;
        }
        // A PChar to a short string's parameter among overloads, one declared overload alone too: none takes it, as dcc64 37.0
        // chooses (TO-DO-PAS "Native Pascal: A PChar Given to a ShortString Parameter": SC(PC) of SC(ShortString) and
        // SC(Char) E2250), though a routine that is not overloaded takes it, as an assignment does.
        if (amongOverloads && TypeRelations.IsShortString(target) && info.Type is { } pointer && TypeRelations.CharPointerElement(pointer) is { Size: 2 })
        {
            error = ArgumentError.Incompatible;
            return -1;
        }
        // An integer constant to an integer parameter costs what its value does, as dcc64 ranks them (IntToHex(5) takes
        // the Int8 overload, IntToHex(200) the UInt8 one): its own type first where a typecast gave it one (Byte(5),
        // DWORD(-11), a constant declared so), not the type an untyped one takes (5, Ord('A'), a constant K = 200); then
        // the types that hold it, the smallest first, a signed one before an unsigned one of its size; then, after every
        // other conversion, those that do not hold it, which dcc64 37.0 passes it to cut to their size, with W1012
        // (ArgumentRanges; TO-DO-PAS "Native Pascal: W1012 for an Integer Constant Beyond Every Overload's Range"). A UInt64
        // holds a constant of a type of fewer than 8 bytes, an untyped one within an Integer's values, a negative one too
        // (passed cut, with W1012), as it holds such a type's values (Conversions.IntegerCost), where an 8-byte type's
        // negative constant is beyond it (TO-DO-PAS "Native Pascal: UInt64 Among Overloads": UD(-3), UD(Integer(-3)) and
        // UD(-2147483648) of overloads of UInt64 and Double take the UInt64, UD(Int64(-3)) and UD(-2147483649) the Double).
        if (info.IsConstant && OrdinalOf(info.Value) is { } integer && IsIntegerType(info.Type) && TypeRelations.Root(target).TypeKind == TypeKind.Integer)
        {
            bool untyped = IsUntypedInteger(argument.Syntax, info);
            if (!untyped && (target == info.Type || TypeRelations.SameType(target, info.Type))) return 0;
            bool heldByUInt64 = Conversions.IntegerSizeAndSign(target) is (8, false)
                && (Conversions.IntegerSizeAndSign(info.Type!).Size < 8 || untyped && integer >= int.MinValue);
            if (target.Low is { } least && target.High is { } most && (integer < least || integer > most) && !heldByUInt64)
                return Conversions.IntegerConstantBeyondCost(target);
            return Conversions.IntegerConstantCost(target);
        }
        // 0 to a pointer type: nil (ZeroToNil; ArgumentsCalled converts it).
        if (ZeroToNil(target, info, argument.Syntax)) return ZeroToNilCost(target);
        // A method reference a name reads (Take(R), Take(O.FR)) is its call to an IInterface, not the reference's interface,
        // which IsAssignable takes of one no name reads (Take(PR^)), as dcc64 37.0 passes it (TO-DO-PAS "Native Pascal:
        // IInterface From a Reference-to Value"): E2010 'IInterface' and 'Integer', of overloads of IInterface and Pointer E2250.
        // An object to a reference to type its class implements is no overload's argument, as dcc64 37.0 chooses (TO-DO-PAS
        // "Native Pascal: A Class Implementing a Reference-to Type Given to It"): of overloads of TRI and IInterface the latter,
        // of TRI and another type the class does not give E2250; a routine that is not overloaded takes it (Take(O)).
        var conversion = TypeRelations.IsSystemIInterface(target) && ProceduralValueSignature(argument.Syntax, info) is not null
            || amongOverloads && TypeRelations.Root(target) is { TypeKind: TypeKind.Procedural, IsReference: true } && info.Type is { } givenClass
                && TypeRelations.Root(givenClass).TypeKind == TypeKind.Class
            ? Conversion.None : ValueConversion(target, info, info.Type!);
        long result;
        if (conversion.IsImplicit) result = conversion.Cost;
        // A function's procedural value to a parameter of another type: its call, costing more than the value itself would
        // to a procedural parameter (ArgumentsCalled marks it).
        else if (!KeepsProceduralValue(target) && CallableResult(argument.Syntax, info) is { } called && Conversions.Classify(target, called) is { IsImplicit: true } callConversion)
            result = callConversion.Cost + 30;
        // A record's class operator Implicit, from or to it, as dcc64 chooses it (Conversions.Operator).
        else if (OperatorCost(target, argument.Syntax, info) is >= 0 and var operatorCost) result = operatorCost;
        // A string or a character constant to a character pointer, the pointer of its own characters before the other, as dcc64
        // 37.0 chooses between overloads of PChar and PAnsiChar (its probes: F('lit'), F(#0), F(Chr($E9)) PChar's, F(#$E9) of an
        // AnsiChar PAnsiChar's; SysUtils' StrLen('lit'), TO-DO-PAS "Native Pascal: W1058 Before Concat's E2010 With a Variant,
        // and SysUtils' StrLen of a PAnsiChar").
        else if (info.Value is string or char && TypeRelations.Root(target) is { TypeKind: TypeKind.Pointer, ElementType: { TypeKind: TypeKind.Char } pointed })
            result = TextFamily(pointed) == (info.Type is { } constantType && TextFamily(constantType) == 2 ? 2 : 1) ? 45 : 46;
        // A string constant given to a TGUID, as Delphi converts it; E2204 where it is no GUID (TO-DO-PAS "Native Pascal: GUID
        // Constants from Strings").
        else if (info.Value is string guidText && IsGuidType(target))
        {
            if (!IsGuidText(guidText))
            {
                error = ArgumentError.Guid;
                return -1;
            }
            result = 45;
        }
        else
        {
            error = ArgumentError.Incompatible;
            return -1;
        }
        if (info.IsConstant && OrdinalOf(info.Value) is { } ordinal && TypeRelations.Root(target).TypeKind == TypeKind.Integer
            && target.Low is { } low && target.High is { } high && (ordinal < low || ordinal > high))
        {
            error = ArgumentError.Range;
            return -1;
        }
        return result;
    }

    /// <summary>
    /// A bracketed list's rank (ListRank) to a set or a dynamic array parameter (ArgumentCost), as dcc64 37.0 ranks a list
    /// among overloads of the two, of an open array and of an array of const (TO-DO-PAS "Native Pascal: A Bracketed List
    /// Among Overloads of a Set and a Dynamic Array" and "Native Pascal: A Bracketed List Among Overloads Where dcc64 Ranks
    /// Its Values", their probes): its worst element's level, an empty list's 10, as an array of const's (CompareListRanks).
    /// To a set, an element of its element type 0 ([cRed] E2251 for overloads of a set and an array of its enumeration), a
    /// constant of another type within the element type's bounds, or a Boolean condition (ElementRank: [True], [I = 1]), 13
    /// (Take([1, 2]) takes a set of Byte's before a dynamic array's of any element type, an open array's of Byte or
    /// Integer after it; ['a'] a set of AnsiChar's before an array of AnsiChar's or of string's, after an array of Char's;
    /// [True] a set of Boolean's before a dynamic array's, after an open array's), one beyond them 75, after a dynamic
    /// array's (Take([300])), a value of a type within the element type's bounds 23 ([Sub] of a 0..200 a set of Byte's
    /// before a dynamic array's of Byte or Integer, after an open array of Byte's), another value 55, after a dynamic
    /// array's that loses values ([I] of an Integer an array of Byte's) but before an open array's; a character value of the other size that is no constant none among overloads
    /// ([WC] of a Char E2250 for overloads of a set of AnsiChar and an array of AnsiChar). To a dynamic array, each element's
    /// level (ElementRank) ten times, 6 more, after an open array's at that level and before one a level worse ([1, B] of a
    /// Byte an array of Byte's before an open array of Integer's), but one that loses values or an integer constant beyond
    /// the type 50, alike, before an open array's and a set's ([I] of an Integer and [300] an array of Byte's before an open
    /// array or a set of Byte's; [5000000000] E2251 for arrays of Integer and of Double); no finer cost, as dcc64 ranks two
    /// dynamic arrays alike at one level ([1], [B] and [L] of an Int64 E2251 for arrays of Integer and of Word); not an
    /// element a record's class operator converts. -1 where an element converts to neither.
    /// </summary>
    long ListCost(TypeSymbol root, TypeSymbol element, Argument argument, List<ExpressionInfo> elements, bool amongOverloads, out ArgumentError error)
    {
        error = ArgumentError.None;
        var inner = WithoutParentheses(argument.Syntax);
        List<ExpressionSyntax> items = inner is SetConstructorSyntax list ? ListItems(list)
            : IsListJoin(inner) ? [.. JoinedLists(inner).SelectMany(joined => joined.Elements)] : [];
        bool set = root.TypeKind == TypeKind.Set;
        var elementRoot = TypeRelations.Root(element);
        decimal? low = element.Low ?? elementRoot.Low, high = element.High ?? elementRoot.High;
        long worst = elements.Count == 0 ? ListRank(10, 0) : 0;
        for (int j = 0; j < elements.Count; j++)
        {
            var item = elements[j];
            // A procedure's name to a dynamic array of a procedural type at level 2, after an open array's (OpenArrayCost's 10):
            // TakeA([P0]) of overloads of an open array of TProc and a TArray<TProc> takes the open array's, as dcc64 37.0
            // chooses it, TakeA([PV]) of a procedural variable too.
            if (!set && !item.IsError && item.Candidates is { Count: > 0 } routines && routines.All(routine => routine.ReturnType is null)
                && KeepsProceduralValue(element))
            {
                worst = Math.Max(worst, ListRank(26, 0));
                continue;
            }
            // An untyped parameter's value is none (TakeDyn([X]), TakeSet([X]); UntypedListElement).
            if (IsUntypedValue(item))
            {
                error = ArgumentError.Incompatible;
                return -1;
            }
            if (item.IsError || IsOpenType(item.Type)) continue;
            // An interface type's name to an array of TGUID, its GUID (GuidArgument).
            if (InterfaceNamed(item) is not null && IsGuidType(element)) continue;
            // A class's name is a value of class of the class (ClassNameReference): [TButton, TEdit] to an array of TPersistentClass.
            var itemType = ClassNameReference(item) ?? item.Type!;
            var syntax = items.Count == elements.Count ? items[j] : null;
            // A function's procedural value is its call's result to a set and to a dynamic array, of a procedural type too
            // (CallableResult), which dcc64 37.0 calls there (TakeSet([FV]), TakeDI([F]); TakeD([F]) of a TArray<TFunc> E2010
            // 'TFunc' and 'Integer'; ArgumentsCalled marks the call).
            if (syntax is not null && CallableResult(syntax, item) is { } called) (item, itemType) = (ExpressionInfo.OfValue(called), called);
            int level;
            if (set)
            {
                // A Variant to a set of integers among overloads as another value, 55 (ArgumentCost).
                if (amongOverloads && TypeRelations.Root(itemType).TypeKind == TypeKind.Variant && IsIntegerType(element))
                {
                    worst = Math.Max(worst, ListRank(55, 0));
                    continue;
                }
                if (!TypeRelations.AreCompatible(element, itemType) || amongOverloads && OtherCharacterSize(element, item, itemType))
                {
                    error = ArgumentError.Incompatible;
                    return -1;
                }
                bool untyped = item.IsConstant && syntax is not null && IsIntegerType(item.Type) && IsUntypedInteger(syntax, item);
                bool beyond = item.IsConstant && OrdinalOf(item.Value) is { } ordinal && (ordinal < low || ordinal > high);
                bool condition = IsBooleanCondition(element, item, itemType, syntax);
                bool own = !untyped && !condition && (itemType == element || TypeRelations.SameType(element, itemType));
                // A value of a type whose bounds lie within the element type's (a 0..200 to a set of Byte) between an open
                // array's that loses no values and a dynamic array's.
                bool within = !item.IsConstant && (itemType.Low ?? TypeRelations.Root(itemType).Low) >= low && (itemType.High ?? TypeRelations.Root(itemType).High) <= high;
                level = beyond ? 75 : own ? 0 : item.IsConstant || condition ? 13 : within ? 23 : 55;
            }
            else
            {
                level = ElementRank(element, item, itemType, syntax).Level;
                if (level is < 0 or 4)
                {
                    error = ArgumentError.Incompatible;
                    return -1;
                }
                level = level < 6 ? level * 10 + 6 : level == 7 ? 65 : 50;
            }
            worst = Math.Max(worst, ListRank(level, 0));
        }
        return worst;
    }

    /// <summary>
    /// The kinds of parameter a bracketed list ranks among (ListRank, CompareListRanks): a set, an open array, an array of
    /// const, a dynamic array, a record whose class operator Implicit takes the list as a set; None for another parameter.
    /// </summary>
    enum ListKind { None, Set, Open, Const, Dynamic, Record }

    /// <summary>The kind of a parameter's type a bracketed list ranks among (ListKind).</summary>
    static ListKind ListKindOf(TypeSymbol? type)
    {
        if (type is null || IsOpenType(type)) return ListKind.None;
        if (type.TypeKind == TypeKind.OpenArray) return ListKind.Open;
        if (type.TypeKind == TypeKind.ArrayOfConst) return ListKind.Const;
        return TypeRelations.Root(type).TypeKind switch
        {
            TypeKind.Set => ListKind.Set,
            TypeKind.DynamicArray => ListKind.Dynamic,
            TypeKind.Record => ListKind.Record,
            _ => ListKind.None,
        };
    }

    /// <summary>What one level of a bracketed list's rank is worth beside its finer cost (ListRank).</summary>
    const long ListLevel = 1000;

    /// <summary>
    /// A bracketed list's rank as an argument's cost (ListCost, OpenArrayCost): its level, by which Beats ranks it against
    /// another overload's (CompareListRanks), and below it a finer cost, by which two open arrays at one level rank.
    /// </summary>
    static long ListRank(int level, long fine) => level * ListLevel + Math.Min(fine, ListLevel - 1);

    /// <summary>
    /// Whether an argument is a bracketed list (or lists joined by +) given to a parameter whose kind it ranks among
    /// (ListKindOf), its cost a list's rank (ListRank) that Beats ranks by CompareListRanks.
    /// </summary>
    static bool IsListRanked(RoutineSymbol routine, Argument argument, int index) =>
        argument.Elements is not null && index < routine.Parameters.Count
        && routine.Parameters[index] is { Modifier: not (ParameterModifier.Var or ParameterModifier.Out), Type: { } type } && ListKindOf(type) != ListKind.None;

    /// <summary>
    /// Two overloads' ranks of one bracketed list (ListRank), as dcc64 37.0 ranks them among a set, an open array, an array of
    /// const and a dynamic array (TO-DO-PAS "Native Pascal: A Bracketed List Among Overloads Where dcc64 Ranks Its Values",
    /// its probes): -1 the first's before the second's, 1 after it, 0 neither. By their levels, a set's element of its own
    /// type alike with a dynamic array's ([B] of a Byte E2251 for a set and a dynamic array of Byte, as for a set and an open
    /// array, though the open array's goes before the dynamic array's); at one level, two open arrays by their finer costs
    /// (Conversions.CompareCosts: [1] an array of Byte's before an array of Integer's, [L] of an Int64 an array of Integer's
    /// before an array of Byte's), then a list of nil alone as nil goes to their element types (Conversions.NilSpecificity:
    /// [nil] an array of a descendant class's before its ancestor's); any two others alike. An empty list ranks alike to
    /// each, but an open array's before a dynamic array's of its element type, and of two open arrays by their element
    /// types (CompareEmptyElements).
    /// </summary>
    static int CompareListRanks(TypeSymbol first, long firstRank, TypeSymbol second, long secondRank, List<ExpressionInfo> elements)
    {
        var (a, b) = (ListKindOf(first), ListKindOf(second));
        if (elements.Count == 0)
        {
            if (a == ListKind.Open && b == ListKind.Open) return CompareEmptyElements(first.ElementType, second.ElementType);
            bool alike = TypeRelations.Root(first).ElementType is { } one && TypeRelations.Root(second).ElementType is { } other && TypeRelations.SameType(one, other);
            return !alike ? 0 : a == ListKind.Open && b == ListKind.Dynamic ? -1 : a == ListKind.Dynamic && b == ListKind.Open ? 1 : 0;
        }
        long x = firstRank / ListLevel, y = secondRank / ListLevel;
        if (x == 0 && y == 6 && a == ListKind.Set && b == ListKind.Dynamic || x == 6 && y == 0 && a == ListKind.Dynamic && b == ListKind.Set) return 0;
        if (x != y) return x < y ? -1 : 1;
        if (a != ListKind.Open || b != ListKind.Open) return 0;
        int order = Conversions.CompareCosts(firstRank % ListLevel, secondRank % ListLevel);
        if (order != 0 || first.ElementType is not { } firstElement || second.ElementType is not { } secondElement) return order;
        // A list of nil, untyped pointers and objects alone ([nil], [P], [nil, D], [P, D]) as nil goes to the element types: of
        // two classes the descendant's, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: Bracketed Lists Among Overloads of
        // Sets and Arrays Where dcc64 Ranks Them Otherwise", its probes).
        bool nils = elements.TrueForAll(element => element.Type is { } type
            && TypeRelations.Root(type) is { TypeKind: TypeKind.Nil or TypeKind.Class } or { TypeKind: TypeKind.Pointer, ElementType: null });
        return nils ? Conversions.NilSpecificity(firstElement, secondElement) : 0;
    }

    /// <summary>
    /// Of two open arrays' element types, which an empty list ([]) goes to first, as dcc64 37.0 takes it (CompareListRanks;
    /// TO-DO-PAS "Native Pascal: A Bracketed List Among Overloads Where dcc64 Ranks Its Values", its probes): an integer
    /// type before a real, two integer types in the order a narrowing takes them (the largest first, an unsigned one before
    /// a signed one of its size: Cardinal before Integer, Integer before Word, Byte before ShortInt), two floats the larger
    /// first (Double and Extended alike), of two classes the ancestor first, others alike (a Currency beside a float, a Char
    /// beside an Integer). Strings, characters and pointers to characters dcc64 ranks pairwise in no one order (string before
    /// AnsiString and Char, Char before AnsiString, AnsiString before AnsiChar, AnsiChar before string), each pair as its
    /// probes found it (EmptyTextOrder).
    /// </summary>
    static int CompareEmptyElements(TypeSymbol? first, TypeSymbol? second)
    {
        if (first is null || second is null || IsOpenType(first) || IsOpenType(second)) return 0;
        if (EmptyTextKind(first) is >= 0 and var firstText && EmptyTextKind(second) is >= 0 and var secondText)
        {
            if (firstText == secondText) return 0;
            int low = Math.Min(firstText, secondText), high = Math.Max(firstText, secondText);
            int winner = EmptyTextOrder[low][high - low - 1] switch { 'r' => low, 'c' => high, _ => -1 };
            return winner == firstText ? -1 : winner == secondText ? 1 : 0;
        }
        var (x, y) = (TypeRelations.Root(first), TypeRelations.Root(second));
        if (x.TypeKind == TypeKind.Class && y.TypeKind == TypeKind.Class && x != y)
            return TypeRelations.DescendsFrom(y, x) ? -1 : TypeRelations.DescendsFrom(x, y) ? 1 : 0;
        if (x.TypeKind == TypeKind.Integer && y.TypeKind == TypeKind.Integer)
            return Conversions.IntegerConstantBeyondCost(first).CompareTo(Conversions.IntegerConstantBeyondCost(second));
        if (x.TypeKind == TypeKind.Integer && y.TypeKind == TypeKind.Real) return -1;
        if (x.TypeKind == TypeKind.Real && y.TypeKind == TypeKind.Integer) return 1;
        if (x.TypeKind != TypeKind.Real || y.TypeKind != TypeKind.Real || IsScaledReal(x) || IsScaledReal(y)) return 0;
        return (TypeLayout.Of(y).Size ?? 0).CompareTo(TypeLayout.Of(x).Size ?? 0);

        static bool IsScaledReal(TypeSymbol real) => real.Name is "Currency" or "Comp";
    }

    /// <summary>
    /// A text type's place in EmptyTextOrder: 0 string, 1 AnsiString (of another code page too), 2 WideString, 3 UTF8String,
    /// 4 RawByteString, 5 a short string, 6 Char, 7 AnsiChar, 8 PChar, 9 PAnsiChar; -1 for another type.
    /// </summary>
    static int EmptyTextKind(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        if (root.TypeKind == TypeKind.String)
        {
            if (root.MaxLength is not null) return 5;
            if (TypeRelations.IsByteString(root)) return TypeRelations.CodePageOf(type) switch { 65001 => 3, 65535 => 4, _ => 1 };
            return root.Name.Equals("WideString", StringComparison.OrdinalIgnoreCase) ? 2 : 0;
        }
        if (root.TypeKind == TypeKind.Char) return (root.Size ?? 2) == 1 ? 7 : 6;
        return TypeRelations.CharPointerElement(root) is { } character ? ((character.Size ?? 2) == 1 ? 9 : 8) : -1;
    }

    /// <summary>
    /// Of two open arrays of text types (EmptyTextKind), which an empty list goes to, as dcc64 37.0 takes it, in either order
    /// of declaration (its probes): row i, the character for each kind j after it, 'r' the row's kind, 'c' the column's, 'x'
    /// neither (E2251).
    /// </summary>
    static readonly string[] EmptyTextOrder =
    [
        "rrrrrrcrc", // string: before AnsiString, WideString, UTF8String, RawByteString, ShortString, Char, PChar; after AnsiChar, PAnsiChar
        "ccxrcrcr",  // AnsiString: after WideString, UTF8String, Char, PChar; before ShortString, AnsiChar, PAnsiChar; RawByteString E2251
        "rrrrcrc",   // WideString: before UTF8String, RawByteString, ShortString, Char, PChar; after AnsiChar, PAnsiChar
        "xrcrcr",    // UTF8String: before ShortString, AnsiChar, PAnsiChar; after Char, PChar; RawByteString E2251
        "rcrcr",     // RawByteString: before ShortString, AnsiChar, PAnsiChar; after Char, PChar
        "crxc",      // ShortString: after Char, PAnsiChar; before AnsiChar; PChar E2251
        "xxx",       // Char beside AnsiChar, PChar, PAnsiChar: E2251
        "xx",        // AnsiChar beside PChar, PAnsiChar
        "x",         // PChar beside PAnsiChar
    ];

    /// <summary>
    /// How an element of a bracketed list converts to an open or a dynamic array's element type, as dcc64 37.0 ranks it among
    /// overloads (ListCost, OpenArrayCost; TO-DO-PAS "Native Pascal: A Bracketed List Among Overloads Where dcc64 Ranks Its
    /// Values" and "Native Pascal: A Bracketed List Among Overloads of array of const as dcc64", their probes): its level, 0
    /// of the element type itself; 1 one dcc64 takes as it is, alike with an array of const's (an integer constant the type
    /// holds, by its value, a typecast's of another type too, but one of 4 bytes at most to an 8-byte type; a Boolean
    /// condition, IsBooleanCondition, and a ByteBool or a WordBool to a Boolean; a character constant to the other
    /// character type; a distinct type of the type, a class to an ancestor, a pointer to an untyped one and back, nil to a
    /// typed one or to a procedural type, a pointer to a procedural type, a string or character constant to a character
    /// pointer, a Double to an Extended, an Int64 to a Comp, ValueTakenAsGiven; to a long string
    /// text of its kind, UTF-16 or bytes, TextFamily, as a short string or a PAnsiChar to an AnsiString); 2 any other that
    /// loses no values (a Byte or a subrange 0..200 to a Byte, an integer constant to an Int64 or a real, a real constant
    /// to a real, an AnsiString to a string, nil to a class, a pointer to a class); 3 one to a Variant; 4
    /// one by a record's class operator Implicit; 6 one that loses values (a real constant to a Double); 7 a class reference
    /// to an untyped pointer; 8 an integer constant beyond the type. A NativeInt to an Int64, nil to an untyped pointer and a
    /// procedural variable to its own type are level 0. With the conversion's cost, by which two open arrays at one level
    /// rank (an integer constant's by its value, Byte before Integer). Level -1 where the element does not convert.
    /// </summary>
    (int Level, long Cost) ElementRank(TypeSymbol element, ExpressionInfo item, TypeSymbol itemType, ExpressionSyntax? syntax)
    {
        var elementRoot = TypeRelations.Root(element);
        bool integerConstant = item.IsConstant && OrdinalOf(item.Value) is not null && IsIntegerType(item.Type);
        if (integerConstant && elementRoot.TypeKind == TypeKind.Integer)
        {
            if ((syntax is null || !IsUntypedInteger(syntax, item)) && (itemType == element || TypeRelations.SameType(element, itemType))) return (0, 0);
            var value = OrdinalOf(item.Value)!.Value;
            decimal? low = element.Low ?? elementRoot.Low, high = element.High ?? elementRoot.High;
            if (value < low || value > high) return (8, Conversions.IntegerConstantBeyondCost(element));
            bool wider = Conversions.IntegerSizeAndSign(element).Size == 8 && Conversions.IntegerSizeAndSign(itemType).Size < 8;
            return (wider ? 2 : 1, Conversions.IntegerConstantCost(element));
        }
        if (itemType != element && TypeRelations.IsWin64Identical(element, itemType)) return (0, 0);
        if (item.IsConstant && item.Value is string or char && TypeRelations.CharPointerElement(elementRoot) is not null) return (1, 0);
        // 0 to a pointer type: nil, at level 2, a typed pointer before an untyped one (ZeroToNil, ZeroToNilCost).
        if (ZeroToNil(element, item, syntax)) return (2, ZeroToNilCost(element));
        var conversion = ValueConversion(element, item, itemType);
        if (!conversion.IsImplicit)
            return elementRoot.TypeKind == TypeKind.Record && Conversions.Operator(itemType, element, typecast: false) is not null ? (4, 60) : (-1, 0);
        var itemRoot = TypeRelations.Root(itemType);
        if (itemRoot.TypeKind == TypeKind.Nil && elementRoot is { TypeKind: TypeKind.Pointer, ElementType: null }) return (0, 0);
        bool condition = IsBooleanCondition(element, item, itemType, syntax);
        if (conversion.Kind == ConversionKind.Identity && !condition && !(item.IsConstant && itemRoot.TypeKind == TypeKind.Real)) return (0, 0);
        int costClass = Conversions.CostClass(conversion.Cost);
        if (costClass > 0) return (costClass switch { 1 => 3, 2 => 6, 3 => 7, _ => 8 }, conversion.Cost);
        bool asGiven = (elementRoot.TypeKind, itemRoot.TypeKind) switch
        {
            (TypeKind.String, _) when elementRoot.MaxLength is null && TextFamily(itemType) is > 0 and var family => family == TextFamily(elementRoot),
            (TypeKind.Char, TypeKind.Char) when item.IsConstant => true,
            (TypeKind.Procedural, TypeKind.Nil or TypeKind.Pointer) => true,
            (not TypeKind.Pointer, TypeKind.Pointer) => false,
            _ => ValueTakenAsGiven(element, item, itemType, conversion.Cost, integerConstant),
        };
        return (condition || asGiven ? 1 : 2, conversion.Cost);
    }

    /// <summary>
    /// Whether a Boolean element of a bracketed list given to a Boolean is a constant (True), an operation's value (I = 1, not
    /// B, B and C), an intrinsic routine's (Odd(I)) or a value of another Boolean type (a WordBool), which dcc64 37.0 ranks as
    /// it ranks an integer constant there, not as a value of the type itself, as a Boolean variable or a function's result is
    /// (ListCost, ElementRank): of overloads of a set and a dynamic array of Boolean, Take([True]) takes the set's, beside an
    /// array of const E2251.
    /// </summary>
    bool IsBooleanCondition(TypeSymbol element, ExpressionInfo item, TypeSymbol itemType, ExpressionSyntax? syntax)
    {
        if (TypeRelations.Root(element).TypeKind != TypeKind.Boolean || TypeRelations.Root(itemType).TypeKind != TypeKind.Boolean) return false;
        if (item.IsConstant || !TypeRelations.SameType(element, itemType)) return true;
        return syntax is not null && WithoutParentheses(syntax) switch
        {
            UnaryExpressionSyntax or BinaryExpressionSyntax => true,
            InvocationExpressionSyntax invocation => NamedSymbol(invocation.Expression) is RoutineSymbol { Intrinsic: not Intrinsic.None },
            _ => false,
        };
    }

    /// <summary>
    /// Whether an integer constant has the type an untyped one takes (a literal's, a folded expression's: Integer,
    /// Cardinal, Int64 or UInt64) rather than one a typecast gave it, in the argument or in a constant's declaration.
    /// </summary>
    bool IsUntypedInteger(ExpressionSyntax syntax, ExpressionInfo info) => compilation.IsUntypedInteger(syntax, info.Type, info.Symbol);

    /// <summary>
    /// The class operator Implicit a value converts to a type by, where either is a record, as dcc64 chooses it among the
    /// records' operators (Conversions.Operator), an untyped integer constant by its value; null where none applies or two
    /// rank alike (E2010 where nothing else converts it).
    /// </summary>
    RoutineSymbol? ImplicitOperator(TypeSymbol target, ExpressionSyntax? syntax, ExpressionInfo value) =>
        value.Type is null ? null : Conversions.Operator(value.Type, target, typecast: false, UntypedConstant(syntax, value));

    /// <summary>
    /// A record's class operator Implicit from a procedural type that takes a procedure's value named alone (a procedural
    /// value's, R := PA, MR := NM; a routine's name, one of its overloads, R := Q, R := Q1, MR := O.M, RR := TFoo.CM) or an
    /// anonymous method, as dcc64 37.0 converts them in an assignment (TO-DO-PAS "Native Pascal: A Record's Implicit
    /// Operator From a Procedural Type"); the first that takes it, null for none.
    /// </summary>
    RoutineSymbol? ProceduralImplicit(TypeSymbol target, ExpressionSyntax syntax, ExpressionInfo value)
    {
        if (value.IsError || value.IsType || value.Symbol is RoutineSymbol { Intrinsic: not Intrinsic.None }
            || TypeRelations.Root(target) is not { TypeKind: TypeKind.Record, Members: { } members } record) return null;
        var inner = WithoutParentheses(syntax);
        if (value.Candidates is not null && MethodValueWithoutObject(syntax, value) is not null) return null;
        bool throughType = value.Candidates is not null && NamedThroughType(inner);
        foreach (var symbol in members.Find("Implicit") ?? [])
        {
            if (symbol is not RoutineSymbol { RoutineKind: RoutineKind.Operator, Parameters.Count: 1, ReturnType: { } result } candidate
                || TypeRelations.Root(result) != record || candidate.Parameters[0].Type is not { } parameter
                || TypeRelations.Root(parameter) is not { TypeKind: TypeKind.Procedural, Signature: not null }) continue;
            bool takes = inner switch
            {
                AnonymousMethodExpressionSyntax anonymous => AnonymousFits(anonymous, parameter),
                _ when value.Candidates is { } routines => ProceduralCandidates(routines).Exists(routine => ProceduralValueError(parameter, routine, throughType) is null),
                _ => value.Type is { } type && TypeRelations.Root(type).TypeKind == TypeKind.Procedural && Conversions.Classify(parameter, type).IsImplicit,
            };
            if (takes) return candidate;
        }
        return null;
    }

    /// <summary>An untyped integer constant's value, which ranks a record's Implicit operators (PascalCompilation.UntypedIntegerValue); null for another value.</summary>
    decimal? UntypedConstant(ExpressionSyntax? syntax, ExpressionInfo value) =>
        syntax is not null && value.IsConstant ? compilation.UntypedIntegerValue(syntax, value.Type, value.Symbol) : null;

    /// <summary>
    /// Whether an integer constant a record's class operator Implicit takes is beyond the bounds of the operator's integer
    /// parameter, which dcc64 37.0 passes cut to the parameter's size with W1012, assigned or given as an argument (TO-DO-PAS
    /// "Native Pascal: Operators Ranked Beside Standard Conversions": RC := -1 and TakeC(-2) of an operator from Cardinal,
    /// RW := 70000 of one from Word).
    /// </summary>
    static bool BeyondOperatorParameter(RoutineSymbol conversion, ExpressionInfo value) =>
        value.IsConstant && OrdinalOf(value.Value) is { } ordinal && IsIntegerType(value.Type)
        && conversion.Parameters is [{ Type: { } taken }] && TypeRelations.Root(taken).TypeKind == TypeKind.Integer
        && taken.Low is { } low && taken.High is { } high && (ordinal < low || ordinal > high);

    /// <summary>
    /// What a value converted by a record's class operator Implicit costs as an argument: more than the conversions that
    /// need none, and more again by the conversion the operator's parameter or result needs, so that of a record's
    /// operator to Cardinal a parameter of Int64 takes it before one of Integer, as dcc64 chooses; -1 where none applies.
    /// </summary>
    long OperatorCost(TypeSymbol target, ExpressionSyntax syntax, ExpressionInfo value)
    {
        if (ImplicitOperator(target, syntax, value) is not { } conversion) return -1;
        return 60 + Conversions.OperatorSideCost(conversion, value.Type!, target, UntypedConstant(syntax, value));
    }

    /// <summary>
    /// The class operator Implicit of a record that takes a bracketed list given to it, as a set of the elements' type, as
    /// dcc64 takes TakeFlags([tfLeft]) through an operator from a set; null where none takes it, or two do.
    /// </summary>
    RoutineSymbol? SetListOperator(TypeSymbol record, List<ExpressionInfo> elements)
    {
        if (TypeRelations.Root(record) is not { Members: { } members }) return null;
        RoutineSymbol? chosen = null;
        foreach (var symbol in members.Find("Implicit") ?? [])
        {
            if (symbol is not RoutineSymbol { RoutineKind: RoutineKind.Operator, Parameters.Count: 1, ReturnType: { } result } candidate
                || TypeRelations.Root(result) != TypeRelations.Root(record)
                || candidate.Parameters[0].Type is not { } parameter || TypeRelations.Root(parameter) is not { TypeKind: TypeKind.Set, ElementType: { } element }) continue;
            bool takes = true;
            foreach (var item in elements)
                if (!item.IsError && !IsOpenType(item.Type) && !TypeRelations.AreCompatible(element, item.Type!)) takes = false;
            if (!takes) continue;
            if (chosen is not null) return null;
            chosen = candidate;
        }
        return chosen;
    }

    /// <summary>
    /// An argument to an open array (array of T, array of const): a bracketed list of T's, an array of T; -1 for others. A
    /// bracketed list's cost is its rank (ListRank): to an array of const level 10, an empty list's too; to an open array,
    /// its worst element's level (ElementRank) ten times, with that element's conversion's cost, as dcc64 37.0 ranks them
    /// (TO-DO-PAS "Native Pascal: A Bracketed List Among Overloads Where dcc64 Ranks Its Values" and "Native Pascal: A
    /// Bracketed List Among Overloads of array of const as dcc64", their probes; CompareListRanks): [I] of an Integer an
    /// open array of Integer's before an array of const's, [1], [Byte(1)] and [D] of a Double to an array of Extended
    /// E2251 beside it, [B] of a Byte the array of const's before an open array of Integer's; an element that loses values
    /// after a set's value of another type and a dynamic array's that loses values ([I] of an Integer to an open array of
    /// Byte after a set or a dynamic array of Byte). A routine's name in a list given to an open array of a procedural type
    /// is the routine, the overload its type takes, as for an argument (TakesRoutineElement), not its call, as dcc64 37.0
    /// passes it (TO-DO-PAS "Native Pascal: A Function's Name in a Bracketed List Given to an Open Array of Functions":
    /// TakeFs([G]) of an array of function: Integer, TakeSs([GO]) of an array of function(N: Integer): Integer the overload
    /// of a parameter), at level 10 beside an array of const's (E2251), a reference to type's at a greater cost, so that of
    /// overloads of an array of TF and of Integer, TakeOv([G]) takes the latter's. A function's procedural value is its call
    /// to an element type that takes no procedural value (TakeOI([F]) of an array of Integer, as dcc64 37.0 calls it), and
    /// where a dynamic array is among the call's overloads (listsCalled) a function's name or procedural value is its call to
    /// any element type, a procedural one too (TakeB([G]) and TakeB([F]) of overloads of an open array and a dynamic array
    /// of TFunc E2250; TO-DO-PAS "Native Pascal: A Function's Name in a Bracketed List of Procedural Values, and a Set Given
    /// an Enumeration's List, as dcc64", its probes).
    /// </summary>
    long OpenArrayCost(TypeSymbol parameter, Argument argument)
    {
        var element = parameter.ElementType;
        if (argument.Elements is { } elements)
        {
            if (parameter.TypeKind == TypeKind.ArrayOfConst) return BadConstElement(elements) < 0 ? ListRank(10, 0) : -1;
            if (element is null || IsOpenType(element) || elements.Count == 0) return ListRank(10, 0);
            long worst = 0;
            List<ExpressionSyntax> items = WithoutParentheses(argument.Syntax) is SetConstructorSyntax listed ? ListItems(listed) : [];
            bool called = listsCalled.Contains(argument.Syntax);
            for (int j = 0; j < elements.Count; j++)
            {
                var item = elements[j];
                if (item.IsError) continue;
                var syntax = items.Count == elements.Count ? items[j] : null;
                bool function = called && item.Candidates is { Count: > 0 } functions && functions.All(routine => routine.ReturnType is not null);
                if (parameter.TypeKind == TypeKind.OpenArray && !function && TakesRoutineElement(element, argument, j) is { } takes)
                {
                    if (!takes) return -1;
                    worst = Math.Max(worst, ListRank(10, TypeRelations.Root(element).IsReference ? 3 : 2));
                    continue;
                }
                // Its call costs more than the value itself would cost to an array of its type, as for an argument (ArgumentCost):
                // T1([F]) of overloads of open arrays of TFunc and of Integer takes the first.
                long callCost = 0;
                if ((called || !KeepsProceduralValue(element)) && syntax is not null && CallableResult(syntax, item) is { } result)
                    (item, callCost) = (ExpressionInfo.OfValue(result), 30);
                // An untyped parameter's value is none (TakeOpen([1, X]): E2010 'Integer' and 'procedure, untyped pointer or
                // untyped parameter', as dcc64 37.0 reports it).
                if (IsUntypedValue(item)) return -1;
                if (IsOpenType(item.Type)) continue;
                // An interface type's name to an open array of TGUID, its GUID (GuidArgument).
                if (InterfaceNamed(item) is not null && IsGuidType(element)) continue;
                // A class's name is a value of class of the class (ClassNameReference), as an argument is ([TButton, TEdit] to an
                // array of TPersistentClass, RegisterClasses's). An element a record's class operator Implicit converts, as for
                // an argument ([1, 'x'] to an array of TValue, TO-DO-PAS "Native Pascal: System.Rtti"), as Delphi converts it.
                var itemType = ClassNameReference(item) ?? item.Type!;
                var (level, cost) = ElementRank(element, item, itemType, syntax);
                if (level < 0) return -1;
                worst = Math.Max(worst, ListRank(level * 10, cost + callCost));
            }
            return worst;
        }
        var type = argument.Info.Type;
        // An untyped parameter's value is no array (TakeOpen(X), TakeArr(X) of an array of const: E2010, as dcc64 37.0 reports it).
        if (IsUntypedValue(argument.Info)) return -1;
        if (argument.Info.IsError || IsOpenType(type)) return 50;
        var root = TypeRelations.Root(type!);
        // A single value of the element type that is a variable or a function's result (IsSingleOpenValue), an open array of
        // one element as dcc64 37.0 passes it, an array of const's TVarRec too, at a cost between an identity's and any
        // conversion's, as dcc64 ranks it: of P(const A: array of Integer) and P(A: Int64), P(I) of an Integer calls the
        // first, of it and P(A: Integer) the second (TO-DO-PAS "Native Pascal: A Single Value Given to an Open Array Parameter").
        if (IsSingleOfElement(parameter, type!) && IsSingleOpenValue(argument.Syntax, argument.Info)) return 1;
        // An array of const takes another (forwarded) and an array of TVarRec.
        if (parameter.TypeKind == TypeKind.ArrayOfConst)
            return root.TypeKind == TypeKind.ArrayOfConst ? 0
                : root.TypeKind is TypeKind.Array or TypeKind.DynamicArray or TypeKind.OpenArray && root.ElementType is { } record && element is not null && TypeRelations.SameType(record, element) ? 2 : -1;
        // An array of NativeInt to an open array of Int64 and back, one element type to dcc64 37.0 on Win64 (IsWin64Identical),
        // its elements' address converted (Lowerer.OpenArrays.cs' OpenArgument).
        if (root.TypeKind is TypeKind.Array or TypeKind.DynamicArray or TypeKind.OpenArray && root.ElementType is { } given)
            return element is null || IsOpenType(element) || given == element || TypeRelations.SameType(given, element)
                || TypeRelations.IsWin64Identical(given, element) ? 2 : -1;
        // A string is an open array of its characters to an array of Char.
        if (root.TypeKind == TypeKind.String && element is not null && TypeRelations.Root(element).TypeKind == TypeKind.Char) return -1;
        return -1;
    }

    /// <summary>
    /// Whether an open array's procedural element type takes an element of a bracketed list that names routines, not their
    /// call, as its value, an overload of them (ProceduralCandidates, ProceduralValueError), as for an argument (ArgumentCost;
    /// OpenArrayCost); null where the element is no such name (a call written so, G(), a function's value of a type not
    /// known, an overloaded procedure's), or a routine's address a plain procedural type takes none of, an untyped Pointer,
    /// or where the list's elements are not each one's (a range). A procedure's name that is not overloaded
    /// (PlainProcedureNamed) is such a name, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Plain Procedure's Name
    /// Alone in a Bracketed List": TakeON([P0]) of an array of procedure(N: Integer) E2009 'Parameter lists differ').
    /// </summary>
    bool? TakesRoutineElement(TypeSymbol element, Argument argument, int index)
    {
        if (TypeRelations.Root(element) is not { TypeKind: TypeKind.Procedural, Signature: not null } procedural
            || argument.Elements is not { } elements || argument.Syntax is not SetConstructorSyntax list || list.Elements.Count != elements.Count || HasRange(list)
            || elements[index] is not { IsError: false, Candidates: { } routines } item
            || IsOpenType(item.Type) && PlainProcedureNamed(list.Elements[index], item) is null)
            return null;
        var named = WithoutParentheses(list.Elements[index]);
        if (named is InvocationExpressionSyntax) return null;
        bool throughType = NamedThroughType(named);
        if (ProceduralCandidates(routines).Any(routine => ProceduralValueError(element, routine, throughType) is null)) return true;
        return named is AddressOfExpressionSyntax && !procedural.IsReference ? null : false;
    }

    /// <summary>
    /// Whether a value's type is an open array parameter's element type, a single element's (IsSingleOpenValue), a NativeInt
    /// an Int64's (IsWin64Identical).
    /// </summary>
    static bool IsSingleOfElement(TypeSymbol parameter, TypeSymbol type) =>
        parameter.ElementType is { } element && !IsOpenType(element)
        && (type == element || TypeRelations.SameType(type, element) || TypeRelations.IsWin64Identical(type, element));

    /// <summary>
    /// Whether a value of an open array's element type is one dcc64 37.0 passes as an open array of one element (TO-DO-PAS
    /// "Native Pascal: A Single Value Given to an Open Array Parameter"): a variable (IsVariable), a const parameter, a
    /// typed constant, a property's value, or a call's result (IsCallResult), a class operator's among them; not a
    /// constant, nor a value another operator, a typecast that converts or one of System's routines dcc64 does not call
    /// makes (OpenArgumentError).
    /// </summary>
    bool IsSingleOpenValue(ExpressionSyntax syntax, ExpressionInfo info)
    {
        if (info.IsConstant) return false;
        switch (syntax)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                return IsSingleOpenValue(parenthesized.Expression, info);
            case BinaryExpressionSyntax or UnaryExpressionSyntax:
                return compilation.GetOperator(syntax) is not null;
            case IndexExpressionSyntax index when NamedSymbol(index.Expression) is PropertySymbol:
                return true;
        }
        return IsVariable(syntax, info) || IsCallResult(syntax) || NamedSymbol(syntax) is ParameterSymbol or ConstantSymbol { IsTyped: true } or PropertySymbol or VariableSymbol;
    }

    /// <summary>
    /// Whether a value is a call's result, which dcc64 37.0 keeps in a temporary that an open array of its type takes: a
    /// routine's or a method's call, by its name alone too, a procedural value's, and of System's routines those dcc64
    /// calls (CalledForOpenArray); a typecast is none.
    /// </summary>
    bool IsCallResult(ExpressionSyntax syntax)
    {
        switch (WithoutParentheses(syntax))
        {
            case InvocationExpressionSyntax invocation:
                return !IsTypecastCallee(invocation.Expression)
                    && (NamedSymbol(invocation.Expression) is not RoutineSymbol { Intrinsic: not Intrinsic.None and var intrinsic } || CalledForOpenArray(intrinsic));
            case var named and (IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax):
                return NamedSymbol(named) is RoutineSymbol routine
                    ? routine.Intrinsic == Intrinsic.None || CalledForOpenArray(routine.Intrinsic)
                    : compilation.GetImplicitCall(named) is not null;
            default:
                return false;
        }
    }

    /// <summary>
    /// The System routines whose result dcc64 37.0 passes to an open array of its type as a call's (its probes: Copy(S, 1, 2),
    /// Sqrt(X), Random(5), ParamStr(1)…, Random, ParamCount and ParamStr being System.pas's routines); Abs, Length, Ord, Succ,
    /// Pred, Round, Trunc, Chr, Odd, Hi, Sqr, Swap, Concat and the others it makes as expressions (E2010, E2036).
    /// </summary>
    static bool CalledForOpenArray(Intrinsic intrinsic) =>
        intrinsic is Intrinsic.Copy or Intrinsic.UpCase or Intrinsic.Pos
            or Intrinsic.Sqrt or Intrinsic.Sin or Intrinsic.Cos or Intrinsic.ArcTan or Intrinsic.Ln or Intrinsic.Exp or Intrinsic.Frac or Intrinsic.Int;

    /// <summary>
    /// dcc64 37.0's error for an argument that is no bracketed list and that an open array parameter does not take, in its
    /// order (TO-DO-PAS "Native Pascal: A Single Value Given to an Open Array Parameter"): a constant's E2192, of any type,
    /// to an array of const too; E2010 for a value neither of the element type nor an array of it, a var or out
    /// parameter's too; then, of the element type, for a var or out parameter (otherwise VariableRequired) a call's result
    /// E2036 and any other value E2197, for a const or value one E2036 for a value dcc64 holds in memory (a string, a
    /// variant, a dynamic array, a set of more than 8 bytes) or that Chr, Swap or Sqr of an integer makes, and E2010 for
    /// another; otherwise for a list and an array.
    /// </summary>
    ArgumentError OpenArgumentError(TypeSymbol parameter, Argument argument, ArgumentError otherwise)
    {
        if (argument.Elements is not null) return otherwise;
        var info = argument.Info;
        if (info.IsConstant) return ArgumentError.OpenConstant;
        // An array of the element type that is no variable, given to a var or out parameter, is E2197 as any.
        if (info.Type is not { } type || !IsSingleOfElement(parameter, type)) return OpenArrayCost(parameter, argument) >= 0 ? otherwise : ArgumentError.Incompatible;
        if (otherwise == ArgumentError.VariableRequired) return IsCallResult(argument.Syntax) ? ArgumentError.OpenVariable : otherwise;
        var root = TypeRelations.Root(type);
        bool variableRequired = root.TypeKind is TypeKind.String or TypeKind.Variant or TypeKind.DynamicArray || root.TypeKind == TypeKind.Set && TypeLayout.Of(type).Size > 8
            || WithoutParentheses(argument.Syntax) is InvocationExpressionSyntax call && NamedSymbol(call.Expression) is RoutineSymbol { Intrinsic: var intrinsic }
                && (intrinsic is Intrinsic.Chr or Intrinsic.Swap || intrinsic == Intrinsic.Sqr && root.TypeKind == TypeKind.Integer);
        return variableRequired ? ArgumentError.OpenVariable : ArgumentError.Incompatible;
    }

    /// <summary>
    /// The first element of a bracketed list given to an array of const of a type Delphi does not take there, E2150's (TO-DO-PAS "Native Pascal: The Run-Time Library"): a record, an enumeration, a set or an array; -1 for none.
    /// An untyped parameter's value too (TakeArr([X]), Format('%d', [X]) E2250 of its overloads, as dcc64 37.0 reports them).
    /// </summary>
    static int BadConstElement(List<ExpressionInfo> elements)
    {
        for (int i = 0; i < elements.Count; i++)
            if (IsUntypedValue(elements[i]) || !elements[i].IsError && elements[i].Type is { } type && !IsOpenType(type)
                && TypeRelations.Root(type).TypeKind is TypeKind.Record or TypeKind.Enumeration or TypeKind.Set or TypeKind.Array or TypeKind.DynamicArray)
                return i;
        return -1;
    }

    /// <summary>
    /// The routine a call chooses among a name's routines by its arguments (see the file's comment): the chosen one, also
    /// where its arguments are wrong (reported) so that its result is the call's; null where the call is E2250 or E2251.
    /// The arguments beyond the most parameters any of the routines has are each E2034, and the call is resolved with the
    /// others alone, as dcc64 37.0 resolves it (TO-DO-PAS "Native Pascal: E2034 for Too Many Arguments"): Random(1, 2) is
    /// E2034 at the 2, Ov('a', 2, 3) of Ov(Integer) and Ov(Integer, Integer) E2034 at the 3 and E2250; reported before
    /// the overloads' errors, which dcc64 reports at the call's end, and of a routine that is not overloaded after its
    /// arguments' (Pair(1, 'a', 3): E2010, then E2034). BindInvocation binds those arguments without their diagnostics
    /// (MostParameters), as dcc64 binds none of them.
    /// </summary>
    RoutineSymbol? ResolveCall(IReadOnlyList<RoutineSymbol> candidates, List<Argument> arguments, SyntaxToken name, SyntaxNode? nameNode)
    {
        // The arguments' own diagnostics, held (BindArguments), come with the call's checks, through its flood control (Binder.cs,
        // "A call's errors in dcc64's order").
        var flood = new Flood(this);
        noOverloadFirst = null;
        // Routines of a C# library's view that Pascal cannot use, every one: NP0007 at the call's name, its arguments not
        // checked against their stand-ins (Binder.Views.cs).
        if (NoneUsable(candidates, name))
        {
            Release(arguments, flood);
            if (nameNode is not null) compilation.Reference(nameNode, candidates[0]);
            CheckUsable(candidates[0], nameNode, name);
            return candidates[0];
        }
        int most = MostParameters(candidates);
        if (arguments.Count <= most) return Resolve(candidates, arguments, name, nameNode, flood);
        bool overloaded = Overloaded(candidates);
        if (overloaded)
        {
            Release(arguments, flood);
            Flooded(flood, () => ReportTooMany(arguments, most));
        }
        var chosen = Resolve(candidates, arguments.GetRange(0, most), name, nameNode, flood);
        if (!overloaded)
        {
            Release(arguments, flood);
            Flooded(flood, () => ReportTooMany(arguments, most));
        }
        return chosen;
    }

    /// <summary>
    /// Whether a call's routines are overloads: two or more, or one declared overload alone, which dcc64 37.0 checks as
    /// overloads (TO-DO-PAS "Native Pascal: E2250 for a Lone Routine Declared overload": X('a'), X, V(5), X(1, 2) of
    /// X(N: Integer); overload alone E2250, E2034 before it, as of two).
    /// </summary>
    static bool Overloaded(IReadOnlyList<RoutineSymbol> candidates) => candidates.Count > 1 || candidates[0].IsOverload;

    /// <summary>The most parameters any of a call's routines has, beyond which an argument is E2034.</summary>
    static int MostParameters(IReadOnlyList<RoutineSymbol> candidates)
    {
        int most = 0;
        foreach (var candidate in candidates) most = Math.Max(most, candidate.Parameters.Count);
        return most;
    }

    /// <summary>E2034 at each argument beyond the most parameters a call's routines have, as dcc64 37.0 reports each.</summary>
    void ReportTooMany(List<Argument> arguments, int most)
    {
        for (int i = most; i < arguments.Count; i++) Report(arguments[i].Syntax, BindingErrors.TooManyParameters);
    }

    /// <summary>
    /// ResolveCall of arguments that no routine has too many of: a routine that is not overloaded or generic argument by
    /// argument (ResolveAlone); others, one declared overload alone among them (Overloaded), with the arguments' own
    /// diagnostics first (ResolveAmong).
    /// </summary>
    RoutineSymbol? Resolve(IReadOnlyList<RoutineSymbol> candidates, List<Argument> arguments, SyntaxToken name, SyntaxNode? nameNode, Flood flood)
    {
        if (!Overloaded(candidates) && candidates[0].TypeParameters.Count == 0) return ResolveAlone(candidates[0], arguments, name, nameNode, flood);
        Release(arguments, flood);
        RoutineSymbol? chosen = null;
        Flooded(flood, () => chosen = ResolveAmong(candidates, arguments, name, nameNode));
        return chosen;
    }

    /// <summary>
    /// A call of a routine that is not overloaded or generic, as dcc64 37.0 checks it (TO-DO-PAS "Native Pascal: Diagnostics
    /// After an Error as dcc64 Gives Them"): each argument's own diagnostics, then its check against its parameter, its
    /// error where the parameter does not take it (ReportWrongArgument) and W1012 for an integer constant beyond the
    /// parameter's type (ArgumentRange), one argument after another, an argument in error passed over; then E2035 where
    /// arguments are missing. All through the call's flood control (Pair('a', 'b') one E2010, Three(1, 'b') no E2035).
    /// </summary>
    RoutineSymbol ResolveAlone(RoutineSymbol routine, List<Argument> arguments, SyntaxToken name, SyntaxNode? nameNode, Flood flood)
    {
        for (int i = 0; i < arguments.Count; i++)
        {
            Release(arguments[i], flood);
            // A routine's name of overloads two or more of which are called without arguments, given to a parameter that
            // takes no routine: its call first (OverloadCalled), E2251 where they tie, before the argument's check, as
            // dcc64 37.0 reports them (TakeI(P) of P and P(N: Integer = 1) E2251, then E2010).
            if (i < routine.Parameters.Count && routine.Parameters[i] is { Modifier: not (ParameterModifier.Var or ParameterModifier.Out), Type: { } wanted }
                && !IsOpenType(wanted) && !KeepsProceduralValue(wanted) && arguments[i].Elements is null)
            {
                var given = arguments[i];
                ExpressionInfo called = given.Info;
                Flooded(flood, () => called = OverloadCalled(given.Syntax, given.Info));
                arguments[i] = given with { Info = called };
            }
            var argument = arguments[i];
            if (i < routine.Parameters.Count && argument.Info.Type == lengthRefusedType && argument.Elements is null)
            {
                var refusing = routine.Parameters[i];
                Flooded(flood, () => LengthRefusedArgument(refusing, argument));
                continue;
            }
            // A bracketed list with an element in error passed over, but for a name reported undeclared, which a set's list
            // takes as a value (UndeclaredElementsTaken).
            if (i >= routine.Parameters.Count || argument.Info.IsError && !ErroneousVariable(routine.Parameters[i], argument)
                || argument.Elements is { } elements && elements.Any(e => e.IsError && e.Type != undeclaredType))
                continue;
            var parameter = routine.Parameters[i];
            Flooded(flood, () =>
            {
                if (GuidArgument(parameter, argument)) return;
                if (ArgumentCost(parameter, argument, out var error) < 0) ReportWrongArgument(parameter, argument, error);
                else
                {
                    WarnLoopVariableArgument(parameter, argument);
                    NestedRoutineArgument(parameter, argument);
                }
                ArgumentRange(parameter, argument);
            });
        }
        if (arguments.Count < ParametersWanted(routine, name)) Flooded(flood, () => ReportCall(name, BindingErrors.NotEnoughParameters));
        if (nameNode is not null) compilation.Reference(nameNode, routine);
        ArgumentsCalled(routine, arguments);
        return routine;
    }

    /// <summary>
    /// A call's overloads in dcc64 37.0's order, which decides the one of a tie that is the call's after E2251 and the order
    /// of its related methods' lines (E2494): each type's or scope's routines where they are found, among them as dcc64 keeps
    /// them (OverloadOrder: W(Integer), W(string) and W(Double) that tie as W(Integer), W(Double), W(string), a public one
    /// before a private one declared before it; TO-DO-PAS "Native Pascal: A Method Refused With E2252 Still Among a Call's
    /// Overloads", its probes). Units' routines, which Scope.Lookup gathers from the nearest scope out, go the other way, the
    /// farthest unit's first: a uses clause's units in its order, then the unit's or program's own, so that the call's routine
    /// after E2251 (W1000 for SysUtils' StrLen beside AnsiStrings' where SysUtils is named first) and after E2250 (its result
    /// checked where it goes) is dcc64's, its E2494 lines in its order too (TO-DO-PAS "Native Pascal: W1000 After StrLen's
    /// E2251 in dcc64's Order of the Units", its probes of two and three units and of a program's own routine beside them).
    /// </summary>
    static IReadOnlyList<RoutineSymbol> InOverloadOrder(IReadOnlyList<RoutineSymbol> candidates)
    {
        if (candidates.Count < 2) return candidates;
        var groups = candidates.GroupBy(candidate => candidate.Container).ToList();
        if (groups.Count > 1 && groups.TrueForAll(group => group.Key is UnitSymbol)) groups.Reverse();
        var ordered = new List<RoutineSymbol>(candidates.Count);
        foreach (var group in groups) ordered.AddRange(OverloadOrder(group));
        return ordered;
    }

    /// <summary>
    /// The first of a call's overloads in dcc64 37.0's order (InOverloadOrder: the first declared) where ResolveCall found
    /// none that takes its arguments (E2250), whose result type is the call's, as dcc64 types it (Binder.Bodies.cs'
    /// BindInvocation); null otherwise.
    /// </summary>
    RoutineSymbol? noOverloadFirst;

    /// <summary>ResolveCall among overloads (Overloaded), or of a generic routine, taken in dcc64 37.0's order (InOverloadOrder).</summary>
    RoutineSymbol? ResolveAmong(IReadOnlyList<RoutineSymbol> candidates, List<Argument> arguments, SyntaxToken name, SyntaxNode? nameNode)
    {
        candidates = InOverloadOrder(candidates);
        bool overloaded = Overloaded(candidates);
        if (overloaded) ListsAmongOverloads(candidates, arguments);
        // An argument with an error reported in it: E2250 where no overload takes the arguments with it taken as dcc64 37.0
        // takes it (NoneTakesBeside); else, of two or more overloads none of them generic, those that take them ranked by
        // the others, then by it (BeatsBeside), E2251 where they tie, the one chosen the call's, as dcc64 37.0 chooses it
        // (TO-DO-PAS "Native Pascal: E2251 for Overloads Tied on an Argument in Error"). Beside a bracketed list with an
        // element in error, or of a generic routine, none is chosen; a generic routine that is not overloaded is still
        // E2035 for an argument missing.
        bool beside = false;
        foreach (var argument in arguments)
        {
            if (!argument.Info.IsError && (argument.Elements is null || !argument.Elements.Any(e => e.IsError))) continue;
            if (!overloaded && arguments.Count < ParametersWanted(candidates[0], name)) ReportCall(name, BindingErrors.NotEnoughParameters);
            if (overloaded && NoneTakesBeside(candidates, arguments, null))
            {
                ReportCall(name, (s, t) => BindingErrors.NoOverload(s, t, name.ValueText));
                CheckAgainstFirst(candidates[0], arguments, name);
                // Beside a name reported undeclared, the call of the first overload's result, as dcc64 37.0 types it (TO-DO-PAS
                // "Native Pascal: System Routines' Errors After an Undeclared Name, as dcc64", its probes: E :=
                // StringOfChar(Foo, 2) E2010 'TE' and 'string'; Binder.Bodies.cs' BindInvocation).
                if (arguments.Exists(given => given.Info.Type == undeclaredType)) noOverloadFirst = candidates[0];
            }
            else if (overloaded && candidates.Count > 1 && candidates.All(candidate => candidate.TypeParameters.Count == 0)
                && !arguments.Any(given => given.Elements is { } elements && elements.Any(e => e.IsError)))
            {
                beside = true;
                break;
            }
            return candidates.Count == 1 ? candidates[0] : null;
        }
        var applicable = new List<(RoutineSymbol Routine, long[] Costs)>();
        // A generic routine called without type arguments: its instance for those its arguments give (Binder.Generics.cs),
        // none where they break its constraints and it is one of several. Among overloads, none is considered where another
        // routine takes the arguments as they are (TakesAsGiven), as dcc64 37.0 decides. Arguments that give it no instance
        // are dcc64's error (Inferred's Refusal), where the routine is the call's only one, which stays the call's (E2531,
        // E2532, E2010 and E2033: ListTypeArgument, Incompatible); among several, E2531 and E2532 the call's, which then calls
        // none, and E2010's and E2033's routine left out.
        bool generics = candidates.Count == 1 || !candidates.Any(candidate => candidate.TypeParameters.Count == 0 && TakesAsGiven(candidate, arguments));
        var routines = new List<RoutineSymbol>();
        foreach (var candidate in candidates)
        {
            if (candidate.TypeParameters.Count == 0) routines.Add(candidate);
            else if (!generics) continue;
            else if (Inferred(candidate, arguments, candidates.Count == 1, out bool unmet, out var refused) is { } instance) routines.Add(instance);
            else if (refused is { } refusal)
            {
                if (candidates.Count > 1 && !refusal.AmongOverloads) continue;
                if (refusal.At is null) ReportCall(name, refusal.Make);
                else ReportArgument(refusal.At, refusal.Make);
                if (candidates.Count > 1) return null;
                routines.Add(candidate);
            }
            else if (!unmet) routines.Add(candidate);
        }
        // A routine's name that no overload takes, nor its call without arguments (RefusedAsCall): its call's own
        // error, E2035, E2250 of overloads (NotEnoughError), as dcc64 37.0 calls it there, from the token after it on;
        // it decides nothing more, as an argument in error (TO-DO-PAS "Native Pascal: E2250 for a Lone Routine Declared
        // overload": TakeO(H) of overloads of an Integer and a string, or of an Integer alone, E2250 'H' for
        // H(N: Integer); overload, E2035 for a function of a parameter that is not overloaded), but E2250 of the call
        // after it where none takes the others beside its call's result (NoneTakesBeside).
        if (overloaded && !beside)
        {
            var refused = new bool[arguments.Count];
            bool anyRefused = false;
            for (int i = 0; i < arguments.Count; i++)
                if (RefusedAsCall(routines, arguments[i], i))
                {
                    ReportArgument(arguments[i].Syntax, NotEnoughError(arguments[i].Syntax, arguments[i].Info));
                    refused[i] = anyRefused = true;
                }
            if (anyRefused)
            {
                if (NoneTakesBeside(routines, arguments, refused)) ReportCall(name, (s, t) => BindingErrors.NoOverload(s, t, name.ValueText));
                return candidates.Count == 1 ? candidates[0] : null;
            }
        }
        foreach (var candidate in routines)
        {
            if (arguments.Count > candidate.Parameters.Count || arguments.Count < RequiredParameters(candidate)) continue;
            // A parameter left to its default costs nothing (Beats); one that takes an argument in error (TakesInError) what
            // ArgumentCost gives such, which ranks nothing.
            var costs = new long[arguments.Count];
            bool fits = true;
            for (int i = 0; i < arguments.Count && fits; i++)
            {
                costs[i] = candidate.TypeParameters.Count > 0 ? 50
                    : arguments[i].Info.IsError && !TakesInError(candidate.Parameters[i], arguments[i]) ? -1
                    : ArgumentCost(candidate.Parameters[i], arguments[i], out _, overloaded);
                fits = costs[i] >= 0;
            }
            if (fits) applicable.Add((candidate, costs));
        }
        RoutineSymbol? chosen = null;
        if (applicable.Count == 0)
        {
            if (!overloaded)
            {
                ReportArguments(routines[0], arguments, name);
                chosen = routines[0];
            }
            // None takes the arguments, but one Pascal cannot use of their number may: NP0007 for it (CheckUsable), not E2250.
            else if (NotUsableTaking(routines, arguments.Count, name) is { } notUsable) chosen = notUsable;
            else
            {
                ReportCall(name, (s, t) => BindingErrors.NoOverload(s, t, name.ValueText));
                noOverloadFirst = routines.Count > 0 ? routines[0] : null;
                if (noOverloadFirst is not null) CheckAgainstFirst(noOverloadFirst, arguments, name);
            }
        }
        else chosen = Best(applicable, arguments, name);
        if (chosen is not null && nameNode is not null) compilation.Reference(nameNode, chosen);
        if (chosen is not null) CheckUsable(chosen, nameNode, name);
        // The hints of the overload chosen (Binder.Hints.cs); a routine's alone its name warns of (BindIdentifier).
        if (chosen is not null && candidates.Count > 1) WarnHints(null, chosen, name, call: true);
        if (chosen is not null) ArgumentsCalled(chosen, arguments);
        if (chosen is not null && overloaded) ReferenceArgumentsCalled(chosen, arguments);
        if (chosen is not null) ArgumentRanges(chosen, arguments);
        if (chosen is not null)
            for (int i = 0; i < arguments.Count && i < chosen.Parameters.Count; i++)
            {
                GuidArgument(chosen.Parameters[i], arguments[i]);
                WarnLoopVariableArgument(chosen.Parameters[i], arguments[i]);
                NestedRoutineArgument(chosen.Parameters[i], arguments[i]);
            }
        return chosen;
    }

    /// <summary>
    /// The bracketed lists given to overloads where a dynamic array is among the parameters at their place, whose function
    /// names and function procedural values are their calls to every overload, an open array of a procedural type too
    /// (OpenArrayCost, ListsAmongOverloads).
    /// </summary>
    readonly HashSet<ExpressionSyntax> listsCalled = [];

    /// <summary>
    /// A call's bracketed lists read before its overloads are ranked, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A
    /// Function's Name in a Bracketed List of Procedural Values, and a Set Given an Enumeration's List, as dcc64", its
    /// probes). Where a dynamic array is among the parameters at a list's place, the list's function names and function
    /// procedural values are their calls to every overload (listsCalled: TakeB([G]) and TakeB([F]) of overloads of an open
    /// array and a dynamic array of TFunc E2250, B2([G]) of an open array of TFunc and a TArray&lt;Integer&gt; the latter's), a
    /// function of parameters named so E2035 there (NotEnoughError: TakeH([H]) of an open array and a dynamic array of
    /// function(X: Integer): Integer), after which the call reports nothing more, as after an element in error. Where a set
    /// is the only parameter at the list's place that takes a list (the others an Integer or a string), the list is the
    /// set's: its errors reported as given to it alone (ListReported: TakeE([D]) of a Double E2001), the call then
    /// reporting nothing more; a Variant or an integer of 8 bytes to a set of integers left to the ranking (ArgumentCost).
    /// </summary>
    void ListsAmongOverloads(IReadOnlyList<RoutineSymbol> candidates, List<Argument> arguments)
    {
        for (int i = 0; i < arguments.Count; i++)
        {
            var argument = arguments[i];
            if (argument.Info.IsError || argument.Elements is not { } elements || elements.Any(e => e.IsError)
                || WithoutParentheses(argument.Syntax) is not SetConstructorSyntax list || list.Elements.Count != elements.Count) continue;
            var takers = new List<TypeSymbol>();
            foreach (var candidate in candidates)
                if (candidate.TypeParameters.Count == 0 && i < candidate.Parameters.Count
                    && candidate.Parameters[i] is { Modifier: not (ParameterModifier.Var or ParameterModifier.Out), Type: { } type }
                    && ListKindOf(type) != ListKind.None)
                    takers.Add(type);
            if (takers.Exists(type => ListKindOf(type) == ListKind.Dynamic))
            {
                listsCalled.Add(argument.Syntax);
                for (int j = 0; j < elements.Count; j++)
                    if (elements[j].Candidates is { Count: > 0 } && ProcedureValueOf(list.Elements[j], elements[j]) == ProcedureValue.NotEnough)
                    {
                        ReportArgument(list.Elements[j], NotEnoughError(list.Elements[j], elements[j]));
                        elements[j] = Failed;
                    }
            }
            else if (takers.Count == 1 && ListKindOf(takers[0]) == ListKind.Set && TypeRelations.Root(takers[0]).ElementType is { } setElement)
            {
                bool wide = IsIntegerType(setElement);
                if (wide) wideElementsFit++;
                bool reported = ListReported(list, elements, out _);
                if (wide) wideElementsFit--;
                if (reported) elements[0] = Failed;
            }
        }
    }

    /// <summary>
    /// A call that no overload takes (E2250), its arguments checked again against the first overload in dcc64 37.0's order
    /// (InOverloadOrder), as dcc64 checks them where its reading has got to, at the call's closing parenthesis, through its
    /// flood control (Binder.cs' Flood; TO-DO-PAS "Native Pascal: A Call Checked Again Against the First Overload After
    /// E2250, as dcc64", its probes): each argument its parameter takes warned of as given to it (ArgumentRange: W1058,
    /// W1057, W1012), each one it does not its error (ReportWrongArgument), one in error passed over, no E2035 for an
    /// argument missing (TO-DO-PAS "Native Pascal: Errors Counted Toward the Limit Where a System Routine Checks a Name or a
    /// Statement Word Follows a Bracket, as dcc64", its probes: S := StringOfChar(C) in each of many routines, E2250 alone
    /// counted); all at that parenthesis, so that the flood control leaves out the errors before the first warning, each
    /// warning after the first and each error after the first after it: of F(const A: ShortString; I: Integer) declared
    /// first, F(S, 'a') is E2250, W1058 and E2010, F(S) E2250 and W1058, F('a', 'b') E2250 alone. Nothing where the parser
    /// made the parenthesis up, nor of a generic routine.
    /// </summary>
    void CheckAgainstFirst(RoutineSymbol first, List<Argument> arguments, SyntaxToken name)
    {
        if (first.TypeParameters.Count > 0 || CallClose(name) is not { IsMissing: false } close || close.Source is not { } source) return;
        var checks = Holding(() =>
        {
            for (int i = 0; i < arguments.Count && i < first.Parameters.Count; i++)
            {
                var argument = arguments[i];
                if (argument.Info.IsError || argument.Elements is { } elements && elements.Any(element => element.IsError)) continue;
                if (ArgumentCost(first.Parameters[i], argument, out var error) >= 0) ArgumentRange(first.Parameters[i], argument);
                else ReportWrongArgument(first.Parameters[i], argument, error);
            }
        });
        foreach (var check in checks)
            Pass(new HeldDiagnostic(check.Diagnostic.Source == source ? OnReadingLine(check.Diagnostic, close.Position) : check.Diagnostic, close.Position), null);
    }

    /// <summary>
    /// Whether an argument is a call without its arguments that every overload with a parameter at its place refuses
    /// so (ArgumentCost's NotEnough: a routine's name none of whose routines is called without arguments, given to a
    /// parameter that takes no routine), none of them generic (ResolveAmong).
    /// </summary>
    bool RefusedAsCall(List<RoutineSymbol> routines, Argument argument, int index)
    {
        bool refused = false;
        foreach (var routine in routines)
        {
            if (index >= routine.Parameters.Count) continue;
            if (routine.TypeParameters.Count > 0 || ArgumentCost(routine.Parameters[index], argument, out var error, true) >= 0 || error != ArgumentError.NotEnough)
                return false;
            refused = true;
        }
        return refused;
    }

    /// <summary>
    /// Whether none of a call's overloads takes its arguments beside one in error or a routine's name that is its call's
    /// own error (<paramref name="refused"/>, RefusedAsCall), each such taken as dcc64 37.0 takes it there, so that it
    /// reports E2250 after its error (TO-DO-PAS "Native Pascal: Overloads Decided Beside an Argument in Error"): an argument
    /// in error as an Integer that is no variable, which an integer, a real, a Variant or an untyped parameter takes, not a
    /// var or out one, nor an open array, a string, a character, a Boolean, an enumeration, a pointer, an object, a set or a
    /// record (O2(Missing, 'a') and O2(Missing, S) of overloads of two Integers and of two strings E2250, O2(Missing, 1)
    /// nothing; OS(Missing) of OS(string); overload alone E2250); a refused name as its first routine's result, a procedure's
    /// as no value (O2(H, S) E2250 after H's for H's first a function of an Integer, nothing for HN's a function of a
    /// string). An argument whose bracketed list has an element in error, and a generic routine, take anything. Beside a
    /// refused name the overloads are not ranked, so that none is chosen and no E2251 follows; beside an argument in error
    /// ResolveAmong ranks them (BeatsBeside).
    /// </summary>
    bool NoneTakesBeside(IReadOnlyList<RoutineSymbol> routines, List<Argument> arguments, bool[]? refused)
    {
        foreach (var routine in routines)
        {
            if (routine.TypeParameters.Count > 0) return false;
            if (arguments.Count > routine.Parameters.Count || arguments.Count < RequiredParameters(routine)) continue;
            bool takes = true;
            for (int i = 0; i < arguments.Count && takes; i++)
            {
                var (parameter, argument) = (routine.Parameters[i], arguments[i]);
                if (argument.Elements is { } elements && elements.Any(e => e.IsError)) continue;
                takes = argument.Info.IsError || refused is not null && refused[i] ? TakesInError(parameter, argument) : ArgumentCost(parameter, argument, out _, true) >= 0;
            }
            if (takes) return false;
        }
        return true;
    }

    /// <summary>
    /// Whether a parameter takes an argument in error, or a routine's name refused as its call (RefusedAsCall), as dcc64 37.0
    /// takes it beside its error (NoneTakesBeside): the first as an Integer that is no variable (ErrorStandIn), the second as
    /// its first routine's result, a procedure's as no value; an untyped parameter or one of a type the binder cannot know
    /// takes either, a var or an out one, an open array and an array of const neither.
    /// </summary>
    bool TakesInError(ParameterSymbol parameter, Argument argument)
    {
        // Length's call of an argument it refuses, which no parameter takes (LengthRefusedArgument; S := IntToStr(Length(J)) E2250).
        if (argument.Info.Type == lengthRefusedType) return false;
        var standIn = argument.Info.IsError ? ErrorStandIn : argument.Info.Candidates is [var first, ..]
            ? first.RoutineKind == RoutineKind.Constructor ? first.Container as TypeSymbol : first.ReturnType : null;
        return parameter.Modifier is not (ParameterModifier.Var or ParameterModifier.Out)
            && (parameter.Type is not { } target || IsOpenType(target)
                || standIn is not null && target.TypeKind is not (TypeKind.OpenArray or TypeKind.ArrayOfConst) && Conversions.Classify(target, standIn).IsImplicit);
    }

    /// <summary>
    /// Length's call of an argument it refuses (Binder.Intrinsics.cs' LengthRefused) given to a routine's parameter, which
    /// takes none, as dcc64 37.0 refuses it at the token after it (TO-DO-PAS "Native Pascal: Length of an Argument in Error and
    /// Its Refused Call Elsewhere, as dcc64", its probes): to a var or an out one E2197 (ReportWrongArgument; PV(Length(J)),
    /// UV(Length(J)) of an untyped one), to an untyped const one E2036 (U(Length(J))), to any other E2010 naming its type and
    /// 'Length' (P(Length(J)), PD(Length(J)) 'Double' and 'Length'); among overloads E2250 (TakesInError).
    /// </summary>
    void LengthRefusedArgument(ParameterSymbol parameter, Argument argument)
    {
        if (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out) ReportWrongArgument(parameter, argument, ArgumentError.VariableRequired);
        else if (parameter.Type is not { } target) ReportArgument(argument.Syntax, BindingErrors.VariableRequired);
        else ReportArgument(argument.Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(target), lengthRefusedType.Name));
    }

    /// <summary>The type dcc64 37.0 takes an argument in error for among overloads, an Integer that is no variable (TakesInError, BeatsBeside).</summary>
    TypeSymbol ErrorStandIn => Types.Integer;

    /// <summary>W1015 for the variable of a for or a for-in loop around a call given to its var or out parameter (LoopVariableNamed), as dcc64 37.0 warns of it.</summary>
    void WarnLoopVariableArgument(ParameterSymbol parameter, Argument argument)
    {
        if (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out && !argument.Info.IsError && LoopVariableNamed(argument.Syntax, out _) is { } loopName)
            Report(argument.Syntax, (s, t) => BindingErrors.ForVariableAsVar(s, t, loopName));
    }

    /// <summary>
    /// E2232 at an interface type's name without a GUID that the parameter of a call's chosen routine takes as a TGUID or as
    /// an untyped parameter, at each element of a bracketed list given to an open or a dynamic array of TGUID too, as dcc64
    /// 37.0 reports it (ReportedWithoutGuid); whether it reported one.
    /// </summary>
    bool GuidArgument(ParameterSymbol parameter, Argument argument)
    {
        if (argument.Info.IsError) return false;
        if (parameter.Type is null || IsGuidType(parameter.Type)) return argument.Elements is null && ReportedWithoutGuid(argument.Syntax, argument.Info);
        if (argument.Elements is not { } elements || WithoutParentheses(argument.Syntax) is not SetConstructorSyntax list
            || TypeRelations.Root(parameter.Type) is not { TypeKind: TypeKind.OpenArray or TypeKind.DynamicArray, ElementType: { } element } || !IsGuidType(element))
            return false;
        bool reported = false;
        for (int i = 0; i < elements.Count && i < list.Elements.Count; i++) reported |= ReportedWithoutGuid(list.Elements[i], elements[i]);
        return reported;
    }

    /// <summary>
    /// A method reference no name reads (PR^, GetRI(), TRI(nil)) given to an IInterface parameter of the overload a call of
    /// several chose: read as its call, as dcc64 37.0 reads it there, though it takes it to a routine that is not overloaded
    /// (Take(PR^)) and to an assignment (TO-DO-PAS "Native Pascal: IInterface From a Reference-to Value"): E2010 naming
    /// IInterface and its result's type, 'procedure, untyped pointer or untyped parameter' for a procedure's, E2035 for one
    /// of parameters.
    /// </summary>
    void ReferenceArgumentsCalled(RoutineSymbol chosen, List<Argument> arguments)
    {
        for (int i = 0; i < arguments.Count && i < chosen.Parameters.Count; i++)
        {
            var parameter = chosen.Parameters[i];
            if (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out || parameter.Type is not { } target || !TypeRelations.IsSystemIInterface(target)
                || arguments[i].Info is not { IsError: false, Type: { } given }
                || TypeRelations.Root(given) is not { TypeKind: TypeKind.Procedural, IsReference: true, Signature: { } signature }) continue;
            if (signature.Parameters.Count > 0) ReportArgument(arguments[i].Syntax, BindingErrors.NotEnoughParameters);
            else ReportArgument(arguments[i].Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(target),
                signature.ReturnType is { } result ? TypeRelations.MessageName(result) : ProcedureValueName));
        }
    }

    /// <summary>
    /// W1012 for an integer constant beyond the bounds of the integer type of the parameter it is given to, which dcc64 37.0
    /// passes cut to the type's size and sign (the lowering's conversion of the constant; TO-DO-PAS "Native Pascal: W1012 for
    /// an Integer Constant Beyond Every Overload's Range"): a constant of another type (Random(10000000000), Small(300) of a
    /// Byte), and a subrange's own constant (Succ(High(TSS))), which ArgumentCost takes as the type's own, but a typecast's,
    /// which is taken as it is (TO-DO-PAS "Native Pascal: Succ and Pred Beyond a Type's Bounds as dcc64 Reports Them"). A
    /// WideChar constant above #$FF given to an AnsiChar is passed as the AnsiChar it narrows to (NarrowToAnsiChar, W1061),
    /// an AnsiChar constant of #128 to #255 given to a WideChar as the Char the ANSI code page makes of it (WidenToChar);
    /// a UTF-16 constant given to a string of bytes is warned of where it loses information (WarnNarrowedString), an array
    /// of characters given to a string of characters of the other size where dcc64 warns of it (WarnCharArrayString).
    /// </summary>
    void ArgumentRanges(RoutineSymbol chosen, List<Argument> arguments)
    {
        for (int i = 0; i < arguments.Count && i < chosen.Parameters.Count; i++) ArgumentRange(chosen.Parameters[i], arguments[i]);
    }

    /// <summary>ArgumentRanges of one argument.</summary>
    void ArgumentRange(ParameterSymbol parameter, Argument argument)
    {
        var info = argument.Info;
        if (parameter.Modifier is not (ParameterModifier.Var or ParameterModifier.Out) && parameter.Type is { } narrowedTo && !IsOpenType(narrowedTo)
            && (NarrowToAnsiChar(argument.Syntax, narrowedTo, info) is not null || WidenToChar(argument.Syntax, narrowedTo, info) is not null))
            return;
        // TakeAnsi(#300): W1058 and W1062, as for a value given to the string (WarnNarrowedString); TakeS(A) of an array of
        // AnsiChar W1057, TakeAnsi(F) of an array of Char W1058 (WarnCharArrayString); TakeAnsi(S) of a string W1058, TakeS(A)
        // of an AnsiString W1057 (WarnStringArgument), TakeAnsi(R) of a record's Implicit to string W1058 'string' to
        // 'AnsiString'; each at the token after the argument where that is on a later line, where dcc64 37.0 reports them.
        if (parameter.Modifier is not (ParameterModifier.Var or ParameterModifier.Out) && parameter.Type is { } stringType && !IsOpenType(stringType) && argument.Elements is null)
        {
            var (savedArgument, savedTo, savedReading) = (movedArgument, movedTo, reading);
            movedTo = ArgumentEnd(argument.Syntax);
            movedArgument = movedTo is null ? null : argument.Syntax;
            if (TokenAfter(argument.Syntax) is { } after) reading = At(after);
            WarnNarrowedString(argument.Syntax, stringType, info);
            if (!info.IsError && info.Type is { } givenType && !IsOpenType(givenType))
            {
                WarnCharArrayString(argument.Syntax, stringType, givenType);
                WarnStringArgument(argument.Syntax, stringType, info);
                if (TypeRelations.Root(givenType).TypeKind == TypeKind.Record
                    && TypeRelations.Root(stringType).TypeKind == TypeKind.String
                    && ImplicitOperator(stringType, argument.Syntax, info) is { ReturnType: { } converted })
                    WarnStringArgument(argument.Syntax, stringType, ExpressionInfo.OfValue(converted));
            }
            (movedArgument, movedTo, reading) = (savedArgument, savedTo, savedReading);
        }
        // TakeC(-2) of a record's operator from Cardinal: W1012, as for a value assigned to the record (BeyondOperatorParameter).
        if (parameter.Modifier is not (ParameterModifier.Var or ParameterModifier.Out) && parameter.Type is { } record && !IsOpenType(record)
            && TypeRelations.Root(record).TypeKind == TypeKind.Record && !info.IsError
            && ImplicitOperator(record, argument.Syntax, info) is { } conversion && BeyondOperatorParameter(conversion, info))
        {
            ReportArgument(argument.Syntax, BindingErrors.ArgumentViolatesSubrange);
            return;
        }
        if (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out || parameter.Type is not { } target || IsOpenType(target)
            || TypeRelations.Root(target).TypeKind != TypeKind.Integer || !info.IsConstant || OrdinalOf(info.Value) is not { } ordinal
            || !IsIntegerType(info.Type) || target.Low is not { } low || target.High is not { } high || ordinal >= low && ordinal <= high
            || (info.Type == target || TypeRelations.SameType(target, info.Type)) && compilation.IsTypecastConstant(argument.Syntax, info.Symbol))
            return;
        ReportArgument(argument.Syntax, BindingErrors.ArgumentViolatesSubrange);
    }

    /// <summary>
    /// The arguments of the routine a call chose that are a function's procedural value its parameter takes by its call
    /// (Called): to a value parameter of another type than a procedural one, and as an element of an open array or an array
    /// of const of such a type.
    /// </summary>
    void ArgumentsCalled(RoutineSymbol chosen, List<Argument> arguments)
    {
        for (int i = 0; i < arguments.Count && i < chosen.Parameters.Count; i++)
        {
            var parameter = chosen.Parameters[i];
            if (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out || parameter.Type is not { } target) continue;
            // Show<T>(F) of a TFunc<T> to a parameter of a type parameter in a generic body: its call (OpenTargetCalls).
            if (IsOpenType(target))
            {
                if (OpenTargetCalls(target, arguments[i].Syntax, arguments[i].Info)) arguments[i] = arguments[i] with { Info = Called(arguments[i].Syntax, arguments[i].Info) };
                continue;
            }
            // A bracketed list a record's class operator Implicit takes as a set: the set's type, which the lowering makes it of.
            if (arguments[i].Elements is { } listed && WithoutParentheses(arguments[i].Syntax) is SetConstructorSyntax set
                && TypeRelations.Root(target).TypeKind == TypeKind.Record && SetListOperator(target, listed)?.Parameters[0].Type is { } setType)
            {
                compilation.Record(set, setType, null);
                continue;
            }
            // An anonymous method a record's class operator Implicit from a procedural type takes (ArgumentCost): the operator,
            // which the lowering calls.
            if (WithoutParentheses(arguments[i].Syntax) is AnonymousMethodExpressionSyntax && TypeRelations.Root(target).TypeKind == TypeKind.Record
                && ProceduralImplicit(target, arguments[i].Syntax, arguments[i].Info) is { } procedural)
            {
                compilation.Operator(arguments[i].Syntax, procedural);
                continue;
            }
            if (target.TypeKind is TypeKind.OpenArray or TypeKind.ArrayOfConst)
            {
                // A range in a bracketed list given to an open array: dcc64 37.0's parser, which reads the list as the array's
                // elements, wants its ']' at the first range's '..', E2029, and reads on after it as it reads on (ForceError;
                // TO-DO-PAS "Native Pascal: Ranges in an Open Array's Bracketed List").
                if (WithoutParentheses(arguments[i].Syntax) is SetConstructorSyntax ranged
                    && ranged.Elements.OfType<RangeExpressionSyntax>().FirstOrDefault() is { } firstRange && !compilation.ForceError(firstRange.DotDot, "']'"))
                    Report(firstRange.DotDot, (s, t) => AsterErrors.Expected(s, t, "']'", "'..'"));
                if (WithoutParentheses(arguments[i].Syntax) is SetConstructorSyntax list && arguments[i].Elements is { } elements)
                    for (int j = 0; j < elements.Count && j < list.Elements.Count; j++)
                    {
                        // An open array of a procedural type takes a routine's name as its value; a procedure's call written so
                        // (P()) is no value there, E2010 (ElementCalled), as dcc64 37.0 takes them (TakeOP([P]) nothing).
                        if (target.TypeKind == TypeKind.OpenArray && target.ElementType is { } routineType && KeepsProceduralValue(routineType))
                        {
                            if (elements[j].IsProcedureCall) elements[j] = ElementCalled(list.Elements[j], elements[j], routineType);
                            // TakeFs([Local]) of a nested routine: E2094 (NestedRoutineError); of a reference to type, E2555 at
                            // the outermost routine's end (NestedRoutineCaptured).
                            else if (NestedRoutineError(routineType, list.Elements[j], elements[j]) is { } nested) Report(list.Elements[j], nested);
                            else NestedRoutineCaptured(routineType, list.Elements[j], elements[j]);
                            continue;
                        }
                        var opened = target.TypeKind == TypeKind.OpenArray ? target.ElementType : null;
                        // [0] of an open array of a pointer type: nil (ZeroToNil).
                        if (opened is not null && ZeroToNil(opened, elements[j], list.Elements[j]))
                        {
                            ConvertZeroToNil(opened, list.Elements[j]);
                            continue;
                        }
                        elements[j] = ElementCalled(list.Elements[j], Called(list.Elements[j], elements[j]), opened);
                        // A procedure's call in an array of const's list: E2150, as dcc64 37.0 reports it after its E2251 (TakeC([P])),
                        // a procedure's name that is not overloaded too (TakeC([P0]), PlainProcedureNamed).
                        if (target.TypeKind == TypeKind.ArrayOfConst && !elements[j].IsError && (elements[j].IsProcedureCall
                            || PlainProcedureNamed(list.Elements[j], elements[j]) is { } procedure && RequiredParameters(procedure) == 0))
                        {
                            Report(list.Elements[j], BindingErrors.BadConstElement);
                            elements[j] = Failed;
                        }
                    }
                continue;
            }
            // A join of bracketed lists given to a dynamic array (BindArguments: TakeD([1] + [G])): a routine's name among its
            // elements called, as in a list's (ElementCalled).
            if (arguments[i].Elements is { } joined && arguments[i].Syntax is BinaryExpressionSyntax join
                && TypeRelations.Root(target) is { TypeKind: TypeKind.DynamicArray, ElementType: { } joinedType })
            {
                var items = JoinedLists(join).SelectMany(list => list.Elements).ToList();
                for (int j = 0; j < joined.Count && j < items.Count; j++) joined[j] = ElementCalled(items[j], joined[j], joinedType, dynamicArray: true);
                CheckListElementRanges(arguments[i], joinedType);
                continue;
            }
            // A bracketed list given to a set or a dynamic array of values: a routine's name among its elements called
            // (ElementCalled), a range's bounds each, as dcc64 37.0 calls it (TakeS([G]), TakeD([G]), TakeS([1..G]) of G and
            // G(N: Integer = 1) E2251; TakeS([H]) of H(N: Integer); overload E2250); a dynamic array's of a procedural type too,
            // where only such a call of a procedure's overloads is no value (TakeAP([P]) of a TArray<TPP>: E2251, then E2010
            // 'TPP'). A procedure's call there: a dynamic array's E2010 naming its element type (ElementCalled), a set's as its
            // list gives it (ProcedureCallInSet), the set's type and 'Set' where it is the first (TakeS([P])).
            if (WithoutParentheses(arguments[i].Syntax) is SetConstructorSyntax brackets && arguments[i].Elements is { } bound
                && TypeRelations.Root(target) is { TypeKind: TypeKind.Set or TypeKind.DynamicArray, ElementType: { } valueType } root
                && (root.TypeKind == TypeKind.DynamicArray || !KeepsProceduralValue(valueType)))
            {
                var arrayElement = root.TypeKind == TypeKind.DynamicArray ? valueType : null;
                // A function's procedural value in a set's list called, its result the element, as dcc64 37.0 calls it (TO-DO-PAS
                // "Native Pascal: A Function's Procedural Value in a Set Parameter's List": TakeSet([FV]), TakeSet([MV, FV])), and
                // in a dynamic array's (TakeDI([F]); ListCost).
                ExpressionInfo SetElementCalled(ExpressionSyntax element, ExpressionInfo info) =>
                    arrayElement is null || CallableResult(element, info) is not null ? Called(element, info) : info;
                var bounds = new List<(ExpressionInfo Bound, ExpressionSyntax BoundSyntax, ExpressionSyntax Element)>();
                int next = 0;
                foreach (var item in brackets.Elements)
                {
                    bool range = item is RangeExpressionSyntax;
                    var low = item is RangeExpressionSyntax lowAndHigh ? lowAndHigh.Low : item;
                    if (next < bound.Count) bounds.Add((bound[next] = ElementCalled(low, SetElementCalled(low, bound[next]), arrayElement, arrayElement is not null), low, item));
                    if (range && next + 1 < bound.Count && ((RangeExpressionSyntax)item).High is var high)
                        bounds.Add((bound[next + 1] = ElementCalled(high, SetElementCalled(high, bound[next + 1]), arrayElement, arrayElement is not null), high, item));
                    next += range ? 2 : 1;
                }
                bool? procedureCall = root.TypeKind == TypeKind.Set ? ProcedureCallInSet(bounds) : true;
                if (procedureCall == false)
                {
                    var setName = TypeRelations.MessageName(target);
                    ReportArgument(arguments[i].Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, setName, "Set"));
                }
                else if (procedureCall is null) CheckSetArgument(brackets, bound, target, elementsReported: listsReported.Contains(brackets));
                if (arrayElement is not null)
                {
                    // [0] of a dynamic array of a pointer type: nil (ZeroToNil).
                    foreach (var (element, elementSyntax, _) in bounds)
                        if (ZeroToNil(arrayElement, element, elementSyntax)) ConvertZeroToNil(arrayElement, elementSyntax);
                    CheckListElementRanges(arguments[i], arrayElement);
                }
                continue;
            }
            // 0 to a pointer type: nil (ZeroToNil).
            if (ZeroToNil(target, arguments[i].Info, arguments[i].Syntax))
            {
                ConvertZeroToNil(target, arguments[i].Syntax);
                continue;
            }
            if (!KeepsProceduralValue(target)) arguments[i] = arguments[i] with { Info = Called(arguments[i].Syntax, arguments[i].Info) };
            else if (arguments[i].Info.Candidates is { } procCandidates && TypeRelations.Root(target) is { TypeKind: TypeKind.Procedural, Signature: not null })
            {
                bool throughType = NamedThroughType(WithoutParentheses(arguments[i].Syntax));
                foreach (var candidate in ProceduralCandidates(procCandidates))
                    if (ProceduralValueError(target, candidate, throughType) is null)
                    {
                        NotePartialAddressUse(candidate, arguments[i].Syntax);
                        break;
                    }
            }
        }
    }

    /// <summary>
    /// The applicable overload that no other beats (Beats); E2251 where that leaves several, the first of them then the
    /// call's. A nil argument that costs alike
    /// to two parameters is better taken by the one whose type descends from the other's, as dcc64 37.0 takes it
    /// (Conversions.NilSpecificity; TO-DO-PAS "Native Pascal: Supports of nil").
    /// </summary>
    RoutineSymbol? Best(List<(RoutineSymbol Routine, long[] Costs)> applicable, List<Argument> arguments, SyntaxToken name)
    {
        if (applicable.Count == 1) return applicable[0].Routine;
        var undominated = new List<(RoutineSymbol Routine, long[] Costs)>();
        foreach (var candidate in applicable)
        {
            bool dominated = false;
            foreach (var other in applicable)
                if (other.Routine != candidate.Routine && BeatsBeside(other, candidate, arguments)) dominated = true;
            if (!dominated) undominated.Add(candidate);
        }
        if (undominated.Count == 1) return undominated[0].Routine;
        // Of methods that rank alike, the nearest class's: one of a class that another's class descends from is dropped, as
        // dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: B.Get() Takes the Nearest Overload With Defaults": B.Get() of TA's
        // Get and TB's Get(N: Integer = 5) TB's, an interface's too); two that each are better on an argument stay E2251.
        var nearest = undominated.Where(candidate => !undominated.Any(other => NearerAlike(other, candidate, arguments))).ToList();
        if (nearest.Count == 1) return nearest[0].Routine;
        // Of a tie, the one routine that is not a generic routine's instance (the file's comment); else E2251, also where
        // each of two is better on an argument, as dcc64 37.0 reports it whatever their conversions cost in all (TO-DO-PAS
        // "Native Pascal: E2251 for Overloads Neither of Which Wins on Every Argument").
        var plain = nearest.Where(candidate => candidate.Routine.TypeParameters.Count == 0 && candidate.Routine.TypeArguments.Count == 0).ToList();
        if (plain.Count == 1) return plain[0].Routine;
        // After E2251 the first of those that tie is the call's, its result checked where it goes, as dcc64 37.0 goes on
        // (TO-DO-PAS "Native Pascal: E2010 After E2251 of a Parenthesized Call in a Bracketed List": A := [1, C.Q()] of Q
        // and Q(N: Integer = 1) E2251, then E2010 'Integer' and 'procedure, untyped pointer or untyped parameter'; T := G()
        // of two functions of an Integer E2251, then E2010 'string' and 'Integer'). The E2251 keeps those that tie as its
        // related methods' lines, which dcc64 gives where its flood control leaves it out (Binder.cs' Pass).
        relatedMethods = [.. nearest.Select(candidate => RelatedMethodLine(candidate.Routine)).OfType<AsterDiagnostic>()];
        ReportCall(name, (s, t) => BindingErrors.AmbiguousOverload(s, t, name.ValueText));
        relatedMethods = null;
        return nearest[0].Routine;
    }

    /// <summary>
    /// An E2251's line of one of its related methods, E2494 at the method's name where dcc64 37.0 gives its line: a type's
    /// method's declaration in the type, another routine's implementation (a unit's routine's, a forward one's); written as
    /// dcc64 writes it (TO-DO-PAS "Native Pascal: E2494 Lines and W1057 or W1058 Beside E2251"): its kind ('procedure',
    /// 'class function', 'constructor'), its name after its types' ('TFoo.TIn.N'), its parameters' modifiers and types
    /// ('var Integer; out Double; const string; const [Ref] Integer; array of Integer; var; array of const', a default
    /// value left out) and its result's (TypeRelations.SignatureName), each type named from its unit. Null for a routine of no
    /// source (System's, a C# library's).
    /// </summary>
    static AsterDiagnostic? RelatedMethodLine(RoutineSymbol routine)
    {
        var declared = routine.Container is TypeSymbol ? routine.Declaration : routine.Implementation ?? routine.Declaration;
        if (declared is not RoutineDeclarationSyntax { Heading.Name: { Source: { } source } name }) return null;
        var saved = TypeRelations.MessageUnit;
        TypeRelations.MessageUnit = routine.Unit ?? saved;
        try
        {
            var keyword = routine.RoutineKind switch
            {
                RoutineKind.Function => "function",
                RoutineKind.Constructor => "constructor",
                RoutineKind.Destructor => "destructor",
                RoutineKind.Operator => "operator",
                _ => "procedure",
            };
            var heading = (routine.IsClassMethod ? "class " : "") + keyword + " " + routine.QualifiedName;
            if (routine.Parameters.Count > 0) heading += "(" + string.Join("; ", routine.Parameters.Select(ParameterText)) + ")";
            if (routine.ReturnType is { } result) heading += ": " + TypeRelations.SignatureName(result, result: true);
            return BindingErrors.RelatedMethod(source, name.Span, heading + ";");
        }
        finally
        {
            TypeRelations.MessageUnit = saved;
        }

        static string ParameterText(ParameterSymbol parameter)
        {
            var modifier = parameter.Modifier switch
            {
                ParameterModifier.Var => "var",
                ParameterModifier.Out => "out",
                ParameterModifier.Const => "const",
                ParameterModifier.ConstRef => "const [Ref]",
                _ => "",
            };
            if (parameter.Type is not { } type) return modifier;
            var typeName = TypeRelations.SignatureName(type, result: false);
            return modifier.Length == 0 ? typeName : modifier + " " + typeName;
        }
    }

    /// <summary>
    /// Whether one overload is a method of a class (or an interface) that descends from another's, and the two rank alike on
    /// every argument (the same conversion's class and cost on each, a parameter left to its default ranking nothing), so
    /// that Best takes the first, the nearer one (TO-DO-PAS "Native Pascal: B.Get() Takes the Nearest Overload With Defaults").
    /// </summary>
    bool NearerAlike((RoutineSymbol Routine, long[] Costs) nearer, (RoutineSymbol Routine, long[] Costs) other, List<Argument> arguments)
    {
        if (nearer.Routine.Container is not TypeSymbol near || other.Routine.Container is not TypeSymbol far || near == far || !TypeRelations.DescendsFrom(near, far))
            return false;
        return RankAlike(nearer, other, arguments);
    }

    /// <summary>Whether two overloads rank alike on every argument: the same conversion's class and cost on each (NearerAlike, BeatsBeside).</summary>
    bool RankAlike((RoutineSymbol Routine, long[] Costs) first, (RoutineSymbol Routine, long[] Costs) second, List<Argument> arguments)
    {
        for (int i = 0; i < first.Costs.Length; i++)
            if (first.Costs[i] != second.Costs[i] || NilOrder(first.Routine, second.Routine, arguments[i], i) != 0
                || ArgumentClass(first.Routine, first.Costs[i], arguments[i], i) != ArgumentClass(second.Routine, second.Costs[i], arguments[i], i))
                return false;
        return true;
    }

    /// <summary>
    /// Beats, and beside an argument in error, which ranks nothing there (ArgumentCost's 50), where two overloads rank alike
    /// on every argument (RankAlike), by the arguments in error taken as an Integer that is no variable (ErrorStandIn), as
    /// dcc64 37.0 ranks them (TO-DO-PAS "Native Pascal: E2251 for Overloads Tied on an Argument in Error"): of (Integer,
    /// Double) and (Double, Integer), OX(Missing, I) takes the second, OX(Missing, Missing) is E2251; of (Integer, Integer)
    /// and (Double, Integer), OZ(Missing, I) takes the first; of (Integer, Integer, Double) and (Double, Double, Integer),
    /// OQ(Missing, I, I) is E2251 (each is better on another argument), OQ(Missing, Missing, I) takes the second, where of
    /// three Integers it would be E2251.
    /// </summary>
    bool BeatsBeside((RoutineSymbol Routine, long[] Costs) first, (RoutineSymbol Routine, long[] Costs) second, List<Argument> arguments)
    {
        if (Beats(first, second, arguments)) return true;
        if (!arguments.Any(argument => argument.Info.IsError) || !RankAlike(first, second, arguments)) return false;
        var standIn = ErrorStandIn;
        var standIns = arguments.Select(argument => argument.Info.IsError ? argument with { Info = ExpressionInfo.OfValue(standIn) } : argument).ToList();
        return Beats((first.Routine, StandInCosts(first, arguments, standIn)), (second.Routine, StandInCosts(second, arguments, standIn)), standIns);

        static long[] StandInCosts((RoutineSymbol Routine, long[] Costs) overload, List<Argument> arguments, TypeSymbol standIn)
        {
            var costs = (long[])overload.Costs.Clone();
            for (int i = 0; i < costs.Length; i++)
            {
                if (!arguments[i].Info.IsError) continue;
                var target = overload.Routine.Parameters[i].Type;
                costs[i] = target is null ? 1 : IsOpenType(target) ? 50 : Conversions.Classify(target, standIn).Cost;
            }
            return costs;
        }
    }

    /// <summary>
    /// Whether one overload's arguments rank before another's, as dcc64 37.0 ranks them (TO-DO-PAS "Native Pascal: E2251 for
    /// Overloads Neither of Which Wins on Every Argument"): by the worst kind of their conversions first (ArgumentKind: none
    /// lost, to a Variant, by a record's operator, values lost…); where that is alike, by the conversions' classes (ArgumentClass), of a better class
    /// on an argument and of no worse one on any; where the classes are alike on every argument, by the conversions
    /// themselves so, an integer constant's to integer types before any other argument's (FineLayer), two that dcc64 does not
    /// rank against each other (Conversions.Incomparable) ranking neither. So of (Integer, Variant) and (Int64, Integer) two
    /// Integers take the second, of (Integer, Integer) and (Int64, Int64) an Integer and an Int64 too; of (Integer, string)
    /// and (Int64, AnsiString) an Integer and an AnsiString are E2251, as of (Integer, Double) and (Double, Integer) two
    /// Integers, of (Integer, Variant) and (Int64, Integer) two Int64s. A parameter left to its default ranks nothing, as
    /// dcc64 ranks it.
    /// </summary>
    bool Beats((RoutineSymbol Routine, long[] Costs) first, (RoutineSymbol Routine, long[] Costs) second, List<Argument> arguments)
    {
        int count = first.Costs.Length;
        var firstClasses = new int[count];
        var secondClasses = new int[count];
        int firstWorst = 0, secondWorst = 0;
        for (int i = 0; i < count; i++)
        {
            firstClasses[i] = ArgumentClass(first.Routine, first.Costs[i], arguments[i], i);
            secondClasses[i] = ArgumentClass(second.Routine, second.Costs[i], arguments[i], i);
            firstWorst = Math.Max(firstWorst, ArgumentKind(firstClasses[i]));
            secondWorst = Math.Max(secondWorst, ArgumentKind(secondClasses[i]));
        }
        if (firstWorst != secondWorst) return firstWorst < secondWorst;
        bool classBetter = false;
        for (int i = 0; i < count; i++)
        {
            if (firstClasses[i] > secondClasses[i]) return false;
            if (firstClasses[i] < secondClasses[i]) classBetter = true;
        }
        if (classBetter) return true;
        for (int layer = 1; layer <= 4; layer++)
        {
            bool better = false;
            for (int i = 0; i < count; i++)
            {
                if (FineLayer(first.Routine, first.Costs[i], second.Routine, second.Costs[i], arguments[i], i) != layer) continue;
                int order = IsListRanked(first.Routine, arguments[i], i) && IsListRanked(second.Routine, arguments[i], i)
                    ? CompareListRanks(first.Routine.Parameters[i].Type!, first.Costs[i], second.Routine.Parameters[i].Type!, second.Costs[i], arguments[i].Elements!)
                    : ByteStringsAlike(first.Routine, first.Costs[i], second.Routine, second.Costs[i], arguments[i], i)
                    ? Conversions.Incomparable : Conversions.CompareCosts(first.Costs[i], second.Costs[i]);
                if (order == 0) order = NilOrder(first.Routine, second.Routine, arguments[i], i);
                if (order == 0) order = OperatorOrder(first.Routine, first.Costs[i], second.Routine, second.Costs[i], arguments[i], i);
                if (order > 0) return false;
                if (order < 0) better = true;
            }
            if (better) return true;
        }
        return false;
    }

    /// <summary>
    /// An argument's conversion's class (Beats), as dcc64 37.0 ranks it among overloads: 0 the identity or a conversion that
    /// keeps the value's representation (Conversions.KeepsRepresentation); 2 another that loses no values, an integer
    /// constant to a type that holds it among them, its own type too (the constant takes the type, keeping no representation
    /// of its own); 3 an integer constant of 4 bytes at most to an 8-byte integer or to a real (of (Integer, Integer) and
    /// (Int64, Int64), Int64(3) and 5 take the first), an object or a class reference to an untyped pointer too (after an
    /// interface's 2, as dcc64 ranks it: Conversions.ObjectToPointerCost); 4 one to a Variant, a Variant's value to an
    /// interface too; 5 one by a record's class operator Implicit that
    /// loses no values on its way (ByOperator), after a Variant's (Take(I) and Take(B) of Take(TR) and Take(Variant) take
    /// the Variant's, TR's operator taking an Integer or a Byte as it is: TO-DO-PAS "Native Pascal: A Variant Overload
    /// Before a Record's Implicit Operator"); 6 one that loses values, an integer constant to a type that does not hold it
    /// among them, after each such by its cost (of (Byte, Byte) and (Double, Double), 5000000000 and 5 take the first, -3 and
    /// Int64(5) are E2251), an operator's whose way loses values after the plain conversions so (OperatorCost); 8 an
    /// interface's value to an untyped pointer. A bracketed list's by its rank's level (IsListRanked, ListRank): 0 below a Variant's,
    /// 4 a Variant's, 5 an operator's, 6 any worse.
    /// </summary>
    int ArgumentClass(RoutineSymbol routine, long cost, Argument argument, int index)
    {
        if (IsListRanked(routine, argument, index)) return (cost / ListLevel) switch { < 30 => 0, < 40 => 4, < 50 => 5, _ => 6 };
        if (ByOperator(routine, cost, argument, index)) return 5;
        int costClass = Conversions.CostClass(cost);
        if (costClass == 1) return 4;
        if (costClass == 2 || costClass == 4) return 6;
        if (costClass == 3) return 8;
        if (index >= routine.Parameters.Count) return 0;
        var parameter = routine.Parameters[index];
        if (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out || parameter.Type is not { } target || IsOpenType(target)
            || argument.Info.IsError || argument.Info.Type is not { } given || IsOpenType(given)) return 0;
        if (IsIntegerConstant(argument))
        {
            var root = TypeRelations.Root(target);
            bool wider = root.TypeKind == TypeKind.Real || root.TypeKind == TypeKind.Integer && Conversions.IntegerSizeAndSign(target).Size == 8;
            return wider && Conversions.IntegerSizeAndSign(given).Size < 8 ? 3 : 2;
        }
        if (cost == 0) return 0;
        // An object to an untyped pointer after an interface it implements, a class reference's as an object's (Conversions.ObjectToPointerCost).
        if (cost == Conversions.ObjectToPointerCost && TypeRelations.Root(given).TypeKind is TypeKind.Class or TypeKind.ClassReference) return 3;
        return Conversions.KeepsRepresentation(target, given) ? 0 : 2;
    }

    /// <summary>
    /// Whether an argument's conversion to its parameter is by a record's class operator Implicit, from the record or to it,
    /// whose conversions on the way lose no values (ArgumentClass): a record on one side and not the other's type, at an
    /// operator's cost (OperatorCost: 60, more by the operator's conversions, those that lose values 100 more again), not a
    /// GUID's text given to a TGUID (45).
    /// </summary>
    static bool ByOperator(RoutineSymbol routine, long cost, Argument argument, int index)
    {
        if (cost < 60 || Conversions.CostClass(cost - 60) != 0 || index >= routine.Parameters.Count) return false;
        var parameter = routine.Parameters[index];
        if (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out || parameter.Type is not { } target || IsOpenType(target)
            || argument.Info.IsError || argument.Info.Type is not { } given || IsOpenType(given)) return false;
        var (x, y) = (TypeRelations.Root(target), TypeRelations.Root(given));
        return x != y && (x.TypeKind == TypeKind.Record || y.TypeKind == TypeKind.Record);
    }

    /// <summary>
    /// The kind of a conversion's class (ArgumentClass), which Beats ranks by the worst of an overload's first: 0 one that
    /// loses no values, 4 one to a Variant, 5 one by a record's operator, 6 one that loses values, 8 an interface's value to
    /// an untyped pointer.
    /// </summary>
    static int ArgumentKind(int argumentClass) => argumentClass <= 3 ? 0 : argumentClass;

    /// <summary>
    /// The order in which Beats ranks an argument's conversions where two overloads' classes are alike on every argument, as
    /// dcc64 37.0 ranks an integer constant's to integer types before any other argument's: 1 where one of the two is its own
    /// type (a typecast's: Byte(5), a constant declared so), 2 where both hold its value, 3 any other argument, 4 where neither
    /// holds its value. So of (Byte, Byte) and (SmallInt, SmallInt), 3 and an Integer take the first, 5000000000 and an
    /// Integer the second; of (Integer, Integer) and (Int64, Int64), a Byte and Int64(5) the second; of (Byte, Byte) and
    /// (Integer, Integer), Integer(3) and Byte(5) are E2251. An integer type beside a real ranks so too (TO-DO-PAS "Native
    /// Pascal: UInt64 Among Overloads": of (UInt64, UInt64) and (Double, Double), an Int64 and 5 take the first, 5 to a
    /// UInt64 before a Double where the Int64 loses values to both).
    /// </summary>
    static int FineLayer(RoutineSymbol first, long firstCost, RoutineSymbol second, long secondCost, Argument argument, int index)
    {
        if (!IsIntegerConstant(argument) || !NumberParameter(first, index) || !NumberParameter(second, index)
            || !IntegerParameter(first, index) && !IntegerParameter(second, index)) return 3;
        if (firstCost == 0 || secondCost == 0) return 1;
        return Conversions.CostClass(firstCost) == 0 && Conversions.CostClass(secondCost) == 0 ? 2 : 4;
    }

    /// <summary>Whether a routine's parameter at an argument's index is of an integer type (FineLayer).</summary>
    static bool IntegerParameter(RoutineSymbol routine, int index) =>
        index < routine.Parameters.Count && routine.Parameters[index].Type is { } type && TypeRelations.Root(type).TypeKind == TypeKind.Integer;

    /// <summary>Whether a routine's parameter at an argument's index is of an integer or a real type (FineLayer).</summary>
    static bool NumberParameter(RoutineSymbol routine, int index) =>
        index < routine.Parameters.Count && routine.Parameters[index].Type is { } type
        && TypeRelations.Root(type).TypeKind is TypeKind.Integer or TypeKind.Real;

    /// <summary>Whether an argument is an integer constant, which ArgumentCost ranks by its value among integer types.</summary>
    static bool IsIntegerConstant(Argument argument) =>
        argument.Info.IsConstant && OrdinalOf(argument.Info.Value) is not null && IsIntegerType(argument.Info.Type);

    /// <summary>
    /// A string's or a character's kind: 1 for UTF-16 (string, WideString, Char, PWideChar), 2 for bytes (an AnsiString of any
    /// code page, UTF8String, RawByteString, a short string, AnsiChar, PAnsiChar), 0 for another type. A bracketed list's
    /// element of a long string's kind ranks as dcc64 37.0 takes it as it is (ElementRank; TO-DO-PAS "Native Pascal:
    /// string.Join of a Bracketed List Ambiguous as dcc64": string.Join(',', ['a', 'b']) E2251 between SysUtils' Join of an
    /// array of const and of an array of string, [WS] and [U8] to an array of string, [SS] and [U8] to an array of
    /// AnsiString too; [AStr] to an array of string, ['ab'] to an array of AnsiString the array of const's).
    /// </summary>
    static int TextFamily(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        if (TypeRelations.CharPointerElement(root) is { } pointed) return pointed.Size == 1 ? 2 : 1;
        if (root.TypeKind == TypeKind.Char) return root.Size == 1 ? 2 : 1;
        if (root.TypeKind != TypeKind.String) return 0;
        return TypeRelations.IsByteString(root) || TypeRelations.IsShortString(root) ? 2 : 1;
    }

    /// <summary>
    /// Of two overloads' parameters at a nil argument that costs alike to both, which takes it better (Best): -1 for the
    /// first's, 1 for the second's, 0 for neither, or for an argument that is not nil.
    /// </summary>
    static int NilOrder(RoutineSymbol first, RoutineSymbol second, Argument argument, int index)
    {
        if (argument.Info.IsError || argument.Info.Type is not { } type || TypeRelations.Root(type).TypeKind != TypeKind.Nil) return 0;
        if (index >= first.Parameters.Count || index >= second.Parameters.Count) return 0;
        var (a, b) = (first.Parameters[index], second.Parameters[index]);
        if (a.Modifier is ParameterModifier.Var or ParameterModifier.Out || b.Modifier is ParameterModifier.Var or ParameterModifier.Out) return 0;
        return a.Type is { } x && b.Type is { } y ? Conversions.NilSpecificity(x, y) : 0;
    }

    /// <summary>
    /// Of two overloads' parameters at an argument, a record's value that each takes by one of the record's class operators
    /// Implicit to the parameter's own type, at an operator's cost alone (ByOperator, OperatorCost's 60), which takes it
    /// better (Beats), as dcc64 37.0 ranks the two types (Conversions.OperatorTargetOrder: of operators to Integer and to
    /// Int64 the Int64's, to Double and to Single the Double's). Of two records that each take a value at one cost by an
    /// operator Implicit (a string by each one's Implicit from a string, a record's value by each one's from its record),
    /// the one that converts to the other by an operator Implicit, its own or the other's, as dcc64 37.0 takes it (TO-DO-PAS
    /// "Native Pascal: An Operand Converted by a Class Operator Implicit, as dcc64", its probes: TakeA('w') of TakeA(TDuo)
    /// and TakeA(TTrio) the TDuo's where TDuo converts to TTrio, D + 'w' of Add(TDuo, TDuo) and Add(TDuo, TTrio) so too,
    /// the TTrio's where TTrio converts to TDuo). -1 for the first's, 1 for the second's, 0 for neither, or for another argument.
    /// </summary>
    static int OperatorOrder(RoutineSymbol first, long firstCost, RoutineSymbol second, long secondCost, Argument argument, int index)
    {
        if (firstCost != secondCost || argument.Info.IsError || argument.Info.Type is not { } given
            || !ByOperator(first, firstCost, argument, index) || !ByOperator(second, secondCost, argument, index)) return 0;
        var (x, y) = (first.Parameters[index].Type!, second.Parameters[index].Type!);
        bool recordFirst = TypeRelations.Root(x).TypeKind == TypeKind.Record, recordSecond = TypeRelations.Root(y).TypeKind == TypeKind.Record;
        if (recordFirst && recordSecond && TypeRelations.Root(x) != TypeRelations.Root(y))
        {
            bool down = Conversions.Operator(x, y, typecast: false) is not null, up = Conversions.Operator(y, x, typecast: false) is not null;
            return down == up ? 0 : down ? -1 : 1;
        }
        if (firstCost != 60 || TypeRelations.Root(given).TypeKind != TypeKind.Record || recordFirst || recordSecond) return 0;
        return Conversions.OperatorTargetOrder(x, y);
    }

    /// <summary>
    /// Whether two overloads' parameters at an argument are a RawByteString's and another byte string's, and the argument
    /// bytes (a byte string, a short string, an AnsiChar, a character literal of #128 to #255 among them, a PAnsiChar, an
    /// array of AnsiChar) that neither takes as it is (a cost above a distinct type's 1), which dcc64 37.0 ranks neither
    /// before the other (Beats), though it ranks the other byte strings by their code pages (Conversions.StringCost; TO-DO-PAS "Native Pascal: A Byte String Given to UTF8String and RawByteString Overloads",
    /// "Native Pascal: Byte String Overload Choices as dcc64's": UR(SS), UR(AC), UR(PA) and UR(A) of an AnsiString A, of
    /// UR(UTF8String) and UR(RawByteString), E2251, as AR(U8) of AR(AnsiString) and AR(RawByteString)).
    /// </summary>
    bool ByteStringsAlike(RoutineSymbol first, long firstCost, RoutineSymbol second, long secondCost, Argument argument, int index)
    {
        if (firstCost <= 1 || secondCost <= 1) return false;
        if (argument.Info.IsError || argument.Info.Type is not { } type || index >= first.Parameters.Count || index >= second.Parameters.Count) return false;
        var (a, b) = (first.Parameters[index], second.Parameters[index]);
        if (a.Modifier is ParameterModifier.Var or ParameterModifier.Out || b.Modifier is ParameterModifier.Var or ParameterModifier.Out) return false;
        if (a.Type is not { } x || b.Type is not { } y || !TypeRelations.IsByteString(x) || !TypeRelations.IsByteString(y)) return false;
        if (TypeRelations.Root(x).Name == "RawByteString" == (TypeRelations.Root(y).Name == "RawByteString")) return false;
        return TextFamily(type) == 2 || TypeRelations.TextArrayElement(TypeRelations.Root(type)) is { Size: 1 };
    }

    /// <summary>
    /// A generic routine that is not overloaded and does not take a call's arguments (no more than its parameters,
    /// ResolveCall): the first wrong argument's error, else the count's, E2035 (another routine's, ResolveAlone).
    /// </summary>
    void ReportArguments(RoutineSymbol routine, List<Argument> arguments, SyntaxToken name)
    {
        if (!ReportWrongArgument(routine, arguments) && arguments.Count < RequiredParameters(routine)) ReportCall(name, BindingErrors.NotEnoughParameters);
    }

    /// <summary>The first of a call's arguments its routine's parameter does not take, its error reported; false where there is none.</summary>
    bool ReportWrongArgument(RoutineSymbol routine, List<Argument> arguments)
    {
        for (int i = 0; i < arguments.Count && i < routine.Parameters.Count; i++)
        {
            var parameter = routine.Parameters[i];
            if (ArgumentCost(parameter, arguments[i], out var error) >= 0) continue;
            ReportWrongArgument(parameter, arguments[i], error);
            return true;
        }
        return false;
    }

    /// <summary>The error of an argument its parameter does not take, of what ArgumentCost found wrong.</summary>
    void ReportWrongArgument(ParameterSymbol parameter, Argument argument, ArgumentError error)
    {
        var at = argument.Syntax;
        switch (error)
        {
            // TakeOpen([1, X]), TakeDyn([X]) and TakeSet([X]) of an untyped parameter's value in the list: E2010 naming the
            // array's element type and it, a set's type and 'Set', as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: An
            // Untyped Parameter's Other Uses Refused by the Binder, as dcc64", its probes).
            case ArgumentError.Incompatible when argument.Elements is { } listed && listed.Any(IsUntypedValue)
                && TypeRelations.Root(parameter.Type!) is { TypeKind: TypeKind.OpenArray or TypeKind.DynamicArray or TypeKind.Set } listRoot:
                var (listTarget, listGiven) = listRoot.TypeKind == TypeKind.Set
                    ? (TypeRelations.MessageName(parameter.Type!), "Set") : (TypeRelations.MessageName(listRoot.ElementType!), ProcedureValueName);
                ReportArgument(at, (s, t) => BindingErrors.IncompatibleTypes(s, t, listTarget, listGiven));
                break;
            case ArgumentError.VariableRequired:
                // dcc64 37.0 says E2197 for each var or out argument that is no variable that may be written, and counts three
                // errors for it toward its limit of 100 (E2226), two for an untyped var parameter's (Binder.FoundMore; TO-DO-PAS
                // "Native Pascal: A Statement After a Call Ended at a Semicolon, and Item 38's Older Cases, as dcc64", its
                // probes: V(1), V(J + 1), O(1) of an out parameter, C.M(1) in each of many routines, E2226 in the 26th; U(1) of
                // an untyped one in the 34th).
                ReportArgument(at, (s, t) =>
                {
                    moreErrors[(s, t.Start, "E2197")] = parameter.Type is null ? 1 : 2;
                    return BindingErrors.ConstantObjectAsVar(s, t);
                });
                break;
            // VI(B) of a var Integer and a Byte: E2033 naming both, as dcc64 37.0 names them there (TypeRelations.VarParameterName).
            case ArgumentError.VarTypes when parameter.Type is { } formal && argument.Info.Type is { } actual:
                ReportArgument(at, (s, t) => BindingErrors.VarParameterTypes(s, t, TypeRelations.VarParameterName(formal), TypeRelations.VarParameterName(actual)));
                break;
            // TakeVarInt(X) of an untyped parameter's value: named as dcc64 37.0 names it (ProcedureValueName).
            case ArgumentError.VarTypes when parameter.Type is { } formal && IsUntypedValue(argument.Info):
                ReportArgument(at, (s, t) => BindingErrors.VarParameterTypes(s, t, TypeRelations.VarParameterName(formal), ProcedureValueName));
                break;
            case ArgumentError.VarTypes:
                ReportArgument(at, BindingErrors.VarParameterTypes);
                break;
            case ArgumentError.OpenConstant:
                ReportArgument(at, BindingErrors.OpenArrayConstant);
                break;
            case ArgumentError.OpenVariable:
                ReportArgument(at, BindingErrors.VariableRequired);
                break;
            case ArgumentError.Range:
                ReportArgument(at, BindingErrors.ConstantViolatesSubrange);
                break;
            case ArgumentError.Guid:
                ReportArgument(at, BindingErrors.ImproperGuidSyntax);
                break;
            case ArgumentError.NotEnough:
                ReportArgument(at, NotEnoughError(at, argument.Info));
                break;
            // An untyped parameter's value where dcc64 37.0's reading has got to, the token after it (TakeArr([X]) over lines).
            case ArgumentError.ConstElement when WithoutParentheses(at) is SetConstructorSyntax list && argument.Elements is { } constants:
                var bad = list.Elements[BadConstElement(constants)];
                if (IsUntypedValue(constants[BadConstElement(constants)])) Reading(bad, () => Report(bad, BindingErrors.BadConstElement));
                else Report(bad, BindingErrors.BadConstElement);
                break;
            case ArgumentError.Incompatible when ProceduralArgumentError(parameter.Type!, argument) is { } refused:
                ReportArgument(at, refused);
                break;
            // TakeP(PS), TakeM(PI): a procedural value of another calling convention or signature (ProceduralTypeError).
            case ArgumentError.Incompatible when argument.Info.Type is { } procedural && !IsOpenType(procedural)
                && ProceduralTypeError(parameter.Type!, procedural) is { } differs:
                ReportArgument(at, differs);
                break;
            // TakeFs([Sq]) of an open array of function: Integer: a routine's name of no overload the element type takes (RefusedRoutineElement).
            case ArgumentError.Incompatible when RefusedRoutineElement(parameter.Type!, argument) is { } refusedElement:
                ReportArgument(at, refusedElement);
                break;
            // TakeShort(F) of an array of Char, TakeShort(3): E2008, as for any value a short string does not take (ReportIncompatible).
            case ArgumentError.Incompatible when TypeRelations.IsShortString(parameter.Type!) && !parameter.Type!.IsOpenString:
                ReportArgument(at, BindingErrors.IncompatibleTypesPlain);
                break;
            // TakeShorts([I, R]) of an open or a dynamic array of short strings, TakeSets([CS]) of sets of Byte: the first element
            // the array does not take, E2008 where it would be given to an element so (PlainIncompatible), as dcc64 37.0 reports it.
            case ArgumentError.Incompatible when WrongListElement(parameter.Type!, argument) is { } wrong
                && PlainIncompatible(wrong.Element, TypeRelations.MessageName(wrong.Element), TypeRelations.MessageName(wrong.Item), wrong.Item):
                ReportArgument(at, BindingErrors.IncompatibleTypesPlain);
                break;
            // TakeSet([V]), TakeSet([1, V]), TakeSet([1, 'a']) of a set, TakeInt(['a', 1]) of an Integer: the list's own errors
            // (ListReported), then E2010 naming the parameter's type and 'Set' where it takes no set of the element type they
            // leave, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: A List's Elements Checked After Its First E2010", its
            // probes: TakeSet([V, 1]) of a set of AnsiChar, TakeBytes(['a', 1]) of a set of Byte, TakeInt([V, 1]) and
            // TakeInt(['a', I]) of an Integer; TakeSet(['a', I, 'b']) of a set of AnsiChar the E2010 of I alone).
            case ArgumentError.Incompatible when WithoutParentheses(at) is SetConstructorSyntax list && argument.Elements is { } elements
                && TypeRelations.Root(parameter.Type!).TypeKind is TypeKind.Set or TypeKind.Integer or TypeKind.Boolean or TypeKind.Char
                    or TypeKind.Real or TypeKind.String or TypeKind.Enumeration or TypeKind.Subrange
                && ListReported(list, elements, out var left):
                if (left is not null && !(TypeRelations.Root(parameter.Type!) is { TypeKind: TypeKind.Set, ElementType: { } taken } && TypeRelations.AreCompatible(taken, left)))
                    ReportArgument(at, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(parameter.Type!), "Set"));
                if (quiet == 0) listsReported.Add(list);
                break;
            // TakeDN([H3]) of a dynamic array of a procedural type: a function's name its call, as in an assignment's list
            // (ElementCalled), E2035 for one of parameters.
            case ArgumentError.Incompatible when FunctionElementNeedingArguments(parameter.Type!, argument) is { } function:
                ReportArgument(function.Syntax, NotEnoughError(function.Syntax, function.Info));
                break;
            // Take(O) and TakeAll([O]) of an interface O's class does not implement, after an error in its unit: nothing
            // (UnimplementedAfterError), the list's element as the array's element type is given it.
            case ArgumentError.Incompatible when WrongListElement(parameter.Type!, argument) is { } element
                ? UnimplementedAfterError(at, element.Element, element.Item) : UnimplementedAfterError(at, parameter.Type!, argument.Info.Type):
                break;
            // Take(procedure begin end) of a parameter that takes no anonymous method (AnonymousMethodName).
            case ArgumentError.Incompatible when WithoutParentheses(at) is AnonymousMethodExpressionSyntax:
                if (!compilation.HasErrorIn(at.Source!))
                    ReportArgument(at, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(parameter.Type!), AnonymousMethodName));
                break;
            // Two types of one name E2008, as in an assignment (PlainIncompatible: Take(L) of a routine's own TR given to the
            // program's TR; TO-DO-PAS "Native Pascal: Two Anonymous Records Assigned", its probes); an open string parameter
            // E2010 'OpenString' still, as dcc64 37.0 reports it.
            default:
                var (needed, given) = IncompatibleArgument(parameter.Type!, argument);
                if (needed == given && PlainIncompatible(parameter.Type!, needed, given, argument.Info.Type))
                    ReportArgument(at, BindingErrors.IncompatibleTypesPlain);
                else ReportArgument(at, (s, t) => BindingErrors.IncompatibleTypes(s, t, needed, given));
                break;
        }
    }

    /// <summary>
    /// An anonymous method's name in E2010 where it is given to a type that does not take it (an assignment's, an argument's),
    /// a function's too, as dcc64 37.0 names it, which reports that E2010 only where no error came before it in its unit,
    /// nothing after one (CheckValueFor, ReportWrongArgument: compilation.HasErrorIn; TO-DO-PAS "Native Pascal: No E2010 for
    /// an Anonymous Method After an Error", its probes: F := function(X: string): Integer ... of a reference to type,
    /// Take(...) of one, Q := procedure begin end of a plain procedural type, I := ... of an Integer).
    /// </summary>
    const string AnonymousMethodName = "Procedure";

    /// <summary>
    /// The bracketed lists given to set parameters whose errors ReportWrongArgument has reported (ListReported), which the
    /// routine chosen does not report again (ArgumentsCalled' CheckSetArgument), so that they count once toward the limit, as
    /// dcc64 37.0 counts them (TO-DO-PAS "Native Pascal: Errors Counted Toward the Limit Beside a Set's Bracketed List, as
    /// dcc64", its probes: TakeSet([J, ea]) and TakeSet([J..ec]) of a set of an enumeration two errors, TakeSet([ea, J]) one).
    /// </summary>
    readonly HashSet<SetConstructorSyntax> listsReported = [];

    /// <summary>
    /// A bracketed list given to a set parameter, bound element by element (BindArguments: a range's two bounds), checked as a
    /// set's elements are (ListBoundFits), as dcc64 37.0 checks it before the parameter (TO-DO-PAS "Native Pascal: A Variant as
    /// a Set Element": TakeSet([V]) E2001, TakeSet([1, V]) E2010 'Integer' and 'Variant', TakeSet([1, 'a']) 'Integer' and
    /// 'AnsiChar'); whether it reported an error. Nothing where an element is in error, a type's name or of a type not known.
    /// After an element in error the later ones are checked on, as in a list given to a type (Binder.Constants.cs,
    /// ListMisfit: TakeSet(['a', 1, 2, 3, 4, 5, 6, 7]) two E2010 through dcc64's flood control); <paramref name="left"/> is
    /// the element type of the set they leave, Integer after E2001 at the first, null where the checks stopped short. A name
    /// reported undeclared among them is taken as a value (UndeclaredElementsTaken).
    /// </summary>
    bool ListReported(SetConstructorSyntax list, List<ExpressionInfo> elements, out TypeSymbol? left)
    {
        elements = UndeclaredElementsTaken(list, elements);
        TypeSymbol? elementType = null;
        bool reported = false;
        left = null;
        int next = 0;
        foreach (var item in list.Elements)
        {
            bool isRange = item is RangeExpressionSyntax;
            if (next + (isRange ? 2 : 1) > elements.Count) return reported;
            var low = elements[next++];
            var high = isRange ? elements[next++] : low;
            var (lowSyntax, highSyntax) = item is RangeExpressionSyntax range ? (range.Low, range.High) : (item, item);
            if (low.IsError || high.IsError || low.IsType || high.IsType || IsUnknownType(low.Type) || IsUnknownType(high.Type)) return reported;
            if (ListBoundFits(ref elementType, low, lowSyntax, item) && ListBoundFits(ref elementType, high, highSyntax, item)) continue;
            reported = true;
            ListMisfit(ref elementType);
        }
        left = elementType;
        return reported;
    }

    /// <summary>
    /// A bracketed list's elements as bound for a set parameter (BindArguments: a range's two bounds), a name reported
    /// undeclared among them taken as a value, as a set's list takes it (Binder.Bodies.cs' UndeclaredBoundTaken); the
    /// elements themselves where none is.
    /// </summary>
    List<ExpressionInfo> UndeclaredElementsTaken(SetConstructorSyntax list, List<ExpressionInfo> elements)
    {
        if (!elements.Exists(element => element.Type == undeclaredType)) return elements;
        TypeSymbol? listType = null;
        var taken = new List<ExpressionInfo>(elements.Count);
        foreach (var item in list.Elements)
            foreach (var bound in item is RangeExpressionSyntax range ? new[] { range.Low, range.High } : new[] { item })
                if (taken.Count < elements.Count) taken.Add(UndeclaredBoundTaken(bound, elements[taken.Count], ref listType, record: false));
        for (int i = taken.Count; i < elements.Count; i++) taken.Add(elements[i]);
        return taken;
    }

    /// <summary>
    /// A bracketed list given to the set parameter of the routine chosen (ArgumentsCalled), checked element by element as
    /// dcc64 37.0 checks it (TO-DO-PAS "Native Pascal: Bracketed Lists Among Overloads of Sets and Arrays Where dcc64 Ranks
    /// Them Otherwise", its probes): an element the set takes only among overloads (a Variant, an integer of 8 bytes; ArgumentCost)
    /// E2001 or E2010 (ListBoundFits), then E2010 naming the set's type and 'Set' where the list's elements are of a type
    /// it does not take, as ReportWrongArgument reports it; an integer constant beyond 0 to 255, a range's bound too, W1012
    /// and E1012, the elements after it not checked (TakeSet([300]), T([300, V]) E1012 alone), a range's high bound of 256
    /// W1012 alone, as a set constructor's constants (Binder.Constants.cs' FoldSet). A name reported undeclared among them is
    /// taken as a value (UndeclaredElementsTaken). Where ReportWrongArgument has reported the list's errors (listsReported),
    /// only the constants beyond 0 to 255 (<paramref name="elementsReported"/>: TakeSet([B, 5000000000]) E2010, then W1012
    /// and E1012).
    /// </summary>
    void CheckSetArgument(SetConstructorSyntax list, List<ExpressionInfo> elements, TypeSymbol target, bool elementsReported = false)
    {
        elements = UndeclaredElementsTaken(list, elements);
        TypeSymbol? elementType = null;
        bool misfit = false;
        int next = 0;
        foreach (var item in list.Elements)
        {
            bool isRange = item is RangeExpressionSyntax;
            if (next + (isRange ? 2 : 1) > elements.Count) return;
            var low = elements[next++];
            var high = isRange ? elements[next++] : low;
            var (lowSyntax, highSyntax) = item is RangeExpressionSyntax range ? (range.Low, range.High) : (item, item);
            if (low.IsError || high.IsError || low.IsType || high.IsType || IsUnknownType(low.Type) || IsUnknownType(high.Type)) return;
            if (elementsReported) quiet++;
            bool fits;
            try
            {
                fits = ListBoundFits(ref elementType, low, lowSyntax, item) && ListBoundFits(ref elementType, high, highSyntax, item);
            }
            finally
            {
                if (elementsReported) quiet--;
            }
            if (!fits)
            {
                misfit = true;
                ListMisfit(ref elementType);
            }
            if (IntegerBound(low) && OrdinalOf(low.Value) is { } first && (!isRange || IntegerBound(high)) && OrdinalOf(high.Value) is { } last)
            {
                if (first < 0 || first > 255 || last < 0 || last > 256)
                {
                    Report(item, BindingErrors.SetElementViolatesSubrange);
                    Report(item, BindingErrors.ConstantViolatesSubrange);
                    return;
                }
                if (last == 256) Report(item, BindingErrors.SetElementViolatesSubrange);
            }
        }
        if (misfit && !elementsReported && elementType is not null
            && !(TypeRelations.Root(target) is { ElementType: { } taken } && TypeRelations.AreCompatible(taken, elementType)))
            ReportArgument(list, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(target), "Set"));

        static bool IntegerBound(ExpressionInfo bound) => bound.IsConstant && IsIntegerType(bound.Type);
    }

    /// <summary>
    /// The types E2010 names for an argument its parameter does not take, as dcc64 37.0 names them: the parameter's and the
    /// argument's, class of the class for a class's name, 'procedure, untyped pointer or untyped parameter' for a procedure's
    /// call; for a bracketed list given to an open or a dynamic array, the elements' type and that of the first element it
    /// does not take.
    /// </summary>
    (string Needed, string Given) IncompatibleArgument(TypeSymbol parameter, Argument argument)
    {
        if (WrongListElement(parameter, argument) is { } wrong) return (TypeRelations.MessageName(wrong.Element), WrongListItemName(parameter, argument, wrong.Item));
        // A procedure's value named alone given to a dynamic array's parameter, not called: named as its type (ProcedureNamedAlone).
        if (argument.Elements is null && TypeRelations.Root(parameter).TypeKind == TypeKind.DynamicArray && ProcedureNamedAlone(argument.Syntax, argument.Info) is { } procedureName)
            return (TypeRelations.MessageName(parameter), procedureName);
        // A procedure's call or name given to a parameter that takes no procedural value, a procedure's call to one that does:
        // named as dcc64 37.0 names it (ProcedureValueOf).
        if (argument.Elements is null && (KeepsProceduralValue(parameter) ? argument.Info.IsProcedureCall
                : ProcedureValueOf(argument.Syntax, argument.Info) == ProcedureValue.NoValue))
            return (TypeRelations.MessageName(parameter), ProcedureValueName);
        // A function's procedural value a name reads, given to a parameter that takes no procedural value, named as its call's
        // result, as dcc64 37.0 names it (TakeS(R) and TakeS(F) of functions of an Integer: 'string' and 'Integer'; TO-DO-PAS
        // "Native Pascal: IInterface From a Reference-to Value", Take(R) 'IInterface' and 'Integer').
        if (argument.Elements is null && !KeepsProceduralValue(parameter) && CallableResult(argument.Syntax, argument.Info) is { } called)
            return (TypeRelations.MessageName(parameter), TypeRelations.MessageName(called));
        // Another value named as a value given to a type is (ValueTypeName: Take(C + 1) of a Cardinal 'Integer', Take(1.5) 'Double').
        var given = ClassNameReference(argument.Info) is { } reference ? TypeRelations.MessageName(reference)
            : argument.Info.Type is not null ? ValueTypeName(argument.Syntax, argument.Info) : argument.Elements is not null ? "Set" : "?";
        return (TypeRelations.MessageName(parameter), given);
    }

    /// <summary>
    /// Of a bracketed list given to an open or a dynamic array parameter, the array's element type and the type of the first
    /// element it does not take (class of the class for a class's name; WrongListIndex); null where the argument is no such
    /// list or the array takes each element.
    /// </summary>
    (TypeSymbol Element, TypeSymbol Item)? WrongListElement(TypeSymbol parameter, Argument argument) =>
        WrongListIndex(parameter, argument) is >= 0 and var index && argument.Elements![index] is var item
            ? (TypeRelations.Root(parameter).ElementType!, CalledListElement(parameter, argument, index) ?? ClassNameReference(item) ?? item.Type!) : null;

    /// <summary>
    /// The result of a function's procedural value in a bracketed list given to an open or a dynamic array, which the array
    /// takes by its call (OpenArrayCost, ListCost: TakeDI([F]), TakeOI([F]), TakeD([F]) of a TArray&lt;TFunc&gt; E2010 'TFunc'
    /// and 'Integer'); null where it takes the element as it is.
    /// </summary>
    TypeSymbol? CalledListElement(TypeSymbol parameter, Argument argument, int index)
    {
        if (TypeRelations.Root(parameter) is not { ElementType: { } element } root || argument.Elements is not { } elements || index >= elements.Count
            || root.TypeKind == TypeKind.OpenArray && KeepsProceduralValue(element) && !listsCalled.Contains(argument.Syntax)) return null;
        var inner = WithoutParentheses(argument.Syntax);
        List<ExpressionSyntax> items = inner is SetConstructorSyntax list ? ListItems(list) : [];
        return items.Count == elements.Count ? CallableResult(items[index], elements[index]) : null;
    }

    /// <summary>
    /// The name E2010 gives the element of a bracketed list, or of a join of lists, that the array an argument is given to
    /// does not take (WrongListElement, of type <paramref name="item"/>): ListItemName's, by the element's syntax.
    /// </summary>
    string WrongListItemName(TypeSymbol parameter, Argument argument, TypeSymbol item)
    {
        var inner = WithoutParentheses(argument.Syntax);
        List<ExpressionSyntax> items = inner is SetConstructorSyntax list ? ListItems(list)
            : IsListJoin(inner) ? [.. JoinedLists(inner).SelectMany(joined => joined.Elements)] : [];
        int index = WrongListIndex(parameter, argument);
        return index >= 0 && items.Count == argument.Elements!.Count ? ListItemName(items[index], argument.Elements[index], item) : TypeRelations.MessageName(item);
    }

    /// <summary>
    /// The name E2010 gives an element of a bracketed list that the array it is given to does not take, as dcc64 37.0 names
    /// it: a real's as a real value given to a type is named (ValueTypeName: [1.5] and [I + 1.5] 'Double', [KR] of KR = 1.5
    /// 'Comp', [E] of an Extended 'Extended'), any other's its type's (TO-DO-PAS "Native Pascal: A Real Constant in a Dynamic
    /// Array's List Named Double in E2010", its probes).
    /// </summary>
    string ListItemName(ExpressionSyntax syntax, ExpressionInfo item, TypeSymbol type) =>
        TypeRelations.Root(type).TypeKind == TypeKind.Real ? ValueTypeName(syntax, item) : TypeRelations.MessageName(type);

    /// <summary>
    /// A constant element of a bracketed list that a dynamic array's element type takes, beyond that type's bounds, as dcc64
    /// 37.0 reports it (TO-DO-PAS "Native Pascal: W1012 for a Constant Out of a Byte Array's Range in a Bracketed List", its
    /// probes): an integer's W1012, the element stored cut to the type's size as an assignment stores it (Y := [300] of an
    /// array of Byte 44), twice for an integer subrange that is no type of System's bounds (SU := [20] of a 1..10's); an
    /// enumeration's or a character's beyond its subrange E1012 (CheckRange).
    /// </summary>
    void CheckListElementRange(ExpressionSyntax item, TypeSymbol element, ExpressionInfo info)
    {
        if (!info.IsConstant || !CheckRange(item, element, info, out bool warned) || !warned) return;
        if (TypeRelations.Root(element) is var root && (element.Low != root.Low || element.High != root.High)) Report(item, BindingErrors.AssignedViolatesSubrange);
    }

    /// <summary>
    /// The constant elements of a bracketed list, or of a join of lists, that an argument gives a dynamic array of an element
    /// type taking each of them (a parameter's, Concat's, Insert's), checked against the type's bounds (CheckListElementRange:
    /// Take([300]), Concat([300], [1]) and Insert([300], Y, 0) of an array of Byte W1012).
    /// </summary>
    void CheckListElementRanges(Argument argument, TypeSymbol element)
    {
        var inner = WithoutParentheses(argument.Syntax);
        List<ExpressionSyntax> items = inner is SetConstructorSyntax list ? ListItems(list)
            : IsListJoin(inner) ? [.. JoinedLists(inner).SelectMany(joined => joined.Elements)] : [];
        if (argument.Elements is not { } elements || items.Count != elements.Count) return;
        for (int j = 0; j < items.Count; j++)
            if (!elements[j].IsError && elements[j].Type is { } type && ValueConversion(element, elements[j], type).IsImplicit)
                CheckListElementRange(items[j], element, elements[j]);
    }

    /// <summary>
    /// Of a bracketed list given to a dynamic array of a procedural type, the first element the array does not take where it
    /// is a function's name that needs arguments, its call there (ElementCalled; TO-DO-PAS "Native Pascal: A Function With
    /// Parameters Named in a Bracketed List of a Procedural Type": TakeDN([H3])); null for any other.
    /// </summary>
    (ExpressionSyntax Syntax, ExpressionInfo Info)? FunctionElementNeedingArguments(TypeSymbol parameter, Argument argument) =>
        TypeRelations.Root(parameter) is { TypeKind: TypeKind.DynamicArray, ElementType: { } element } && KeepsProceduralValue(element)
        && WithoutParentheses(argument.Syntax) is SetConstructorSyntax list && !HasRange(list) && WrongListIndex(parameter, argument) is >= 0 and var index
        && index < list.Elements.Count && argument.Elements![index] is { Candidates: { } routines } item && routines.All(routine => routine.ReturnType is not null)
        && ProcedureValueOf(list.Elements[index], item) == ProcedureValue.NotEnough
            ? (list.Elements[index], item) : null;

    /// <summary>
    /// Of a bracketed list given to an open or a dynamic array parameter, the index of the first element the array does not
    /// take, an open array of a procedural type a routine's name of no overload it takes among them (TakesRoutineElement);
    /// -1 where the argument is no such list or the array takes each element.
    /// </summary>
    int WrongListIndex(TypeSymbol parameter, Argument argument)
    {
        if (argument.Elements is { } elements && TypeRelations.Root(parameter) is { TypeKind: TypeKind.OpenArray or TypeKind.DynamicArray, ElementType: { } element } root && !IsOpenType(element))
            for (int j = 0; j < elements.Count; j++)
            {
                var item = elements[j];
                if (item.IsError) continue;
                bool function = listsCalled.Contains(argument.Syntax) && item.Candidates is { Count: > 0 } functions
                    && functions.All(routine => routine.ReturnType is not null);
                if (root.TypeKind == TypeKind.OpenArray && !function && TakesRoutineElement(element, argument, j) is { } takes)
                {
                    if (takes) continue;
                    return j;
                }
                if (CalledListElement(parameter, argument, j) is { } result) item = ExpressionInfo.OfValue(result);
                if (IsOpenType(item.Type) || (ClassNameReference(item) ?? item.Type) is not { } itemType) continue;
                if (!ValueConversion(element, item, itemType).IsImplicit
                    && !(TypeRelations.Root(element).TypeKind == TypeKind.Record && Conversions.Operator(itemType, element, typecast: false) is not null))
                    return j;
            }
        return -1;
    }

    /// <summary>
    /// Of a bracketed list given to an open array of a procedural type, the error of a routine's name of no overload the type
    /// takes, where it is the first element the array does not take (WrongListIndex), as an argument's (ProceduralValueError,
    /// of the first), as dcc64 37.0 reports it (TakeFs([Sq]) of an array of function: Integer: E2009 'Parameter lists
    /// differ'); null for any other argument.
    /// </summary>
    Func<SourceText, TextSpan, AsterDiagnostic>? RefusedRoutineElement(TypeSymbol parameter, Argument argument)
    {
        if (parameter.TypeKind != TypeKind.OpenArray || parameter.ElementType is not { } element
            || WrongListIndex(parameter, argument) is not (>= 0 and var index)
            || TakesRoutineElement(element, argument, index) != false || argument.Syntax is not SetConstructorSyntax list)
            return null;
        return ProceduralValueError(element, argument.Elements![index].Candidates![0], NamedThroughType(WithoutParentheses(list.Elements[index])));
    }

    /// <summary>
    /// A class's name as a value: of the type class of the class, which converts to a class reference type of the class or
    /// of an ancestor (TChild to class of TBase, not TBase to class of TChild) and to an untyped Pointer, as dcc64 37.0 takes
    /// it, naming it 'class of TBase' in its E2010 (TO-DO-PAS "Native Pascal: A Class Reference of a Descendant's Class
    /// Reference Type"); null for any other expression, another type's name among them.
    /// </summary>
    TypeSymbol? ClassNameReference(ExpressionInfo info) => info.IsType && info.Type is { TypeKind: TypeKind.Class } named ? ClassReferenceTo(named) : null;

    /// <summary>An element of a bracketed list given to a dynamic array: its type, class of the class for a class's name (ClassNameReference); null where it is not known.</summary>
    TypeSymbol? ElementTypeOf(ExpressionSyntax item)
    {
        if (compilation.GetType(item) is { } type) return type;
        var name = WithoutParentheses(item);
        return compilation.GetSymbol(name is MemberAccessExpressionSyntax access ? access.Name : name) is TypeSymbol { TypeKind: TypeKind.Class } named ? ClassReferenceTo(named) : null;
    }

    /// <summary>A bracketed list's element as bound, of the type ElementTypeOf gives it, a constant with its value.</summary>
    ExpressionInfo ElementInfo(ExpressionSyntax item, TypeSymbol type) =>
        compilation.GetConstantValue(item) is { } value ? ExpressionInfo.Constant(value, type) : ExpressionInfo.OfValue(type);

    /// <summary>
    /// A call's arguments, each bound; a bracketed list element by element, where the callee's parameters decide what it is,
    /// and a join of lists given to a dynamic array (<paramref name="arrayAt"/>, the array's type at an index; DynamicArrayAt)
    /// too, or given to Concat (<paramref name="joinsAsLists"/>), which takes it as a list (Concat([1] + [2], [3]), as dcc64
    /// 37.0 takes it). Those from <paramref name="reported"/> on, beyond the most parameters the callee's routines have, are
    /// bound without their diagnostics, as dcc64 37.0 binds none of them, reporting each E2034 (ResolveCall). Insert's list
    /// (<paramref name="listInto"/>, its destination's type; InsertListInto) has its elements that are lists bound as the
    /// element array's elements, unchecked, Insert deciding what the list is (Binder.Intrinsics.cs' InsertedList).
    /// </summary>
    List<Argument> BindArguments(InvocationExpressionSyntax invocation, Scope scope, bool bracketsByElement, int reported = int.MaxValue,
        Func<int, TypeSymbol?>? arrayAt = null, bool joinsAsLists = false, Func<int, TypeSymbol?>? listInto = null)
    {
        var arguments = new List<Argument>();
        // The arguments' held diagnostics are among those held while the later ones are bound (Binder.Bodies.cs' ErrorReported).
        int holdingsBefore = holdings.Count;
        foreach (var argument in invocation.Arguments.Arguments)
        {
            if (arguments.Count == reported) quiet++;
            Argument bound = default;
            // Its diagnostics held, which the call reports with its checks (Release; Binder.cs, "A call's errors in dcc64's order").
            var diagnostics = Holding(() =>
            {
                if (bracketsByElement && argument.Expression is SetConstructorSyntax list)
                {
                    var elements = new List<ExpressionInfo>();
                    // Given to an array of dynamic arrays by each routine (DynamicArrayAt), an element that is a list is the
                    // element array's elements (NestedArgument: Take([[1], [2, 3]])).
                    var nestedType = HasRange(list) || arrayAt?.Invoke(arguments.Count) is not { } listArray ? null : TypeRelations.Root(listArray).ElementType;
                    var insertedType = HasRange(list) || nestedType is not null || listInto?.Invoke(arguments.Count) is not { } intoArray ? null : TypeRelations.Root(intoArray).ElementType;
                    foreach (var element in list.Elements)
                    {
                        if (element is RangeExpressionSyntax range)
                        {
                            elements.Add(BindExpression(range.Low, scope));
                            elements.Add(BindExpression(range.High, scope));
                        }
                        else elements.Add(NestedArgument(element, nestedType, scope) ?? BindNestedList(element, insertedType, scope) ?? BindExpression(element, scope));
                    }
                    bound = new Argument(list, ExpressionInfo.Unknown, elements);
                }
                // A join of bracketed lists given to a dynamic array ([1] + [2]): its lists' elements, one list's after another's,
                // as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: Two Bracketed Lists Joined Into a Dynamic Array"); one of -
                // or * E2015 (ListSetOperationRefused), one with a range a set (E2010 'TInts' and 'Set').
                else if ((joinsAsLists || arrayAt?.Invoke(arguments.Count) is not null) && argument.Expression is BinaryExpressionSyntax join && IsListJoin(join)
                    && !JoinedLists(join).Exists(HasRange))
                {
                    var elements = new List<ExpressionInfo>();
                    foreach (var joinedList in JoinedLists(join))
                        foreach (var element in joinedList.Elements) elements.Add(BindExpression(element, scope));
                    bound = new Argument(join, ListSetOperationRefused(join) ? Failed : ExpressionInfo.Unknown, elements);
                }
                // Concat of bracketed lists alone given to a dynamic array, of its type (BindGiven: TakeD(Concat([1], [2]))).
                else bound = new Argument(argument.Expression, BindGiven(argument.Expression, arrayAt?.Invoke(arguments.Count), scope), null);
                // The last before a cut's dot, of a value without members: its E2671 (Binder.Cuts.cs' ReportMemberlessCut).
                if (argument == invocation.Arguments.Arguments[^1]) ReportMemberlessCut(invocation, argument.Expression, bound.Info);
                if (argument.Width is not null) BindExpression(argument.Width, scope);
                if (argument.Precision is not null) BindExpression(argument.Precision, scope);
            });
            arguments.Add(bound with { Held = diagnostics });
            holdings.Add(diagnostics);
        }
        holdings.RemoveRange(holdingsBefore, holdings.Count - holdingsBefore);
        if (arguments.Count > reported) quiet--;
        return arguments;
    }

    /// <summary>
    /// The dynamic array type each of a call's routines that has a parameter at an index gives its argument there to, by a
    /// value or a const parameter of a routine that is no generic one not yet given its type arguments, the first's where
    /// they differ: there a join of bracketed lists is the array's elements, Concat of lists alone of its type
    /// (BindArguments); null where a routine gives the argument to another type or none has a parameter there.
    /// </summary>
    static TypeSymbol? DynamicArrayAt(IReadOnlyList<RoutineSymbol> routines, int index)
    {
        TypeSymbol? first = null;
        foreach (var routine in routines)
        {
            if (index >= routine.Parameters.Count) continue;
            if (routine.TypeParameters.Count > 0 && routine.TypeArguments.Count == 0
                || routine.Parameters[index] is not { Modifier: not (ParameterModifier.Var or ParameterModifier.Out), Type: { } type }
                || IsOpenType(type) || TypeRelations.Root(type).TypeKind != TypeKind.DynamicArray)
                return null;
            first ??= type;
        }
        return first;
    }

    /// <summary>The name a call names its routine by: the identifier, a member access's member, inherited's name.</summary>
    static (SyntaxToken Token, SyntaxNode Node)? CalleeName(ExpressionSyntax callee) => callee switch
    {
        IdentifierNameSyntax identifier => (identifier.Identifier, identifier),
        GenericNameSyntax generic => (generic.Identifier, generic),
        MemberAccessExpressionSyntax access => (IdentifierOf(access.Name), access.Name),
        InheritedExpressionSyntax { Name: { } name } => (IdentifierOf(name), name),
        _ => null,
    };

    /// <summary>How many loops the statement being bound is in, for Break and Continue (E2097); a routine's body starts at none.</summary>
    int loopDepth;

    /// <summary>The variables of the for and for-in loops whose bodies are being bound, each with the anonymous methods it was inside then (LoopVariableNamed).</summary>
    readonly List<(Symbol Variable, int Anonymous)> loopVariables = [];

    /// <summary>How many anonymous methods the expression being bound is inside (BindAnonymousMethod).</summary>
    int anonymousDepth;

    /// <summary>
    /// The name of the variable of a for or a for-in loop around an expression that names it, alone or through its record's
    /// fields and its static array's elements (X := X + 1, Q.F := 1, Inc(X) and a var or an out argument in for var X in B),
    /// which dcc64 37.0 refuses to assign (E2081) and warns of as a var argument (W1015) (TO-DO-PAS "Native Pascal: E2081 for
    /// an Assignment to a For-In Loop's Variable"); null for any other. Captured: whether an anonymous method inside the loop
    /// names it, where dcc64 refuses the assignment as E2064.
    /// </summary>
    string? LoopVariableNamed(ExpressionSyntax syntax, out bool captured)
    {
        captured = false;
        if (loopVariables.Count == 0) return null;
        var part = WithoutParentheses(syntax);
        while (true)
        {
            if (part is MemberAccessExpressionSyntax access && compilation.GetType(access.Expression) is { } owner && TypeRelations.Root(owner).TypeKind == TypeKind.Record)
                part = WithoutParentheses(access.Expression);
            else if (part is IndexExpressionSyntax index && compilation.GetType(index.Expression) is { } array && TypeRelations.Root(array).TypeKind == TypeKind.Array)
                part = WithoutParentheses(index.Expression);
            else break;
        }
        if (part is not IdentifierNameSyntax name || compilation.GetSymbol(name) is not { } symbol) return null;
        foreach (var (variable, anonymous) in loopVariables)
            if (variable == symbol)
            {
                captured = anonymousDepth > anonymous;
                return symbol.Name;
            }
        return null;
    }

    /// <summary>A loop's body bound with its variable among those it may not assign (LoopVariableNamed).</summary>
    void BindLoopBody(StatementSyntax body, Symbol? variable, Scope scope)
    {
        if (variable is not null) loopVariables.Add((variable, anonymousDepth));
        loopDepth++;
        BindStatement(body, scope);
        loopDepth--;
        if (variable is not null) loopVariables.RemoveAt(loopVariables.Count - 1);
    }

    /// <summary>
    /// The conversion of a value of type <paramref name="type"/> to a type (Conversions.Classify), but a character value
    /// that is no constant converts to a character type of another size only by a typecast (OtherCharacterSize), and a
    /// string or character constant to an array of characters where it fits it (FitsCharArray), after a string's own conversions.
    /// </summary>
    static Conversion ValueConversion(TypeSymbol target, ExpressionInfo value, TypeSymbol type) =>
        OtherCharacterSize(target, value, type) ? Conversion.Explicit
        : FitsCharArray(target, value) ? Conversion.Implicit(50) : Conversions.Classify(target, type);

    /// <summary>
    /// Whether an integer constant of the value 0 given to a pointer type (an untyped Pointer, a PChar, a typed pointer) is
    /// nil there, as dcc64 37.0 converts it with W1013 (TO-DO-PAS "Native Pascal: Bracketed Lists Among Overloads of Sets and
    /// Arrays Where dcc64 Ranks Them Otherwise", its probes: P := 0, (0), 1 - 1, $0, Integer(0), Byte(0), Ord(False), Take(0),
    /// P: Pointer = 0, [0] of an open or a dynamic array of Pointer or PChar); not a constant named alone (P := K, [K] of K =
    /// 0 E2010), nor a class, a procedural type or a comparison's operand (P = 0 E2015). ConvertZeroToNil converts it.
    /// </summary>
    bool ZeroToNil(TypeSymbol target, ExpressionInfo value, ExpressionSyntax? syntax) =>
        syntax is not null && TypeRelations.Root(target).TypeKind == TypeKind.Pointer && value.IsConstant && IsIntegerType(value.Type)
        && OrdinalOf(value.Value) == 0 && !(WithoutParentheses(syntax) is IdentifierNameSyntax or MemberAccessExpressionSyntax
            && (value.Symbol ?? compilation.GetSymbol(WithoutParentheses(syntax))) is ConstantSymbol);

    /// <summary>
    /// What 0 given to a pointer type costs among overloads (ZeroToNil): a conversion that loses values, after a Variant's and
    /// a real's (Take(0) of overloads of Pointer and Variant takes the Variant's), to a typed pointer before an untyped one, two
    /// typed pointers alike (E2251), as dcc64 37.0 ranks them; in a bracketed list this is its finer cost at level 2 (ElementRank).
    /// </summary>
    static long ZeroToNilCost(TypeSymbol target) => TypeRelations.Root(target).ElementType is null ? 199 : 198;

    /// <summary>0 given to a pointer type (ZeroToNil): W1013 at it, recorded as nil of the type for the lowering.</summary>
    void ConvertZeroToNil(TypeSymbol target, ExpressionSyntax zero)
    {
        Report(zero, BindingErrors.ZeroConvertedToNil);
        compilation.Record(zero, target, NilValue.Instance);
    }

    /// <summary>
    /// A character value that is no constant (a variable, a typed constant, a function's result, a string's character)
    /// given to a character type of another size: a Char to an AnsiChar or to a subrange of one, an AnsiChar to a Char,
    /// which dcc64 37.0 takes for no conversion (A := C, C := A, A := KW of KW: Char = 'w', TakeA(C), [C] for an array of
    /// AnsiChar: E2010 'AnsiChar' and 'Char'; E2250 among overloads, of which O(C) takes a string's); a constant converts,
    /// narrowed to an AnsiChar (NarrowToAnsiChar; TO-DO-PAS "Native Pascal: E2010 for a Char Variable Given to an AnsiChar").
    /// </summary>
    static bool OtherCharacterSize(TypeSymbol target, ExpressionInfo value, TypeSymbol type) =>
        !value.IsConstant && TypeRelations.Root(target) is { TypeKind: TypeKind.Char } x && TypeRelations.Root(type) is { TypeKind: TypeKind.Char } y
        && (x.Size ?? 2) != (y.Size ?? 2);

    /// <summary>
    /// A value given to a type (an assignment's, Exit's, a parameter's default): E2010 where the type does not take it,
    /// E1012 for a constant beyond its bounds, W1057 or W1058 for an array of characters given to a string of characters
    /// of the other size (WarnCharArrayString). Nothing where either's type is not known, but a function's procedural value
    /// given to a type parameter's value, which is its call (OpenTargetCalls). An assignment's value
    /// (<paramref name="assigned"/>) that is a procedure's value named alone, given to a record or a dynamic array, is not
    /// called: E2010 names it (ProcedureNamedAlone), but where a record's class operator Implicit from a procedural type
    /// takes it, as one takes an anonymous method assigned (ProceduralImplicit), recorded for the lowering. Exit's value
    /// (<paramref name="called"/>) is read as where the type takes no procedural value, whatever the type: a routine's name, a
    /// procedural variable or a typecast to a procedural type is its call, but an anonymous method, as dcc64 37.0 reads it
    /// (TO-DO-PAS "Native Pascal: Exit of a Routine's Name in a Function Returning a Procedural Type": Exit(G) of a function
    /// of a procedural result E2010 'TF' and 'Integer', Exit(P) 'TP' and 'procedure, untyped pointer or untyped parameter').
    /// </summary>
    void CheckValueFor(TypeSymbol target, ExpressionInfo value, SyntaxNode at, bool assigned = false, bool called = false)
    {
        // Length's call of an argument it refuses, assigned: E2010 naming 'Length', whatever the target (Binder.Intrinsics.cs'
        // LengthRefused).
        if (value.Type == lengthRefusedType && assigned) ReportIncompatible(at, target, TypeRelations.MessageName(target), lengthRefusedType.Name);
        if (value.IsError) return;
        // Result := nil of an unconstrained T: E2010 'T' and 'Pointer' (NilRefusedBy); L := 0 of a T in its generic body
        // E2010 'T' and 'Integer' (TypeParameterRefusal).
        if (NilRefusedBy(target, value)) ReportIncompatible(at, target, TypeRelations.MessageName(target), ValueTypeName(at, value));
        else if (TypeParameterRefusal(target, value, at) is { } refused) ReportIncompatible(at, target, TypeRelations.MessageName(target), refused);
        if (IsOpenType(target))
        {
            // Result := F, X := F and Exit(F) of a TFunc<T> in a generic body: its call (OpenTargetCalls).
            if (at is ExpressionSyntax opened && OpenTargetCalls(target, opened, value)) Called(opened, value);
            return;
        }
        // [1..3] where a dynamic array is expected: a set (BindRangedList), E2010 'TArray<Integer>' and 'Set' as dcc64 37.0's.
        if (at is SetConstructorSyntax ranged && HasRange(ranged) && TypeRelations.Root(target).TypeKind == TypeKind.DynamicArray)
        {
            ReportIncompatible(at, target, TypeRelations.MessageName(target), "Set");
            return;
        }
        // A bracketed list whose first element is E2001's (Binder.Constants.cs' ListMisfit), a set of Integer: E2010 naming the
        // type and 'Set' where the type is no set of an integer type, as dcc64 37.0 reports it after its E2001 (Exit([[9], [10,
        // 11]]) of an array of arrays, CS := [V, 'a', 1, 2] of a set of AnsiChar; TO-DO-PAS "Native Pascal: E2010 After E2001
        // for Exit of a List of Lists").
        if (value.Type is { } listType && listType == untypedListType
            && !(TypeRelations.Root(target) is { TypeKind: TypeKind.Set, ElementType: { } integers } && IsIntegerType(integers)))
        {
            ReportIncompatible(at, target, TypeRelations.MessageName(target), "Set");
            return;
        }
        // An interface type's name given to a TGUID (G := IFoo, Result := IFoo): its GUID, E2232 for an interface without one
        // (ReportedWithoutGuid).
        if (IsGuidType(target) && InterfaceNamed(value) is not null)
        {
            ReportedWithoutGuid(at, value);
            return;
        }
        // R := PA, R := O.M0, D := Q of a record (an object type, TGUID) or a dynamic array: through a record's operator
        // Implicit from a procedural type that takes it (R := Q, R := PA; TO-DO-PAS "Native Pascal: A Record's Implicit
        // Operator From a Procedural Type"); without another operator Implicit that takes it, E2010 naming it as dcc64 37.0
        // does, before Called, which would report E2076 for TFoo.M0.
        if (assigned && at is ExpressionSyntax alone && TypeRelations.Root(target).TypeKind is TypeKind.Record or TypeKind.DynamicArray
            && ProcedureNamedAlone(alone, value) is { } procedureName)
        {
            if (ProceduralImplicit(target, alone, value) is { } procedural)
            {
                compilation.Operator(alone, procedural);
                return;
            }
            if (ImplicitOperator(target, alone, value) is null)
            {
                Report(at, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(target), procedureName));
                return;
            }
        }
        // S := [P] of a set: a bracketed list whose first element is a procedure's call (SetOf, ProcedureCallInSet), E2010
        // naming the type and 'Set', as dcc64 37.0 reports it after its E2251 (TO-DO-PAS "Native Pascal: E2010 After E2251 of a
        // Procedure's Name in a Bracketed List").
        if (value.IsProcedureCall && at is ExpressionSyntax procedureList && WithoutParentheses(procedureList) is SetConstructorSyntax)
        {
            ReportIncompatible(at, target, TypeRelations.MessageName(target), "Set");
            return;
        }
        // A function's procedural value given to a type that takes no procedural value (an untyped Pointer takes one): its call.
        // Exit's value too, whatever the type, but an anonymous method.
        bool keeps = KeepsProceduralValue(target) && !(called && at is ExpressionSyntax read && WithoutParentheses(read) is not AnonymousMethodExpressionSyntax);
        if (at is ExpressionSyntax given && !keeps) value = Called(given, value);
        if (value.IsError) return;
        // A procedure's call, a routine's name or a procedural value that gives no value of the type (X := Randomize, V := Q,
        // P := PV): E2010 naming it as dcc64 37.0 does, E2035 for one of parameters (ReportProcedureValue).
        if (at is ExpressionSyntax used && !keeps && ReportProcedureValue(target, value, used)) return;
        // A procedure's call given to a procedural type (P := M(), P := inherited M): no value, E2010 naming it as dcc64 37.0
        // does (TO-DO-PAS "Native Pascal: inherited M of a Procedure as Its Call Without a Value").
        if (value.IsProcedureCall && KeepsProceduralValue(target))
        {
            ReportIncompatible(at, target, TypeRelations.MessageName(target), ProcedureValueName);
            return;
        }
        // An anonymous method: a reference to type of its signature takes it (AnonymousFits), a record's class operator
        // Implicit from one too (ProceduralImplicit, recorded for the lowering: RR := procedure begin end); another type
        // E2010 where no error came before it in its unit (AnonymousMethodName).
        if (at is ExpressionSyntax expression && WithoutParentheses(expression) is AnonymousMethodExpressionSyntax anonymous)
        {
            if (AnonymousFits(anonymous, target)) return;
            if (ProceduralImplicit(target, expression, value) is { } converted) compilation.Operator(expression, converted);
            else if (!compilation.HasErrorIn(at.Source!)) ReportIncompatible(at, target, TypeRelations.MessageName(target), AnonymousMethodName);
            return;
        }
        // [A, B] where a dynamic array is expected makes one of the elements (Delphi XE7's), not a set, a join of such lists
        // bound as its elements too ([1] + [2]; elementJoins): each element must convert to the element type, its error as
        // given to it (ReportIncompatible: E2008 for a short string's, DS := [R]).
        if ((at is SetConstructorSyntax || at is ExpressionSyntax join && elementJoins.Contains(join))
            && TypeRelations.Root(target) is { TypeKind: TypeKind.DynamicArray, ElementType: { } element })
        {
            foreach (var list in JoinedLists((ExpressionSyntax)at))
                foreach (var item in list.Elements)
                {
                    // A list bound as an element array's elements (BindNestedList), checked as given to that array.
                    if (nestedLists.TryGetValue(item, out var nested)) CheckValueFor(nested.Array, nested.Info, item);
                    // An interface type's name to an array of TGUID ([IFoo]): its GUID, E2232 for an interface without one.
                    else if (IsGuidType(element) && InterfaceNamedBy(item) is { } listed) ReportedWithoutGuid(item, listed);
                    else if (ElementTypeOf(item) is { } itemType && !IsOpenType(itemType))
                    {
                        var itemInfo = ElementInfo(item, itemType);
                        // DP := [0] of a dynamic array of a pointer type: nil (ZeroToNil).
                        if (ZeroToNil(element, itemInfo, item)) ConvertZeroToNil(element, item);
                        else if (!ValueConversion(element, itemInfo, itemType).IsImplicit)
                            ReportIncompatible(item, element, TypeRelations.MessageName(element), ListItemName(item, itemInfo, itemType), itemType);
                        else CheckListElementRange(item, element, itemInfo);
                    }
                }
            return;
        }
        // P := 0 of a pointer type: nil (ZeroToNil).
        if (at is ExpressionSyntax zero && ZeroToNil(target, value, zero))
        {
            ConvertZeroToNil(target, zero);
            return;
        }
        // A constant a record's class operator Implicit converts (C := 7).
        var valueSyntax = at as ExpressionSyntax;
        if (value.IsConstant && !(TypeRelations.Root(target).TypeKind == TypeKind.Record && ImplicitOperator(target, valueSyntax, value) is not null))
        {
            ConstantFor(target, value, at);
            return;
        }
        // A routine's name for a procedural type is the routine, never its call (a function's of the type's result too, GetProc
        // where GetProc() is the call): one of its overloads the type takes, else dcc64 37.0's error for the first
        // (ProceduralValueError). A routine's address is an untyped Pointer. Exit's value is the routine's call (called).
        if (!called && value.Candidates is [var first, ..] && TypeRelations.Root(target) is { TypeKind: TypeKind.Procedural, Signature: not null }
            && !(valueSyntax is not null && WithoutParentheses(valueSyntax) is AddressOfExpressionSyntax))
        {
            bool throughType = valueSyntax is not null && NamedThroughType(WithoutParentheses(valueSyntax));
            // M := M0 of an instance method's value where no object is: E2124 (MethodValueWithoutObject).
            if (valueSyntax is not null && MethodValueWithoutObject(valueSyntax, value) is { } withoutObject)
            {
                Report(at, withoutObject);
                return;
            }
            foreach (var routine in ProceduralCandidates(value.Candidates))
                if (ProceduralValueError(target, routine, throughType) is null)
                {
                    // F := Local of a nested routine, assigned: E2094 (NestedRoutineError), RF := Local of a reference to
                    // type E2555 at the outermost routine's end (NestedRoutineCaptured). Exit's value is called, above.
                    if (assigned && valueSyntax is not null)
                    {
                        if (NestedRoutineError(target, valueSyntax, value) is { } nested) Report(at, nested);
                        else NestedRoutineCaptured(target, valueSyntax, value);
                    }
                    NotePartialAddressUse(routine, at);
                    return;
                }
            Report(at, ProceduralValueError(target, first, throughType)!);
            return;
        }
        // A class's name: a value of class of the class (ClassNameReference), E2010 'class of TBase' for a class reference of a descendant.
        if (ClassNameReference(value) is { } reference) value = ExpressionInfo.OfValue(reference);
        // S := [C] of a set of Byte: a bracketed list of values that are not all constants, which the binder does not type
        // (SetOf), of elements the set's type does not take (ListElementType), as a constant list ('TByteSet' and 'Set').
        if (value.Type is null && !value.IsType && valueSyntax is not null && WithoutParentheses(valueSyntax) is SetConstructorSyntax
            && TypeRelations.Root(target) is { TypeKind: TypeKind.Set, ElementType: { } setElement }
            && ListElementType(valueSyntax) is { } listElement && !TypeRelations.AreCompatible(setElement, listElement))
        {
            ReportIncompatible(at, target, TypeRelations.MessageName(target), "Set");
            return;
        }
        if (IsOpenType(value.Type) || value.IsType) return;
        // A procedural value of another calling convention or signature (PS := PI, PI := PB, A[0] := PB): dcc64 37.0's error
        // for the first difference (ProceduralTypeError).
        if (ProceduralTypeError(target, value.Type!) is { } otherSignature)
        {
            Report(at, otherSignature);
            return;
        }
        // A value given to a string of another kind, assigned as passed: W1057 or W1058 as dcc64 37.0 warns of its conversion
        // (WarnCharArrayString, WarnStringArgument; TO-DO-PAS "Native Pascal: W1057 and W1058 for String Variables": A := S
        // W1058 'string' to 'AnsiString', S := A W1057 'AnsiString' to 'string', SS := C W1058 'string' to 'ShortString').
        if (ValueConversion(target, value, value.Type!).IsImplicit)
        {
            WarnCharArrayString(at, target, value.Type!);
            WarnStringArgument(at, target, value);
            return;
        }
        // A record's class operator Implicit, from or to it, as dcc64 chooses it (Conversions.Operator); a string it gives
        // warned of as a value of its result's type (A := R of an Implicit to string W1058 'string' to 'AnsiString').
        if (ImplicitOperator(target, valueSyntax, value) is { } implicitOperator)
        {
            if (implicitOperator.ReturnType is { } converted) WarnStringArgument(at, target, ExpressionInfo.OfValue(converted));
            if (BeyondOperatorParameter(implicitOperator, value)) Report(at, BindingErrors.AssignedViolatesSubrange);
            return;
        }
        ReportIncompatible(at, target, TypeRelations.MessageName(target), ValueTypeName(at, value), value.Type);
    }

    /// <summary>
    /// E2010 for a value given to a type that does not take it, naming the two (<paramref name="targetName"/> and
    /// <paramref name="valueName"/>); E2008 where both have one name but are no procedural types (PlainIncompatible: two
    /// arrays of Integer declared apart, two records of no name a program and a routine number ':1' both, two sets, S :=
    /// ['a'] and S := CS of a set of Byte 'Set' both), as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2008 for a
    /// Set of Characters Given to a Set of Byte"), and for any value a short string does not take (SS :=
    /// F of an array of Char, SS := 5, SS := O; TO-DO-PAS "Native Pascal: Character Arrays Assigned to a String as dcc64").
    /// A bracketed list's type, unknown, is a set's. Nothing for an object its class does not implement the interface of
    /// after an error in its unit (UnimplementedAfterError).
    /// </summary>
    void ReportIncompatible(SyntaxNode at, TypeSymbol target, string targetName, string valueName, TypeSymbol? valueType = null)
    {
        if (UnimplementedAfterError(at, target, valueType)) return;
        if (PlainIncompatible(target, targetName, valueName, valueType)) Report(at, BindingErrors.IncompatibleTypesPlain);
        else Report(at, (s, t) => BindingErrors.IncompatibleTypes(s, t, targetName, valueName));
    }

    /// <summary>
    /// Whether a value given to a type that does not take it is an object given to an interface or a reference to type its
    /// class does not implement (TypeRelations.Implements) after an error in its unit: dcc64 37.0 reports E2010 of one only
    /// where no error came before it in its unit, nothing after one (TO-DO-PAS "Native Pascal: E2010 for a Class Given to an
    /// Interface It Lists Only Through a Descendant Interface"), as of a typecast to one (BindTypecast).
    /// </summary>
    bool UnimplementedAfterError(SyntaxNode at, TypeSymbol target, TypeSymbol? valueType) =>
        Unimplemented(target, valueType) && compilation.HasErrorIn(at.Source!);

    /// <summary>Whether a value's type is a class that does not implement a type that is an interface or a reference to type.</summary>
    static bool Unimplemented(TypeSymbol target, TypeSymbol? valueType) =>
        valueType is not null && TypeRelations.Root(valueType) is { TypeKind: TypeKind.Class } objectClass
        && TypeRelations.Root(target) is { TypeKind: TypeKind.Interface } or { TypeKind: TypeKind.Procedural, IsReference: true }
        && !TypeRelations.Implements(objectClass, target);

    /// <summary>
    /// Whether a value a type does not take is E2008 rather than E2010 (ReportIncompatible): a short string's, or two types
    /// of one name, as dcc64 37.0 gives no E2010 that names one name twice: two dynamic arrays, sets or typed pointers of
    /// one name, as two pointers of no name are 'Pointer' both (PW := PQ of a ^Word and a ^Double, PW := @Proc under {$T+};
    /// TO-DO-PAS "Native Pascal: {$T+} and the Type of @X"); two static arrays of no name declared apart ('array[0..1] of
    /// Integer' both, an array[Boolean] of Integer and an array[0..1] of Integer too, an array[-5..-4] and an array[-3..-2]
    /// of Integer 'array of Integer' both; TO-DO-PAS "Native Pascal: Two Anonymous Static Arrays Assigned", its probes); a
    /// program's record or enumeration of no name and a routine's that its routine numbers so too (':1' both), a program's
    /// type and a routine's of its name, of any kinds (a record TE and an enumeration TE; TO-DO-PAS "Native Pascal: Two
    /// Anonymous Records Assigned", its probes). Not two procedural types, which dcc64 tells apart by their signatures
    /// (ProceduralTypeError).
    /// </summary>
    static bool PlainIncompatible(TypeSymbol target, string targetName, string valueName, TypeSymbol? valueType)
    {
        var targetKind = TypeRelations.Root(target).TypeKind;
        var valueKind = valueType is null ? TypeKind.Set : TypeRelations.Root(valueType).TypeKind;
        return targetName == valueName && targetKind != TypeKind.Procedural && valueKind != TypeKind.Procedural
            || TypeRelations.IsShortString(target);
    }

    /// <summary>
    /// An expression as a statement: a call (a routine's bare name calls it without arguments; an instance method's through
    /// its type, E2076, InstanceMethodCalledThroughType; a property's that its reader method reads); anything else is E2014,
    /// a System function's that dcc64 37.0 makes inline among them (InlineIntrinsic). In parentheses it is the statement
    /// without them, as dcc64 takes it ((GetValue);, (F.M);, (Pos('a', S));, (QA); E2035; TO-DO-PAS "Native Pascal: A
    /// Parenthesized Call as a Statement"; Lowerer.LowerCallStatement).
    /// </summary>
    void BindExpressionStatement(ExpressionSyntax expression, Scope scope)
    {
        if (expression is ParenthesizedExpressionSyntax)
        {
            BindExpressionStatement(WithoutParentheses(expression), scope);
            return;
        }
        // One that dcc64 37.0 ends at a dot after a name no scope declares, read on as statements after it (Binder.Cuts.cs).
        if (Cuts(null, expression, scope) is { Count: > 0 } cuts)
        {
            BindCutStatement(null, expression, cuts, scope);
            return;
        }
        if (EqualsForAssign(expression) && AssignedAfterEquals((BinaryExpressionSyntax)expression, scope)) return;
        var info = BindExpression(expression, scope);
        // A routine where a statement starts, which the parser reads as an anonymous method as dcc64 37.0 does
        // (Parser.ParseRoutineStatement): its block bound, nothing more reported (TO-DO-PAS "Native Pascal: A Unit's
        // Sections After initialization and finalization Read as dcc64", its probes).
        if (expression is AnonymousMethodExpressionSyntax) return;
        // Its errors where dcc64 37.0's reading has got to, the token after the expression (TO-DO-PAS "Native Pascal: An
        // Expression's Error on the Line of the Token After It"); at a token that ends no statement, the expression whole (no
        // call's parenthesis missing), before the parser's "'END' expected" there (J      + 1); E2014 alone; TO-DO-PAS
        // "Native Pascal: (X).Y Far Along the Line Before an
        // Operator or a Colon, and dcc64's Error Count After a Cut", its probes; endedCalls).
        var end = After(expression);
        if (expression.LastToken() is { IsMissing: false } && EndsNoStatementAt(end)) endedCalls.Add((end.Source, end.Position));
        CheckStatementExpression(expression, info, end, scope);
    }

    /// <summary>
    /// Whether the token at a reading position, skipped or not, is one after a statement that ends none, where the parser
    /// reports "'END' expected": a closing parenthesis or bracket, a comma, '..', then, do, of or to (Parser's
    /// EndsCompoundAfterStatement).
    /// </summary>
    static bool EndsNoStatementAt(ReadingPosition at)
    {
        var text = at.Source.Text;
        int start = at.Position, end = start;
        if (start >= text.Length) return false;
        if (text[start] is ')' or ']' or ',') return true;
        if (text[start] == '.') return start + 1 < text.Length && text[start + 1] == '.';
        while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_')) end++;
        var word = text.Substring(start, end - start);
        return word.Equals("then", StringComparison.OrdinalIgnoreCase) || word.Equals("do", StringComparison.OrdinalIgnoreCase)
            || word.Equals("of", StringComparison.OrdinalIgnoreCase) || word.Equals("to", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Whether a statement's expression is a comparison by = where the parser reported dcc64 37.0's "':=' expected but '='
    /// found" (Parser.ParseStatementItself: B = B;), on an empty skipped trivia before the =, after which dcc64 reports no
    /// E2014 (CheckStatementExpression).
    /// </summary>
    static bool EqualsForAssign(ExpressionSyntax expression)
    {
        if (expression is not BinaryExpressionSyntax { OperatorToken: { Kind: SyntaxKind.EqualsToken } equals }) return false;
        foreach (var trivia in equals.LeadingTrivia)
            if (trivia.Kind == SyntaxKind.SkippedTokensTrivia && trivia.Text.Length == 0 && trivia.Diagnostics.Any(d => d.Id == "E2029"))
                return true;
        return false;
    }

    /// <summary>
    /// A comparison by = where the parser reported "':=' expected" (EqualsForAssign), read as dcc64 37.0 reads it, an
    /// assignment of its right operand to its left (TO-DO-PAS "Native Pascal: Errors Counted Toward the Limit Where a System
    /// Routine Checks a Name or a Statement Word Follows a Bracket, as dcc64", its probes): a left operand that may not be
    /// written one error more at the =, left out there and counted (I + 1 = 2;, (B) = B;, 1 = 2;, Abs(I) = 2; in each of
    /// many routines, E2226 in the 51st; I = 2;, A[1] = 2; and S[1] = C; none), the right operand given to the left's type
    /// where dcc64's reading is after it (I = S; E2010 'Integer' and 'string', 'a' = S; 'Char' and 'string'). Not where the
    /// left operand is a procedure's call (WriteLn(1) = 2;: Binder.Operators.cs' ProcedureOperand), whose binding is
    /// dropped for BindExpressionStatement's own; false then.
    /// </summary>
    bool AssignedAfterEquals(BinaryExpressionSyntax comparison, Scope scope)
    {
        ExpressionInfo left = default;
        var leftBinding = Holding(() => left = BindExpression(comparison.Left, scope));
        if (ProcedureValueOf(comparison.Left, left) != ProcedureValue.None) return false;
        foreach (var held in leftBinding) Pass(held, null);
        var right = BindExpression(comparison.Right, scope);
        if (comparison.Source is { } source && !left.IsError && !left.IsType && !IsWritable(comparison.Left, left))
            foreach (var trivia in comparison.OperatorToken.LeadingTrivia)
                if (trivia.Kind == SyntaxKind.SkippedTokensTrivia && trivia.Diagnostics.FirstOrDefault(d => d.Id == "E2029") is { } wanted)
                {
                    moreAtSyntaxError[(source, wanted.Span.Start)] = moreAtSyntaxError.GetValueOrDefault((source, wanted.Span.Start)) + 1;
                    break;
                }
        if (!left.IsError && !left.IsType && !right.IsType && left.Type is { } target)
            Reading(After(comparison), () => CheckValueFor(target, right, comparison.Right, assigned: true));
        return true;
    }

    /// <summary>An expression statement's expression as bound, checked (CheckExpressionStatement) where it is no error, its errors where dcc64's reading has got to (end).</summary>
    void CheckStatementExpression(ExpressionSyntax expression, ExpressionInfo info, ReadingPosition end, Scope scope)
    {
        // Length's call of an argument it refuses as a statement, in parentheses too: E2014 naming 'Length' (Binder.Intrinsics.cs'
        // LengthRefused).
        if (info.Type == lengthRefusedType && !afterBareNew.Contains(expression))
            Reading(end, () => Report(expression, (s, t) => BindingErrors.StatementExpected(s, t, lengthRefusedType.Name)));
        // An is that the left operand refuses (B is TObject;: E2015) is still a Boolean to dcc64 37.0, its E2014 left out and
        // counted (TO-DO-PAS "Native Pascal: Errors Counted Toward the Limit Where a System Routine Checks a Name or a
        // Statement Word Follows a Bracket, as dcc64", its probes: B is TObject; in each of many routines, E2226 in the 51st).
        if (info.IsError && expression is BinaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.IsKeyword } refusedIs
            && compilation.GetType(refusedIs.Left) is { TypeKind: not TypeKind.Error } && compilation.GetSymbol(refusedIs.Right) is TypeSymbol
            && end.Position < end.Source.Length)
            CountAt(BindingErrors.StatementExpected(end.Source, new TextSpan(end.Position, 1), "Boolean"), 1);
        if (info.IsError || afterBareNew.Contains(expression) || EqualsForAssign(expression)) return;
        Reading(end, () => CheckExpressionStatement(expression, info, scope));
    }

    /// <summary>An expression statement's expression as bound (BindExpressionStatement): a call, a typecast's, or E2076 or E2014.</summary>
    void CheckExpressionStatement(ExpressionSyntax expression, ExpressionInfo info, Scope scope)
    {
        // T.Create; and T.Create(); of a type parameter: E2014 naming T, as dcc64 37.0 reports it, where a class's constructor
        // called on its type is a statement (TO-DO-PAS "Native Pascal: T.Create of a Type Parameter With the constructor
        // Constraint Given Integer", its probes).
        if ((expression is InvocationExpressionSyntax { Expression: var constructing } ? constructing : expression) is MemberAccessExpressionSyntax { Expression: var created } constructor
            && !info.IsType && compilation.GetSymbol(created) is TypeSymbol { TypeKind: TypeKind.TypeParameter } parameter
            && compilation.GetSymbol(constructor.Name) is RoutineSymbol { RoutineKind: RoutineKind.Constructor })
        {
            Report(expression, (s, t) => BindingErrors.StatementExpected(s, t, TypeRelations.StatementName(parameter)));
            return;
        }
        // TProc0(Code); a typecast to a procedural type as a statement: its call without arguments, as dcc64 37.0 calls it
        // (Lowerer.Places.cs' LowerCallStatement): E2035 for a signature of parameters without defaults, E2014 for a
        // reference to type's.
        if (expression is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } cast && compilation.GetSymbol(cast.Expression) is TypeSymbol
            && !info.IsType && info.Type is { } castType && TypeRelations.Root(castType) is { TypeKind: TypeKind.Procedural, Signature: { } castSignature } procedural)
        {
            if (procedural.IsReference) Report(expression, (s, t) => BindingErrors.StatementExpected(s, t, TypeRelations.StatementName(castType)));
            else ResolveCall([castSignature], [], expression.LastToken()!, null);
            return;
        }
        // TObject(O);, Integer(I);, TRec(Rec);, Pointer(O); a typecast to a type that is no procedural type as a statement,
        // parenthesized too: E2014, as dcc64 37.0 reports it, but where it is a call (TypecastCalls; TO-DO-PAS "Native
        // Pascal: E2014 for a Typecast as a Statement").
        if (WithoutParentheses(expression) is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } typecast && IsTypecastCallee(typecast.Expression)
            && !info.IsType && info.Type is { } typecastType && TypeRelations.Root(typecastType).TypeKind != TypeKind.Procedural)
        {
            if (!TypecastCalls(typecast)) Report(expression, (s, t) => BindingErrors.StatementExpected(s, t, TypeRelations.StatementName(typecastType)));
            return;
        }
        if (expression is InvocationExpressionSyntax invocation)
        {
            // Abs(I);, Ord(C);, Length(SS);: a System function's call that dcc64 37.0 makes inline, a value as any other's; not
            // where its arguments end at a token that is no closing parenthesis (Abs(1; Abs(1 then), whose "')' expected" dcc64
            // gives alone (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 List After an Error, Further, as dcc64").
            if (NamedSymbol(invocation.Expression) is RoutineSymbol { Intrinsic: not Intrinsic.None and var called } && info.Type is not null
                && InlineIntrinsic(called, invocation) && !invocation.Arguments.CloseParen.IsMissing)
                Report(expression, (s, t) => BindingErrors.StatementExpected(s, t, ValueTypeName(expression, info, statement: true)));
            return;
        }
        if (expression is InheritedExpressionSyntax)
        {
            // inherited M0; of an instance method in a class method: E2076 (InstanceMethodCalledThroughType).
            if (NamedCall(info) is { } inherited && InstanceMethodCalledThroughType(expression, inherited)) Report(expression, BindingErrors.InstanceMethodThroughType);
            return;
        }
        if (info.Symbol is RoutineSymbol { Intrinsic: not Intrinsic.None and var intrinsic })
        {
            // Pi; a System function named alone that dcc64 37.0 makes inline: E2014 as for its call (InlineIntrinsic).
            var result = BindIntrinsicCall(intrinsic, expression, expression, [], scope);
            if (result.Type is not null && InlineIntrinsic(intrinsic, null))
                Report(expression, (s, t) => BindingErrors.StatementExpected(s, t, ValueTypeName(expression, result, statement: true)));
            return;
        }
        if (info.Candidates is { } candidates && CalleeName(expression) is { } name)
        {
            ResolveCall(candidates, [], name.Token, name.Node);
            if (NamedCall(info) is { } called && InstanceMethodCalledThroughType(expression, called)) Report(expression, BindingErrors.InstanceMethodThroughType);
            // An object type's method through its type outside its methods and its descendants' (E2075), its constructor on Self in a
            // method (E2382), as dcc64 37.0 reports them (Binder.Objects.cs).
            else if (NamedCall(info) is { } objectCalled && ObjectCallError(expression, objectCalled, scope) is { } objectError) Report(expression, objectError);
            return;
        }
        // (TFoo.M0) of a routine's name in parentheses: its call.
        if (NamedCall(info) is { } named && InstanceMethodCalledThroughType(expression, named))
        {
            Report(expression, BindingErrors.InstanceMethodThroughType);
            return;
        }
        // A procedural value: its call, a reference to a routine's only where a name reads it (CalledReference; P^;, Rec.R;
        // of a reference to type E2014, as dcc64 37.0 reports it), none named through its type (TFoo.CP;, TRec.CP; of a class
        // var, TFoo.CPP; of a class property, E2014 as dcc64 37.0 reports it; ProceduralValueSignature).
        if (!info.IsType && info.Type is { TypeKind: TypeKind.Procedural, Signature: { } signature }
            && !(TypeRelations.Root(info.Type).IsReference && !CalledReference(expression)) && !(expression is MemberAccessExpressionSyntax && NamedThroughType(expression)))
        {
            ResolveCall([signature], [], expression.LastToken()!, null);
            return;
        }
        // O.Prop;, O.Items[I]; of a property its reader method reads: the reader's call, as dcc64 37.0 calls it.
        if (ReadByMethod(expression)) return;
        // Cu * Cu;, Cu / Cv;, Co / 2; a product or a quotient that dcc64 37.0 computes by a call: a statement, its value
        // computed and dropped (ComputedByCall; Lowerer.LowerCallStatement).
        if (ComputedByCall(expression, info)) return;
        // X; and (X); of an untyped parameter's value: E2014 naming it as dcc64 37.0 does (TO-DO-PAS "Native Pascal: An Untyped
        // Parameter's Other Uses Refused by the Binder, as dcc64", its probes).
        if (IsUntypedValue(info))
        {
            Report(expression, (s, t) => BindingErrors.StatementExpected(s, t, ProcedureValueName));
            return;
        }
        if (info.Type is null || IsOpenType(info.Type) && !info.IsConstant) return;
        Report(expression, (s, t) => BindingErrors.StatementExpected(s, t, ValueTypeName(expression, info, statement: true)));
    }

    /// <summary>
    /// Whether an expression statement's expression is a real product or quotient that dcc64 37.0 computes by a call, and so
    /// takes as a statement (its probes; TO-DO-PAS "Native Pascal: A Currency Product as a Statement"), by its operands'
    /// classes (RealClass), where it is no constant: a product of Currency and Scaled values, currency literals and Comp
    /// constants (Cu * Cu, Cu * 2.5, 2.5 * Cu, (Cu + Cv) * KR), not one with a Comp, an integer or another real (Cu * Co,
    /// Cu * 2, Cu * D: E2014); a quotient without a Double's, a Single's or an Extended's value: of a Currency, a Scaled
    /// value, a currency literal or a Comp constant by anything but an integer (Cu / Cv, Cu / Co, 2.5 / Cu; Cu / 2 E2014),
    /// of a Comp value by anything (Co / 2), of an integer by a Currency, a Scaled value or a Comp constant (I / Cu, I / KR;
    /// I / Co, I / 2.5 E2014). A constant (Currency(2.5) * Currency(1.5), 2.5 / 1.5) is E2014.
    /// </summary>
    bool ComputedByCall(ExpressionSyntax expression, ExpressionInfo info)
    {
        if (info.IsConstant || info.Type is not { } type || TypeRelations.Root(type).TypeKind != TypeKind.Real
            || WithoutParentheses(expression) is not BinaryExpressionSyntax { SecondOperatorToken: null, OperatorToken.Text: "*" or "/" } binary
            || compilation.GetConstantValue(binary) is not null)
            return false;
        return ScaledCallClass(binary.OperatorToken.Text, RealClass(binary.Left, 0), RealClass(binary.Right, 0))
            is ScaledCall.CurrencyProduct or ScaledCall.Quotient or ScaledCall.IntegerByScaled;
    }

    /// <summary>
    /// How dcc64 37.0 computes a real product or quotient that is no constant, by its operands' classes (RealClass), each
    /// returned, from its probes (TO-DO-PAS "Native Pascal: A Currency Product as a Statement" and "Native Pascal: A
    /// Currency Product and a Comp or Currency Quotient Checked as dcc64's"; Lowerer.Currency.cs' ScaledCallValue): those
    /// it computes by a call of its own and checks under {$Q-} too (ComputedByCall), a Currency product (EIntOverflow beyond
    /// an Int64), a quotient (EZeroDivide by 0) and an integer's quotient by a Currency, a Scaled value or a Comp constant
    /// (a Currency, EDivByZero by 0); and an integer's quotient by a Comp value (I / Co, the Int64 quotient, EDivByZero by
    /// 0); ScaledCall.None for any other (ScaledCallClass).
    /// </summary>
    internal (ScaledCall Kind, RealOperand Left, RealOperand Right) ScaledCallOf(BinaryExpressionSyntax binary)
    {
        if (binary.SecondOperatorToken is not null || binary.OperatorToken.Text is not ("*" or "/") || compilation.GetConstantValue(binary) is not null
            || compilation.GetType(binary) is not { } type || TypeRelations.Root(type).TypeKind != TypeKind.Real)
            return (ScaledCall.None, RealOperand.Double, RealOperand.Double);
        var (left, right) = (RealClass(binary.Left, 0), RealClass(binary.Right, 0));
        return (ScaledCallClass(binary.OperatorToken.Text, left, right), left, right);
    }

    /// <summary>
    /// How dcc64 37.0 computes * or / of operands of two classes (RealClass; ScaledCallOf): a product of Currency and Scaled
    /// values, currency literals and Comp constants a Currency product (Cu * Cu, Cu * 2.5, 2.5 * Cu, (Cu + Cv) * KR); a
    /// quotient without a Double's, a Single's or an Extended's value of a Currency, a Scaled value, a currency literal or a
    /// Comp constant by anything but an integer (Cu / Cv, Cu / Co, 2.5 / Cu), of a Comp value by anything (Co / 2) a
    /// Quotient; of an integer by a Currency, a Scaled value or a Comp constant (I / Cu, I / KR) IntegerByScaled, by a Comp
    /// value (I / Co) IntegerByComp; None for any other (Cu * Co, Cu * 2, Cu / 2, I / 2.5, one with a Double).
    /// </summary>
    static ScaledCall ScaledCallClass(string op, RealOperand left, RealOperand right)
    {
        if (left == RealOperand.Double || right == RealOperand.Double) return ScaledCall.None;
        if (op == "*")
            return left is RealOperand.Currency or RealOperand.Scaled or RealOperand.Literal or RealOperand.Constant
                && right is RealOperand.Currency or RealOperand.Scaled or RealOperand.Literal or RealOperand.Constant
                ? ScaledCall.CurrencyProduct : ScaledCall.None;
        return left switch
        {
            RealOperand.Comp => ScaledCall.Quotient,
            RealOperand.Integer => right is RealOperand.Currency or RealOperand.Scaled or RealOperand.Constant ? ScaledCall.IntegerByScaled
                : right == RealOperand.Comp ? ScaledCall.IntegerByComp : ScaledCall.None,
            _ => right != RealOperand.Integer ? ScaledCall.Quotient : ScaledCall.None,
        };
    }

    /// <summary>
    /// Whether a System function's call is one dcc64 37.0 makes inline, a value and no call, which as a statement is E2014 (its
    /// probes; TO-DO-PAS "Native Pascal: A Parenthesized Call as a Statement"): Abs, Addr, Assigned, Chr, Concat, Default,
    /// GetTypeKind, HasWeakRef, Hi, IsManagedType, Lo, Low, Odd, Ord, Pi, Pred, Ptr, SizeOf, Sqr, Succ, Swap, Trunc, TypeInfo
    /// and TypeOf (TypeOf(O); of an object E2014 'Pointer'); Round but of a Currency; Length and High but of a long string's or a dynamic array's variable (Length of a
    /// PChar's or a variant's too), which it calls. Copy, Pos, Sqrt and the other routines are calls, and so are Round and
    /// Trunc of a record, its own class operator's (Round(R);, TO-DO-PAS "Native Pascal: Round and Trunc of a Record's Own
    /// Operator, and of a Variant").
    /// </summary>
    bool InlineIntrinsic(Intrinsic intrinsic, InvocationExpressionSyntax? call)
    {
        var argument = call is { Arguments.Arguments.Count: > 0 } ? call.Arguments.Arguments[0].Expression : null;
        var root = argument is not null && compilation.GetType(argument) is { } given ? TypeRelations.Root(given) : null;
        switch (intrinsic)
        {
            case Intrinsic.Round or Intrinsic.Trunc when root is { TypeKind: TypeKind.Record }:
                return false;
            case Intrinsic.Abs or Intrinsic.Addr or Intrinsic.Assigned or Intrinsic.Chr or Intrinsic.Concat or Intrinsic.Default
                or Intrinsic.GetTypeKind or Intrinsic.HasWeakRef or Intrinsic.Hi or Intrinsic.IsManagedType or Intrinsic.Lo
                or Intrinsic.Low or Intrinsic.Odd or Intrinsic.Ord or Intrinsic.Pi or Intrinsic.Pred or Intrinsic.Ptr
                or Intrinsic.SizeOf or Intrinsic.Sqr or Intrinsic.Succ or Intrinsic.Swap or Intrinsic.Trunc or Intrinsic.TypeInfo
                or Intrinsic.TypeOf:
                return true;
            case Intrinsic.Round:
                return root is not { TypeKind: TypeKind.Real, Name: "Currency" };
            case Intrinsic.Length or Intrinsic.High:
                if (argument is null || root is null || compilation.GetConstantValue(argument) is not null || compilation.GetSymbol(argument) is TypeSymbol) return true;
                if (root.TypeKind == TypeKind.DynamicArray || root.TypeKind == TypeKind.String && !TypeRelations.IsShortString(root)) return false;
                return !(intrinsic == Intrinsic.Length && root.TypeKind is TypeKind.Pointer or TypeKind.Variant);
            default:
                return false;
        }
    }

    /// <summary>
    /// Whether a typecast as a statement is a call, as dcc64 37.0 takes it (its probes; TO-DO-PAS "Native Pascal: E2014 for
    /// a Typecast as a Statement"): one a record's class operator converts (TOpRec(I);, Integer(Op);), or one to its
    /// operand's own type (an alias's too, NativeInt Int64's and NativeUInt UInt64's, Win64Identity) of a call, a routine's
    /// (by its name too), a procedural value's (a function's without parentheses too), a property's reader's, an inherited
    /// method's or a System routine's that dcc64 calls (IsCallResult: Integer(GetValue);, TObject(GetObj);, Integer(F0);,
    /// Integer(O.Prop);, Integer(Pos('a', S));), or of such a typecast (Integer(Integer(GetValue));). Not one that converts
    /// or reads the value as another type (Byte(GetValue);, Pointer(GetObj);, TObject(TFoo.Create);, TDist(GetValue); of a
    /// distinct type, Integer(V); of a variant), nor one of a value that is no call: an operator's, an intrinsic's that dcc64
    /// makes inline (Abs, Length, Trunc), a field's, an element's, a pointer's target (Integer(Ptr^);).
    /// </summary>
    bool TypecastCalls(InvocationExpressionSyntax typecast)
    {
        var argument = typecast.Arguments.Arguments[0].Expression;
        var inner = WithoutParentheses(argument);
        if (compilation.GetType(typecast) is not { } type || IsOpenType(type)) return true;
        bool called = IsCallResult(inner) || inner is InheritedExpressionSyntax || ReadByMethod(inner);
        if ((compilation.GetType(argument) ?? compilation.GetType(inner)) is not { } from) return called;
        if (IsOpenType(from)) return true;
        decimal? untyped = compilation.GetConstantValue(argument) is null ? null : compilation.UntypedIntegerValue(argument, from, compilation.GetSymbol(argument));
        if ((TypeRelations.Root(from).TypeKind == TypeKind.Record || TypeRelations.Root(type).TypeKind == TypeKind.Record)
            && Conversions.Operator(from, type, typecast: true, untyped) is not null)
            return true;
        if (Win64Identity(type) != Win64Identity(from)) return false;
        if (inner is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } cast && IsTypecastCallee(cast.Expression)) return TypecastCalls(cast);
        return called;
    }

    /// <summary>A type as Delphi identifies it on the target, where NativeInt is Int64/Integer and NativeUInt is UInt64/Cardinal.</summary>
    TypeSymbol Win64Identity(TypeSymbol type) => compilation.PointerSize == 4
        ? (type == SystemType("NativeInt") ? Types.Integer : type == SystemType("NativeUInt") ? Types.Cardinal : type)
        : (type == SystemType("NativeInt") ? Types.Int64 : type == SystemType("NativeUInt") ? Types.UInt64 : type);

    /// <summary>Whether an expression reads a property through its reader method (O.Prop, O.Items[I], O[I] of a default one, an interface's).</summary>
    bool ReadByMethod(ExpressionSyntax expression) => expression switch
    {
        IndexExpressionSyntax index => NamedSymbol(index.Expression) is PropertySymbol named ? named.Reader is RoutineSymbol
            : compilation.GetType(index.Expression) is { } indexed && DefaultProperty(TypeRelations.Root(indexed)) is { Reader: RoutineSymbol },
        _ => NamedSymbol(expression) is PropertySymbol { Reader: RoutineSymbol },
    };

    /// <summary>
    /// An assignment: its target a variable that may be written (E2064; IsWritable) or a property with a writer (E2129;
    /// a record's property that a field writes, written where the record may be, E2064), its value one the target's type
    /// takes (E2010, E1012). A function's name as the target in its own body is its Result.
    /// </summary>
    void BindAssignment(AssignmentStatementSyntax assignment, Scope scope)
    {
        // One that dcc64 37.0 ends at a dot after a name no scope declares, read on as statements after it (Binder.Cuts.cs).
        if (Cuts(assignment.Target, assignment.Value, scope) is { Count: > 0 } cuts)
        {
            BindCutStatement(assignment.Target, assignment.Value, cuts, scope);
            return;
        }
        // Its errors at a token after the value that ends no statement come before the parser's "'END' expected" there, which
        // the flood control then leaves out, as an expression statement's do (BindExpressionStatement; TO-DO-PAS "Native Pascal:
        // A Statement After a Call Ended at a Semicolon, and Item 38's Older Cases, as dcc64", its probes: J := 'a' ) and J :=
        // 'a' then J := 2 E2010 alone; endedCalls).
        var valueEnd = After(assignment.Value);
        if (assignment.Value.LastToken() is { IsMissing: false } && EndsNoStatementAt(valueEnd))
            endedCalls.Add((valueEnd.Source, valueEnd.Position));
        assignmentTarget = assignment.Target;
        var target = BindExpression(assignment.Target, scope);
        assignmentTarget = null;
        // [A, B] given to a dynamic array is its elements (Delphi XE7's), bound one by one, not a set (E2001 for strings); a
        // join of such lists too ([1, 2] + [3]; BindJoinedElements), and Concat of lists alone is of its type (BindGiven).
        var value = IsListJoin(assignment.Value) && target.Type is { } arrayType && TypeRelations.Root(arrayType).TypeKind == TypeKind.DynamicArray
            ? BindJoinedElements(assignment.Value, arrayType, scope) : BindGiven(assignment.Value, target.Type, scope);
        // A type's name that is no class's as the value is a value of the type, checked where dcc64 37.0's reading is
        // (Binder.Cuts.cs' TypecastWithoutParenthesis).
        if (TypecastWithoutParenthesis(assignment.Value, value) is { } read) (value, valueEnd) = (ExpressionInfo.OfValue(value.Type!), read);
        // A target a cut ended is not assigned to (Binder.Cuts.cs' CutTarget).
        if (!CutTarget(assignment.Target)) AssignTo(assignment.Target, target, assignment.Value, value, valueEnd, scope);
    }

    /// <summary>
    /// The value or the target of the statement right after a bare New that starts with a parenthesis (ReadAsArguments), as
    /// dcc64 37.0 reads it: no E2014 for a value ((I);), no E2064 for a member of the parenthesized value assigned ((R).X := 1),
    /// E2064 counting four errors toward its limit for the parenthesized value itself ((I) := 1, (Lost) := 1; LeftSideError).
    /// </summary>
    readonly HashSet<ExpressionSyntax> afterBareNew = [];

    /// <summary>E2064 at an assignment's target, counting four errors toward dcc64 37.0's limit right after a bare New (afterBareNew).</summary>
    Func<SourceText, TextSpan, AsterDiagnostic> LeftSideError(ExpressionSyntax target) => (s, t) =>
    {
        if (afterBareNew.Contains(target)) moreErrors[(s, t.Start, "E2064")] = 3;
        return BindingErrors.LeftSideCannotBeAssigned(s, t);
    };

    /// <summary>
    /// An assignment's target and value as bound, checked (BindAssignment): the target's errors (E2129, E2064) where dcc64
    /// 37.0's reading has got to, its :=, the value's (CheckValueFor, or a file's E2015) where it has got to after the value
    /// (valueEnd; Binder.cs, Flood).
    /// </summary>
    void AssignTo(ExpressionSyntax targetSyntax, ExpressionInfo target, ExpressionSyntax valueSyntax, ExpressionInfo value, ReadingPosition valueEnd, Scope scope)
    {
        if (target.IsError)
        {
            // A name no scope declares in parentheses ((Lost) := 1): E2064 after its E2003, as for a variable's, as dcc64 37.0
            // reports it (TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing = and a Bare New, as dcc64", its probes).
            if (targetSyntax is ParenthesizedExpressionSyntax && WithoutParentheses(targetSyntax) is IdentifierNameSyntax name && IsUndeclaredName(name, scope))
                Reading(targetSyntax, () => Report(targetSyntax, LeftSideError(targetSyntax)));
            return;
        }
        if (target.Symbol is PropertySymbol property)
        {
            // E2129 for one without a writer, one whose accessors were both refused (E2168) too (NamesAccessor).
            if (property.Writer is null && (property.Reader is not null || NamesAccessor(property)))
                Reading(targetSyntax, () => Report(targetSyntax, BindingErrors.ReadOnlyProperty));
            else if (property.Writer is FieldSymbol && !PartWritable(targetSyntax, true)) Reading(targetSyntax, () => Report(targetSyntax, BindingErrors.LeftSideCannotBeAssigned));
            else if (property.Type is { } propertyType)
                Reading(valueEnd, () =>
                {
                    int errors = errorsReported;
                    CheckValueFor(propertyType, value, valueSyntax, assigned: true);
                    // A writer that takes its value as a var or out parameter (E2282 at the declaration) given a value it
                    // cannot take, after the value's own errors: E2036, or E2010 for a function's name (VarWriterError).
                    if (errors == errorsReported && property.Writer is RoutineSymbol { Parameters: [.., { Modifier: ParameterModifier.Var or ParameterModifier.Out }] }
                        && VarWriterError(propertyType, valueSyntax, value) is { } refused)
                        Report(valueSyntax, refused);
                });
            return;
        }
        var type = target.Type;
        if (target.Symbol is RoutineSymbol routine && OwnFunction(routine, target.Candidates, scope.Routine) is { } function)
            type = function.ReturnType;
        else if (!IsWritable(targetSyntax, target, true))
        {
            if (!(targetSyntax is MemberAccessExpressionSyntax && afterBareNew.Contains(targetSyntax)))
                Reading(targetSyntax, () => Report(targetSyntax, LeftSideError(targetSyntax)));
            return;
        }
        // A C# readonly field written: NP0007 not yet (the across draft's section 8.9).
        if (ReadOnlyViewField(targetSyntax, target.Symbol) is { } readOnly)
        {
            Reading(targetSyntax, () => ReportNotUsable(targetSyntax, readOnly));
            return;
        }
        // The variable of a for or a for-in loop around it: E2081, E2064 in an anonymous method inside the loop (LoopVariableNamed).
        if (LoopVariableNamed(targetSyntax, out bool captured) is { } loopName)
        {
            if (captured) Reading(targetSyntax, () => Report(targetSyntax, BindingErrors.LeftSideCannotBeAssigned));
            else Reading(targetSyntax, () => Report(targetSyntax, (s, t) => BindingErrors.ForVariableAssigned(s, t, loopName)));
            return;
        }
        // A file is never assigned (T := T2 of Text, F := K of file, of System.file or of file of T, F := 5): E2015 whatever
        // the value, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: System.file as the Untyped File Type", its probes).
        if (type is not null && TypeRelations.Root(type).TypeKind == TypeKind.File)
        {
            if (!value.IsError) Reading(valueEnd, () => Report(valueSyntax, BindingErrors.OperatorNotApplicable));
            return;
        }
        // An untyped var or out parameter (X := 1, X := X): E2015 where dcc64 37.0's reading has got to, the value's end, then
        // E2014 naming the value's type at the token after it, which its flood control leaves out on that line within 10
        // columns (TO-DO-PAS "Native Pascal: An Untyped Parameter's Other Uses Refused by the Binder, as dcc64", its probes: X
        // := 12345678901234 E2015 alone, over three lines both; a const one E2064, above).
        if (IsUntypedValue(target))
        {
            if (value.IsError) return;
            Reading(new ReadingPosition(valueSyntax.Source!, valueSyntax.Span.End), () => Report(valueSyntax, BindingErrors.OperatorNotApplicable));
            string? valueName = IsUntypedValue(value) ? ProcedureValueName : value.Type is null ? null : ValueTypeName(valueSyntax, value, statement: true);
            if (valueName is not null && TokensAfter(valueSyntax, 1) is [var after])
                Reading(At(after), () => Report(after, (s, t) => BindingErrors.StatementExpected(s, t, valueName)));
            return;
        }
        if (type is not null) Reading(valueEnd, () => CheckValueFor(type, value, valueSyntax, assigned: true));
    }

    /// <summary>
    /// Whether a routine's body is <paramref name="body"/>: the routine itself, or the routine a method's implementation
    /// made from its heading, which repeats its parameters or result (TCanvas.GetPixel's GetPixel := … in Vcl.Graphics;
    /// TO-DO-PAS "Native Pascal: A Method's Name Assigned as Its Result").
    /// </summary>
    static bool IsBodyOf(RoutineSymbol routine, RoutineSymbol body) => routine == body || routine.BodyRoutine == body;

    /// <summary>
    /// The function whose Result a name assigned stands for, as Delphi takes it: the routine whose body the assignment is in,
    /// or one it is nested in (a nested procedure's Outer := N), where the name is that function's; null otherwise.
    /// </summary>
    static RoutineSymbol? OwnFunction(RoutineSymbol named, IReadOnlyList<RoutineSymbol>? candidates, RoutineSymbol? body)
    {
        for (var current = body; current is not null; current = current.Container as RoutineSymbol)
            if (current.ReturnType is not null && (IsBodyOf(named, current) || candidates?.Any(candidate => IsBodyOf(candidate, current)) == true))
                return current;
        return null;
    }

    /// <summary>The innermost function from one routine outward that a name assigned names, whose Result it stands for; null for none.</summary>
    static RoutineSymbol? FunctionNamed(IdentifierNameSyntax name, Symbol? from)
    {
        for (var current = from as RoutineSymbol; current is not null; current = current.Container as RoutineSymbol)
            if (current.ReturnType is not null && name.Identifier.ValueText.Equals(current.Name, StringComparison.OrdinalIgnoreCase))
                return current;
        return null;
    }

    /// <summary>
    /// A bracketed list's elements, each bound, a routine's name called (ElementCalled: A := [G] of G and
    /// G(N: Integer = 1) E2251), a function's procedural value too, whatever the element type (CallableResult: AI := [F],
    /// AF := [F] of a TArray&lt;TFunc&gt; E2010 'TFunc' and 'Integer', as dcc64 37.0 calls it), for a dynamic array: nothing
    /// known of the list itself. One with a range is a set (BindRangedList), which no dynamic array takes (CheckValueFor).
    /// Of an array of dynamic arrays, an element that is a list or a join of lists is the element array's own elements,
    /// bound so in turn (BindNestedList: M := [[1], [2, 3]]).
    /// </summary>
    ExpressionInfo BindElements(SetConstructorSyntax brackets, TypeSymbol arrayType, Scope scope)
    {
        if (HasRange(brackets)) return BindRangedList(brackets, scope);
        var elementType = TypeRelations.Root(arrayType).ElementType;
        foreach (var element in brackets.Elements)
        {
            if (element is RangeExpressionSyntax range)
            {
                BindExpression(range.Low, scope);
                BindExpression(range.High, scope);
            }
            else if (BindNestedList(element, elementType, scope) is null)
            {
                var info = BindExpression(element, scope);
                if (CallableResult(element, info) is not null) info = Called(element, info);
                ElementCalled(element, info, elementType, dynamicArray: true);
            }
        }
        return ExpressionInfo.Unknown;
    }

    /// <summary>
    /// An element of a bracketed list given to an array of dynamic arrays that is itself a bracketed list or a join of lists
    /// without parentheses (IsListJoin): the element array's elements, bound as that array's (BindJoinedElements), as dcc64
    /// 37.0 takes M := [[1], [2, 3]] of a TArray&lt;TArray&lt;Integer&gt;&gt; (TO-DO-PAS "Native Pascal: Nested Bracketed Lists Given to
    /// a Dynamic Array of Dynamic Arrays", its probes), each level so in turn, and checked as that array's (nestedLists,
    /// CheckValueFor: [[1], ['a']] E2010 'Integer' and 'Char', [[1..2]] 'TInts' and 'Set'). Null for any other element,
    /// and where the element type is no dynamic array.
    /// </summary>
    ExpressionInfo? BindNestedList(ExpressionSyntax element, TypeSymbol? elementType, Scope scope)
    {
        if (elementType is null || TypeRelations.Root(elementType).TypeKind != TypeKind.DynamicArray || !IsListJoin(element)) return null;
        var nested = BindJoinedElements(element, elementType, scope);
        nestedLists[element] = (elementType, nested);
        return nested;
    }

    /// <summary>
    /// An element of a call's bracketed list given to an array of dynamic arrays that is itself a list (BindNestedList),
    /// checked as given to the element array (CheckValueFor) where it is bound, its diagnostics among the argument's: a value
    /// of the element array's type where it takes it, failed where it does not; null for any other element.
    /// </summary>
    ExpressionInfo? NestedArgument(ExpressionSyntax element, TypeSymbol? elementType, Scope scope)
    {
        if (BindNestedList(element, elementType, scope) is not { } nested) return null;
        if (nested.IsError) return Failed;
        int before = reportedCount;
        CheckValueFor(elementType!, nested, element);
        return reportedCount == before ? ExpressionInfo.OfValue(elementType) : Failed;
    }

    /// <summary>The bracketed lists and joins of lists bound as an element array's elements (BindNestedList), with that array's type and their binding.</summary>
    readonly Dictionary<ExpressionSyntax, (TypeSymbol Array, ExpressionInfo Info)> nestedLists = [];

    /// <summary>
    /// A bracketed list or a join of lists without parentheses (IsListJoin: [1, 2] + [2, 3], [1] + [2] + [3]) given to a
    /// dynamic array: the array's elements, each list's bound one by one (BindElements), as dcc64 37.0 joins them (TO-DO-PAS
    /// "Native Pascal: Two Bracketed Lists Joined Into a Dynamic Array", its probes), an array of all their elements, each
    /// checked as the array's (CheckValueFor: [1] + ['a'] 'Integer' and 'Char'). One with a range anywhere is a set ([1..2] +
    /// [3], [1] - [2..3]: E2010 'TInts' and 'Set'); one of - or * E2015 at the first, after its elements' own errors, which
    /// are then not checked (ListSetOperationRefused: ['a'] - [1] E2015 alone).
    /// </summary>
    ExpressionInfo BindJoinedElements(ExpressionSyntax join, TypeSymbol arrayType, Scope scope)
    {
        if (join is SetConstructorSyntax brackets) return BindElements(brackets, arrayType, scope);
        var lists = JoinedLists(join);
        if (lists.Exists(HasRange)) return BindExpression(join, scope);
        foreach (var list in lists) BindElements(list, arrayType, scope);
        if (ListSetOperationRefused(join)) return Failed;
        elementJoins.Add(join);
        return ExpressionInfo.Unknown;
    }

    /// <summary>The joins of bracketed lists bound as a dynamic array's elements (BindJoinedElements, BindListJoin), which CheckValueFor checks element by element.</summary>
    readonly HashSet<ExpressionSyntax> elementJoins = [];

    /// <summary>Whether a bracketed list has a range among its elements ([1..3, 7]).</summary>
    static bool HasRange(SetConstructorSyntax list) => list.Elements.Any(element => element is RangeExpressionSyntax);

    /// <summary>
    /// A bracketed list with a range where a dynamic array is expected: a set, as dcc64 37.0 takes it (TO-DO-PAS "Native
    /// Pascal: Ranges in a Dynamic Array's Bracketed List"), whose E2010 names the array's type and 'Set' (CheckValueFor),
    /// after an element's own error (an undeclared name: D := [Missing..2]); failed where the set's are in error ('AnsiChar'
    /// and 'Integer' of ['x', 1..2], E2001 of [1.5, 1..2]), which dcc64 reports alone, its later elements not checked (['x',
    /// 1..2, 3, 4, 5, 6, 7] one E2010).
    /// </summary>
    ExpressionInfo BindRangedList(SetConstructorSyntax list, Scope scope)
    {
        var elements = BindSetElements(list, scope);
        return SetOf(elements.FindAll(element => !element.Low.IsError && !element.High.IsError), stopAtMisfit: true).IsError ? Failed : ExpressionInfo.Unknown;
    }

    /// <summary>The target of the assignment being bound, whose property is written, not read (E2130 is for reads).</summary>
    ExpressionSyntax? assignmentTarget;

    /// <summary>
    /// The result of a function's procedural value that Delphi calls where its context takes a value of another type (TO-DO-PAS "Native Pascal: Parameterless Procedural Variables in Expressions"): a variable, a field, a parameter or a property (not a routine named, not after @, not a call already) of a
    /// procedural type of a function without parameters, or of default ones only (W := F, F + 1, if B of a function(X:
    /// Integer = 5): Word, as dcc64 37.0 calls it; TO-DO-PAS "Native Pascal: SizeOf of a Procedural Variable Read as a Call,
    /// as dcc64", its probes); null for any other expression.
    /// </summary>
    TypeSymbol? CallableResult(ExpressionSyntax syntax, ExpressionInfo info) =>
        ProceduralValueSignature(syntax, info) is { ReturnType: { } result } signature && RequiredParameters(signature) == 0 ? result : null;

    /// <summary>
    /// The signature of a procedural value an expression reads, which dcc64 37.0 calls where its context takes a value of
    /// another type (TO-DO-PAS "Native Pascal: A Procedural Variable Beside an Operator as dcc64"): a variable, a parameter,
    /// a field, a property or an element of a procedural type, one cast to it (TFunc0(P)), and a method's result of a
    /// procedural type that is no reference to a routine, named through a value (O.GetF, O.GetF(), Self.GetF, R.GetF; not
    /// its bare name, nor through its type). A reference to a routine only where a name reads it (CalledReference). Null for
    /// any other expression: after @, a routine's name, a function's call (GetP, GetP(), whose result dcc64 does not call;
    /// Binder.Operators.cs, ProceduralResult), a call's result (IsCallResult), a class var's or a class property's named
    /// through its type (TFoo.CF, TRec.CF, TOuter.TInner.CF; not O.CF, C.CF of a class reference, nor CF in a method) and a
    /// default array property's value (O[0], Self[0], A[0][0]; not O.Items[0], DefaultPropertyValue), which dcc64 37.0 does
    /// not call (SizeOf(TFoo.CF) 8 and SizeOf(O[0]) 8 of a function: Word's, W := TFoo.CF and W := O[0] E2010, TFoo.CF + 1
    /// E2008, TFoo.CF; E2014; TO-DO-PAS "Native Pascal: SizeOf of a Procedural Variable Read as a Call, as dcc64", its probes).
    /// </summary>
    RoutineSymbol? ProceduralValueSignature(ExpressionSyntax syntax, ExpressionInfo info)
    {
        if (info.IsError || info.IsType || info.IsCallResult || info.Unit is not null || info.Type is not { } type
            || TypeRelations.Root(type) is not { TypeKind: TypeKind.Procedural, Signature: { } signature } procedural)
            return null;
        var inner = WithoutParentheses(syntax);
        if (inner is AddressOfExpressionSyntax) return null;
        if (MethodResultThroughValue(inner, info)) return procedural.IsReference ? null : signature;
        if (info.Candidates is not null || info.Symbol is RoutineSymbol or TypeSymbol) return null;
        if (inner is MemberAccessExpressionSyntax && NamedThroughType(inner) || DefaultPropertyValue(inner)) return null;
        if (procedural.IsReference && !CalledReference(inner)) return null;
        return inner is not InvocationExpressionSyntax invocation || compilation.GetSymbol(invocation.Expression) is TypeSymbol ? signature : null;
    }

    /// <summary>Whether an expression is a default array property's value, its object indexed (O[0], Self[0], A[0][0] of an array of objects; not O.Items[0]).</summary>
    bool DefaultPropertyValue(ExpressionSyntax inner) =>
        inner is IndexExpressionSyntax index && compilation.GetType(index.Expression) is { } indexed
        && TypeRelations.Root(indexed).TypeKind is TypeKind.Class or TypeKind.Interface or TypeKind.Record;

    /// <summary>
    /// Whether an expression reads a reference to a routine that dcc64 37.0 calls where its context takes a value of another
    /// type or a statement (its probes; TO-DO-PAS "Native Pascal: A Pointer's Target of a Reference-to Type Not Called"): a
    /// name alone, a variable's, a parameter's, a field's or a property's of Self or of a with statement's value, a class
    /// var's, a global variable's qualified by its unit's name (R, (R), FR, U.R). Not its pointer's target (PR^), an element
    /// (A[0]), a member named through a value or a type (Rec.R, O.R, Self.FR, TC.CR) nor a typecast to it (TRef(P^)), which
    /// it takes as the reference itself, as a function's result (E2008, E2010, E2014).
    /// </summary>
    bool CalledReference(ExpressionSyntax inner) =>
        inner is IdentifierNameSyntax or GenericNameSyntax || inner is MemberAccessExpressionSyntax member && NamedSymbol(member) is VariableSymbol;

    /// <summary>The overload a routine's name calls without arguments, of a name in parentheses too ((TFoo.F0)); null for any other expression.</summary>
    static RoutineSymbol? NamedCall(ExpressionInfo info) =>
        (info.Candidates is not null && info.Symbol is RoutineSymbol { Intrinsic: Intrinsic.None } ? info.Candidates : info.ParenthesizedRoutines)
            ?.FirstOrDefault(routine => RequiredParameters(routine) == 0);

    /// <summary>
    /// Whether a routine's call calls an instance method named through its type, which dcc64 37.0 refuses wherever it is
    /// called (E2076, TO-DO-PAS "Native Pascal: E2076 for an Instance Method Called Through Its Type"): a method that is
    /// neither a class method, a constructor nor static (a virtual one, a destructor, a class helper's), named through a class
    /// or record type (TFoo.M0, TRec.RM, TFoo.HM) or a class reference's value (C.M0, Self.M0 in a class method), in the
    /// type's own methods and its descendants' too; or named bare, or after inherited, in a class method, where Self is a
    /// class (InstanceMethodOfClassMethod). An old-style object type's (TObj.OM), dcc64's E2075 outside the type's and its
    /// descendants' methods and a call on Self in them, is not one.
    /// </summary>
    bool InstanceMethodCalledThroughType(ExpressionSyntax callee, RoutineSymbol chosen)
    {
        if (!IsMethodValue(chosen) || chosen.IsClassMethod || chosen.RoutineKind == RoutineKind.Constructor) return false;
        var inner = WithoutParentheses(callee);
        if (inner is IdentifierNameSyntax or GenericNameSyntax or InheritedExpressionSyntax) return InstanceMethodOfClassMethod(inner, chosen);
        if (inner is not MemberAccessExpressionSyntax member) return false;
        if (compilation.GetSymbol(member.Expression is MemberAccessExpressionSyntax qualified ? qualified.Name : member.Expression) is TypeSymbol type)
            return TypeRelations.Root(type) is { TypeKind: TypeKind.Class or TypeKind.Record } root
                && (root.Definition ?? root.Declaration) is not TypeDeclarationSyntax { Type: ClassTypeSyntax { Keyword.Kind: SyntaxKind.ObjectKeyword } };
        return compilation.GetType(member.Expression) is { } value && TypeRelations.Root(value).TypeKind == TypeKind.ClassReference;
    }

    /// <summary>
    /// Whether an instance method named bare (M0, M0(), I := F0, (M0)) or after inherited (inherited M0) is one of the class
    /// whose class method the name is in, or of its ancestors, where Self is the class and no object, which dcc64 37.0
    /// refuses (E2076; TO-DO-PAS "Native Pascal: E2076 for an Instance Method Named Bare in a Class Method", its probes): in
    /// a class method, a static one, a class constructor, a routine or an anonymous method nested in one, of a class, a
    /// record, a generic type or a helper (the helper's own instance methods and its extended type's). Not a with
    /// statement's object's method, nor one of an enclosing type of the class method's (TOuter.M0 in TOuter.TInner's,
    /// dcc64's E2124, which BindIdentifier reports, BareInstanceMember).
    /// </summary>
    bool InstanceMethodOfClassMethod(ExpressionSyntax name, RoutineSymbol chosen)
    {
        if (name is not InheritedExpressionSyntax && compilation.GetWith(name) is not null || chosen.Container is not TypeSymbol declaring) return false;
        for (var current = routineBeingBound; current is not null; current = current.Container as RoutineSymbol)
        {
            if (current.Container is not TypeSymbol owner) continue;
            if (!current.IsClassMethod) return false;
            var self = TypeRelations.Root(owner is { TypeKind: TypeKind.Helper, ElementType: { } extended } ? extended : owner);
            if (declaring == owner) return true;
            var declared = TypeRelations.Root(declaring is { TypeKind: TypeKind.Helper, ElementType: { } helped } ? helped : declaring);
            return TypeRelations.DescendsFrom(self, declared);
        }
        return false;
    }

    /// <summary>Where an instance member is named without an object (BareInstanceMember).</summary>
    enum NoObject { None, ClassMethod, Enclosing }

    /// <summary>
    /// Where an instance member (IsInstanceMember) named bare (X, P, M0) has no object, as dcc64 37.0 refuses it (TO-DO-PAS
    /// "Native Pascal: E2124 and E2233 for Instance Members Where No Object Is", its probes): ClassMethod in a class method
    /// of its type or a descendant's (a static one, a class constructor, a routine or an anonymous method nested in one, of
    /// a class, a record, a generic type or a helper, whose extended type's members it names); Enclosing in any method of a
    /// type nested in the member's (TOuter.X in TOuter.TInner's methods); None in an instance method, outside methods, and
    /// for a with statement's object's member.
    /// </summary>
    NoObject BareInstanceMember(SyntaxNode name, Symbol member)
    {
        if (!IsInstanceMember(member) || member.Container is not TypeSymbol declaring || compilation.GetWith(name) is not null) return NoObject.None;
        var declared = TypeRelations.Root(declaring is { TypeKind: TypeKind.Helper, ElementType: { } helped } ? helped : declaring);
        for (var current = routineBeingBound; current is not null; current = current.Container as RoutineSymbol)
        {
            if (current.Container is not TypeSymbol owner) continue;
            var self = TypeRelations.Root(owner is { TypeKind: TypeKind.Helper, ElementType: { } extended } ? extended : owner);
            if (declaring != owner && !TypeRelations.DescendsFrom(self, declared)) return NoObject.Enclosing;
            return current.IsClassMethod ? NoObject.ClassMethod : NoObject.None;
        }
        return NoObject.None;
    }

    /// <summary>
    /// The instance field that a class property reads, or writes where it is the assignment's target, named where no object
    /// is, which dcc64 37.0 refuses with E2124 naming the field (TO-DO-PAS "Native Pascal: E2124 for a Class Property Whose
    /// Reader Is an Instance Field", its probes): bare in a class method of its type or a descendant's (a static one, a
    /// routine nested in one, a record's, a helper's), in any method of a type nested in its own, in a with statement over a
    /// type or a class reference, or named through a type or a class reference's value (TA.C1, Self.C1 in a class method;
    /// <paramref name="throughObject"/> false); not bare in an instance method, nor through an object or a record's value.
    /// A method's accessor is not checked at a use (dcc64 reports E2355 at the declaration alone). Null where none.
    /// </summary>
    FieldSymbol? ClassPropertyFieldWithoutObject(SyntaxNode node, PropertySymbol property, Scope scope, bool? throughObject)
    {
        if (!property.IsClassProperty || (node == assignmentTarget ? property.Writer : property.Reader) is not FieldSymbol { IsClassVar: false } field)
            return null;
        if (throughObject is { } through) return through ? null : field;
        if (node is IdentifierNameSyntax bare && scope.WithOf(bare.Identifier.ValueText) is { With: not null } withScope) return withScope.WithClass ? field : null;
        if (property.Container is not TypeSymbol declaring) return null;
        var declared = TypeRelations.Root(declaring is { TypeKind: TypeKind.Helper, ElementType: { } helped } ? helped : declaring);
        for (var current = routineBeingBound; current is not null; current = current.Container as RoutineSymbol)
        {
            if (current.Container is not TypeSymbol owner) continue;
            var self = TypeRelations.Root(owner is { TypeKind: TypeKind.Helper, ElementType: { } extended } ? extended : owner);
            if (declaring != owner && !TypeRelations.DescendsFrom(self, declared)) return field;
            return current.IsClassMethod ? field : null;
        }
        return null;
    }

    /// <summary>Whether a member needs an object: a field that is no class var, a property that is no class property, a method that is no class method, constructor nor static.</summary>
    static bool IsInstanceMember(Symbol member) => member switch
    {
        FieldSymbol field => !field.IsClassVar,
        PropertySymbol property => !property.IsClassProperty,
        RoutineSymbol routine => IsMethodValue(routine) && !routine.IsClassMethod && routine.RoutineKind != RoutineKind.Constructor,
        _ => false,
    };

    /// <summary>
    /// dcc64 37.0's E2124 for a method's value where no object is (TO-DO-PAS "Native Pascal: E2124 and E2233 for Instance
    /// Members Where No Object Is"): an instance method named bare in a class method (M := M0, TakeMeth(M0), @M0) or after a
    /// class reference's value (M := Self.M0, C.M0 in a class method too), given to a procedural type or taken the address
    /// of; null for any other value. A call of one is E2076 (InstanceMethodCalledThroughType).
    /// </summary>
    Func<SourceText, TextSpan, AsterDiagnostic>? MethodValueWithoutObject(ExpressionSyntax value, ExpressionInfo info)
    {
        if (info.IsError || info.Candidates is not [var first, ..] || !IsInstanceMember(first)) return null;
        var inner = WithoutParentheses(value);
        bool noObject = inner switch
        {
            IdentifierNameSyntax or GenericNameSyntax => BareInstanceMember(inner, first) == NoObject.ClassMethod,
            MemberAccessExpressionSyntax member => compilation.GetType(member.Expression) is { } through && !NamedThroughType(member)
                && TypeRelations.Root(through).TypeKind == TypeKind.ClassReference,
            _ => false,
        };
        var name = first.Name;
        return noObject ? (s, t) => BindingErrors.InstanceMemberInaccessible(s, t, name) : null;
    }

    /// <summary>Whether an expression calls a method named through a value (O.GetF, O.GetF(), Self.GetF), not through its type, nor by its bare name.</summary>
    bool MethodResultThroughValue(ExpressionSyntax inner, ExpressionInfo info) => inner switch
    {
        MemberAccessExpressionSyntax member => info.Candidates is not null && info.Symbol is RoutineSymbol { Container: TypeSymbol } && !NamedThroughType(member),
        InvocationExpressionSyntax { Expression: var callee } => WithoutParentheses(callee) is MemberAccessExpressionSyntax member
            && (compilation.GetSymbol(member.Name) ?? compilation.GetSymbol(member)) is RoutineSymbol { Container: TypeSymbol } && !NamedThroughType(member),
        _ => false,
    };

    /// <summary>
    /// Where the context takes a value of another type than the expression's procedural one: the call of a function's
    /// procedural value (CallableResult), its result's type recorded and the call marked for the lowering
    /// (PascalCompilation.GetImplicitCall), a call's result not called again (IsCallResult); a function's name the overload
    /// its call takes (OverloadCalled), the first of those that tie after E2251; the value as it is for any other expression.
    /// </summary>
    ExpressionInfo Called(ExpressionSyntax syntax, ExpressionInfo info)
    {
        info = OverloadCalled(syntax, info);
        if (info.IsError) return info;
        // A routine's name called here: an instance method's through its type is E2076 (InstanceMethodCalledThroughType).
        if (NamedCall(info) is { } named && InstanceMethodCalledThroughType(syntax, named))
        {
            Report(syntax, BindingErrors.InstanceMethodThroughType);
            return Failed;
        }
        // An object type's function through its type outside its methods and its descendants' (E2075, Binder.Objects.cs).
        if (NamedCall(info) is { } objectCalled && ObjectCallError(syntax, objectCalled, null) is { } objectError)
        {
            Report(syntax, objectError);
            return Failed;
        }
        if (CallableResult(syntax, info) is not { } result) return info;
        compilation.MarkImplicitCall(syntax, info.Type!);
        compilation.Record(syntax, result, null);
        return ExpressionInfo.OfValue(result) with { IsCallResult = true };
    }

    /// <summary>
    /// A routine's name, in parentheses too, whose call two or more of its overloads take without arguments, where its
    /// context calls it (Called, BindTypecast, ElementCalled, ResolveAlone): the one Best takes, the nearest class's,
    /// recorded on the name for the lowering (Lowerer.Names.cs, Parameterless); where they tie, E2251, as dcc64 37.0
    /// reports it wherever such a name stands for its call's value (TO-DO-PAS "Native Pascal: E2251 for Two Overloads
    /// Called Without Arguments": I := G, (G), WriteLn(G), Take(G), G + 1, -G, case G of, Exit(G), Integer(G), Result := F
    /// and Self.F in a method, of G and G(N: Integer = 1); its call as a statement or with parentheses is ResolveAmong's),
    /// then the first of those that tie, as Best gives it, a function's whose result its context checks (T := G of
    /// functions of an Integer E2010 'string' and 'Integer'), a procedure's which its context reports as no value
    /// (TO-DO-PAS "Native Pascal: E2251 for Parameterless Overloads in a Bracketed List or a Procedure's Name as a Value":
    /// I := P, Integer(P), WriteLn(P), TakeI(P) of P and P(N: Integer = 1) E2251, then E2010, E2089, E2054, E2010), a
    /// procedure's chosen marked as its call (IsProcedureCall), which a bracketed list reports as an element so (S := [P],
    /// A := [P]: ElementCalled, ProcedureCallInSet). The value as it is for any other expression.
    /// </summary>
    ExpressionInfo OverloadCalled(ExpressionSyntax syntax, ExpressionInfo info)
    {
        bool named = info.Candidates is not null && info.Symbol is RoutineSymbol { Intrinsic: Intrinsic.None };
        var overloads = named ? info.Candidates : info.ParenthesizedRoutines;
        // The one overload called without arguments: its hints (Binder.Hints.cs), as ResolveAmong warns of a call's.
        if (!info.IsError && overloads is { Count: > 1 } && overloads.Count(routine => RequiredParameters(routine) == 0) == 1
            && CalleeName(WithoutParentheses(syntax)) is { } called)
            WarnHints(null, overloads.First(routine => RequiredParameters(routine) == 0), called.Token, call: true);
        if (info.IsError || overloads is null || overloads.Count(routine => RequiredParameters(routine) == 0) < 2
            || CalleeName(WithoutParentheses(syntax)) is not { } name)
            return info;
        var chosen = ResolveCall(overloads, [], name.Token, name.Node);
        if (chosen is null)
        {
            if (info.Type is not null) return Failed;
            chosen = overloads.FirstOrDefault(routine => RequiredParameters(routine) == 0)!;
        }
        var type = chosen.RoutineKind == RoutineKind.Constructor ? info.Type : ResultOf(chosen);
        // A procedure's: its call, no value (IsProcedureCall), as a list's element too (ElementCalled, ProcedureCallInSet).
        bool procedureCall = info.IsProcedureCall || chosen.ReturnType is null && chosen.RoutineKind != RoutineKind.Constructor;
        return named ? info with { Symbol = chosen, Candidates = [chosen], Type = type, IsProcedureCall = procedureCall }
            : info with { ParenthesizedRoutines = [chosen], Type = type, IsProcedureCall = procedureCall };
    }

    /// <summary>
    /// An element of a bracketed list, or a range's bound there, that is a routine's name, called, as dcc64 37.0 calls it in
    /// a list whatever takes the list (TO-DO-PAS "Native Pascal: E2251 for Parameterless Overloads in a Bracketed List or a
    /// Procedure's Name as a Value": A := [G], S := [G], S := [1..G], TakeS([G]) of G and G(N: Integer = 1) E2251, [P] of
    /// such procedures E2251; [H] of H(N: Integer); overload E2250, of a function of a parameter that is not overloaded
    /// E2035): OverloadCalled, then a call without its arguments' error (NotEnoughError), failed where that is reported;
    /// not for an element of a procedural type (<paramref name="elementType"/>), which takes such a routine as its value
    /// (Events := [O.Heard] of a TNotifyEvent's array), but a function's of a dynamic array's (AN := [H3]). A procedure's call, that name's or a call written so (P()), given
    /// to an element type, of a dynamic or an open array, a procedural one too: E2010 naming it and 'procedure, untyped
    /// pointer or untyped parameter', failed, as dcc64 37.0 reports it after its E2251 (TO-DO-PAS "Native Pascal: E2010
    /// After E2251 of a Procedure's Name in a Bracketed List": A := [P], AP := [P] of a TArray&lt;TPP&gt;, TakeD([P]),
    /// TakeA([P()]); a set's list's in ProcedureCallInSet). A procedure's name that is not overloaded (PlainProcedureNamed),
    /// given to an element type, as dcc64 37.0 takes it in a list (TO-DO-PAS "Native Pascal: A Plain Procedure's Name Alone
    /// in a Bracketed List"): a procedural element type's value, E2009 or E2010 where the type does not take it
    /// (ProceduralValueError: AN := [P0] of a TArray&lt;TPN&gt; 'Parameter lists differ', AF := [P0] of an array of
    /// function: Integer 'TFI' and 'Procedure'); a dynamic array's (<paramref name="dynamicArray"/>) other element type,
    /// E2010 naming it as ProcedureNamedAlone does (A := [P0], TakeD([1, P0]), A := A + [P0], A := [P1] 'Integer' and
    /// 'Procedure', A := [C.M0] 'Procedure of object'); an open array's, one without required parameters its call, E2010
    /// 'procedure, untyped pointer or untyped parameter' (TakeA([P0])), one with them E2035, as before; a set's, an array of
    /// const's as ProcedureCallInSet and ArgumentsCalled call it.
    /// </summary>
    ExpressionInfo ElementCalled(ExpressionSyntax element, ExpressionInfo info, TypeSymbol? elementType = null, bool dynamicArray = false)
    {
        info = OverloadCalled(element, info);
        if (PlainProcedureNamed(element, info) is { } procedure && elementType is not null && !IsOpenType(elementType))
        {
            if (KeepsProceduralValue(elementType))
            {
                // AP := [LocalP] of a nested procedure: E2094 (NestedRoutineError).
                if ((ProceduralValueError(elementType, procedure, NamedThroughType(WithoutParentheses(element))) ?? NestedRoutineError(elementType, element, info))
                    is not { } refused)
                {
                    NotePartialAddressUse(procedure, element);
                    return info;
                }
                Report(element, refused);
                return Failed;
            }
            if (dynamicArray && ProcedureNamedAlone(element, info) is { } procedureName)
            {
                ReportIncompatible(element, elementType, TypeRelations.MessageName(elementType), procedureName);
                return Failed;
            }
            if (RequiredParameters(procedure) == 0) info = info with { IsProcedureCall = true };
        }
        if (info.IsProcedureCall && !info.IsError && elementType is not null && !IsOpenType(elementType))
        {
            ReportIncompatible(element, elementType, TypeRelations.MessageName(elementType), ProcedureValueName);
            return Failed;
        }
        // A function's name in a dynamic array's list is its call whatever the element type, as dcc64 37.0 calls it (TO-DO-PAS
        // "Native Pascal: A Function With Parameters Named in a Bracketed List of a Procedural Type": AN := [H3] of a
        // TArray<TPN> E2035, AFN := [H1] of a function of the element type's signature too, [HO] of overloads E2250).
        if (info.IsError || info.Candidates is not { } routines
            || elementType is not null && KeepsProceduralValue(elementType) && !(dynamicArray && routines.All(routine => routine.ReturnType is not null))
            || ProcedureValueOf(element, info) != ProcedureValue.NotEnough)
            return info;
        ReportArgument(element, NotEnoughError(element, info));
        return Failed;
    }

    /// <summary>
    /// A procedure's call among the bounds of a set's bracketed list, in order (a call written so, P(), or a procedure's name
    /// of overloads called, OverloadCalled), no value, as dcc64 37.0 reports it after its E2251 (TO-DO-PAS "Native Pascal:
    /// E2010 After E2251 of a Procedure's Name in a Bracketed List"): after a bound of an ordinal type, E2010 naming that
    /// type as the list's (ListTypeName) and 'procedure, untyped pointer or untyped parameter' at its element, true (S := [1,
    /// P], S := [1..P]: 'Integer'); as the first, a later bound of an ordinal type E2010 naming the call and its type at its
    /// element, true (S := [P0, 2], [P0(), 2] = S, TakeS([P0, 2]): 'procedure, untyped pointer or untyped parameter' and
    /// 'Integer'; TO-DO-PAS "Native Pascal: A Procedure in a Bracketed List Beside Another List's Operator", its probes), else
    /// nothing reported, false, for the list's context to report it (S := [P] and TakeS([P]) the set's type and 'Set', 1 in
    /// [P] the value's type and the procedure's, [1] = [P] ProcedureOperand's); null where none is one, or where a bound
    /// before it is in error, a type's name, of a type not known, no ordinal or of another ordinal type than the first's,
    /// which is that bound's own error (ListBoundFits). A procedure's name that is not overloaded, of no required parameters
    /// (PlainProcedureNamed), is its call there, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Plain Procedure's Name
    /// Alone in a Bracketed List": S := [P0], S := [1, P0], TakeS([P0]); 1 in [P0] E2001, Binder.Bodies.cs'
    /// UncalledProcedureInList).
    /// </summary>
    bool? ProcedureCallInSet(IEnumerable<(ExpressionInfo Bound, ExpressionSyntax BoundSyntax, ExpressionSyntax Element)> bounds)
    {
        TypeSymbol? elementType = null;
        bool callFirst = false;
        foreach (var (bound, boundSyntax, element) in bounds)
        {
            // An untyped parameter's value so too (ST := [X] E2010 'TSet' and 'Set', as dcc64 37.0 reports it; IsUntypedValue).
            if (!bound.IsError && (bound.IsProcedureCall || IsUntypedValue(bound)
                || PlainProcedureNamed(boundSyntax, bound) is { } procedure && RequiredParameters(procedure) == 0))
            {
                if (callFirst) continue;
                if (elementType is null)
                {
                    callFirst = true;
                    continue;
                }
                var listType = ListTypeName(elementType);
                Report(element, (s, t) => BindingErrors.IncompatibleTypes(s, t, listType, ProcedureValueName));
                return true;
            }
            if (callFirst)
            {
                if (bound.IsError || bound.IsType || !IsOrdinalType(bound.Type)) return false;
                var laterType = ListTypeName(bound.Type!);
                Report(element, (s, t) => BindingErrors.IncompatibleTypes(s, t, ProcedureValueName, laterType));
                return true;
            }
            if (bound.IsError || bound.IsType || !IsOrdinalType(bound.Type) || elementType is not null && !TypeRelations.AreCompatible(elementType, bound.Type!))
                return null;
            elementType ??= bound.Type;
        }
        return callFirst ? false : null;
    }

    /// <summary>
    /// Whether a type takes a procedural value as it is: a procedural type. An untyped Pointer takes a function's procedural
    /// value's call, as dcc64 does (P := KbdLayerDescriptor in Vcl.Menus; TO-DO-PAS "Native Pascal: A Function's Procedural
    /// Variable Read as Its Result"), and the routine's address only with @ (P := @F).
    /// </summary>
    static bool KeepsProceduralValue(TypeSymbol type) => TypeRelations.Root(type) is { TypeKind: TypeKind.Procedural };

    /// <summary>
    /// Whether a function's procedural value given to a type the binder cannot know (IsOpenType) is its call: a variable, a
    /// parameter, a field or a property of a function type without parameters (CallableResult) given to a value of a type
    /// parameter, or of another open type that is no procedural type, as dcc64 37.0 calls it in a generic body (TO-DO-PAS
    /// "Native Pascal: A TFunc&lt;T&gt; Named Without Parentheses Called in a Generic Routine, as dcc64": Result := F, X := F,
    /// Exit(F) and Show&lt;T&gt;(F) of an F: TFunc&lt;T&gt;), so that the frontend's instances and the templates call it alike.
    /// </summary>
    bool OpenTargetCalls(TypeSymbol target, ExpressionSyntax syntax, ExpressionInfo info) =>
        !KeepsProceduralValue(target) && CallableResult(syntax, info) is not null;

    /// <summary>How dcc64 37.0 names the value of a procedure's call in its E2010.</summary>
    const string ProcedureValueName = "procedure, untyped pointer or untyped parameter";

    /// <summary>
    /// Whether a value is an untyped var, const or out parameter's (X of procedure P(var X)), in its routine or one nested in
    /// it; not a typecast of it nor its address, nor a value parameter's whose type is missing (E2067).
    /// </summary>
    static bool IsUntypedValue(ExpressionInfo info) =>
        info is { IsType: false, IsError: false, Type: null, Symbol: ParameterSymbol { Type: null, Modifier: not ParameterModifier.Value } };

    /// <summary>An untyped parameter's value (IsUntypedValue), in parentheses too, which is then no variable ((X), a procedure's call to Binder.Bodies.cs).</summary>
    bool IsUntypedValueIn(ExpressionSyntax syntax, ExpressionInfo info) => IsUntypedValue(info)
        || info.IsProcedureCall && compilation.GetSymbol(WithoutParentheses(syntax)) is ParameterSymbol { Type: null, Modifier: not ParameterModifier.Value };

    /// <summary>
    /// What an expression is where its context wants a value of a type that is no procedural type (after Called), as dcc64
    /// 37.0 takes it (TO-DO-PAS "Native Pascal: E2010 for a Procedure's Call Used as a Value"): a procedure's call (Q(),
    /// F.M(1), PV(), IsProcedureCall), a routine's name whose overload without required parameters is a procedure (Q, F.M,
    /// TFoo.CM, I.M, Randomize), and a procedural value of a procedure without parameters (PV, which Delphi calls there)
    /// are no value (NoValue: E2010 naming it 'procedure, untyped pointer or untyped parameter' where a type takes a value,
    /// E2012 for a condition, E2008, E2015 or E2010 beside an operator, E2054 written, E2008 or E2250 to a System routine,
    /// E2089 cast, E2001 a case's selector); a routine's name none of whose overloads is called without arguments, and a
    /// procedural value of parameters, are a call without them (NotEnough: E2035). Procedural values (ProceduralValueSignature,
    /// P = nil and M = N beside an operator too, as dcc64 37.0 calls them: TO-DO-PAS "Native Pascal: Procedural Values
    /// Compared Without @ as dcc64 Refuses Them") only where <paramref name="variables"/>, not in a typecast and in
    /// parentheses, which take them otherwise. None for any other expression, a function's name and a constructor's among
    /// them, and after @. An untyped parameter's value (X of procedure P(var X), IsUntypedValue), which dcc64 37.0 names as
    /// it names a procedure's call, is no value either where <paramref name="variables"/>, not in a typecast, which takes it
    /// (TO-DO-PAS "Native Pascal: An Untyped Parameter's Other Uses Refused by the Binder, as dcc64": S := X, X + 1, if X).
    /// </summary>
    ProcedureValue ProcedureValueOf(ExpressionSyntax syntax, ExpressionInfo info, bool variables = true)
    {
        if (info.IsError || info.IsType || info.Unit is not null) return ProcedureValue.None;
        if (info.IsProcedureCall || variables && IsUntypedValue(info)) return ProcedureValue.NoValue;
        if (variables && ProceduralValueSignature(syntax, info) is { } signature)
            return RequiredParameters(signature) > 0 ? ProcedureValue.NotEnough : signature.ReturnType is null ? ProcedureValue.NoValue : ProcedureValue.None;
        // System's Fail too, a procedure (if Fail then its E2012, as dcc64 37.0 reports it).
        if (info.Candidates is { } routines && info.Symbol is RoutineSymbol { Intrinsic: Intrinsic.None or Intrinsic.Fail }
            && WithoutParentheses(syntax) is IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax)
        {
            foreach (var routine in routines)
                if (RequiredParameters(routine) == 0)
                    return routine.ReturnType is null && routine.RoutineKind != RoutineKind.Constructor ? ProcedureValue.NoValue : ProcedureValue.None;
            return ProcedureValue.NotEnough;
        }
        // System's Move named alone, a procedure of parameters in dcc64's System (I := Move, TakeRec(Move) E2035; R := Move
        // names it, ProcedureNamedAlone).
        if (info.Symbol is RoutineSymbol { Intrinsic: Intrinsic.Move } && WithoutParentheses(syntax) is IdentifierNameSyntax or MemberAccessExpressionSyntax)
            return ProcedureValue.NotEnough;
        return ProcedureValue.None;
    }

    /// <summary>
    /// Whether an expression is a routine's name not called, written as it is (Q, F, O.M, TFoo.CM, G&lt;T&gt;, a procedure's or a
    /// function's; not (Q) nor Q(), which call it, nor @Q): no variable for Assigned (E2036) and no procedural value for a
    /// typecast (E2089), as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Procedure's Call in Assigned, High, with, raise, a
    /// Typecast and Exit").
    /// </summary>
    static bool IsRoutineName(ExpressionSyntax syntax, ExpressionInfo info) =>
        info.Candidates is not null && info.Symbol is RoutineSymbol { Intrinsic: Intrinsic.None }
        && syntax is IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax;

    /// <summary>
    /// A procedure's call or a routine's name given to a type that takes no procedural value (ProcedureValueOf): E2010
    /// naming the type and 'procedure, untyped pointer or untyped parameter' (E2008 for a short string, ReportIncompatible),
    /// E2035 for a call without its arguments; true where one was reported.
    /// </summary>
    bool ReportProcedureValue(TypeSymbol target, ExpressionInfo value, ExpressionSyntax syntax)
    {
        switch (ProcedureValueOf(syntax, value))
        {
            case ProcedureValue.NoValue:
                ReportIncompatible(syntax, target, TypeRelations.MessageName(target), ProcedureValueName);
                return true;
            case ProcedureValue.NotEnough:
                Report(syntax, NotEnoughError(syntax, value));
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// The error of an expression ProcedureValueOf finds a call without its arguments (NotEnough): E2250 for a routine's
    /// name whose routines are overloads (Overloaded), one declared overload alone too, as dcc64 37.0 reports it wherever
    /// such a name stands for its call (TO-DO-PAS "Native Pascal: E2250 for a Lone Routine Declared overload": I := H,
    /// WriteLn(H), TakeI(H), H + 1, case H of, Integer(H) of H(N: Integer); overload, I := P of a procedure
    /// P(N: Integer); overload); E2035 otherwise.
    /// </summary>
    Func<SourceText, TextSpan, AsterDiagnostic> NotEnoughError(ExpressionSyntax syntax, ExpressionInfo info)
    {
        if (info.Candidates is not { Count: > 0 } routines || !Overloaded(routines) || CalleeName(WithoutParentheses(syntax)) is not { } name)
            return BindingErrors.NotEnoughParameters;
        var written = name.Token.ValueText;
        return (s, t) => BindingErrors.NoOverload(s, t, written);
    }

    /// <summary>
    /// The name dcc64 37.0 gives a procedure's value named alone where it does not call it, assigned to a record or a dynamic
    /// array or given to a dynamic array's parameter (TO-DO-PAS "Native Pascal: A Procedural Variable Named Alone Given to a
    /// Record"): a procedural value of a procedure, of parameters too, its type's (ProceduralValueSignature; R := PA
    /// 'Procedure', R := NM 'TMeth0', R := TProc1(PA) 'TProc1'); a routine's name of a procedure that is not overloaded nor
    /// an interface's method, 'Procedure of object' for a method pointer's (IsMethodValue: R := O.M1, R := TFoo.CM), else
    /// 'Procedure' (R := Q, R := TFoo.SM, R := TFoo.M0 of an instance method), or a precompiled unit's routine's name
    /// (PrecompiledName). Null for any other value: a function's, a call (PA(), Q()), one in parentheses ((PA)), overloads, a
    /// System routine's that the binder knows itself (Halt).
    /// </summary>
    string? ProcedureNamedAlone(ExpressionSyntax syntax, ExpressionInfo info)
    {
        if (info.IsError || info.IsType || info.Unit is not null || syntax is ParenthesizedExpressionSyntax) return null;
        if (ProceduralValueSignature(syntax, info) is { ReturnType: null }) return TypeRelations.MessageName(info.Type!);
        // System's Move, a procedure in dcc64's System, by its name (PrecompiledName).
        if (info.Symbol is RoutineSymbol { Intrinsic: Intrinsic.Move } && syntax is IdentifierNameSyntax or MemberAccessExpressionSyntax) return "Move";
        if (info.Candidates is not [var routine] || info.Symbol is not RoutineSymbol { Intrinsic: Intrinsic.None }
            || syntax is not (IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax)
            || routine.ReturnType is not null || routine.RoutineKind == RoutineKind.Constructor || routine.Container is TypeSymbol { TypeKind: TypeKind.Interface })
            return null;
        bool throughType = !routine.IsClassMethod && NamedThroughType(syntax);
        if (IsMethodValue(routine) && !throughType) return "Procedure of object";
        return PrecompiledName(routine) ?? "Procedure";
    }

    /// <summary>
    /// The procedure a bracketed list's element names, written as it is (P0, O.M0, TFoo.CM, not P0() nor (P0)), of no
    /// overloads, nor an interface's method, nor one of System's the binder knows itself; null for any other element, a
    /// procedure's name its context already called among them (ElementCalled, Binder.Operators.cs' ProcedureOperand).
    /// </summary>
    static RoutineSymbol? PlainProcedureNamed(ExpressionSyntax syntax, ExpressionInfo info) =>
        !info.IsError && !info.IsProcedureCall && info.Candidates is [var routine] && info.Symbol is RoutineSymbol { Intrinsic: Intrinsic.None }
        && syntax is IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax && IsPlainProcedure(routine) ? routine : null;

    /// <summary>Whether a routine is a procedure of no overloads, not an interface's method nor one of System's the binder knows itself (PlainProcedureNamed).</summary>
    static bool IsPlainProcedure(RoutineSymbol routine) =>
        routine is { Intrinsic: Intrinsic.None, IsOverload: false, ReturnType: null } && routine.RoutineKind != RoutineKind.Constructor
        && routine.Container is not TypeSymbol { TypeKind: TypeKind.Interface };

    /// <summary>
    /// The name dcc64 37.0 gives a precompiled unit's routine in a message, where it names one of source 'Procedure'
    /// (TO-DO-PAS "Native Pascal: Precompiled Units' Routines Named in Messages"): its unit's, its types' and its own, but
    /// System's without the unit (R := Randomize 'Randomize', R := Abort 'System.SysUtils.Abort', R := TObject.Free
    /// 'TObject.Free', R := TThread.Yield 'System.Classes.TThread.Yield', R := UP 'U6.UP' of a unit from its .dcu). A
    /// precompiled unit is npas's run-time library's, from its sources too (PascalCompilation.IsLibraryUnit), as dcc64 has
    /// it from its .dcu files, and one bound from an .nlib (UnitSymbol.Library); null for any other routine.
    /// </summary>
    string? PrecompiledName(RoutineSymbol routine)
    {
        var name = routine.Name;
        var container = routine.Container;
        for (int guard = 0; container is TypeSymbol type && guard < 64; container = type.Container, guard++) name = type.Name + "." + name;
        if (container is not UnitSymbol unit || unit.Library is null && !compilation.IsLibraryUnit(unit)) return null;
        return string.Equals(unit.Name, "System", StringComparison.OrdinalIgnoreCase) ? name : unit.Name + "." + name;
    }

    /// <summary>
    /// Write, WriteLn, Read, ReadLn, Halt, Exit, RunError, Break and Continue named alone: their call, no value where the
    /// context wants one (IsProcedureCall; ProcedureValueOf), as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: System
    /// Procedures Given to a Record as Values"): R := WriteLn, I := Halt, TakeRec(Write) E2010 naming it 'procedure, untyped
    /// pointer or untyped parameter', a record's too (ProcedureNamedAlone names only the routines of source), if Halt then
    /// E2012, Halt + 1 E2008. Break and Continue outside a loop are E2097 instead, here where neither a statement nor a call
    /// with parentheses reports it (BindIntrinsicCall).
    /// </summary>
    ExpressionInfo IntrinsicProcedureNamed(IdentifierNameSyntax identifier, ExpressionInfo named, Intrinsic procedure)
    {
        if (procedure is Intrinsic.Break or Intrinsic.Continue && loopDepth == 0 && !CalledOrStatement(identifier))
        {
            Report(identifier, BindingErrors.BreakOutsideLoop);
            return Failed;
        }
        return named with { IsProcedureCall = true };
    }

    /// <summary>
    /// A System procedure that needs arguments named without parentheses, as a statement or a value (TO-DO-PAS "Native
    /// Pascal: System Procedures Named Without Their Parentheses"): dcc64 37.0's parser wants its '(' at the token after the
    /// name, E2029 "'(' expected but ';' found", reads that token as the parenthesis and what follows as the arguments: at
    /// an end after the semicolon, a second E2029 (ArgumentsBeforeEnd), "Expression expected but 'END' found" after those of
    /// two arguments or more, none after the others. UniqueString, overloads of its source to dcc64, is E2250 where dcc64's
    /// reading has got to after the name. Initialize and Finalize are H2243 there too, as for no variable to initialize,
    /// which starts the flood control's count anew, their value a procedure's (E2010 naming 'procedure, untyped pointer or
    /// untyped parameter'). The statement after the semicolon is read as the arguments (ReadAsArguments).
    /// </summary>
    ExpressionInfo IntrinsicProcedureWithoutArguments(IdentifierNameSyntax identifier, ExpressionInfo named, Intrinsic procedure, Scope scope)
    {
        if (procedure == Intrinsic.UniqueString)
        {
            Reading(identifier, () => Report(identifier, (s, t) => BindingErrors.NoOverload(s, t, "UniqueString")));
            return Failed;
        }
        var after = TokensAfter(identifier, 2);
        if (after.Count == 0) return Failed;
        var found = after[0];
        // The "'(' expected" at the semicolon counts several errors toward dcc64 37.0's limit (Found): New's five (TO-DO-PAS
        // "Native Pascal: A Bare New Before a Statement Starting With a Parenthesis, inherited, try or goto, as dcc64", its
        // probes), Dispose's and those of the procedures that want something at an end four, the others' three as a statement
        // (Inc;), four as a value (I := Inc;); the error at an end after it more (MoreAtEnd; TO-DO-PAS "Native Pascal: What Is
        // Left of a Constant's Missing = and a Bare New, as dcc64", its probes).
        bool semicolon = found.Kind == SyntaxKind.SemicolonToken;
        int more = procedure == Intrinsic.New ? 4
            : procedure != Intrinsic.Dispose && ArgumentsBeforeEnd(procedure) is null && identifier.Parent is ExpressionStatementSyntax ? 2 : 3;
        Report(found, (s, t) =>
        {
            if (semicolon) moreErrors[(s, t.Start, "E2029")] = more;
            return AsterErrors.Expected(s, t, "'('", DescribeToken(found));
        });
        // Not at an end the parser skipped to from a statement it ended at (ParseOptions.IdentifierEndsStatements).
        if (semicolon && after.Count > 1 && after[1].Kind == SyntaxKind.EndKeyword
                && PositionAfter(found.Source, found.Span.End) == after[1].Position && ArgumentsBeforeEnd(procedure) is { } wanted)
            Report(after[1], (s, t) =>
            {
                moreErrors[(s, t.Start, "E2029")] = MoreAtEnd(procedure);
                return AsterErrors.Expected(s, t, wanted, DescribeToken(after[1]));
            });
        bool initialize = procedure is Intrinsic.Initialize or Intrinsic.Finalize;
        // H2243 right after the E2029, before the diagnostics of the statement read as the arguments, as dcc64 gives it
        // (TO-DO-PAS "Native Pascal: H2243 Before the Next Statement's Error, as dcc64").
        if (initialize) Report(found, BindingErrors.NeedsNoInitialize);
        if (found.Kind == SyntaxKind.SemicolonToken) ReadAsArguments(identifier, found, procedure, scope);
        if (!initialize) return Failed;
        return CalledOrStatement(identifier) ? Failed : named with { IsProcedureCall = true };
    }

    /// <summary>Whether a routine's name is not the callee of a call with parentheses.</summary>
    static bool NamedAlone(ExpressionSyntax name) => !(name.Parent is InvocationExpressionSyntax call && call.Expression == name);

    /// <summary>
    /// A System function dcc64 37.0 compiles itself named without the parentheses it wants (WithoutParentheses), as a value,
    /// a statement, after @ or @@ or in Addr (TO-DO-PAS "Native Pascal: @ of a System Routine or a Type and @ as No Use, as
    /// dcc64", its probes: P := @Length, P := @System.Length, I := Ord, I := Ord + 1, Length;, WriteLn(Chr), Addr(SizeOf),
    /// @(Length), @Length[1]): its parser wants the '(' at the token after the name, E2029 there, and the call is in error,
    /// nothing more reported of it. The E2029 counts toward dcc64's limit the errors WithoutParentheses gives, one more
    /// for a function of a value of its own type as a statement (its E2014) and where that value is no value of the type
    /// an assignment's target has; after @ or in Addr one more (Length's one less, Concat's as many), after @@ one more
    /// again, the address a Pointer that WriteLn takes not, as it takes no enumeration; before a comma one less (but
    /// Length's); in parentheses as many (Length's one less), whatever is around them (its probes: each in each of 60
    /// lines, E2226 in the 21st, the 26th, the 34th or the 51st). Left (the Language Reference's section 16): what dcc64
    /// reads on after the name of Copy, AtomicExchange and AtomicCmpExchange, before an operator, and in an if statement's,
    /// a case statement's or a for statement's header, and its count there and before a bracket, then or do.
    /// </summary>
    ExpressionInfo FunctionWithoutArguments(ExpressionSyntax name, Intrinsic function)
    {
        namedWithoutArguments.Add(name);
        if (TokensAfter(name, 1) is not [var found]) return Failed;
        var (count, kind, statement) = WithoutParentheses(function)!.Value;
        // In parentheses ((Length), @(Ord)) as many, Length's one less, whatever is around them.
        if (kind != '-' && name.Parent is ParenthesizedExpressionSyntax)
        {
            if (function == Intrinsic.Length) count--;
        }
        else if (kind != '-')
        {
            // Before a comma (WriteLn(Ord, 1)) one less, but Length's.
            if (found.Kind == SyntaxKind.CommaToken && function != Intrinsic.Length) count--;
            SyntaxNode value = name;
            TypeSymbol? result = kind switch
            {
                'N' => Types.Integer,
                'B' => Types.Boolean,
                'H' => Types.Char,
                'P' => Types.Pointer,
                'E' => SystemType("TTypeKind"),
                _ => null,
            };
            if (AddressTakenOf(name) is { } address)
            {
                count += function switch { Intrinsic.Length => -1, Intrinsic.Concat => 0, _ => 1 };
                if (address is AddressOfExpressionSyntax { OperatorToken.Kind: SyntaxKind.AtAtToken }) count++;
                (value, result) = (address, Types.Pointer);
            }
            else if (statement && name.Parent is ExpressionStatementSyntax) count++;
            if (result is not null && value.Parent is AssignmentStatementSyntax assignment && assignment.Value == value
                && compilation.GetType(assignment.Target) is { } target && !TypeRelations.IsAssignable(target, result))
                count++;
            else if (result is not null && TypeRelations.Root(result).TypeKind is TypeKind.Pointer or TypeKind.Enumeration
                && value.Parent is ArgumentSyntax { Parent: SeparatedSyntaxList<ArgumentSyntax> { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax call } } }
                && compilation.GetSymbol(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Write or Intrinsic.WriteLn })
                count++;
        }
        Report(found, (s, t) =>
        {
            if (count > 1) moreErrors[(s, t.Start, "E2029")] = count - 1;
            return AsterErrors.Expected(s, t, "'('", DescribeToken(found));
        });
        return Failed;
    }

    /// <summary>The System functions named without their parentheses (FunctionWithoutArguments), whose @ is in error with nothing more reported (Binder.Bodies.cs' BindAddressOf).</summary>
    readonly HashSet<ExpressionSyntax> namedWithoutArguments = [];

    /// <summary>The @ or @@ a name is the operand of, or the call of Addr it is the argument of; null for another name.</summary>
    SyntaxNode? AddressTakenOf(ExpressionSyntax name) => name.Parent switch
    {
        AddressOfExpressionSyntax address => address,
        ArgumentSyntax { Parent: SeparatedSyntaxList<ArgumentSyntax> { Count: 1, Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax call } } }
            when compilation.GetSymbol(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Addr } => call,
        _ => null,
    };

    /// <summary>
    /// The System functions dcc64 37.0 compiles itself that want their parentheses (FunctionWithoutArguments), null for any
    /// other routine: the errors their E2029 counts toward its limit as a value of the type their call gives (its probes:
    /// Swap's, Sqr's, the Atomic ones' and Concat's that of their arguments), that type's kind ('N' an integer, 'B' a
    /// Boolean, 'H' a character, 'P' a pointer, 'E' TTypeKind, '?' none, '-' a count the same anywhere), and whether as a
    /// statement they count one more.
    /// </summary>
    static (int Count, char Kind, bool Statement)? WithoutParentheses(Intrinsic function) => function switch
    {
        Intrinsic.SizeOf or Intrinsic.Abs or Intrinsic.Ord or Intrinsic.High or Intrinsic.Low or Intrinsic.Pred or Intrinsic.Succ
            or Intrinsic.Round or Intrinsic.Trunc or Intrinsic.Hi or Intrinsic.Lo => (3, 'N', true),
        Intrinsic.FilePos or Intrinsic.FileSize => (3, 'N', false),
        Intrinsic.Odd or Intrinsic.IsManagedType or Intrinsic.HasWeakRef => (3, 'B', true),
        Intrinsic.Assigned => (4, 'B', true),
        Intrinsic.Chr => (3, 'H', true),
        Intrinsic.Ptr or Intrinsic.Addr => (3, 'P', true),
        Intrinsic.TypeInfo or Intrinsic.TypeOf or Intrinsic.Default => (4, 'P', true),
        Intrinsic.GetTypeKind => (3, 'E', true),
        Intrinsic.Length => (4, '?', false),
        Intrinsic.Swap or Intrinsic.Sqr or Intrinsic.AtomicIncrement or Intrinsic.AtomicDecrement or Intrinsic.Concat => (3, '?', false),
        Intrinsic.Copy or Intrinsic.AtomicExchange or Intrinsic.AtomicCmpExchange => (4, '-', false),
        _ => null,
    };

    /// <summary>The statements a System procedure named without its parentheses read as its arguments (ReadAsArguments), which BindStatementItself binds no more.</summary>
    readonly HashSet<StatementSyntax> readAsArguments = [];

    /// <summary>
    /// The statement after a System procedure named without its parentheses and the semicolon (IntrinsicProcedureWithoutArguments),
    /// which dcc64 37.0 reads as the procedure's arguments, the semicolon taken for the parenthesis (TO-DO-PAS "Native
    /// Pascal: The Statement After a Bare System Procedure Read as Its Arguments", its probes: SetLength; Writeln(1) E2008):
    /// for a procedure that wants something at an end (ArgumentsBeforeEnd), an expression statement's expression or an
    /// assignment's target, its own diagnostics reported (E2003), then "')' expected" at the token after it (the ; or the
    /// :=), after SetLength's and Delete's E2008 there for a string or a dynamic array variable or a value that is no
    /// variable, and Insert's E2035 for a string variable, which leave it out by the flood control. The statement is not
    /// bound as a statement (readAsArguments, BindStatementItself). A compound statement there is "Expression expected but
    /// 'BEGIN' found" (New's "Identifier expected"), then bound. After the others (Initialize, Inc, Include, FreeMem),
    /// dcc64 reads the statement as a statement, which is bound as one (an assignment's E2010 and E2064, a value's E2014,
    /// no error at a begin; TO-DO-PAS "Native Pascal: H2243 Before the Next Statement's Error, as dcc64", its probes).
    /// After New, dcc64 wants a name there: a statement that starts with one or with @ is E2467 "Record or object type
    /// required" at it, one that starts with if, while, for, repeat, case, with, raise, a literal or nil "Identifier
    /// expected" at that token, the statement then bound as one (TO-DO-PAS "Native Pascal: E2467 for New Followed by a
    /// Non-Pointer Value, as dcc64", its probes: New; then I := 1;, P := nil;, Lost := 1;, WriteLn(1); E2467), a parenthesis
    /// and goto so too; try and inherited end the statements there, an error forced at the word (ParseOptions.
    /// IdentifierEndsStatements), whose "Identifier expected" the parser reports, as dcc64 reads them (TO-DO-PAS "Native
    /// Pascal: A Bare New Before a Statement Starting With a Parenthesis, inherited, try or goto, as dcc64", its probes).
    /// New's E2467 and "Identifier expected" count three errors toward dcc64's limit, its "'(' expected" five, the one at
    /// an end after it two (IntrinsicProcedureWithoutArguments); a statement that starts with a parenthesis after New is
    /// read as dcc64 reads it there (afterBareNew). Left (the Language Reference's section 16): a statement that the
    /// arguments' comma or closing parenthesis go on after (SetLength; S, 3); dcc64 takes the call, then reports nothing
    /// more in the routine), an if statement (dcc64's conditional expression), which npas binds as statements, and a
    /// variable read as the arguments that dcc64 checks as the first argument (AssignFile; then I := 1;, its E2008).
    /// </summary>
    void ReadAsArguments(IdentifierNameSyntax identifier, SyntaxToken semicolon, Intrinsic procedure, Scope scope)
    {
        if (ArgumentsBeforeEnd(procedure) is not { } wanted) return;
        if (identifier.FirstAncestorOrSelf<StatementSyntax>() is not { } statement || statement.Parent is not SeparatedSyntaxList<StatementSyntax> list
            || TokensAfter(statement, 1) is not [var next] || next != semicolon)
            return;
        int at = -1;
        for (int i = 0; i < list.Count; i++)
            if (list[i] == statement) at = i;
        if (at < 0 || at + 1 >= list.Count) return;
        var following = list[at + 1];
        if (following is CompoundStatementSyntax compound)
        {
            Report(compound.BeginKeyword, (s, t) => AsterErrors.Expected(s, t, wanted, DescribeToken(compound.BeginKeyword)));
            return;
        }
        if (procedure == Intrinsic.New)
        {
            // try or inherited there, the statements ended at it by the parser (ParseOptions.IdentifierEndsStatements), its
            // "Identifier expected" counting three errors toward dcc64's limit.
            if (following is EmptyStatementSyntax && compilation.ForcedExpectation(semicolon.Source, PositionAfter(semicolon.Source, semicolon.Span.End))
                    == ParseOptions.IdentifierEndsStatements)
            {
                moreAtSyntaxError[(semicolon.Source, PositionAfter(semicolon.Source, semicolon.Span.End))] = 2;
                return;
            }
            if (following.FirstToken() is { IsMissing: false } first)
            {
                if (first.Kind is SyntaxKind.TryKeyword or SyntaxKind.InheritedKeyword
                    && compilation.ForceError(first, ParseOptions.IdentifierEndsStatements))
                    return;
                if (first.Kind is SyntaxKind.IdentifierToken or SyntaxKind.AtToken)
                {
                    Report(first, (s, t) =>
                    {
                        moreErrors[(s, t.Start, "E2467")] = 2;
                        return BindingErrors.RecordOrObjectTypeRequired(s, t);
                    });
                    return;
                }
                if (first.Kind is SyntaxKind.IfKeyword or SyntaxKind.WhileKeyword or SyntaxKind.ForKeyword or SyntaxKind.RepeatKeyword
                    or SyntaxKind.CaseKeyword or SyntaxKind.WithKeyword or SyntaxKind.RaiseKeyword or SyntaxKind.IntegerLiteralToken
                    or SyntaxKind.RealLiteralToken or SyntaxKind.StringLiteralToken or SyntaxKind.NilKeyword or SyntaxKind.OpenParenToken
                    or SyntaxKind.GotoKeyword or SyntaxKind.TryKeyword or SyntaxKind.InheritedKeyword)
                {
                    // A statement that starts with a parenthesis: its value or its target read as dcc64 37.0 reads it there
                    // (afterBareNew), a member after the parenthesis ((R).X := 1;, (R).X;) three errors more toward its limit
                    // (TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing = and a Bare New, as dcc64", its probes).
                    int more = 2;
                    ExpressionSyntax? read = following switch
                    {
                        AssignmentStatementSyntax assigned => assigned.Target,
                        ExpressionStatementSyntax value => value.Expression,
                        _ => null,
                    };
                    if (first.Kind == SyntaxKind.OpenParenToken && read is not null)
                    {
                        // A value as bound without its parentheses (BindExpressionStatement).
                        afterBareNew.Add(following is ExpressionStatementSyntax ? WithoutParentheses(read) : read);
                        if (read is MemberAccessExpressionSyntax { Expression: ParenthesizedExpressionSyntax }) more = 5;
                    }
                    Report(first, (s, t) =>
                    {
                        moreErrors[(s, t.Start, "E2029")] = more;
                        return AsterErrors.Expected(s, t, wanted, DescribeToken(first));
                    });
                    return;
                }
            }
        }
        ExpressionSyntax? argument = following switch
        {
            ExpressionStatementSyntax expression => expression.Expression,
            AssignmentStatementSyntax assignment => assignment.Target,
            _ => null,
        };
        if (argument is null) return;
        readAsArguments.Add(following);
        var info = BindExpression(argument, scope);
        if (TokensAfter(argument, 1) is not [var end]) return;
        // The "')' expected" counts three errors toward dcc64 37.0's limit where no other error comes before it there (SetLength;
        // then I := 1;, TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing = and a Bare New, as dcc64", its probes).
        bool alone = true;
        if (!info.IsError)
        {
            bool variable = !info.IsProcedureCall && info.Type is not null && IsWritable(argument, info);
            var kind = info.Type is { } type ? TypeRelations.Root(type).TypeKind : TypeKind.Error;
            // SetLength and Delete: E2008 for a string or a dynamic array variable, whose next argument is missing, or for a
            // value that is no variable; Insert: E2035 for a string variable.
            if (procedure is Intrinsic.SetLength or Intrinsic.Delete && (!variable || kind is TypeKind.String or TypeKind.DynamicArray))
            {
                Report(end, BindingErrors.IncompatibleTypesPlain);
                alone = false;
            }
            else if (procedure == Intrinsic.Insert && variable && kind == TypeKind.String)
            {
                Report(end, BindingErrors.NotEnoughParameters);
                alone = false;
            }
        }
        else alone = false;
        Report(end, (s, t) =>
        {
            if (alone) moreErrors[(s, t.Start, "E2029")] = 2;
            return AsterErrors.Expected(s, t, "')'", DescribeToken(end));
        });
    }

    /// <summary>What dcc64 37.0 wants at an end after a System procedure named without parentheses and a semicolon (IntrinsicProcedureWithoutArguments); null where it reports nothing there.</summary>
    static string? ArgumentsBeforeEnd(Intrinsic procedure) => procedure switch
    {
        Intrinsic.New => "Identifier",
        Intrinsic.Assign or Intrinsic.AssignFile or Intrinsic.BlockRead or Intrinsic.BlockWrite or Intrinsic.Delete or Intrinsic.FillChar
            or Intrinsic.GetMem or Intrinsic.Insert or Intrinsic.ReallocMem or Intrinsic.Rename or Intrinsic.Seek or Intrinsic.SetLength
            or Intrinsic.SetString or Intrinsic.Str or Intrinsic.Val or Intrinsic.GetDir
            or Intrinsic.SetTextBuf => "Expression",
        _ => null,
    };

    /// <summary>
    /// The errors more than one that the error at an end after a System procedure named without parentheses and a semicolon
    /// counts toward dcc64 37.0's limit (ArgumentsBeforeEnd, IntrinsicProcedureWithoutArguments; TO-DO-PAS "Native Pascal: What
    /// Is Left of a Constant's Missing = and a Bare New, as dcc64", its probes).
    /// </summary>
    static int MoreAtEnd(Intrinsic procedure) => procedure switch
    {
        Intrinsic.Str => 2,
        Intrinsic.BlockRead or Intrinsic.BlockWrite or Intrinsic.Delete or Intrinsic.FillChar or Intrinsic.Insert or Intrinsic.SetString
            or Intrinsic.Val => 4,
        _ => 1,
    };

    /// <summary>The tokens of the source after a node's last one, up to count of them, none missing.</summary>
    static List<SyntaxToken> TokensAfter(SyntaxNode node, int count)
    {
        var result = new List<SyntaxToken>();
        if (node.LastToken() is not { } last) return result;
        var root = node;
        while (root.Parent is { } parent) root = parent;
        bool past = false;
        foreach (var token in root.DescendantTokens())
        {
            if (past && !token.IsMissing && token.Source == last.Source)
            {
                result.Add(token);
                if (result.Count == count) break;
            }
            else if (token == last) past = true;
        }
        return result;
    }

    /// <summary>A token as dcc64 37.0 names it in E2029, as the parser names it: 'END', ';', identifier 'X', number, real constant, end of file.</summary>
    static string DescribeToken(SyntaxToken token) => token.Kind switch
    {
        SyntaxKind.EndOfFileToken => "end of file",
        SyntaxKind.IdentifierToken => $"identifier '{token.Text}'",
        SyntaxKind.IntegerLiteralToken => "number",
        SyntaxKind.RealLiteralToken => "real constant",
        SyntaxKind.StringLiteralToken => "string constant",
        _ when SyntaxFacts.IsReservedWord(token.Kind) => $"'{token.Text.ToUpperInvariant()}'",
        _ => $"'{token.Text}'",
    };

    /// <summary>Whether a name is a call's callee (Break()) or an expression statement's, in parentheses too ((Break);).</summary>
    static bool CalledOrStatement(ExpressionSyntax name)
    {
        if (name.Parent is InvocationExpressionSyntax invocation && invocation.Expression == name) return true;
        SyntaxNode node = name;
        while (node.Parent is ParenthesizedExpressionSyntax parenthesized) node = parenthesized;
        return node.Parent is ExpressionStatementSyntax;
    }

    /// <summary>
    /// Whether a System routine's argument at a place is a value that a function's procedural value gives by its call: each of
    /// Write's, Ord's, Length's and the others that take values; Inc's, Dec's, SetLength's and Delete's but their variable;
    /// Str's value. Assigned, Addr, SizeOf and the routines of variables and types take it as it is.
    /// </summary>
    static bool CallsArgument(Intrinsic intrinsic, int index) => intrinsic switch
    {
        Intrinsic.Abs or Intrinsic.ArcTan or Intrinsic.Chr or Intrinsic.Concat or Intrinsic.Copy or Intrinsic.Cos or Intrinsic.Exp or Intrinsic.Frac
            or Intrinsic.Hi or Intrinsic.Int or Intrinsic.Length or Intrinsic.Ln or Intrinsic.Lo or Intrinsic.Odd or Intrinsic.Ord
            or Intrinsic.Pos or Intrinsic.Pred or Intrinsic.Round or Intrinsic.Sin or Intrinsic.Sqr or Intrinsic.Sqrt or Intrinsic.Succ or Intrinsic.Swap
            or Intrinsic.Trunc or Intrinsic.UpCase or Intrinsic.Write or Intrinsic.WriteLn or Intrinsic.Exit or Intrinsic.Halt or Intrinsic.RunError
            or Intrinsic.Assert => true,
        Intrinsic.Inc or Intrinsic.Dec or Intrinsic.SetLength or Intrinsic.Delete => index > 0,
        Intrinsic.Str => index == 0,
        _ => false,
    };

    /// <summary>
    /// A condition of if, while or repeat: a Boolean (E2012; a procedure's call too, and E2035 for a call without its arguments,
    /// ProcedureValueOf). A Boolean typecast's constant holds where the ordinal it keeps is not 0 (BooleanCastOrdinal: if
    /// Boolean(256) runs its statement, while Boolean(5) or False loops), as dcc64 37.0 tests it (TO-DO-PAS "Native Pascal: A
    /// Boolean Typecast of a Constant in Conditions, not, and, Succ and Integer Casts, as dcc64"; PascalCompilation.GetKeptCondition).
    /// </summary>
    void BindCondition(ExpressionSyntax condition, Scope scope)
    {
        UnderTypedPointers(SettingsAfter(condition), () => CheckCondition(condition, Called(condition, BindExpression(condition, scope)), After(condition)));
        if (compilation.GetConstantValue(condition) is bool && BooleanCastOrdinal(condition) is { } kept) compilation.RecordKeptCondition(condition, kept != 0);
    }

    /// <summary>
    /// A condition as bound (BindCondition), its errors where dcc64 37.0's reading has got to, the token after it (then, do,
    /// ;; end), TO-DO-PAS "Native Pascal: An Expression's Error on the Line of the Token After It"; none for a call ended
    /// at that token (EndedCallAt: if Take1(1 then), whose syntax error there comes first, as dcc64 37.0 reads it (TO-DO-PAS
    /// "Native Pascal: The Parser Reading On as dcc64 After a Call Ended Early, and Item 38's Older Cases", its probes); none
    /// for a System routine's call ended at a forced comma, the whole condition, which AfterForcedComma checks where dcc64's
    /// reading has got to after the comma (TO-DO-PAS "Native Pascal: What dcc64 Reads After a System Routine's Extra
    /// Argument", its probes).
    /// </summary>
    void CheckCondition(ExpressionSyntax condition, ExpressionInfo info, ReadingPosition end)
    {
        if (WithoutParentheses(condition) is InvocationExpressionSyntax call && EndedCallAt(call) is not null) return;
        if (condition is InvocationExpressionSyntax ended && ForcedCommaAfter(ended) is not null) return;
        // Nor for one that holds such a call in another's arguments or in brackets, read on by CommaReadOn (if F(Length(S,
        // 'x')) then: E2010 'Integer' and 'Char', E2012 at the parenthesis after F's, none at F; TO-DO-PAS "Native Pascal: An
        // Extra Argument in Brackets, a Variant Part's Field Type Before a Parenthesis, and E2005 or E2124, as dcc64").
        if (commaRead.Count > 0 && HoldsCommaRead(condition)) return;
        if (ProcedureValueOf(condition, info) is not ProcedureValue.None and var procedure)
        {
            Reading(end, () => Report(condition, procedure == ProcedureValue.NotEnough ? NotEnoughError(condition, info) : BindingErrors.BooleanRequired));
            return;
        }
        if (info.IsError || IsOpenType(info.Type) || info.IsType) return;
        if (TypeRelations.Root(info.Type!).TypeKind is TypeKind.Boolean or TypeKind.Variant) return;
        Reading(end, () => Report(condition, BindingErrors.BooleanRequired));
    }
}

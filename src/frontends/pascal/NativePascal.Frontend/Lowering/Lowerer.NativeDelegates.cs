// Calls through what GetProcAddress gives (TO-DO-PAS "Native Pascal: Calls Through GetProcAddress"): a Pointer cast to a
// plain procedural type (neither a method pointer nor a method reference), TAdd(GetProcAddress(H, 'Add')), or given to a
// procedural variable by @F := P, is HNIR's Convert of the pointer to the type's delegate, which the platform makes a
// delegate that calls the code at the address in Windows x64's convention (TO-DO "Platform: Delegates of Native Code"),
// its parameters and result as an external routine's; nil gives nil. Such a delegate passes primitives and pointers by
// value and anything by reference, and returns a primitive, a pointer or nothing. A type of other parameters or results
// (TO-DO-PAS "Native Pascal: Code Pointers of Record Parameters" and "Native Pascal: The Address of a Routine of Strings
// and Interfaces") is DelegateOf an adapter on the code, $native.<type>.<native type>, which calls the code through the
// platform's delegate of the parameters as Delphi's Win64 code passes them (Lowerer.RoutineAddresses.cs' NativeParameter
// and NativeResult: a record of uncounted values of 1, 2, 4 or 8 bytes as the integer of its bytes, of another size and a
// [Ref] one by its address, as an external routine's call passes them; an object, a string, a dynamic array, a reference to
// a routine or a COM interface as its one pointer; a plain procedural value as the code it holds (CodeParameters, PlainCode;
// TO-DO-PAS "Native Pascal: A Routine's Address Taking a Routine's Code for a Plain Procedural Parameter, as Delphi"), which a
// routine's thunk makes the delegate of; a record holding counted references,
// a Native Pascal interface, a method pointer or a variant by its copy's address) and takes the result as it is, as the
// integer of its bytes, or from where a hidden first parameter points, as a routine's thunk passes them, so that a
// routine of npas's called through its address is given what its thunk reads. A type of a parameter or result that
// NativeParameter or NativeResult does not pass is refused.
// In a template, a pointer cast to a generic procedural type of its type parameters (TPick<T>(Code)), or given to a variable of
// one by @F := P or F := P (TO-DO-PAS "Native Pascal: A Pointer Cast to a Generic Procedural Type and a Method's Code Compared,
// in Templates"; the generics draft, Documents/architecture/generics-v1-draft.md, section 12.10, item 10), is DelegateOf the
// type's adapter template on the code, $native.<type>.open(…), which the platform's pass instantiates with each instance's
// arguments, as ATLAS DevTools agreed: the template chooses each parameter's and the result's passing by the type facts the pass
// folds (TypeFact Form, Kind and Managed) and by SizeOf, as NativeParameter and NativeResult choose it for the closed type
// (NativeTemplateAdapter). Its type parameters' arguments are plain ones (Lowerer.Templates.cs' madeParameters), whose values the
// adapter passes as their bits or their address; any other instance stays the frontend's, with the closed adapter.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The adapters of delegates of native code made, by name (NativeAdapter).</summary>
    readonly HashSet<string> nativeAdapters = [];

    const string InterfaceBitsName = "$InterfaceBits";

    /// <summary>
    /// Two raw pointer words holding a Native Pascal interface reference's 16 bytes without counting them: used by
    /// NativePassedArgument so passing an interface's address to native code does not expose the parameter as writable and
    /// make LNIR retain and release it (TO-DO-PAS "Native Pascal: An Interface Argument Through a Typecast to a Procedural
    /// Type and a reference to Variable Given a Plain Routine, Counted as dcc64's").
    /// </summary>
    StructType InterfaceBitsType()
    {
        if (!structs.ContainsKey(InterfaceBitsName))
            structs[InterfaceBitsName] = new StructDef(InterfaceBitsName, [new Field("W0", VoidPointer), new Field("W1", VoidPointer)]);
        return new StructType(InterfaceBitsName);
    }

    /// <summary>
    /// A parameter given to native code by an adapter (NativeAdapter, NativeTemplateCall): a non-COM interface passed by
    /// address is copied through an uncounted $InterfaceBits local so its parameter's address never escapes into the opaque
    /// Invoke call, keeping the parameter borrowed as dcc64 37.0 passes it; any other parameter as NativeArgument passes it.
    /// </summary>
    Expr NativePassedArgument(Expr place, HType type, HType passed)
    {
        if (type is InterfaceType iface && !comNames.Contains(iface.Name) && passed is PointerType { Element: var element } && element == type)
        {
            var bits = InterfaceBitsType();
            var copy = new LocalRef(Temporary("intf", bits));
            return new Sequence([new Assign(copy, new Deref(new H.Convert(new H.AddressOf(place), new PointerType(bits))))],
                new H.Convert(new H.AddressOf(copy), passed));
        }
        return NativeArgument(place, type, passed);
    }

    /// <summary>Whether a type is a plain procedural type, whose values a pointer to native code converts to.</summary>
    static bool IsPlainProcedural(TypeSymbol? type) =>
        type is not null && TypeRelations.Root(type) is { TypeKind: TypeKind.Procedural, IsMethodPointer: false, IsReference: false };

    /// <summary>
    /// A pointer to native code as a value of a plain procedural type: the delegate that calls it, the platform's delegate of
    /// native code where the type's parameters and result are passed as they are, else DelegateOf the type's adapter on the
    /// code (nil for nil); refused where the type's parameters or result cannot be passed to native code. In a template, a
    /// generic procedural type of its type parameters is DelegateOf the type's adapter template (TemplateNativeDelegate).
    /// </summary>
    Expr NativeDelegate(Expr pointer, TypeSymbol procedural, SyntaxNode at)
    {
        if (Lower(procedural, at) is not DelegateType type) return Refused(at, "a pointer as this procedural type");
        if (template is not null && MadeOfTypeParameter(procedural, 0)) return TemplateNativeDelegate(pointer, procedural, type, at);
        // A generic procedural type's parameter passed in place where in memory as the platform's pass resolves it (Lowerer.Procedural.cs'
        // Resolved), the adapter's, a delegate of native code of such a type being refused before the pass (NCP0043).
        var resolved = Resolved(type);
        if (NativeSignature(procedural, resolved) is not { } native)
            return Refused(at, "a pointer as a procedural type whose parameters or result the system cannot pass");
        var code = new H.Convert(pointer, CodePointer);
        if (native.Equals(type)) return new H.Convert(code, type) { Span = SpanOf(at) };
        usesDelegateParts = true;
        var adapter = NativeAdapter(resolved, native, CodeParameters(procedural), at);
        return Once(code, CodePointer, held => new Conditional(new Binary(BinaryOp.Eq, held, NullConstant), new H.Convert(NullConstant, type),
            new DelegateOf(new FunctionCode(adapter), held, type)) { Span = SpanOf(at) });
    }

    /// <summary>
    /// The platform's delegate of native code that calls the code of a plain procedural type as Delphi's Win64 code calls it:
    /// a var or out parameter by reference; any other as NativeParameter passes it (an open array its elements' address and
    /// its High); the result as NativeResult passes it, as it is, as the integer of its bytes, or where a hidden first
    /// parameter points, nothing returned. The type's own delegate where it passes them as they are; null where a parameter
    /// or the result is not passed.
    /// </summary>
    DelegateType? NativeSignature(TypeSymbol procedural, DelegateType type)
    {
        if (TypeRelations.Root(procedural).Signature is not { } signature) return null;
        var parameters = ImmutableArray.CreateBuilder<HType>();
        var byRef = ImmutableArray.CreateBuilder<bool>();
        if (NativeResult(signature.ReturnType, type.Return) is not { } result) return null;
        var returns = result.Passed;
        if (result.Hidden)
        {
            parameters.Add(result.Passed);
            byRef.Add(false);
            returns = HType.Void;
        }
        int index = 0;
        foreach (var parameter in signature.Parameters)
        {
            // An untyped parameter's address and an open array's High as they are; an open array's elements' address as a pointer.
            bool open = parameter.Type is { } declared && (IsOpenArray(declared) || IsOpenString(parameter));
            for (int part = 0; part < (open ? 2 : 1); part++, index++)
            {
                var lowered = type.Parameters[index];
                bool reference = type.IsByRef(index);
                var passed = reference ? lowered : NativeParameter(parameter.Type is null || open ? null : parameter, lowered);
                if (passed is null) return null;
                parameters.Add(passed);
                byRef.Add(reference);
            }
        }
        return new DelegateType(parameters.ToImmutable(), returns)
        {
            ByRef = byRef.Contains(true) ? byRef.ToImmutable() : [],
            CallingConvention = NativeCallingConvention(signature),
        };
    }

    /// <summary>
    /// Which of a plain procedural type's delegate's parameters native code is given a routine's code for, as Delphi's Win64
    /// code gives it (Lowerer.RoutineAddresses.cs' TakesRoutineCode: one of a plain procedural type by value or const that
    /// native code calls), each place of the delegate's parameters (an open array's two) false or true; empty where none is.
    /// </summary>
    ImmutableArray<bool> CodeParameters(TypeSymbol procedural)
    {
        if (TypeRelations.Root(procedural).Signature is not { } signature || !signature.Parameters.Any(TakesRoutineCode)) return [];
        var codes = ImmutableArray.CreateBuilder<bool>();
        foreach (var parameter in signature.Parameters)
        {
            codes.Add(TakesRoutineCode(parameter));
            if (parameter.Type is { } declared && (IsOpenArray(declared) || IsOpenString(parameter))) codes.Add(false);
        }
        return codes.ToImmutable();
    }

    /// <summary>
    /// $native.&lt;type&gt;.&lt;native type&gt;(code, parameters…), the function a delegate of a procedural type of native code calls
    /// on the code (NativeDelegate): the code called through the platform's delegate of native code of the native signature
    /// (NativeSignature), each parameter given as it passes it (NativeArgument: its value, its address, or the integer of its
    /// bytes, a reference's among them), a plain procedural one native code takes a routine's code for (codes,
    /// CodeParameters) the code it holds, as @P gives it (Lowerer.Procedural.cs' PlainCode: a routine's address, the code a
    /// value made of native code holds, nil for nil), as Delphi's Win64 code passes it (TO-DO-PAS "Native Pascal: A
    /// Routine's Address Taking a Routine's Code for a Plain Procedural Parameter, as Delphi"), and the result returned, as
    /// it is, from its bits, or from where the hidden first parameter pointed, a local of the adapter's. Named by its two
    /// delegate types and, where it passes a code, the places of the codes, which make its body, so that a unit's .nlib and
    /// the program make one alike and the platform's join keeps one (Lowerer.Libraries.cs' LibraryParts).
    /// </summary>
    string NativeAdapter(DelegateType type, DelegateType native, ImmutableArray<bool> codes, SyntaxNode at)
    {
        var name = "$native." + type + "." + native + (codes.IsEmpty ? "" : ".codes" + string.Concat(codes.Select(code => code ? '1' : '0')));
        if (!nativeAdapters.Add(name)) return name;
        var outer = current;
        current = new FunctionContext(null);
        try
        {
            var parameters = ImmutableArray.CreateBuilder<Parameter>();
            var arguments = ImmutableArray.CreateBuilder<Expr>();
            parameters.Add(new Parameter("code", CodePointer));
            bool hidden = native.Parameters.Length > type.Parameters.Length;
            string? result = hidden || type.Return is not VoidType && native.Return != type.Return ? current.AddLocal("result$", type.Return) : null;
            if (hidden) arguments.Add(new H.AddressOf(new LocalRef(result!)));
            for (int i = 0; i < type.Parameters.Length; i++)
            {
                var parameter = "p" + i;
                parameters.Add(new Parameter(parameter, type.Parameters[i]) { ByRef = type.IsByRef(i) });
                var passed = native.Parameters[i + (hidden ? 1 : 0)];
                arguments.Add(type.IsByRef(i) ? new ParamRef(parameter)
                    : !codes.IsEmpty && codes[i] ? new H.Convert(PlainCode(new ParamRef(parameter), type.Parameters[i], at), CodePointer)
                    : NativePassedArgument(new ParamRef(parameter), type.Parameters[i], passed));
            }
            var call = new Invoke(new H.Convert(new ParamRef("code"), native), arguments.ToImmutable());
            var body = ImmutableArray.CreateBuilder<Stmt>();
            if (type.Return is VoidType) body.Add(new ExprStmt(call));
            else if (hidden)
            {
                body.Add(new ExprStmt(call));
                body.Add(new Return(new LocalRef(result!)));
            }
            else if (result is not null)
            {
                body.Add(new Assign(new Deref(new H.Convert(new H.AddressOf(new LocalRef(result)), new PointerType(native.Return))), call));
                body.Add(new Return(new LocalRef(result)));
            }
            else body.Add(new Return(call));
            functions.Add(new Function(name, FunctionKind.Static, null, parameters.ToImmutable(), type.Return, [.. current.Locals], new H.Block(body.ToImmutable())));
            return name;
        }
        finally
        {
            current = outer;
        }
    }

    /// <summary>
    /// In a template, a pointer to native code as a value of a generic procedural type of its type parameters (TPick&lt;T&gt;(Code),
    /// @F := Code; NativeCastFits): DelegateOf the type's adapter template on the code (NativeTemplateAdapter), named with the
    /// template's own type parameters, which the platform's pass instantiates with each instance's arguments; nil for nil.
    /// Refused where the type is not one NativeCastFits takes, which the template's check keeps out (Lowerer.Templates.cs).
    /// </summary>
    Expr TemplateNativeDelegate(Expr pointer, TypeSymbol procedural, DelegateType type, SyntaxNode at)
    {
        if (!NativeCastFits(procedural) || NativeTemplateAdapter(procedural, type) is not { } adapter)
            return Refused(at, "a pointer as a generic procedural type whose parameters or result the system cannot pass");
        usesDelegateParts = true;
        var code = new H.Convert(pointer, CodePointer);
        return Once(code, CodePointer, held => new Conditional(new Binary(BinaryOp.Eq, held, NullConstant), new H.Convert(NullConstant, type),
            new DelegateOf(new FunctionCode(adapter.Name) { TypeArguments = adapter.TypeArguments }, held, type)) { Span = SpanOf(at) });
    }

    /// <summary>
    /// Whether a template's pointer to native code given to a generic procedural type (TPick&lt;T&gt;(Code), @F := Code) has an adapter
    /// template (NativeTemplateAdapter): a plain procedural type a template lowers (Lowerer.Templates.cs' TemplateProcedural), its
    /// parameters var, out or [Ref], or by value or const of its type parameters or of closed types native code passes
    /// (NativeParameter), none a plain procedural one native code is given a routine's code for (CodeParameters), its result of a
    /// type parameter or of a closed type native code returns (NativeResult), and no more than three type parameters among its
    /// parameters by value or const and its result, whose floating-point forms make the native signatures the adapter chooses among.
    /// </summary>
    bool NativeCastFits(TypeSymbol procedural) =>
        IsPlainProcedural(procedural) && TemplateProcedural(procedural) && TypeRelations.Root(procedural).Signature is { } signature
        && CodeParameters(procedural).IsEmpty && NativeTypeParameters(signature) is { Count: <= 3 };

    /// <summary>
    /// The type parameters of a generic procedural type's signature that native code is given values of or returns
    /// (NativeCastFits), by name, in their order: its parameters' by value or const and its result's; null where a parameter or the
    /// result of a closed type is one native code does not pass (NativeParameter, NativeResult), or a parameter is untyped.
    /// </summary>
    List<string>? NativeTypeParameters(RoutineSymbol signature)
    {
        var names = new List<string>();
        void Add(string name)
        {
            if (!names.Contains(name, StringComparer.OrdinalIgnoreCase)) names.Add(name);
        }
        foreach (var parameter in signature.Parameters)
        {
            if (parameter.Type is not { } typed) return null;
            if (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out || IsRefParameter(parameter)) continue;
            if (typed.TypeKind == TypeKind.TypeParameter) Add(typed.Name);
            else if (NativeParameter(parameter, Lower(typed, parameter.Declaration)) is null) return null;
        }
        if (signature.ReturnType is { } returns)
        {
            if (returns.TypeKind == TypeKind.TypeParameter) Add(returns.Name);
            else if (NativeResult(returns, Lower(returns, signature.Declaration)) is null) return null;
        }
        return names;
    }

    /// <summary>How a template's adapter passes a value of a type parameter (NativeTemplateAdapter): a word of an integer register, a Single or a Double.</summary>
    enum NativeForm { Word, Single, Double }

    /// <summary>
    /// $native.&lt;type&gt;.open(…), the adapter template a delegate of native code of a generic procedural type of a template's type
    /// parameters calls on the code (TemplateNativeDelegate), with those type parameters, made once by its name: for each choice of
    /// floating-point forms of its type parameters (a Single, a Double, any other), which the platform's pass keeps where the
    /// instance's arguments' TypeFact(Form) give it, the code called through the platform's delegate of native code of that choice's
    /// signature, as NativeParameter and NativeResult pass the closed type (NativeTemplateCall). A parameter var, out or [Ref] goes as
    /// its address; one by value or const of a type parameter as a Single, a Double, or a word holding its bits or its address
    /// (NativeWord); one of a closed type as NativeParameter passes it; the result likewise, as it is, from the word or where a
    /// hidden first parameter points, a local of the adapter's. Its parameters are the delegate type's, flagged where its are, so
    /// that the pass resolves both by its rule. Named by the delegate type, how each parameter and the result go to native code,
    /// and the convention, which make its body. Null where the signature is not one NativeTypeParameters takes.
    /// </summary>
    (string Name, ImmutableArray<HType> TypeArguments)? NativeTemplateAdapter(TypeSymbol procedural, DelegateType type)
    {
        if (TypeRelations.Root(procedural).Signature is not { } signature || NativeTypeParameters(signature) is not { } floats) return null;
        bool system = SystemConvention(signature);
        // The adapter's type parameters: the template's own the delegate type names, in their order.
        var typeParameters = new List<TypeParameterType>();
        foreach (var part in type.Parameters.Append(type.Return))
            if (part is TypeParameterType open && !typeParameters.Contains(open)) typeParameters.Add(open);
        var passing = new List<string>();
        for (int i = 0; i < type.Parameters.Length; i++)
            passing.Add(type.IsByRef(i) ? "ref" : type.Parameters[i] is TypeParameterType ? (type.IsInPlace(i) ? "const" : "value")
                : NativeParameter(signature.Parameters[i], type.Parameters[i])?.ToString() ?? "?");
        passing.Add(type.Return is VoidType or TypeParameterType ? type.Return.ToString()
            : NativeResult(signature.ReturnType, type.Return) is { } closed ? closed.Passed + (closed.Hidden ? " hidden" : "") : "?");
        var name = "$native." + type + ".open(" + string.Join(", ", passing) + ")" + (system ? ".system" : "");
        var arguments = ImmutableArray.CreateRange(typeParameters.Select(open => (HType)open));
        if (!nativeAdapters.Add(name)) return (name, arguments);
        var outer = current;
        current = new FunctionContext(null);
        try
        {
            var parameters = ImmutableArray.CreateBuilder<Parameter>();
            parameters.Add(new Parameter("code", CodePointer));
            for (int i = 0; i < type.Parameters.Length; i++)
                parameters.Add(new Parameter("p" + i, type.Parameters[i]) { ByRef = type.IsByRef(i), InPlaceWhereInMemory = type.IsInPlace(i) });
            string? result = type.Return is VoidType ? null : current.AddLocal("result$", type.Return);
            var openOf = floats.Select(name => typeParameters.First(open => open.Name.Equals(name, StringComparison.OrdinalIgnoreCase))).ToList();
            var body = ImmutableArray.CreateBuilder<Stmt>();
            int choices = 1;
            for (int k = 0; k < openOf.Count; k++) choices *= 3;
            for (int choice = 0; choice < choices; choice++)
            {
                var forms = new Dictionary<string, NativeForm>(StringComparer.OrdinalIgnoreCase);
                Expr? condition = null;
                for (int k = 0, rest = choice; k < openOf.Count; k++, rest /= 3)
                {
                    var form = (NativeForm)(rest % 3);
                    forms[openOf[k].Name] = form;
                    Expr single = FormFact(openOf[k], TypeForms.Primitive + (int)PrimitiveKind.F32), real = FormFact(openOf[k], TypeForms.Primitive + (int)PrimitiveKind.F64);
                    Expr test = form switch { NativeForm.Single => single, NativeForm.Double => real, _ => Not(new Binary(BinaryOp.LogicalOr, single, real)) };
                    condition = condition is null ? test : new Binary(BinaryOp.LogicalAnd, condition, test);
                }
                var call = NativeTemplateCall(type, signature, forms, result, system);
                if (condition is null) body.AddRange(call);
                else body.Add(new If(condition, new H.Block(call), null));
            }
            if (result is not null) body.Add(new Return(new LocalRef(result)));
            functions.Add(new Function(name, FunctionKind.Static, null, parameters.ToImmutable(), type.Return, [.. current.Locals], new H.Block(body.ToImmutable()))
            {
                TypeParameters = [.. typeParameters.Select(open => new TypeParameterDef(open.Name))],
            });
            return (name, arguments);
        }
        finally
        {
            current = outer;
        }
    }

    /// <summary>
    /// An adapter template's call of the code for one choice of its type parameters' floating-point forms (NativeTemplateAdapter):
    /// each parameter given as it goes (var, out and [Ref] ones as their address; one of a type parameter as a Single, a Double or a
    /// word, NativeWord; one of a closed type as NativeParameter passes it), and the result taken as NativeResult returns it: of a
    /// type parameter as a Single, a Double, from a word (a primitive, a pointer, a class, a struct of 1, 2, 4 or 8 bytes whose
    /// release runs no code), else where a hidden first parameter points, chosen by its size where it is a struct.
    /// </summary>
    ImmutableArray<Stmt> NativeTemplateCall(DelegateType type, RoutineSymbol signature, Dictionary<string, NativeForm> forms, string? result, bool system)
    {
        var slots = new List<HType>();
        var arguments = new List<Expr>();
        for (int i = 0; i < type.Parameters.Length; i++)
        {
            var place = new ParamRef("p" + i);
            if (type.IsByRef(i))
            {
                slots.Add(CodePointer);
                arguments.Add(new H.Convert(new H.AddressOf(place), CodePointer));
            }
            else if (type.Parameters[i] is TypeParameterType open)
                switch (forms[open.Name])
                {
                    case NativeForm.Single:
                        slots.Add(HType.F32);
                        arguments.Add(ReadAs(place, HType.F32));
                        break;
                    case NativeForm.Double:
                        slots.Add(HType.F64);
                        arguments.Add(ReadAs(place, HType.F64));
                        break;
                    default:
                        slots.Add(HType.U64);
                        arguments.Add(NativeWord(place, open, constant: type.IsInPlace(i) && !system));
                        break;
                }
            else
            {
                var passed = NativeParameter(signature.Parameters[i], type.Parameters[i])!;
                slots.Add(passed);
                arguments.Add(NativePassedArgument(place, type.Parameters[i], passed));
            }
        }
        Expr Called(HType returns, bool hidden)
        {
            var natives = ImmutableArray.CreateBuilder<HType>();
            var given = ImmutableArray.CreateBuilder<Expr>();
            if (hidden)
            {
                natives.Add(CodePointer);
                given.Add(new H.Convert(new H.AddressOf(new LocalRef(result!)), CodePointer));
            }
            natives.AddRange(slots);
            given.AddRange(arguments);
            return new Invoke(new H.Convert(new ParamRef("code"), new DelegateType(natives.ToImmutable(), returns) { CallingConvention = NativeCallingConvention(signature) }), given.ToImmutable());
        }
        if (type.Return is VoidType) return [new ExprStmt(Called(HType.Void, false))];
        var resultPlace = new LocalRef(result!);
        if (type.Return is TypeParameterType returned)
        {
            switch (forms[returned.Name])
            {
                case NativeForm.Single:
                    return [new Assign(new Deref(new H.Convert(new H.AddressOf(resultPlace), new PointerType(HType.F32))), Called(HType.F32, false))];
                case NativeForm.Double:
                    return [new Assign(new Deref(new H.Convert(new H.AddressOf(resultPlace), new PointerType(HType.F64))), Called(HType.F64, false))];
            }
            // From the word: its bytes the result's; a struct of another size or whose release runs code where a hidden first parameter points.
            var bits = current.AddLocal("bits$", HType.U64);
            H.Block Word() => new H.Block([new Assign(new LocalRef(bits), Called(HType.U64, false)),
                new Assign(resultPlace, new Deref(new H.Convert(new H.AddressOf(new LocalRef(bits)), new PointerType(returned))))]);
            var hidden = new H.Block([new ExprStmt(Called(HType.Void, true))]);
            var elsewhere = new Binary(BinaryOp.LogicalOr, Fact(TypeFactKind.Managed, returned), Not(InWord(returned)));
            return [new If(FormFact(returned, TypeForms.Struct), new H.Block([new If(elsewhere, hidden, Word())]), Word())];
        }
        var native = NativeResult(signature.ReturnType, type.Return)!.Value;
        if (native.Hidden) return [new ExprStmt(Called(HType.Void, true))];
        if (native.Passed == type.Return) return [new Assign(resultPlace, Called(native.Passed, false))];
        return [new Assign(new Deref(new H.Convert(new H.AddressOf(resultPlace), new PointerType(native.Passed))), Called(native.Passed, false))];
    }

    /// <summary>A place's bits read as another type's, from its address.</summary>
    static Expr ReadAs(Expr place, HType type) => new Deref(new H.Convert(new H.AddressOf(place), new PointerType(type)));

    /// <summary>Whether a type parameter's argument is of 1, 2, 4 or 8 bytes, which Windows x64 passes in a register: SizeOf, which the platform's pass does not fold in a condition, so a constant of each instance.</summary>
    static Expr InWord(TypeParameterType open)
    {
        Expr Is(int size) => new Binary(BinaryOp.Eq, new H.SizeOf(open), new Const(size, HType.I32));
        return new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.LogicalOr, Is(1), Is(2)), new Binary(BinaryOp.LogicalOr, Is(4), Is(8)));
    }

    /// <summary>
    /// The word an adapter template gives native code for a parameter by value or const of a type parameter whose argument is not
    /// a Single or a Double, as NativeParameter passes the closed type: the address of a struct whose release runs code or of
    /// another size than 1, 2, 4 and 8 bytes, of a const record or static array of 8 bytes and of a const set of 8 bytes (TypeFact
    /// Kind, Pascal's tkRecord, tkArray, tkSet), which dcc64 37.0 passes as the caller's variable (Lowerer.ConstReferences.cs'
    /// ConstByReference; constant, false in the system's convention); else its bits, its SizeOf bytes zero-extended (an ordinal, a
    /// pointer, a class, a Currency, a Comp, a short string or a record of 1, 2, 4 or 8 bytes).
    /// </summary>
    Expr NativeWord(Expr place, TypeParameterType open, bool constant)
    {
        Expr Address() => new H.Convert(new H.AddressOf(place), HType.U64);
        Expr Is(int size) => new Binary(BinaryOp.Eq, new H.SizeOf(open), new Const(size, HType.I32));
        Expr Bits() => new Conditional(Is(1), new H.Convert(ReadAs(place, HType.U8), HType.U64), new Conditional(Is(2), new H.Convert(ReadAs(place, HType.U16), HType.U64),
            new Conditional(Is(4), new H.Convert(ReadAs(place, HType.U32), HType.U64), ReadAs(place, HType.U64))));
        Expr structAddressed = new Binary(BinaryOp.LogicalOr, Fact(TypeFactKind.Managed, open), Not(InWord(open)));
        if (!constant) return new Conditional(FormFact(open, TypeForms.Struct), new Conditional(structAddressed, Address(), Bits()), Bits());
        var recordOf8 = new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.LogicalOr, KindFact(open, "tkRecord"), KindFact(open, "tkArray")), Is(8));
        var setOf8 = new Binary(BinaryOp.LogicalAnd, KindFact(open, "tkSet"), FormFact(open, TypeForms.Primitive + (int)PrimitiveKind.U64));
        return new Conditional(FormFact(open, TypeForms.Struct), new Conditional(new Binary(BinaryOp.LogicalOr, structAddressed, recordOf8), Address(), Bits()),
            new Conditional(setOf8, Address(), Bits()));
    }

    /// <summary>@F := P of a plain procedural variable F: F given the delegate that calls the code P points to; null for another assignment.</summary>
    Stmt? AssignRoutineAddress(AssignmentStatementSyntax assignment)
    {
        if (assignment.Target is not AddressOfExpressionSyntax { Operand: var operand } || TypeOf(operand) is not { } procedural || !IsPlainProcedural(procedural)) return null;
        var pointer = LowerTo(assignment.Value, SystemType("Pointer"));
        return new Assign(Place(operand), NativeDelegate(pointer, procedural, assignment)) { Span = SpanOf(assignment) };
    }
}

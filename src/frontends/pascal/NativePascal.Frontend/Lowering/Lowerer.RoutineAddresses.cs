// A routine's address as a pointer (TO-DO-PAS "Native Pascal: A Routine's Address as a Pointer"): @Routine and
// Addr(Routine), a native function the system can call back, a callback of Windows' (EnumSystemCodePagesW, CreateThread's
// start, a sort's comparison, EnumFonts' of const records). HNIR's FunctionAddress is of a static, non-generic function
// whose parameters and result are integers, reals or pointers, which Windows x64's convention passes (a real in its XMM
// register), and which nothing thrown leaves, so the address is a thunk's, $address.<the routine's function>, one per
// routine: it takes the routine's parameters as Delphi's code and Windows pass them, calls the routine, and ends the
// program where an exception leaves it, as an exception the main block does not handle ends it (the program's
// unhandled-exception handler, then _Halt with its exit code). As dcc64 37.0 passes them (TO-DO-PAS "Native Pascal: The
// Address of a Routine of Record and Real Parameters" and "Native Pascal: The Address of a Routine of Strings and
// Interfaces", their probes; NativeParameter and NativeResult): a var or out parameter, and one the routine takes as the
// caller's variable (one declared [Ref], const [Ref], [Ref] const or [Ref] alone, whatever its type, a const record of more
// than 8 bytes and the others Lowerer.ConstReferences.cs names), as its place's address; an object, a string, a dynamic array, a
// reference to a routine and a COM interface as the one pointer that is the value; a plain procedural value as a routine's code,
// which the thunk makes the delegate of (ThunkTakesCode, Lowerer.CodePointers.cs' CodeDelegate; TO-DO-PAS "Native Pascal: A
// Routine's Address Taking a Routine's Code for a Plain Procedural Parameter, as Delphi"); a record, a static
// array, a set held in a struct, a Currency, a Comp or a Real48 of uncounted values by value or const as the integer of
// its bytes where its size is 1, 2, 4 or 8 (a record of a Double too), else as the address of the caller's copy, which the
// routine copies, and so a record holding counted references (a managed record), a Native Pascal interface (16 bytes), a
// method pointer and a variant whatever their sizes; an open array as its elements' address and High; a result of such an
// uncounted record of 1, 2, 4 or 8 bytes as the integer of its bytes, a result of another record or of a counted type (a
// string, a dynamic array, an interface, a procedural value, a variant) where a hidden first parameter points, a place the
// caller made and the routine's result is assigned to, whose address the thunk returns. The values are Native Pascal's
// own, not Delphi's layouts: what npas's code makes on one side (Lowerer.NativeDelegates.cs' NativeAdapter) the thunk
// reads on the other. On Win64 Delphi's stdcall, cdecl and register are one convention, the system's. An external
// routine's thunk calls its function, the import or the function that passes its parameters to the import as Delphi
// passes them (Lowerer.Declarations.cs), as Delphi's import thunk jumps to the import, without a handler, since nothing
// Pascal raises leaves an import (TO-DO-PAS "Native Pascal: External Routines' Addresses"); it is never nil, as Delphi's
// is not, a delayed routine's included. A method pointer made of a TMethod whose code is a thunk would call the code in
// the platform's convention, the object first, which passes some parameters otherwise than the thunk takes them, and its
// caller would not see an exception that leaves the routine, which the thunk's handler ends the program for; for every
// routine whose address is taken (but an import's of parameters passed alike) a function of that convention,
// $method.<the routine's function> (MethodTwin), is recorded with the thunk in $init, and the method pointer calls it
// instead, which lets an exception go to its caller (TO-DO-PAS "Native Pascal: A TMethod's Code Given a Routine's Address
// Through a Pointer" and "Native Pascal: An Exception Through a TMethod's Code Given a Routine's Address"). A static
// method's address (@TFoo.SM, @O.SM, @TRec.SM) is a thunk as a routine's is, and a record's method's (@TRec.M) one that
// takes Self first, the record's address, before a hidden result's, as dcc64 37.0's code takes them, and whose
// $method.<function> takes the TMethod's data as Self (TO-DO-PAS "Native Pascal: A Static Class Method's and a Record
// Method's Address as a Pointer"), an object type's method's being its method pointer's code, <function>$method, so that
// TMethod(MP).Code of O.M is @TObj.M, as dcc64's (TO-DO-PAS "Native Pascal: @TObj.M Beside an Object's Method Pointer's
// Code"); a helper's static method's is a routine's thunk, and a record or type helper's method's
// one that takes Self first, the extended value's address, as a record's method's, as dcc64 37.0's code takes them (TO-DO-PAS
// "Native Pascal: A Helper's Method's Address as a Pointer"); a class's other methods' addresses are their code, a class
// helper's too (Lowerer.MethodPointers.cs). A generic record's method whose template takes Self has thunks that are templates
// of the record's type parameters, its address and its method pointers' code their instances at the record's, in a template of
// the record too, each instance recorded by a generic global's initializer (TemplateThunks; the generics draft's section 12.8;
// TO-DO-PAS "Native Pascal: Generic Records' Remaining Forms as Templates"); a static one's too, its plain procedural values
// delegates of its template whose code the initializer records with the address (TemplateDelegate; TO-DO-PAS "Native Pascal:
// A Generic Record's Static Method Named Other Than in a Call, in Templates"). Refused: an interface's method's address, a nested
// routine's, a generic routine's, and the address of a routine of System that is one of HNIR's operations ('$hnir').
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The thunks of the routines whose addresses are taken, by routine.</summary>
    readonly Dictionary<RoutineSymbol, string> routineAddresses = [];

    /// <summary>How a result goes between Pascal and native code (NativeResult): its type there, and whether a hidden first parameter points where it goes.</summary>
    readonly record struct NativeReturn(HType Passed, bool Hidden);

    /// <summary>@Routine or Addr(Routine): its thunk's address, of the type the binder gives the address.</summary>
    Expr RoutineAddress(RoutineSymbol routine, SyntaxNode at, TypeSymbol? addressType)
    {
        // A static method's, a record's method's and a record or type helper's method's are thunks as a routine's (a class's
        // other methods are their code, Lowerer.MethodPointers.cs' MethodAddress, a class helper's too); an interface's method
        // is refused.
        bool thunked = routine.Container is not TypeSymbol || routine.IsStatic || TakesSelf(routine);
        var refusal = !thunked ? "a method's address as a pointer"
            : routine.Container is RoutineSymbol ? "a nested routine's address"
            : routine.TypeParameters.Count > 0 ? "a generic routine's address"
            : routine.IsExternal && ExternalOf(routine) is ("$hnir", _) ? "the address of a routine that is one of the compiler's operations"
            : null;
        if (refusal is not null) return Refused(at, refusal);
        Expr address;
        // A generic record's method whose template's thunks are made (TemplateThunkOf): their address at the method's arguments.
        if (TemplateThunkOf(routine, at, address: true) is { } templated) address = templated;
        else if (ThunkOf(routine, at) is not { } thunk) return Refused(at, "the address of a routine whose parameters or result the system cannot pass");
        else address = new FunctionAddress(thunk) { Span = SpanOf(at) };
        return addressType is not null && Lower(addressType, at) is PointerType type && type != new PointerType(HType.Void) ? new H.Convert(address, type) : address;
    }

    /// <summary>The thunks of templates (TemplateThunks): a template's address thunk, its method twin (null for a static method whose first parameter no register holds), and the generic global whose initializer records them.</summary>
    readonly record struct TemplateThunk(string Address, string? Code, string Registration);

    /// <summary>The thunks of the templates whose addresses or method pointers are made (TemplateThunks), by definition; null where the system cannot pass them.</summary>
    readonly Dictionary<RoutineSymbol, TemplateThunk?> templateThunks = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// The initializers of the template thunks' registrations (TemplateThunks) and of templates' typed constants (Lowerer.
    /// GenericTypedConstants.cs' TemplateTypedConstant), data initializers after $init.
    /// </summary>
    readonly List<string> templateThunkInitializers = [];

    /// <summary>
    /// Whether a template's address and method pointers are its thunks' templates (TemplateThunks; TO-DO-PAS "Native Pascal:
    /// Generic Records' Remaining Forms as Templates"; Documents/architecture/generics-v1-draft.md, section 12.8): a generic
    /// record's method that takes Self, or a static one (TO-DO-PAS "Native Pascal: A Generic Record's Static Method Named Other
    /// Than in a Call, in Templates"), not generic itself, neither an operator nor a constructor, whose parameters and result
    /// are made of no type parameter, so that its thunks pass them as an instance's do (NativeParameter, NativeResult). Its
    /// closed instances' addresses, method pointers and plain procedural values are the same thunks' instances, so that
    /// TMethod(P).Code of a method pointer a template makes, and @F of a procedural value, is the instance's address, as
    /// dcc64 37.0's is.
    /// </summary>
    bool TemplateThunksFit(RoutineSymbol definition) =>
        RecordTemplateOwner(definition) is not null && definition.TypeParameters.Count == 0 && (TakesSelf(definition) || definition.IsStatic)
        && definition.RoutineKind is not (RoutineKind.Operator or RoutineKind.Constructor)
        && definition.Parameters.All(parameter => parameter.Type is not { } type || !MadeOfTypeParameter(type, 0))
        && (definition.ReturnType is not { } returnType || !MadeOfTypeParameter(returnType, 0));

    /// <summary>
    /// A template's thunks, made once, as a template's instance's are (ThunkOf) but of the template's type parameters
    /// (TemplateParametersOf): $address.&lt;the template's function&gt; (AddressThunk), $method.&lt;the template's function&gt;
    /// (MethodTwin), and $methodcode.&lt;the template's function&gt;, a generic global of them whose initializer, a data initializer after $init,
    /// records the thunk's instance with the twin's (System's _InitMethodCode), which the platform's pass lists for each
    /// instantiation of the global (the generics draft's sections 12.5 and 12.8); a static method's with the code of a delegate
    /// of the template's instance too (System's _InitDelegateCode), once the program records such codes (Lowerer.Procedural.cs'
    /// RecordsDelegateCodes, TemplateDelegateCodes), as a closed routine's in $init (RecordDelegateCode). Null where the system
    /// cannot pass the template's parameters or result. A template of another kind (a generic class's static method) takes
    /// them so too, with its own type parameters.
    /// </summary>
    TemplateThunk? TemplateThunks(RoutineSymbol definition, SyntaxNode at)
    {
        if (templateThunks.TryGetValue(definition, out var known)) return known;
        templateThunks[definition] = null;
        var typeParameters = ImmutableArray.CreateRange(TemplateParametersOf(definition).Select(parameter => TypeParameterDefOf(parameter, parameter.Declaration ?? definition.Declaration)));
        ImmutableArray<HType> arguments = [.. typeParameters.Select(parameter => (HType)new TypeParameterType(parameter.Name))];
        // Lowered as the template's body is, its type parameters HNIR's TypeParameterType; named by the template's function.
        var outer = (template, specialization);
        (template, specialization) = (definition, null);
        try
        {
            var name = FunctionOf(definition);
            if (AddressThunk(definition, at, name) is not { } address) return null;
            var code = MethodTwin(definition, at, name);
            if (TakesSelf(definition) && code is null)
            {
                functions.RemoveAll(f => f.Name == address);
                return null;
            }
            for (int i = functions.Count - 1; i >= 0; i--)
                if (functions[i].Name == address || code is not null && functions[i].Name == code)
                    functions[i] = functions[i] with { TypeParameters = typeParameters };
            var registration = "$methodcode." + name;
            var initializer = "$methodcode.init." + name;
            usesDelegateParts = true;
            ImmutableArray<Stmt> initBody = code is not null
                ? [new ExprStmt(SystemCall("_InitMethodCode", new FunctionAddress(address) { TypeArguments = arguments }, new FunctionCode(code) { TypeArguments = arguments }))]
                : [];
            functions.Add(new Function(initializer, FunctionKind.Static, null, [], HType.Void, [], new H.Block(initBody)) { TypeParameters = typeParameters, NoInline = true });
            globals.Add(new Global(registration, HType.Bool) { TypeParameters = typeParameters, Initializer = initializer });
            templateThunkInitializers.Add(initializer);
            // A static method's plain procedural value: its delegate's code recorded with the address, now or once the program
            // records such codes (TemplateDelegateCodes).
            if (!TakesSelf(definition))
            {
                var delegated = new MakeDelegate(name, null, DelegateOfSignature(definition, at)) { TypeArguments = arguments };
                templateDelegateCodes[initializer] = new ExprStmt(SystemCall("_InitDelegateCode", new FunctionAddress(address) { TypeArguments = arguments },
                    new DelegateCode(delegated)));
                if (RecordsDelegateCodes) TemplateDelegateCodes();
            }
            var made = new TemplateThunk(address, code, registration);
            templateThunks[definition] = made;
            return made;
        }
        finally
        {
            (template, specialization) = outer;
        }
    }

    /// <summary>The statements that record a static method's template's delegate code with its address (TemplateThunks), by its registration's initializer, until they are added to it.</summary>
    readonly Dictionary<string, Stmt> templateDelegateCodes = [];

    /// <summary>
    /// The registrations' initializers of static methods' template thunks (TemplateThunks) given the statement that records
    /// the delegate code of the template's instance with its address (System's _InitDelegateCode), once the program records
    /// such codes (Lowerer.Procedural.cs' RecordsDelegateCodes, TakeProceduralCodes), as a closed routine's are in $init.
    /// </summary>
    void TemplateDelegateCodes()
    {
        if (templateDelegateCodes.Count == 0) return;
        for (int i = 0; i < functions.Count; i++)
            if (templateDelegateCodes.Remove(functions[i].Name, out var recorded))
                functions[i] = functions[i] with { Body = new H.Block([.. functions[i].Body.Statements, recorded]) };
    }

    /// <summary>
    /// A delegate of a generic record's static method whose template's thunks are made (TemplateThunksFit; TO-DO-PAS "Native
    /// Pascal: A Generic Record's Static Method Named Other Than in a Call, in Templates"), in a template of the record and at a
    /// closed instance alike: a delegate of the template at the instance's type arguments, of a plain procedural type after
    /// naming the registration's global at them, whose initializer records the delegate's code with the thunk's address
    /// (TemplateThunks), so that @F is the instance's address, as dcc64 37.0 gives it; null for any other routine, and where
    /// the type's delegate is not the routine's own (own: Lowerer.Procedural.cs' StaticDelegate).
    /// </summary>
    Expr? TemplateDelegate(RoutineSymbol routine, DelegateType? own, HType type, TypeSymbol root, H.SourceSpan? span, SyntaxNode at)
    {
        if (own is not null || TakesSelf(routine) || TemplateDefinition(routine) is not { } definition || !TemplateThunksFit(definition)) return null;
        var arguments = TemplateArgumentsOf(routine, at);
        Expr made = new MakeDelegate(FunctionOf(routine), null, type) { Span = span, TypeArguments = arguments };
        if (!IsPlainProcedural(root) || TemplateThunks(definition, at) is not { } thunks) return made;
        var registered = new Assign(new GlobalRef(thunks.Registration) { TypeArguments = arguments }, new Const(true, HType.Bool)) { Span = span };
        return new Sequence([registered], made) { Span = span };
    }

    /// <summary>
    /// A routine's address (FunctionAddress) or its method pointer's code (FunctionCode) where its template's thunks are made
    /// (TemplateThunksFit, TemplateThunks): theirs at the instance's type arguments (TemplateArgumentsOf), the template's own
    /// in a template, after naming the registration's global at them, whose instance the platform's pass makes and records the
    /// two with; null for any other routine.
    /// </summary>
    Expr? TemplateThunkOf(RoutineSymbol routine, SyntaxNode at, bool address)
    {
        if (TemplateDefinition(routine) is not { } definition || !TemplateThunksFit(definition) || TemplateThunks(definition, at) is not { } thunks) return null;
        if (!address && thunks.Code is null) return null;
        var arguments = TemplateArgumentsOf(routine, at);
        var span = SpanOf(at);
        Expr code = address ? new FunctionAddress(thunks.Address) { TypeArguments = arguments, Span = span } : new FunctionCode(thunks.Code!) { TypeArguments = arguments, Span = span };
        var registered = new Assign(new GlobalRef(thunks.Registration) { TypeArguments = arguments }, new Const(true, HType.Bool)) { Span = span };
        return new Sequence([registered], code) { Span = span };
    }

    /// <summary>
    /// A routine's thunk, made once (AddressThunk), of a routine RoutineAddress takes; null where the system cannot pass its
    /// parameters or result.
    /// </summary>
    string? ThunkOf(RoutineSymbol routine, SyntaxNode at)
    {
        if (routineAddresses.TryGetValue(routine, out var known)) return known;
        // A routine given a routine's code for a parameter (ThunkTakesCode): the program takes procedural values' codes from
        // now on (Lowerer.Procedural.cs' TakeProceduralCodes, which the thunk's CodeDelegate and the method twin's PlainCode
        // call), which records the routines made procedural values and may make this thunk first.
        if (routine.Parameters.Any(parameter => ThunkTakesCode(routine, parameter)))
        {
            TakeProceduralCodes(at);
            if (routineAddresses.TryGetValue(routine, out known)) return known;
        }
        if (AddressThunk(routine, at) is not { } thunk) return null;
        routineAddresses[routine] = thunk;
        // The routine's function of the method pointer's convention, recorded with System in $init, which a method pointer
        // made of a TMethod whose code is the thunk calls instead: its parameters as a method's, an exception to the caller.
        if (MethodTwin(routine, at) is { } twin)
        {
            usesDelegateParts = true;
            initContext ??= new FunctionContext(null);
            initStatements.Add(new ExprStmt(SystemCall("_InitMethodCode", new FunctionAddress(thunk), new FunctionCode(twin))));
        }
        // The code of a plain procedural value of the routine, recorded with the address where the program takes such a
        // value's code (Lowerer.Procedural.cs).
        RecordDelegateCode(routine, at);
        return thunk;
    }

    /// <summary>
    /// Whether a routine's address takes a routine's code for a parameter, as Delphi's Win64 code takes it (TO-DO-PAS "Native
    /// Pascal: A Routine's Address Taking a Routine's Code for a Plain Procedural Parameter, as Delphi"): one of a plain
    /// procedural type by value or const, an external routine's whatever its type's parameters (its function takes the code,
    /// Lowerer.Declarations.cs' ExternalCode), another routine's where it is not declared [Ref] and native code calls a value
    /// of its type (NativeSignature), which the thunk makes the delegate of the code (Lowerer.CodePointers.cs' CodeDelegate);
    /// a delegate of native code passes such an argument's code (Lowerer.NativeDelegates.cs' NativeAdapter, CodeParameters).
    /// </summary>
    bool ThunkTakesCode(RoutineSymbol routine, ParameterSymbol parameter) =>
        parameter.Modifier is not (ParameterModifier.Var or ParameterModifier.Out) && IsRoutineCode(parameter.Type)
        && (routine.IsExternal || TakesRoutineCode(parameter));

    /// <summary>
    /// Whether a parameter of a plain procedural type, by value or const and not declared [Ref], is given a routine's code
    /// between Pascal and native code: where native code calls a value of its type (NativeSignature); a type of parameters or
    /// a result native code does not pass (a class reference's) goes as its delegate's one pointer, as NativeParameter passes it.
    /// </summary>
    bool TakesRoutineCode(ParameterSymbol parameter) =>
        parameter.Modifier is not (ParameterModifier.Var or ParameterModifier.Out) && IsRoutineCode(parameter.Type) && !PassedByReferenceAsDeclared(parameter)
        && Lower(parameter.Type!, parameter.Declaration) is DelegateType type && NativeSignature(parameter.Type!, Resolved(type)) is not null;

    /// <summary>Whether the system passes a value of an HNIR type as it is: an integer, a character, a Boolean, a real or a pointer.</summary>
    static bool PassedAsItIs(HType type) => type is PointerType or PrimitiveType;

    /// <summary>The integer of a value's bytes, as Windows x64 passes a struct of 1, 2, 4 or 8 bytes in a register; null for another size.</summary>
    static HType? RegisterBits(int? size) => size switch { 1 => HType.U8, 2 => HType.U16, 4 => HType.U32, 8 => HType.U64, _ => null };

    /// <summary>Whether a thunk passes a struct of a type as Windows x64 passes it, its bits or its address: not where its value holds counted references.</summary>
    bool PassedAsBytes(TypeSymbol type, HType lowered) => !IsManaged(type) && !HoldsCounted(lowered);

    /// <summary>
    /// How Delphi's Win64 code passes a parameter that is neither var nor out between Pascal and native code, as dcc64 37.0
    /// passes it (TO-DO-PAS "Native Pascal: The Address of a Routine of Record and Real Parameters", "Native Pascal: Code
    /// Pointers of Record Parameters" and "Native Pascal: The Address of a Routine of Strings and Interfaces", their probes):
    /// one the routine takes as the caller's variable (one declared [Ref], const [Ref], [Ref] const or [Ref] alone, whatever its
    /// type, a const record, static array or set of another size than 1, 2 or 4 bytes, of more than 8 in stdcall or cdecl, a
    /// const variant, method pointer or ShortString: PassedByReferenceAsDeclared, Lowerer.ConstReferences.cs, a generic procedural
    /// type's const parameter of its type parameter so too, whose delegate the platform passes by its rule) as the address of the
    /// caller's variable, its place, which the routine's function takes by reference; an integer, a
    /// character, a Boolean, a real or a pointer as it is; an object, a string, a dynamic array, a plain procedural value, a
    /// reference to a routine or a COM interface as the one pointer that is the value, Native Pascal's own; a record, a static
    /// array, a set held in a struct, a Currency, a Comp or a Real48 of uncounted values, by value or const, as the integer of
    /// its bytes where its size is 1, 2, 4 or 8, else as its address, a value one's the caller's copy's; a record holding
    /// counted references, a Native Pascal interface, a method pointer or a variant as its address whatever its size, as
    /// dcc64 passes a managed record, a method pointer or a variant. Null for another type. Thunks take it so (AddressThunk,
    /// NativeValue); external routines' functions (Lowerer.Declarations.cs' External) and delegates of native code
    /// (Lowerer.NativeDelegates.cs' NativeAdapter) give it so (NativeArgument); a plain procedural value both give and take
    /// as a routine's code where ThunkTakesCode and CodeParameters say, the pointer being the code then.
    /// </summary>
    HType? NativeParameter(ParameterSymbol? parameter, HType type) =>
        parameter is not null && PassedByReferenceAsDeclared(parameter) ? new PointerType(type)
        : PassedAsItIs(type) ? type
        : type is ClassType or StringType or ArrayType || type is DelegateType && !IsMethodPointerType(parameter?.Type)
            || type is InterfaceType && IsComInterface(parameter?.Type) ? CodePointer
        : type is StructType && (parameter?.Type is not { } declared || PassedAsBytes(declared, type)) && RegisterBits(parameter?.Type?.Size) is { } bits ? bits
        : type is StructType or InterfaceType or DelegateType ? new PointerType(type)
        : null;

    /// <summary>
    /// How a routine's result goes between Pascal and native code, as dcc64 37.0 returns it: nothing; an integer, a character,
    /// a Boolean, a real or a pointer as it is; an object as its pointer; a record of uncounted values of 1, 2, 4 or 8 bytes as
    /// the integer of its bytes; another record, a string, a dynamic array, an interface, a procedural value or a variant
    /// where a hidden first parameter points, a place the caller made (a plain procedural value too, which Delphi returns as
    /// its code, since Native Pascal's is counted). Null for another type.
    /// </summary>
    NativeReturn? NativeResult(TypeSymbol? type, HType returns) =>
        returns is VoidType || PassedAsItIs(returns) ? new NativeReturn(returns, false)
        : returns is ClassType ? new NativeReturn(CodePointer, false)
        : returns is StructType && type is not null && PassedAsBytes(type, returns) && RegisterBits(type.Size) is { } bits ? new NativeReturn(bits, false)
        : returns is StructType or StringType or ArrayType or InterfaceType or DelegateType ? new NativeReturn(new PointerType(returns), true)
        : null;

    /// <summary>A parameter's place given to native code as NativeParameter passes it: its value, its address, or the integer of its bytes (a reference's bits among them).</summary>
    static Expr NativeArgument(Expr place, HType type, HType passed) =>
        passed == type ? place
        : passed is PointerType { Element: var element } && element == type ? new H.AddressOf(place)
        : new Deref(new H.Convert(new H.AddressOf(place), new PointerType(passed)));

    /// <summary>What native code gave as NativeParameter passes it, as the parameter's value: itself, what its address points to, or the value of its bits.</summary>
    Expr NativeValue(Expr value, HType type, HType passed) =>
        passed == type ? value
        : passed is PointerType { Element: var element } && element == type ? new Deref(value)
        : Reinterpret(value, passed, type);

    /// <summary>Whether a routine's thunk calls an import, without a handler, since nothing Pascal raises leaves one (AddressThunk).</summary>
    bool IsImportThunk(RoutineSymbol routine) => routine.IsExternal && ExternalOf(routine).Library != "$coremath";

    /// <summary>
    /// Whether a method pointer, which calls its code in the platform's own convention, the object first (HNIR's DelegateOf,
    /// TNotifyEvent(M) of a TMethod), passes a routine's parameters after its first and takes its result as the routine's
    /// thunk takes them, the object in the first parameter's register: as they are, or as the one pointer that is the value,
    /// which the two conventions pass alike (integers, reals, pointers, objects, strings, dynamic arrays, plain procedural
    /// values, references to routines, COM interfaces, var and out parameters, open arrays). Not a record, a Native Pascal
    /// interface, a method pointer or a variant by value or const, a [Ref] parameter, a result of a record or one where a
    /// hidden parameter points, nor a parameter the thunk takes a routine's code for (ThunkTakesCode), where the method
    /// pointer passes its delegate.
    /// </summary>
    bool MethodPassesAsAddress(RoutineSymbol routine, SyntaxNode at)
    {
        // As it is, or as the one pointer that is the value, which the platform's convention passes alike.
        bool Alike(HType type, HType? passed) => passed == type || passed == CodePointer && type is not StructType;
        for (int i = 1; i < routine.Parameters.Count; i++)
        {
            var parameter = routine.Parameters[i];
            if (parameter.Type is null || IsOpenArray(parameter.Type) || parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out) continue;
            if (ThunkTakesCode(routine, parameter)) return false;
            var type = Lower(parameter.Type, at);
            if (!Alike(type, NativeParameter(parameter, type))) return false;
        }
        return routine.ReturnType is not { } returnType
            || Lower(returnType, at) is var returns && NativeResult(returnType, returns) is { Hidden: false } result && Alike(returns, result.Passed);
    }

    /// <summary>
    /// $method.&lt;the routine's function&gt;, the function a method pointer made of a TMethod calls in place of a routine's thunk
    /// where the TMethod's code is the routine's address: a static function of the method pointer's convention that takes
    /// the object first and the routine's other parameters as the routine's function takes them, and calls the routine's
    /// function, given the object as its first parameter as native code gives a routine's first parameter in its register
    /// (Delphi's method pointer gives the routine its object there), and the others as they came, so that the routine is
    /// given what a direct call gives it, as Delphi's method pointer calls it, and an exception that leaves it goes to the
    /// caller, as dcc64 37.0's does, where the thunk's handler ends the program (TO-DO-PAS "Native Pascal: An Exception
    /// Through a TMethod's Code Given a Routine's Address"). System's _InitMethodCode records it with the thunk, and
    /// Lowerer.MethodPointers.cs' DelegateOfMethod calls it for the thunk (_MethodCode). An object type's method's is its
    /// method pointer's code, &lt;function&gt;$method (Lowerer.Objects.cs' AddObjectThunks), which takes the object's address
    /// first as this function would, so that a method pointer of O.M and one made of @TObj.M and O's address are one, and
    /// TMethod(MP).Code of the first is @TObj.M (_RoutineCode), as dcc64 37.0's are (TO-DO-PAS "Native Pascal: @TObj.M
    /// Beside an Object's Method Pointer's Code"). Null for an import whose thunk, which has no handler, the method pointer
    /// passes the parameters and result alike (MethodPassesAsAddress), and where the first parameter is not one that a
    /// general register holds (a real, an open array). A template's is named by its template's name (TemplateThunks).
    /// </summary>
    string? MethodTwin(RoutineSymbol routine, SyntaxNode at, string? thunkName = null)
    {
        if (IsImportThunk(routine) && MethodPassesAsAddress(routine, at)) return null;
        if (IsObjectMethod(routine) && !IsObjectConstructor(routine)) return FunctionOf(routine) + "$method";
        var target = FunctionOf(routine);
        var outer = current;
        current = new FunctionContext(null);
        try
        {
            var parameters = ImmutableArray.CreateBuilder<Parameter>();
            var arguments = ImmutableArray.CreateBuilder<Expr>();
            parameters.Add(new Parameter("self$", CodePointer));
            Expr self = new ParamRef("self$");
            // A record's method: the object is its Self, the record's address, as dcc64 37.0's method pointer of a TMethod whose
            // code is @TRec.Method gives it the record its data points to; its parameters all the others.
            bool takesSelf = TakesSelf(routine);
            if (takesSelf) arguments.Add(new Deref(new H.Convert(self, new PointerType(Lower(RecordOwner(routine)!, at)))));
            for (int i = 0; i < routine.Parameters.Count; i++)
            {
                var parameter = routine.Parameters[i];
                var name = "p" + i;
                var type = parameter.Type is { } declared ? Lower(declared, at) : BytePointer;
                bool open = parameter.Type is { } typed && (IsOpenArray(typed) || IsOpenString(parameter));
                // By reference as the routine's function takes it: a var or out one, and one that is the caller's variable
                // (Lowerer.ConstReferences.cs), as the method pointer's delegate passes it too; a template's instance's passed in
                // place where in memory as Native Pascal's own passing of its type, which the method pointer's delegate has, its
                // place given to the template, which reads it as a value (TO-DO-PAS "Native Pascal: Template Routines With a const
                // T Parameter as Procedural Values, and Their Code in Templates").
                bool byRef = parameter.Type is not null && (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out || PassedByReferenceAsDeclared(parameter));
                if (i == 0 && !takesSelf)
                {
                    // The object, as native code gives the first parameter: an untyped one's or a var one's address, a routine's
                    // code as the thunk takes it (ThunkTakesCode: an external routine's function takes it as it is, any other's
                    // the delegate made of it), or the parameter as its thunk reads its register (a pointer's, a reference's,
                    // the integer of a record's bytes).
                    if (open) return null;
                    if (parameter.Type is null) arguments.Add(new H.Convert(self, BytePointer));
                    else if (ThunkTakesCode(routine, parameter)) arguments.Add(routine.IsExternal ? self : CodeDelegate(self, parameter.Type, at));
                    else if (byRef) arguments.Add(new Deref(new H.Convert(self, new PointerType(type))));
                    else if (NativeParameter(parameter, type) is { } passed && (passed is PointerType || passed.IsInteger))
                        arguments.Add(NativeValue(new H.Convert(self, passed), type, passed));
                    else return null;
                    continue;
                }
                // The others as the routine's function takes them: by reference, an open array's elements' address and High, an
                // external routine's procedural one the code of the method pointer's argument, as @P gives it (PlainCode).
                parameters.Add(new Parameter(name, type) { ByRef = byRef });
                arguments.Add(routine.IsExternal && ThunkTakesCode(routine, parameter)
                    ? new H.Convert(PlainCode(new ParamRef(name), type, at), CodePointer) : new ParamRef(name));
                if (open)
                {
                    parameters.Add(new Parameter(name + "high", HType.I32));
                    arguments.Add(new ParamRef(name + "high"));
                }
            }
            var returns = routine.ReturnType is { } returnType ? Lower(returnType, at) : HType.Void;
            // A template's instance: the template's call with the instance's type arguments, the twin named by the instance (Lowerer.Templates.cs).
            var call = new H.Call(target, arguments.ToImmutable()) { TypeArguments = TemplateArgumentsOf(routine, at) };
            var body = returns is VoidType ? H.Block.Of(new ExprStmt(call)) : H.Block.Of(new Return(call));
            var twin = "$method." + (thunkName ?? InstanceName(routine));
            functions.Add(new Function(twin, FunctionKind.Static, null, parameters.ToImmutable(), returns, [.. current.Locals], body) { Span = SpanOf(at) });
            return twin;
        }
        finally
        {
            current = outer;
        }
    }

    /// <summary>
    /// A routine's thunk, $address.<its function> (a template's instance's $address.<the instance's name>, Lowerer.Templates.cs'
    /// InstanceName; a template's $address.<the template's name>, TemplateThunks); null where the system cannot pass one of its
    /// parameters or its result.
    /// </summary>
    string? AddressThunk(RoutineSymbol routine, SyntaxNode at, string? thunkName = null)
    {
        var target = FunctionOf(routine);
        var outer = current;
        current = new FunctionContext(null);
        try
        {
            var parameters = ImmutableArray.CreateBuilder<Parameter>();
            var arguments = ImmutableArray.CreateBuilder<Expr>();
            var objectPointer = new PointerType(HType.Void);
            // A record's method: Self first, the record's address, the place the method is given, before a hidden result's
            // address, as dcc64 37.0's code of @TRec.Method takes them (TO-DO-PAS "Native Pascal: A Static Class Method's and a
            // Record Method's Address as a Pointer", its probes).
            if (TakesSelf(routine))
            {
                parameters.Add(new Parameter("p0", new PointerType(Lower(RecordOwner(routine)!, at))));
                arguments.Add(new Deref(new ParamRef("p0")));
            }
            // The result (NativeResult): as it is, an object's as its pointer, a record's as the integer of its bytes, or where a
            // hidden first parameter points (after a record's Self), as Windows x64 and dcc64 return it.
            var returns = routine.ReturnType is { } returnType ? Lower(returnType, at) : HType.Void;
            if (NativeResult(routine.ReturnType, returns) is not { } result) return null;
            bool hiddenResult = result.Hidden;
            if (hiddenResult) parameters.Add(new Parameter("result$", result.Passed));
            var passed = hiddenResult ? objectPointer : result.Passed;
            foreach (var parameter in routine.Parameters)
            {
                var name = "p" + arguments.Count;
                Expr value = new ParamRef(name);
                if (parameter.Type is null)
                {
                    // An untyped var, out or const parameter: its argument's address already (Lowerer.Declarations.cs).
                    parameters.Add(new Parameter(name, BytePointer));
                    arguments.Add(value);
                    continue;
                }
                var type = Lower(parameter.Type, at);
                if (IsOpenArray(parameter.Type))
                {
                    // An open array: its elements' address and its High, as the routine's function takes them.
                    parameters.Add(new Parameter(name, type));
                    arguments.Add(value);
                    var high = "p" + arguments.Count;
                    parameters.Add(new Parameter(high, HType.I32));
                    arguments.Add(new ParamRef(high));
                    continue;
                }
                if (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out)
                {
                    // A var or out parameter: its place's address, the place the routine is given; an open string's greatest
                    // length after it (Lowerer.OpenStrings.cs).
                    parameters.Add(new Parameter(name, new PointerType(type)));
                    arguments.Add(new Deref(value));
                    if (IsOpenString(parameter))
                    {
                        var high = "p" + arguments.Count;
                        parameters.Add(new Parameter(high, HType.I32));
                        arguments.Add(new ParamRef(high));
                    }
                    continue;
                }
                // A parameter of a plain procedural type: a routine's code, as Delphi's Win64 code takes it (ThunkTakesCode), which
                // an external routine's function takes as it is (Lowerer.Declarations.cs' ExternalCode; TO-DO-PAS "Native Pascal:
                // An External Routine With a Procedural Parameter as a Procedural Value, as Delphi"), and any other routine as
                // the delegate made of it: the routine's own where the code is a routine's address, else a delegate of native
                // code (Lowerer.CodePointers.cs' CodeDelegate; TO-DO-PAS "Native Pascal: A Routine's Address Taking a Routine's
                // Code for a Plain Procedural Parameter, as Delphi").
                if (ThunkTakesCode(routine, parameter))
                {
                    parameters.Add(new Parameter(name, CodePointer));
                    arguments.Add(routine.IsExternal ? value : CodeDelegate(value, parameter.Type, at));
                    continue;
                }
                // Any other as NativeParameter passes it: a [Ref] one's or a copy's address, a reference's or a record's bits, or as it is.
                if (NativeParameter(parameter, type) is not { } passedAs) return null;
                parameters.Add(new Parameter(name, passedAs));
                arguments.Add(NativeValue(value, type, passedAs));
            }
            // A template's instance: the template's call with the instance's type arguments, the thunk named by the instance (Lowerer.Templates.cs).
            Expr call = new H.Call(target, arguments.ToImmutable()) { TypeArguments = TemplateArgumentsOf(routine, at) };
            if (!hiddenResult && passed != returns) call = Reinterpret(call, returns, passed);
            // The call's statement, and what the thunk returns: a hidden result's address, as Windows x64 returns it.
            Stmt Called(string? local) => hiddenResult ? new Assign(new Deref(new ParamRef("result$")), call)
                : local is null ? new ExprStmt(call) : new Assign(new LocalRef(local), call);
            Expr? Returned(string? local) => hiddenResult ? new H.Convert(new ParamRef("result$"), objectPointer) : local is null ? null : new LocalRef(local);
            var thunk = "$address." + (thunkName ?? InstanceName(routine));
            var thunkConvention = NativeCallingConvention(routine);
            if (IsImportThunk(routine))
            {
                // An import, which nothing Pascal raises leaves: the call alone, as Delphi's import thunk is a jump.
                var called = passed is VoidType || hiddenResult ? H.Block.Of(Called(null), new Return(Returned(null))) : H.Block.Of(new Return(call));
                functions.Add(new Function(thunk, FunctionKind.Static, null, parameters.ToImmutable(), passed, [.. current.Locals], called) { Span = SpanOf(at), CallingConvention = thunkConvention });
                return thunk;
            }
            // An exception that leaves the routine ends the program, as one the main block does not handle does: System's
            // handler, which calls SysUtils' where the program uses it (_UnhandledProc), since a unit's .nlib lowers this
            // without knowing whether it does (System.pas).
            usesExceptions = true;
            var handler = SystemFunction("_UnhandledException");
            var root = ClassOf(ObjectType, at);
            var exception = current.AddLocal("$exception", new ClassType(root));
            string? resultLocal = passed is VoidType || hiddenResult ? null : current.AddLocal("$result", passed);
            var halt = new ExprStmt(new H.Call(SystemFunction("_Halt"), [new H.Call(handler, [new LocalRef(exception)])]));
            var body = H.Block.Of(
                // A catch of any object, a C# exception too, which _UnhandledException takes as an object that is no Exception
                // (Lowerer.Exceptions.cs' AnyHandler).
                new Try(H.Block.Of(Called(resultLocal)), [new Catch(root, exception, null, H.Block.Of(halt)) { AnyObject = true }], null),
                new Return(Returned(resultLocal)));
            functions.Add(new Function(thunk, FunctionKind.Static, null, parameters.ToImmutable(), passed, [.. current.Locals], body) { Span = SpanOf(at), CallingConvention = thunkConvention });
            return thunk;
        }
        finally
        {
            current = outer;
        }
    }
}

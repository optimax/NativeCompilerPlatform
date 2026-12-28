// Exceptions (TO-DO-PAS "Native Pascal: Exceptions"). An exception is an object, raised by HNIR's Throw and handled by its
// Try: try…finally is a Try with a finally, try…except one with a catch per `on E: T do` handler, in order, and one of any
// object, naming TObject's class, for else or a bare except (Catch.AnyObject), which takes a C# exception too, as the
// lowering's own catch-alls do (a callback's, safecall's, a managed result's; TO-DO-PAS "Native Pascal: A C# Exception in
// Pascal's Handlers"). A handler frees its exception when it ends, however it ends, as Delphi's
// does, unless it re-raised it (`raise;`) or a program acquired it (AcquireExceptionObject), by HNIR's Free of an object slot
// (System's _HandlerEnds, through _FreeObject), TObject's Free for a Pascal object: the System unit keeps the
// exceptions raised and being handled, each with its address, the latest of which ExceptObject and ExceptAddr give, in a
// finally part an exception passes through too, as Delphi's (_Raising, _HandlerStarts, _HandlerEnds, _Reraise). Exit in a
// function's try goes to the function's end, so that a finally that sets Result sets what it returns.
// Break, Continue and Exit out of a finally are refused. A constructor called on a class type or a class reference is HNIR's
// New or NewThrough (Lowerer.Classes.cs, Lowerer.ClassReferences.cs), which runs TObject's root methods' protocol around it
// (Module.RootMethods, which System's code lists): the object made by the class's NewInstance, AfterConstruction after the
// constructor, and where the constructor or AfterConstruction raises, BeforeDestruction, the destructor and FreeInstance, the
// exception raised on, as Delphi's does, for a class of any language derived from TObject alike; HNIR's Free is TObject.Free. Where the program uses
// System.SysUtils, HNIR's failures raise its exception classes (EDivByZero, ERangeError, EIntOverflow, EInvalidCast,
// EAccessViolation, EArgumentOutOfRangeException), an abstract method's call raises EAbstractError, and an exception the
// program does not handle is written on the standard error as "Exception EClass in module Name at Offset." and its
// message, with exit code 1, as Delphi's SysUtils ends the program; without it, the failures are Delphi's runtime errors
// (201, 215, 219), which halt the program, but a division by zero, an access through nil and an integer division's
// overflow end the process with Windows' code for it once the finally parts around have run, no handler handling them, as
// the processor's exception ends dcc64 37.0's program (DefineFailures), an abstract method's call runtime error 210, and
// an exception not handled runtime error 217 with exit code 217. In a program that joins C# code the platform's handler of
// an exception not handled takes any object, a C# exception ending the program as an object that is no Exception does
// (LowerExceptionHandler).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>Whether the program raises or handles exceptions: it then has an unhandled-exception handler.</summary>
    bool usesExceptions;
    /// <summary>Whether a handler has a filter, which needs HNIR's capability exceptions.filters.</summary>
    bool usesFilters;
    string? unhandledHandler;
    ImmutableDictionary<Failure, FailureClass> failures = ImmutableDictionary<Failure, FailureClass>.Empty;
    /// <summary>The makers to write once every function is lowered: their name, the class made, the constructor's function and what New runs (ConstructorFunction).</summary>
    readonly List<(string Name, string Class, string Function, string Runs)> makers = [];
    readonly HashSet<string> makerNames = new(StringComparer.Ordinal);
    /// <summary>The HNIR constructors to write once every function is lowered, each of a constructor that is not virtual: its name, its class, the constructor's function.</summary>
    readonly List<(string Name, string Class, string Constructor)> constructorWrappers = [];
    readonly HashSet<string> constructorWrapperNames = new(StringComparer.Ordinal);

    /// <summary>
    /// HNIR's failures and the SysUtils classes they raise, with the message Delphi's have, and the runtime error each is
    /// without SysUtils, Delphi's System's (an argument out of range, which Delphi's System has no error of, a range error).
    /// </summary>
    static readonly (Failure Failure, string Class, string Message, int RunError)[] FailureClasses =
    [
        (Failure.DivideByZero, "EDivByZero", "Division by zero", 200),
        (Failure.IndexOutOfRange, "ERangeError", "Range check error", 201),
        (Failure.Overflow, "EIntOverflow", "Integer overflow", 215),
        (Failure.InvalidCast, "EInvalidCast", "Invalid class typecast", 219),
        (Failure.NullReference, "EAccessViolation", "Access violation", 216),
        (Failure.ArgumentOutOfRange, "EArgumentOutOfRangeException", "Argument out of range", 201),
    ];

    /// <summary>
    /// The platform's failures that end a program without SysUtils at once, with Windows' exception code, as the processor's
    /// exception ends dcc64 37.0's: EXCEPTION_INT_DIVIDE_BY_ZERO, EXCEPTION_ACCESS_VIOLATION, EXCEPTION_INT_OVERFLOW.
    /// </summary>
    static readonly (Failure Failure, uint Code)[] TerminatingFailures =
    [
        (Failure.DivideByZero, 0xC0000094),
        (Failure.NullReference, 0xC0000005),
        (Failure.AccessViolation, 0xC0000005),
        (Failure.Overflow, 0xC0000095),
    ];

    /// <summary>Without SysUtils, each failure's runtime error, which the compiler's own checks raise (FailureObject).</summary>
    ImmutableDictionary<Failure, FailureClass> runErrors = ImmutableDictionary<Failure, FailureClass>.Empty;

    /// <summary>The program's System.SysUtils, if it uses it.</summary>
    UnitSymbol? SysUtils => compilation.Units.FirstOrDefault(unit => unit.Name.Equals("System.SysUtils", StringComparison.OrdinalIgnoreCase));

    /// <summary>A routine or a type of System.SysUtils' interface, or null where absent.</summary>
    T? SysUtilsSymbolOrNull<T>(string name) where T : Symbol
    {
        foreach (var symbol in SysUtils?.Interface.Find(name) ?? [])
            if (symbol is T found) return found;
        return null;
    }

    /// <summary>A routine or a type of System.SysUtils' interface.</summary>
    T SysUtilsSymbol<T>(string name) where T : Symbol =>
        SysUtilsSymbolOrNull<T>(name) ?? throw new InvalidOperationException("System.SysUtils has no " + name);

    /// <summary>System.SysUtils' Exception.Create, which a failure's exception runs with Delphi's message.</summary>
    RoutineSymbol ExceptionCreate => SysUtilsSymbol<TypeSymbol>("Exception").Members?.Find("Create")?.OfType<RoutineSymbol>().First()
        ?? throw new InvalidOperationException("System.SysUtils' Exception has no Create");

    /// <summary>TObject, the class of every exception.</summary>
    TypeSymbol ObjectType => ObjectMethod("Free").Container as TypeSymbol ?? throw new InvalidOperationException("TObject");

    /// <summary>
    /// try … except … end, try … finally … end. A try with handlers keeps, as it starts, how many exceptions are raised or
    /// being handled (System's _TryCount), which its handlers give _HandlerStarts.
    /// </summary>
    void LowerTry(TryStatementSyntax tryStatement, ImmutableArray<Stmt>.Builder into)
    {
        usesExceptions = true;
        current.TryDepth++;
        var body = ImmutableArray.CreateBuilder<Stmt>();
        // Its statements a block whose discarded results an exception leaving it releases too (Lowerer.DiscardedResults.cs).
        TryBlockScope(tryStatement, lowered => LowerStatements(tryStatement.Statements, 0, lowered), body);
        var catches = ImmutableArray.CreateBuilder<Catch>();
        if (tryStatement.Except is { } except)
        {
            var count = Temporary("raised", HType.I32);
            into.Add(new Assign(new LocalRef(count), SystemCall("_TryCount")) { Span = SpanOf(tryStatement) });
            foreach (var handler in except.Handlers) catches.Add(Handler(handler, count));
            // A bare except, or else after the handlers, handles any exception.
            if (except.Handlers.Count == 0) catches.Add(AnyHandler(except.Statements, except, count));
            else if (except.ElseKeyword is not null) catches.Add(AnyHandler(except.ElseStatements, except, count));
        }
        H.Block? finallyBlock = null;
        if (tryStatement.Finally is { } finallyClause)
        {
            var loops = current.FinallyLoops;
            current.FinallyLoops = current.ContinueLabels.Count;
            var statements = ImmutableArray.CreateBuilder<Stmt>();
            InScope(finallyClause, lowered => LowerStatements(finallyClause.Statements, 0, lowered), statements);
            current.FinallyLoops = loops;
            // The block's own statements (the results it keeps, released) on finally's line for a debugger (Spanned).
            finallyBlock = new H.Block(statements.ToImmutable());
            if (SpanOf(finallyClause) is { } finallySpan) finallyBlock = SpannedBlock(finallyBlock, finallySpan);
        }
        current.TryDepth--;
        into.Add(new Try(new H.Block(body.ToImmutable()), catches.ToImmutable(), finallyBlock) { Span = SpanOf(tryStatement) });
    }

    /// <summary>
    /// on E: T do S, in its local E (a temporary where it names none); on E: T when C do S (the dialect's exception filter)
    /// HNIR's filter C, which runs with E set, before the finally blocks inside the try, as C#'s first pass runs it. Count:
    /// the local holding the try's _TryCount.
    /// </summary>
    Catch Handler(ExceptionHandlerSyntax handler, string count)
    {
        var variable = SymbolAt(handler) as VariableSymbol;
        var type = variable?.Type ?? SymbolAt(handler.Type) as TypeSymbol;
        if (!IsClassType(type)) return new Catch(ClassOf(ObjectType, handler), null, null, H.Block.Of(new ExprStmt(Refused(handler.Type, "an exception handler of anything but a class"))));
        // A generic class's instance that its template takes: a catch of the root filtered by HNIR's TypeTest (Lowerer.ClassTemplates.cs).
        if (ClassTypeOf(type!, handler) is { TypeArguments.IsEmpty: false } instance) return TemplateHandler(handler, count, variable, instance);
        var className = ClassOf(type!, handler);
        string local = variable is not null && Variable(variable, handler) is LocalRef named ? named.Name : Temporary("exception", new ClassType(className));
        var filter = handler.Filter is null ? null : Condition(handler.Filter);
        usesFilters |= filter is not null;
        bool any = className == ClassOf(ObjectType, handler);
        return new Catch(className, local, filter, HandlerBody(local, count, handler, any, into => InScope(handler.Statement, lowered => LowerStatement(handler.Statement, lowered), into), type));
    }

    /// <summary>
    /// A bare except's statements, or else's: a handler of any exception, HNIR's catch of any object naming TObject (Catch.AnyObject;
    /// TO-DO-PAS "Native Pascal: A C# Exception in Pascal's Handlers"; the across draft's sections 8.8 and 8.11, item 12), so that it
    /// takes another language's exception too (a C# one), its local a TObject that holds it, the platform calling the root's Caught
    /// role on it first.
    /// </summary>
    Catch AnyHandler(IEnumerable<StatementSyntax> statements, SyntaxNode at, string count)
    {
        var className = ClassOf(ObjectType, at);
        var local = Temporary("exception", new ClassType(className));
        return new Catch(className, local, null, HandlerBody(local, count, at, true, into => InScope(at, lowered => LowerStatements([.. statements], 0, lowered), into)))
            { AnyObject = true };
    }

    /// <summary>
    /// A handler's statements, with its exception recorded as handled (System's _HandlerStarts, given the try's count, which
    /// takes it, with its address, out of the exceptions raised in the try), and in a finally taken out and freed unless kept
    /// (System's _HandlerEnds); that bookkeeping on the handler's line for a debugger (Spanned). Any: whether it is TObject's,
    /// which takes the object of a crash too (DefineFailures): without SysUtils, it throws a crash's on first (System's
    /// _Crashed), so that no handler handles it, as no handler of dcc64 37.0's program handles the processor's exception.
    /// </summary>
    /// <summary>Converts a class value to TObject: static Convert for TObject/unified Exception classes, bit reinterpret for non-Exception C# classes.</summary>
    Expr AsTObject(Expr value, TypeSymbol type, SyntaxNode at)
    {
        var rootType = Lower(ObjectType, at);
        return TypeRelations.DescendsFrom(TypeRelations.Root(type), ObjectType)
            ? new H.Convert(value, rootType)
            : Reinterpret(value, Lower(type, at), rootType);
    }

    H.Block HandlerBody(string local, string count, SyntaxNode at, bool any, Action<ImmutableArray<Stmt>.Builder> lower, TypeSymbol? caughtType = null)
    {
        var type = caughtType ?? ObjectType;
        current.Handlers.Add((local, type));
        var body = ImmutableArray.CreateBuilder<Stmt>();
        lower(body);
        current.Handlers.RemoveAt(current.Handlers.Count - 1);
        var handling = ImmutableArray.CreateBuilder<Stmt>();
        if (any && SysUtils is null)
            handling.Add(new If(SystemCall("_Crashed", AsTObject(new LocalRef(local), type, at)), H.Block.Of(new Rethrow()), null));
        handling.Add(new ExprStmt(SystemCall("_HandlerStarts", AsTObject(new LocalRef(local), type, at), new LocalRef(count), new SystemValue(SystemValueKind.StackAvailable))));
        handling.Add(new Try(new H.Block(body.ToImmutable()), [],
            H.Block.Of(new ExprStmt(SystemCall("_HandlerEnds", AsTObject(new LocalRef(local), type, at))))));
        var handled = new H.Block(handling.ToImmutable());
        return SpanOf(at) is { } span ? SpannedBlock(handled, span) : handled;
    }

    /// <summary>
    /// raise E: E thrown; raise E at A: E thrown with A, which ExceptAddr gives its handler; raise; in a handler: its
    /// exception thrown again with its address (System's _Reraise), which keeps the handler from freeing it. An object of
    /// TObject's line is given to System's _Raising first, with A where the raise gives it, which keeps the frames where it
    /// is raised for the unhandled exception's report and Delphi's Exception.StackInfo (TO-DO-PAS "npas: -g and the
    /// Unhandled Exception's Frames") and records its address with it, the raise's address in its routine without A, as
    /// Delphi's ExceptAddr gives it (TO-DO-PAS "Native Pascal: ExceptAddr as the Raise's Address"); the exception kept in a
    /// temporary unless it is a variable or a parameter already. Another language's object records nothing (A evaluated),
    /// since a handler of the program's, of TObject's line, does not take it.
    /// </summary>
    void LowerRaise(RaiseStatementSyntax raise, ImmutableArray<Stmt>.Builder into)
    {
        usesExceptions = true;
        var pointer = new PointerType(HType.Void);
        if (raise.Exception is not { } exception)
        {
            if (current.Handlers.Count == 0)
            {
                Refuse(raise, "a raise without an exception outside an exception handler");
                return;
            }
            var (handlerLocal, handlerType) = current.Handlers[^1];
            var handled = AsTObject(new LocalRef(handlerLocal), handlerType, raise);
            into.Add(new ExprStmt(SystemCall("_Reraise", handled)) { Span = SpanOf(raise) });
            into.Add(new Throw(new LocalRef(handlerLocal)) { Span = SpanOf(raise) });
            return;
        }
        var thrownType = TypeOf(exception);
        if (!IsClassType(thrownType))
        {
            Refuse(exception, "a raise of anything but an object");
            return;
        }
        // The exception made before the address, as Delphi evaluates them, and kept while the address is evaluated.
        var thrown = LowerExpression(exception);
        if (raise.Address is not null || thrown is not (LocalRef or ParamRef))
        {
            var kept = new LocalRef(Temporary("raised", Lower(thrownType, exception)));
            into.Add(new Assign(kept, thrown));
            thrown = kept;
        }
        Expr address = raise.Address is { } given ? Coerce(LowerExpression(given), TypeOf(given), pointer, given) : new H.Convert(NullConstant, pointer);
        var raising = SystemCall("_Raising", AsTObject(thrown, thrownType!, raise), Int(1), new Const(raise.Address is not null, HType.Bool), address);
        into.Add(new ExprStmt(raising) { Span = SpanOf(raise) });
        into.Add(new Throw(thrown) { Span = SpanOf(raise) });
    }

    /// <summary>Break, Continue or Exit out of a finally, which Native Pascal refuses (Delphi's compiler does too).</summary>
    bool LeavesFinally(bool exit) => current.FinallyLoops is { } loops && (exit || current.ContinueLabels.Count == loops);

    /// <summary>
    /// The function HNIR's New and NewThrough run as a constructor's (Documents/architecture/object-model-v1-draft.md, sections 4.4
    /// and 4.5): a virtual constructor's own, which constructs (Function.Constructs) and which NewThrough calls through the new
    /// object's VMT; for any other, an HNIR constructor of its class of its own, $ctor.&lt;function&gt;, which calls the constructor's
    /// function on the object, so that the function stays one that a constructor or a method calls on an object that exists
    /// (inherited Create, Obj.Create). TObject's construction roles run around it (DefineRootMethods).
    /// </summary>
    string ConstructorFunction(RoutineSymbol constructor)
    {
        // A C# constructor: its library's code's HNIR constructor, as C#'s new runs it (Lowerer.CSharp.cs).
        if (IsCSharp(constructor)) return FunctionOf(constructor);
        // An object made by a constructor is destroyed where it raises: the program has its unhandled-exception handler.
        usesExceptions = true;
        var function = FunctionOf(constructor);
        // A virtual constructor's own; a constructor of a class with a C# ancestor, which is an HNIR constructor itself (MethodFunction).
        if (IsVirtualMethod(constructor) || TypeRelations.IsHnirConstructor(constructor)) return function;
        var name = "$ctor." + function;
        if (constructorWrapperNames.Add(name))
        {
            if (FromLibrary(constructor) && constructor.Unit!.Library!.Code.Functions.FirstOrDefault(f => f.Name == name) is { } libCtor)
            {
                functions.Add(libCtor);
                return name;
            }
            constructorWrappers.Add((name, ClassOf(ClassOwner(constructor)!, constructor.Declaration), function));
            // A generic class's constructor's template: its wrapper the template class's, calling it at the class's type parameters
            // (Lowerer.ClassTemplates.cs).
            var defined = TemplateDefinition(constructor) ?? constructor;
            if (ClassTemplateOwner(defined) is { } owner && IsTemplate(defined)) wrapperTypeArguments[name] = OwnTypeArguments(owner);
        }
        return name;
    }

    /// <summary>
    /// The maker of a constructor for a class, which a unit's declarations name (Lowerer.NlibDeclarations.cs; "Across" slice 5,
    /// Documents/architecture/pascal-csharp-across-draft.md, section 7.11, item 1): $make.&lt;class&gt;.&lt;function&gt;, a static
    /// function of the constructor's parameters that gives HNIR's New of the class with the constructor, as C.Create is.
    /// </summary>
    string MakerOf(string className, RoutineSymbol constructor)
    {
        var function = FunctionOf(constructor);
        var name = "$make." + className + "." + function;
        if (makerNames.Add(name)) makers.Add((name, className, function, ConstructorFunction(constructor)));
        return name;
    }

    /// <summary>
    /// The makers' and the HNIR constructors' functions, once every function is lowered, their parameters the constructors' after
    /// Self: each maker HNIR's New, each constructor a call of the constructor's function on its object; and the functions that
    /// run constructors called on objects (Lowerer.Classes.cs' ConstructedOnObject).
    /// </summary>
    void FinishMakers()
    {
        var byName = functions.ToDictionary(function => function.Name, StringComparer.Ordinal);
        foreach (var (name, className, function, runs) in makers)
        {
            var ctorFn = byName[function];
            var parameters = ctorFn.Parameters.RemoveAt(0);
            var arguments = parameters.Select(p => (Expr)new ParamRef(p.Name)).ToImmutableArray();
            if (classDefinitions.TryGetValue(className, out var classDef) && !classDef.TypeParameters.IsEmpty)
            {
                ImmutableArray<HType> ownArgs = [.. classDef.TypeParameters.Select(p => (HType)new TypeParameterType(p.Name))];
                if (ctorFn.Parameters[0].Type is ClassType { Name: var ctorClass } && ctorClass != className
                    && classDefinitions.TryGetValue(ctorClass, out var ctorClassDef) && !ctorClassDef.TypeParameters.IsEmpty)
                {
                    var map = AncestorTypeMap(classDef, ctorClass);
                    parameters = [.. parameters.Select(p => p with { Type = Generic.Substitute(p.Type, map) })];
                }
                functions.Add(new Function(name, FunctionKind.Static, null, parameters, new ClassType(className) { TypeArguments = ownArgs }, [],
                    H.Block.Of(new Return(new New(className, runs, arguments) { TypeArguments = ownArgs }))) { TypeParameters = classDef.TypeParameters });
            }
            else
                functions.Add(new Function(name, FunctionKind.Static, null, parameters, new ClassType(className), [], H.Block.Of(new Return(new New(className, runs, arguments)))));
        }
        foreach (var (name, className, constructor) in constructorWrappers)
        {
            var parameters = byName[constructor].Parameters;
            var arguments = parameters.Select(p => (Expr)new ParamRef(p.Name)).ToImmutableArray();
            var typeArguments = wrapperTypeArguments.TryGetValue(name, out var given) ? given : ImmutableArray<HType>.Empty;
            functions.Add(new Function(name, FunctionKind.Constructor, className, parameters, HType.Void, [],
                H.Block.Of(new ExprStmt(new H.Call(constructor, arguments) { TypeArguments = typeArguments }))));
        }
        FinishConstructedOnObject(byName);
    }

    /// <summary>Maps an ancestor template class's type parameters to a descendant template class's type arguments.</summary>
    Dictionary<string, HType> AncestorTypeMap(ClassDef descendant, string ancestorName)
    {
        var current = descendant;
        ImmutableArray<HType> args = [.. descendant.TypeParameters.Select(p => (HType)new TypeParameterType(p.Name))];
        for (int guard = 0; guard < 64 && current.Base is { } baseName; guard++)
        {
            var map = Generic.Map(current.TypeParameters, args);
            args = [.. current.BaseTypeArguments.Select(a => Generic.Substitute(a, map))];
            if (!classDefinitions.TryGetValue(baseName, out var next)) break;
            if (baseName == ancestorName) return Generic.Map(next.TypeParameters, args);
            current = next;
        }
        return [];
    }

    /// <summary>
    /// TObject's Constructed role, which New runs after the constructor: AfterConstruction through the object's class; where it
    /// raises, BeforeDestruction through the object's class, and the exception raised on, to New's Unconstructed role, which runs
    /// Destroy and FreeInstance (TO-DO-PAS "Native Pascal: A Failed Constructor's Object Destroyed Without BeforeDestruction, as dcc64",
    /// its probes of dcc64 37.0): BeforeDestruction runs only where AfterConstruction raises, and where it raises itself its
    /// exception goes on in the other's place, Destroy still run, as dcc64 does.
    /// </summary>
    Stmt Constructed(Expr instance) => new Try(H.Block.Of(new ExprStmt(new VirtualCall(FunctionOf(ObjectMethod("AfterConstruction")), [instance]))),
        [new Catch(ClassOf(ObjectType, null), null, null, H.Block.Of(new ExprStmt(new VirtualCall(FunctionOf(ObjectMethod("BeforeDestruction")), [instance])),
            new Rethrow())) { AnyObject = true }], null);

    /// <summary>
    /// TObject's Unconstructed role, which New runs where the constructor or the Constructed role raises, before it raises the
    /// exception on: Destroy and FreeInstance through the object's class, without BeforeDestruction (the Constructed role's, where
    /// AfterConstruction raises), a TInterfacedObject's count left as it is, 1 where its constructor raised, as dcc64 37.0
    /// destroys the object.
    /// </summary>
    ImmutableArray<Stmt> Unconstructed(Expr instance) =>
    [
        new ExprStmt(new VirtualCall(FunctionOf(ObjectMethod("Destroy")), [instance])),
        new ExprStmt(FreeInstanceCall(instance)),
    ];

    /// <summary>TObject's root methods, once DefineRootMethods has made them (Module.RootMethods).</summary>
    ImmutableArray<RootMethod> rootMethods = [];
    bool rootMethodsDefined;

    /// <summary>System.SysUtils.Exception's cross-language unification model ("Across" slice 8), where defined from source.</summary>
    ExceptionModel? exceptionModel;
    bool exceptionModelDefined;

    /// <summary>System's cross-language exception lifetime hooks ("Across" slice 8), where System is defined from source.</summary>
    ExceptionHooks? exceptionHooks;
    bool exceptionHooksDefined;

    static readonly (string Role, string Class)[] PascalSharedExceptions =
    [
        ("Argument", "EArgumentException"),
        ("ArgumentNull", "EArgumentNilException"),
        ("OutOfMemory", "EOutOfMemory"),
        ("InvalidOperation", "EInvalidOpException"),
        ("NotSupported", "ENotSupportedException"),
        ("NotImplemented", "ENotImplemented"),
        ("ObjectDisposed", "EObjectDisposed"),
        ("OperationCanceled", "EOperationCancelled"),
    ];

    /// <summary>Whether System's exception lifetime hooks are still to be recorded (System compiled from source).</summary>
    bool ExceptionHooksPending => !exceptionHooksDefined && rootClass is not null && !FromLibrary(ObjectType)
        && (ObjectType.Unit?.Interface.Find("_ExceptionRaised") ?? []).OfType<RoutineSymbol>().FirstOrDefault() is not null;

    void DefineExceptionHooks()
    {
        exceptionHooksDefined = true;
        string? Hook(string name) => (ObjectType.Unit?.Interface.Find(name) ?? []).OfType<RoutineSymbol>().FirstOrDefault() is { } r
            ? FunctionOf(r) : null;
        var thrown = Hook("_ExceptionRaised");
        var caught = Hook("_ExceptionCaught");
        var released = Hook("_ExceptionReleased");
        var acquired = Hook("_ExceptionAcquired");
        var unacquired = Hook("_ExceptionUnacquired");
        var clearRaised = Hook("_ClearRaised");
        if (thrown is null && caught is null && released is null && acquired is null && unacquired is null && clearRaised is null) return;
        exceptionHooks = new ExceptionHooks
        {
            Thrown = thrown,
            Caught = caught,
            Released = released,
            Acquired = acquired,
            Unacquired = unacquired,
            ClearRaised = clearRaised,
        };
    }

    /// <summary>Whether System.SysUtils.Exception's unification model is still to be recorded (System.SysUtils compiled from source).</summary>
    bool ExceptionModelPending => !exceptionModelDefined && SysUtils is { Library: null } && SysUtilsSymbolOrNull<TypeSymbol>("Exception") is not null;

    void DefineExceptionModel()
    {
        exceptionModelDefined = true;
        if (SysUtilsSymbolOrNull<TypeSymbol>("Exception") is not { } exType) return;
        var exClass = ClassOf(exType, null);
        string? Method(string name) => (exType.Members?.Find(name) ?? []).OfType<RoutineSymbol>().FirstOrDefault(r => r.Parameters.Count == 0) is { } r
            ? FunctionOf(r) : null;
        string? StackStub() => SysUtilsSymbolOrNull<RoutineSymbol>("_ExceptionStackTrace") is { } r ? FunctionOf(r) : null;
        var shared = ImmutableArray.CreateBuilder<SharedExceptionClass>();
        foreach (var (role, name) in PascalSharedExceptions)
            if (SysUtilsSymbolOrNull<TypeSymbol>(name) is { } cls)
                shared.Add(new SharedExceptionClass(role, ClassOf(cls, null)));
        exceptionModel = new ExceptionModel(exClass)
        {
            MessageField = "FMessage",
            MessageGetter = Method("GetMessage"),
            InnerField = "FInnerException",
            ToStringMethod = Method("ToString"),
            GetBaseExceptionMethod = Method("GetBaseException"),
            StackTraceGetter = StackStub(),
            SharedClasses = shared.ToImmutable(),
        };
    }

    /// <summary>
    /// Whether TObject's root methods are still to be made: a class is named, and the module defines TObject from System's source,
    /// as System's code does ("Across" slice 5, Documents/architecture/pascal-csharp-across-draft.md, section 7.11, item 3). A module
    /// built against System's .nlib lists none: the join takes System's.
    /// </summary>
    bool RootMethodsPending => !rootMethodsDefined && rootClass is not null && !FromLibrary(ObjectType);

    /// <summary>
    /// TObject's root methods (Module.RootMethods; the across draft's sections 7.2 to 7.5 and 7.11, item 3): ToString, Equals and
    /// GetHashCode its virtual methods, which a join with C#'s code makes override System.Object's; Free its Free, whose call of
    /// Destroy on the object runs BeforeDestruction, Destroy and FreeInstance; the protocol HNIR's New and NewThrough run around a
    /// constructor of any class derived from TObject, Pascal's and another language's alike: Constructed and Unconstructed, functions
    /// of the object; and NewInstance and FreeInstance (Documents/architecture/object-model-v1-draft.md, section 6.5, part C, item 3),
    /// through whose overrides the platform makes the object of a constructor called on a class and frees one its protocol frees, as
    /// Delphi's constructor and destructor do (TO-DO-PAS "Native Pascal: A Constructor Calling Its Class's NewInstance, as Delphi").
    /// No Constructing role: TInterfacedObject's NewInstance sets its count, as Delphi's, which a constructor now calls.
    /// </summary>
    void DefineRootMethods()
    {
        rootMethodsDefined = true;
        // The Constructed role's handler (Constructed).
        usesExceptions = true;
        var root = ClassOf(ObjectType, null);
        var self = new ParamRef("Self");
        string Role(string role, ImmutableArray<Stmt> body)
        {
            var name = root + ".$" + role;
            functions.Add(new Function(name, FunctionKind.Static, null, [new Parameter("Self", new ClassType(root))], HType.Void, [], new H.Block(body)));
            return name;
        }
        rootMethods =
        [
            new RootMethod(root, RootRoles.ToStringMethod, FunctionOf(ObjectMethod("ToString"))),
            new RootMethod(root, RootRoles.EqualsMethod, FunctionOf(ObjectMethod("Equals"))),
            new RootMethod(root, RootRoles.GetHashCodeMethod, FunctionOf(ObjectMethod("GetHashCode"))),
            new RootMethod(root, RootRoles.Free, FunctionOf(ObjectMethod("Free"))),
            new RootMethod(root, RootRoles.Constructed, Role(RootRoles.Constructed, [Constructed(self)])),
            new RootMethod(root, RootRoles.Unconstructed, Role(RootRoles.Unconstructed, Unconstructed(self))),
            new RootMethod(root, RootRoles.NewInstance, FunctionOf(ObjectMethod("NewInstance"))),
            new RootMethod(root, RootRoles.FreeInstance, FunctionOf(ObjectMethod("FreeInstance"))),
        ];
    }

    /// <summary>
    /// HNIR's failures as SysUtils' exception classes, where the program uses SysUtils: for each, a constructor of its own
    /// that runs Exception.Create with Delphi's message, after it gives the object to System's _Raising with Skip 2, which
    /// keeps the frames from the failing routine's on (TO-DO-PAS "npas: -g and the Unhandled Exception's Frames"), the first
    /// the exception's address, which ExceptAddr gives (TO-DO-PAS "Native Pascal: ExceptAddr as the Raise's Address"): the
    /// constructor is never inlined, and the platform calls it as though the failing routine did (the backend's
    /// FailureHelper), so its frame is the second one skipped; _Raising goes first, where it cannot be a tail call. Without
    /// SysUtils, as runtime errors: for each error, a constructor of TObject's of its own that calls System's _RunError, which
    /// writes it and halts, so that the object the platform allocates for the failure is never raised; the platform's
    /// division by zero, access through nil and integer division's overflow, as dcc64 37.0's programs end at the processor's
    /// exception (TO-DO-PAS "Native Pascal: Runtime Errors Without SysUtils as dcc64's"), as a crash: a constructor that
    /// gives the object and Windows' code for it to System's _Crash, which keeps them, and the object raised, which no
    /// handler handles (HandlerBody), so that the finally parts around run, as dcc64's do, until the program's handler of an
    /// unhandled exception, which every such program has, ends the process with the code (System's _UnhandledException;
    /// TO-DO-PAS "Native Pascal: finally Parts Run Before a Crash Without SysUtils, and the Standard Files' InOutFunc and
    /// FlushFunc, as dcc64"); the compiler's own {$Q+} checks stay runtime error 215 (runErrors).
    /// </summary>
    void DefineFailures()
    {
        var builder = ImmutableDictionary.CreateBuilder<Failure, FailureClass>();
        if (SysUtils is null)
        {
            var root = ClassOf(ObjectType, null);
            var runError = SystemFunction("_RunError");
            var defined = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (failure, _, _, code) in FailureClasses)
            {
                var constructor = root + ".$runerror" + code;
                if (defined.Add(constructor))
                    functions.Add(new Function(constructor, FunctionKind.Constructor, root, [new Parameter("Self", new ClassType(root))], HType.Void, [],
                        H.Block.Of(new ExprStmt(new H.Call(runError, [Int(code)])))));
                builder[failure] = new FailureClass(root, constructor);
            }
            runErrors = builder.ToImmutable();
            var crash = SystemFunction("_Crash");
            foreach (var (failure, code) in TerminatingFailures)
            {
                var constructor = root + ".$crash" + failure;
                functions.Add(new Function(constructor, FunctionKind.Constructor, root, [new Parameter("Self", new ClassType(root))], HType.Void, [],
                    H.Block.Of(new ExprStmt(new H.Call(crash, [new ParamRef("Self"), Int(unchecked((int)code))])))));
                builder[failure] = new FailureClass(root, constructor);
            }
            failures = builder.ToImmutable();
            usesExceptions = true;
            return;
        }
        usesExceptions = true;
        var create = ExceptionCreate;
        var rootType = new ClassType(ClassOf(ObjectType, null));
        var pointer = new PointerType(HType.Void);
        var noAddress = new H.Convert(NullConstant, pointer);
        foreach (var (failure, name, message, _) in FailureClasses)
        {
            var className = ClassOf(SysUtilsSymbol<TypeSymbol>(name), null);
            var constructor = className + ".$failure";
            if (failure == Failure.NullReference)
            {
                // Platform null checks (nil object) and hardware access violations (below or at/above 64 KB) both raise
                // EAccessViolation with Delphi's address message and EExternal.ExceptionRecord (access-violation-v1-draft.md,
                // sections 5.6 and 6.4): $failure captures the raise's address first (Skip 2, not a tail call), then builds the
                // record and message for Read of address 0; $fault takes the processor's code address, data address and access
                // from __nc_fault_throw, builds the record and message, then gives the code address to _Raising.
                var accessViolation = FunctionOf(SysUtilsSymbol<RoutineSymbol>("_AccessViolation"));
                functions.Add(new Function(constructor, FunctionKind.Constructor, className, [new Parameter("Self", new ClassType(className))], HType.Void, [],
                    H.Block.Of(new ExprStmt(SystemCall("_Raising", new H.Convert(new ParamRef("Self"), rootType), Int(2), new Const(false, HType.Bool), noAddress)),
                        new ExprStmt(new H.Call(accessViolation, [new ParamRef("Self"), SystemCall("ExceptAddr"), noAddress, Int(0)])))) { NoInline = true });
                var faultConstructor = className + ".$fault";
                functions.Add(new Function(faultConstructor, FunctionKind.Constructor, className,
                    [new Parameter("Self", new ClassType(className)), new Parameter("Code", pointer), new Parameter("Data", pointer), new Parameter("Access", HType.I32)],
                    HType.Void, [],
                    H.Block.Of(new ExprStmt(new H.Call(accessViolation, [new ParamRef("Self"), new ParamRef("Code"), new ParamRef("Data"), new ParamRef("Access")])),
                        new ExprStmt(SystemCall("_Raising", new H.Convert(new ParamRef("Self"), rootType), Int(1), new Const(true, HType.Bool), new ParamRef("Code"))))) { NoInline = true });
                var faultClass = new FailureClass(className, constructor) { FaultConstructor = faultConstructor };
                builder[Failure.NullReference] = faultClass;
                builder[Failure.AccessViolation] = faultClass;
                continue;
            }
            functions.Add(new Function(constructor, FunctionKind.Constructor, className, [new Parameter("Self", new ClassType(className))], HType.Void, [],
                H.Block.Of(new ExprStmt(SystemCall("_Raising", new H.Convert(new ParamRef("Self"), rootType), Int(2), new Const(false, HType.Bool), noAddress)),
                    new ExprStmt(new H.Call(FunctionOf(create), [new ParamRef("Self"), new Const(message, HType.String)])))) { NoInline = true });
            builder[failure] = new FailureClass(className, constructor);
        }
        failures = builder.ToImmutable();
        usesStrings = true;
    }

    /// <summary>Whether the program uses exceptions and its unhandled-exception handler is not lowered yet.</summary>
    bool ExceptionsPending => usesExceptions && unhandledHandler is null;

    /// <summary>
    /// The unhandled-exception handler: SysUtils' where the program uses it, the System unit's otherwise. In a program, which
    /// the platform hands an exception that escapes an initializer or its entry, it ends as Delphi's does, with Halt(ExitCode),
    /// ExitCode the handler's result, so that a finalization section that sets ExitCode sets the program's exit code ("Across"
    /// slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.2): $unhandledHalt; a library's is the handler.
    /// In a program or a library that joins C# code (PascalCompilation.ReachesCSharp) the platform's handler is of the values'
    /// root, HNIR's object, so that it takes a C# exception too and the finalizers run, and HNIR's New of a C# constructor that
    /// raises frees the object, its catch being of the handler's class (TO-DO-PAS "Native Pascal: The Unhandled-Exception Handler
    /// in a Program That Joins C#"; the across draft's sections 8.8 and 8.11, item 10): it hands _UnhandledException the object's
    /// bits as a TObject, which ends the program for an object that is no TObject (a C# exception) as for a TObject that is no
    /// Exception, since it reads it only by the descriptor's services (its ClassName, is) and compares it, as a catch of any
    /// object's TObject holds a C# exception (AnyHandler); a library's is $unhandled.
    /// </summary>
    void LowerExceptionHandler()
    {
        if (!ExceptionsPending) return;
        var handler = SysUtils is null ? SystemFunction("_UnhandledException") : FunctionOf(SysUtilsSymbol<RoutineSymbol>("_UnhandledException"));
        bool anyObject = compilation.ReachesCSharp;
        if (libraryMode && !anyObject)
        {
            unhandledHandler = handler;
            return;
        }
        const string exception = "E", bits = "exception$";
        var name = libraryMode ? "$unhandled" : "$unhandledHalt";
        var at = compilation.MainUnit!.Syntax!;
        var rootType = Lower(ObjectType, at);
        var parameterType = anyObject ? new ClassType(ValuesRootClass) : rootType;
        ImmutableArray<Local> locals = anyObject ? [new Local(bits, parameterType)] : [];
        Expr given = anyObject ? new Deref(new H.Convert(new AddressOf(new LocalRef(bits)), new PointerType(rootType))) : new ParamRef(exception);
        var handled = new H.Call(handler, [given]);
        var exitCode = libraryMode ? null : ExitCodeValue(at);
        Stmt[] body = exitCode is null or Const ? [new Return(handled)]
            : [new Assign(exitCode, handled), new ExprStmt(new H.Call(SystemFunction("_Halt"), [exitCode])), new Return(exitCode)];
        if (anyObject) body = [new Assign(new LocalRef(bits), new ParamRef(exception)), .. body];
        functions.Add(new Function(name, FunctionKind.Static, null, [new Parameter(exception, parameterType)], HType.I32, locals, new H.Block([.. body])));
        unhandledHandler = name;
    }

    /// <summary>What an abstract method's call does: SysUtils' EAbstractError where the program uses it, runtime error 210 otherwise.</summary>
    string AbstractErrorFunction() => SysUtils is null ? SystemFunction("_AbstractError") : FunctionOf(SysUtilsSymbol<RoutineSymbol>("_RaiseAbstractError"));
}

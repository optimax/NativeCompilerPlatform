// Routines, globals and constants as HNIR's (TO-DO-PAS "Native Pascal: The First Programs"): a routine is a static
// function named after its unit and its path (Program.Outer.Inner; $2 and on for an overload), its var and out parameters
// by reference, a function's Result a local returned at its end; an external routine an import of its library; a global
// variable or a typed constant (a local one too, which keeps its value between calls) a global holding its initial value.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The function of a routine, lowered later if it is not yet.</summary>
    string FunctionOf(RoutineSymbol routine)
    {
        // A unit's finalization named as a procedure (Binder.FinalizationOf): the unit's finalizer (Lowerer.ClassConstructors.cs).
        if (routine.Container is UnitSymbol finalized && finalized.FinalizationRoutine == routine) return UnitFinalization(finalized);
        // A method's call or address: a use of its type, which runs the type's class constructor (Lowerer.ClassConstructors.cs).
        if (definingClasses == 0 && routine.Container is TypeSymbol methodType && !IsClassSpecial(routine)) UseType(methodType);
        // A generic routine's instance named in an instance's body, made there (Lowerer.ClassConstructors.cs' MadeInBody).
        if (routine.TypeArguments.Count > 0) MadeInBody(routine);
        if (functionNames.TryGetValue(routine, out var name)) return name;
        // A template's instance: the template's function, which its calls name with the instance's type arguments (Lowerer.Templates.cs).
        if (TemplateDefinition(routine) is { } definition && definition != routine) return functionNames[routine] = FunctionOf(definition);
        // A C# method, constructor or accessor: its function in its library's code (Lowerer.CSharp.cs).
        if (CSharpFunction(routine) is { } csharp) return csharp;
        // A run-time library routine declared external '$coremath': the correctly rounded math library's (Lowerer.CoreMath.cs).
        if (CoreMathExternal(routine) is { } coreMath) return functionNames[routine] = coreMath;
        // An interface's method: an abstract function made with its interface (Lowerer.Interfaces.cs), or a generic interface method template (Lowerer.InterfaceTemplates.cs).
        if (InterfaceOwner(routine) is { } owner)
        {
            if (InterfaceTemplateMethod(routine) is { } templateMethod)
            {
                InterfaceOf(owner, routine.Declaration);
                return functionNames[routine] = functionNames[templateMethod];
            }
            if (routine.Arity > 0 && IsGenericInterfaceMethodTemplate(routine))
                return EmitGenericInterfaceMethodTemplate(OriginalOf(routine));
            var interfaceName = InterfaceOf(owner, routine.Declaration);
            // A generic method's instance: a method of its interface of its own (Lowerer.Generics.cs).
            if (routine.TypeArguments.Count > 0 && !functionNames.ContainsKey(routine)) GenericInterfaceMethod(routine, interfaceName);
            return functionNames[routine];
        }
        bool isTemplate = IsTemplate(routine);
        name = isTemplate ? TemplateName(routine) : ModuleName(routine);
        functionNames[routine] = name;
        // A routine of a unit given as a .nlib: the unit's function (Lowerer.Libraries.cs); a template present in the unit's
        // code is taken directly from it, while a fallback instance or unemitted template is lowered from the unit's view.
        if (FromLibrary(routine) && (!IsInstance(routine) && !isTemplate || isTemplate && routine.Unit!.Library!.Code.Functions.Any(f => f.Name == name)))
            LibraryFunction(routine, name);
        else pending.Enqueue((routine, false));
        return name;
    }

    /// <summary>The System unit's routine of the name, which the lowering of Write, WriteLn, Round and Halt calls.</summary>
    string SystemFunction(string name)
    {
        foreach (var symbol in compilation.System.Interface.Find(name) ?? [])
            if (symbol is RoutineSymbol routine) return FunctionOf(routine);
        throw new InvalidOperationException("the System unit has no " + name);
    }

    /// <summary>System's ReturnAddress, whose callers are never inlined.</summary>
    bool IsReturnAddress(RoutineSymbol routine) =>
        routine.Container == compilation.System && routine.Name.Equals("ReturnAddress", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A routine's function, its substitution in force where it is an instance's (Lowerer.Generics.cs); or its expanded copy
    /// (expansion; Lowerer.InlineCalls.cs' ExpansionOf), lowered as dcc64 37.0's expansion counts (loweringExpansion). The
    /// parameters of a routine with both take each function's own way of passing them (DeclareParameters), not the other's.
    /// </summary>
    void LowerFunction(RoutineSymbol routine, bool expansion = false)
    {
        if (HasExpandedCopy(routine))
            foreach (var parameter in routine.BodyRoutine.Parameters)
            {
                referencedParameters.Remove(parameter);
                expandedReferences.Remove(parameter);
            }
        var outer = loweringExpansion;
        loweringExpansion = expansion ? routine.Original as RoutineSymbol ?? routine : null;
        try
        {
            LowerFunction(routine, expansion ? expansionNames[routine] : functionNames[routine]);
        }
        finally
        {
            loweringExpansion = outer;
        }
    }

    /// <summary>A routine's function of a name (LowerFunction).</summary>
    void LowerFunction(RoutineSymbol routine, string name)
    {
        var declaration = routine.Implementation ?? routine.Declaration as RoutineDeclarationSyntax;
        var parameters = ImmutableArray.CreateBuilder<Parameter>();
        // The body's own symbols: an implementation's heading declares its parameters again. Its variables are described for a
        // debugger unless it is compiled under {$L-} or {$D-} (Lowerer.DebugData.cs).
        var function = new FunctionContext(routine.BodyRoutine) { Described = DescribesVariables(declaration ?? routine.Declaration) };
        current = function;
        var prologue = ImmutableArray.CreateBuilder<Stmt>();
        // A nested routine: the closures of the function it is nested in, and the frame around it first where it is given
        // one (Lowerer.Closures.cs).
        bool nested = nestedClosures.TryGetValue(routine, out var around);
        if (nested)
        {
            (function.Closures, function.Owner, function.SelfIsClass) = (around.Closures, around.Owner, around.Closures.SelfIsClass);
            if (around.Owner.Given is { } given)
            {
                function.GivenName = function.NewName("$given");
                parameters.Add(new Parameter(function.GivenName, new ClassType(FrameOf(given, around.Closures, routine.Declaration))));
            }
        }
        // A record's method takes Self, the record it is called on, by reference (Lowerer.Methods.cs).
        if (TakesSelf(routine))
        {
            function.SelfName = function.NewName("Self");
            parameters.Add(new Parameter(function.SelfName, Lower(RecordOwner(routine), routine.Declaration)) { ByRef = true });
        }
        // A class's method takes Self, the object (Lowerer.Classes.cs).
        else if (TakesObject(routine))
        {
            function.SelfName = function.NewName("Self");
            parameters.Add(new Parameter(function.SelfName, ClassTypeOf(ClassOwner(routine)!, routine.Declaration)));
        }
        // A class method takes Self, the class reference, its class's handle (Lowerer.ClassReferences.cs).
        else if (TakesClass(routine))
        {
            function.SelfName = function.NewName("Self");
            function.SelfIsClass = true;
            parameters.Add(new Parameter(function.SelfName, HandleType(ClassOwner(routine)!, routine.Declaration)));
        }
        DeclareParameters(routine.BodyRoutine.Parameters, function, parameters, prologue, routine.Parameters);
        // An old-style object type's constructor returns the object's address, a Pointer, nil where it fails (Lowerer.Objects.cs).
        var returns = routine.ReturnType is { } returnType ? Lower(returnType, declaration?.Heading.ReturnType)
            : IsObjectConstructor(routine) ? new PointerType(HType.Void) : HType.Void;
        if (routine.IsExternal)
        {
            functions.AddRange(External(routine, name, parameters.ToImmutable(), returns));
            return;
        }
        if (routine.Container is TypeSymbol && RecordOwner(routine) is null && ClassOwner(routine) is null) Refuse(declaration, "methods of interfaces and helpers");
        // A helper's methods are static: Delphi gives a helper no table of its own (Lowerer.Helpers.cs).
        if (HelperOwner(routine) is not null && (routine.IsVirtual || routine.IsOverride || routine.IsAbstract)) Refuse(declaration, "virtual methods of helpers");
        // An abstract method stops the program with runtime error 210, as Delphi's does without SysUtils (Lowerer.Classes.cs),
        // or raises EAbstractError where the program uses SysUtils (Lowerer.Exceptions.cs).
        if (routine.IsAbstract && (ClassOwner(routine) is not null || IsObjectMethod(routine)))
        {
            var stop = new ExprStmt(new H.Call(AbstractErrorFunction(), []));
            var abstractBody = returns == HType.Void ? H.Block.Of(stop) : H.Block.Of(stop, new Return(new Default(returns)));
            functions.Add(MethodFunction(routine, name, parameters.ToImmutable(), returns, [], abstractBody, declaration ?? routine.Declaration));
            // An old-style object type's method: its method pointer's thunk, a virtual one's in its type's table (Lowerer.Objects.cs).
            AddObjectThunks(routine, name, parameters.ToImmutable(), returns, declaration ?? routine.Declaration);
            return;
        }
        if (declaration?.Body is not { } body)
        {
            Refuse(declaration ?? routine.Declaration, "a routine without its body");
            return;
        }
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        statements.AddRange(prologue);
        // A constructor of a class with a C# ancestor whose body calls no constructor on Self: its parent's of no parameters run on
        // its receiver first, as C#'s implicit base() (Binder.Views.cs' CheckConstruction; the across draft's section 8.6).
        if (routine.BodyRoutine.ImplicitParentConstructor is { } parentConstructor && function.SelfName is { } receiver)
            statements.Add(new ExprStmt(new H.Call(FunctionOf(parentConstructor), [new ParamRef(receiver)])
                { Span = SpanOf(declaration), TypeArguments = TemplateArgumentsOf(parentConstructor, declaration) }));
        // Its anonymous methods and nested routines, and its frame of the variables they capture, Self among them in a
        // method (a record's as its address); a nested routine's frame, of the closures found where the function around it
        // was lowered (Lowerer.Closures.cs).
        if (nested) MakeFrame(around.Owner, statements, declaration);
        else
        {
            HType? self = TakesObject(routine) || TakesClass(routine) ? parameters[0].Type : TakesSelf(routine) ? new PointerType(parameters[0].Type) : null;
            FindClosures([body.Block], name, self, statements, declaration);
        }
        LowerBody(routine, returns, body.Block, body, statements);
        // Its parameters as a debugger shows them, Self and the frame it is given among them (Lowerer.DebugData.cs).
        var lowered = MethodFunction(routine, name, WithDebug(parameters.ToImmutable(), routine.BodyRoutine.Parameters), returns, [.. function.Locals],
            new H.Block(statements.ToImmutable()), declaration);
        // System's _Raising, which skips its own frame where it keeps a raised exception's (Lowerer.Exceptions.cs), and its
        // ReturnAddress, _ReturnAddress and WriteRuntimeError, which skip their own and their caller's, are never inlined,
        // nor a routine that calls ReturnAddress (TO-DO-PAS "Native Pascal: Abort's ExceptAddr as Its Caller's", "Native
        // Pascal: The Address After a Runtime Error's Code").
        bool framed = routine.Container == compilation.System && (routine.Name.Equals("_Raising", StringComparison.OrdinalIgnoreCase)
            || routine.Name.Equals("_ReturnAddress", StringComparison.OrdinalIgnoreCase)
            || routine.Name.Equals("WriteRuntimeError", StringComparison.OrdinalIgnoreCase))
            || IsReturnAddress(routine) || function.TakesReturnAddress;
        functions.Add(framed ? lowered with { NoInline = true } : lowered);
        // An old-style object type's method: its method pointer's thunk, a virtual one's in its type's table (Lowerer.Objects.cs);
        // made with its function, not with its expanded copy.
        if (loweringExpansion is null) AddObjectThunks(routine, name, parameters.ToImmutable(), returns, declaration);
    }

    /// <summary>
    /// A routine's parameters as its function's, each declared in the function's context: var and out ones by reference,
    /// and those Delphi passes as the caller's variable (PassedByReference, by the declaration's parameters, declaring, where
    /// the body's own are another heading's or an anonymous method's of a procedural type); an open array's elements' address
    /// and its High (a value one copied in the prologue), an untyped one's address.
    /// </summary>
    void DeclareParameters(IReadOnlyList<ParameterSymbol> declared, FunctionContext function, ImmutableArray<Parameter>.Builder parameters,
        ImmutableArray<Stmt>.Builder prologue, IReadOnlyList<ParameterSymbol>? declaring = null)
    {
        for (int index = 0; index < declared.Count; index++)
        {
            var parameter = declared[index];
            var parameterName = function.Declare(parameter, parameter.Name);
            // An untyped var or out parameter: its argument's address (Lowerer.Interfaces.cs).
            if (parameter.Type is null)
            {
                parameters.Add(new Parameter(parameterName, BytePointer));
                continue;
            }
            var type = Lower(parameter.Type, parameter.Declaration);
            if (IsOpenArray(parameter.Type))
            {
                // An open array: its elements' address and its High (Lowerer.OpenArrays.cs); a value one of managed records copied
                // where the body names it, among the parameters it copies (LowerBody, CopyManagedOpenArray).
                var high = function.DeclareHigh(parameter, parameter.Name);
                parameters.Add(new Parameter(parameterName, type));
                parameters.Add(new Parameter(high, HType.I32));
                if (parameter.Modifier == ParameterModifier.Value && !IsManaged(TypeRelations.Root(parameter.Type).ElementType))
                    CopyOpenArray(parameter, parameterName, high, prologue);
                continue;
            }
            if (IsOpenString(parameter))
            {
                // An open string: its variable's address and its greatest length (Lowerer.OpenStrings.cs).
                var high = function.DeclareHigh(parameter, parameter.Name);
                parameters.Add(new Parameter(parameterName, type) { ByRef = true });
                parameters.Add(new Parameter(high, HType.I32));
                continue;
            }
            // The caller's variable, though neither var nor out (Lowerer.ConstReferences.cs); the caller's hidden local, which an
            // expanded inline routine writes (Lowerer.InlineCalls.cs' ExpandedByReference); a template's const parameter of a type
            // parameter of values passed in place where in memory, which the platform's pass resolves (Lowerer.Templates.cs), and
            // an anonymous method's of a generic procedural type's const parameter of its type parameter, as the type's delegate
            // takes it (Lowerer.Templates.cs' InPlaceProceduralParameter), in closed code too.
            var declaringParameter = declaring is not null && index < declaring.Count ? declaring[index] : parameter;
            bool referenced = PassedByReference(declaringParameter);
            if (referenced) referencedParameters.Add(parameter);
            if (referenced && ExpandedByReference(declaringParameter)) expandedReferences.Add(parameter);
            parameters.Add(new Parameter(parameterName, type)
            {
                ByRef = referenced || parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out,
                // A closed method's that overrides a generic class's virtual method's so (Lowerer.Templates.cs' OverridesInPlace).
                InPlaceWhereInMemory = (template is not null || InPlaceProceduralParameter(declaringParameter) || OverridesInPlace(declaringParameter))
                    && InPlaceParameter(declaringParameter),
            });
        }
    }

    /// <summary>
    /// A routine's or an anonymous method's statements after its prologue: its Result, its value parameters of interface
    /// types held, its managed locals initialized in its try and finalized, then the value parameters it copies finalized, its block,
    /// and Result returned at its end. What runs as it ends, its finalizers and its return, is on its block's end for a
    /// debugger, as Delphi's stops there (Lowerer.Statements.cs' Spanned).
    /// </summary>
    void LowerBody(RoutineSymbol routine, HType returns, StatementSyntax block, SyntaxNode at, ImmutableArray<Stmt>.Builder statements)
    {
        var function = current;
        var end = block is CompoundStatementSyntax compound ? TokenSpan(compound.EndKeyword) : SpanOf(block);
        // A given result (Documents/architecture/strings-and-lifetime-v1-draft.md, section 9): a managed record's, and a template's
        // of a type parameter of values, given at each instance whose argument is one. Result is the storage its caller gives,
        // begun, and ends, HNIR's ResultPlace, which the function neither begins nor ends, on any exit; Exit(V) assigns it, and
        // the function returns without a value, so that one template serves both kinds of instance (ResultGiven). A managed
        // record's that a nested routine uses too, its frame holding its address (Lowerer.Closures.cs' CapturedByAddress); not a
        // template's that one uses, which its frame holds.
        function.ResultGiven = routine.ReturnType is { } resultType && (IsManaged(resultType) || ValuedParameter(resultType) is not null)
            && (function.Owner?.CapturedResult is not { } captured || function.Closures is { } closures && CapturedByAddress(captured, closures));
        if (function.ResultGiven) function.ResultLocal = function.NewName("Result");
        else if (routine.ReturnType is not null) function.ResultLocal = function.AddLocal("Result", returns, ResultLocalDebug());
        // An old-style object type's constructor: its result the object's address, which Fail sets to nil (Lowerer.Objects.cs).
        else if (IsObjectConstructor(routine) && function.SelfName is { } self)
        {
            function.ResultLocal = function.AddLocal("$constructed", returns);
            statements.Add(new Assign(new LocalRef(function.ResultLocal), new H.Convert(new H.AddressOf(new ParamRef(self)), returns)) { Span = SpanOf(at) });
        }
        // A result of a record type: a use of the type, which runs its class constructor (Lowerer.ClassConstructors.cs).
        UseRecordType(routine.ReturnType);
        // A template's Result of a type parameter of values that a frame holds: begun where its argument is a managed record, and
        // ended where the body raises, last among the finalizers, where the function did not return (Lowerer.Templates.cs).
        var templateResult = function.ResultLocal is not null && !function.ResultGiven ? ValuedParameter(routine.ReturnType) : null;
        if (templateResult is not null) TemplateResultBegun(templateResult, at, statements);
        // A value parameter of a managed record that the routine names: its own copy, made now and finalized with the parameters
        // it copies, as dcc64 37.0 copies it, which neither copies nor finalizes one never named; not one declared [Ref], which
        // is the caller's variable (Lowerer.ConstReferences.cs). A template's of a type parameter of values so where its argument
        // is a managed record, released among them where it is another struct (Lowerer.Templates.cs' CopyTemplateParameter). A
        // value open array of managed records that the routine (or a routine nested in it) names but to ask its length: its own
        // copy, made in their order and finalized with them, as dcc64 37.0 copies it (Lowerer.OpenArrays.cs' NamesOpenArray,
        // CopyManagedOpenArray).
        var copies = new Dictionary<ParameterSymbol, List<Stmt>>();
        foreach (var parameter in routine.BodyRoutine.Parameters)
            if (parameter.Modifier == ParameterModifier.Value && !referencedParameters.Contains(parameter) && !IsOpenArray(parameter.Type) && IsManaged(parameter.Type)
                && NamesParameter(at, parameter) && !(ExpandedHere(routine) && InFrame(parameter)))
                CopyManagedParameter(parameter, at, statements, copies[parameter] = []);
            else if (parameter.Modifier == ParameterModifier.Value && IsOpenArray(parameter.Type) && IsManaged(TypeRelations.Root(parameter.Type!).ElementType)
                && NamesOpenArray(at, parameter))
                CopyManagedOpenArray(parameter, at, statements, copies[parameter] = []);
            else if (parameter.Modifier == ParameterModifier.Value && !referencedParameters.Contains(parameter) && ValuedParameter(parameter.Type) is { } copied
                && NamesParameter(at, parameter))
                CopyTemplateParameter(parameter, copied, at, statements, copies[parameter] = []);
        // A value parameter of an interface type, a long string or a byte string that the body names held for the call, as
        // dcc64's callee holds it, once: owned by the platform from the start, by an assignment to itself that never runs
        // (Lowerer.InterfaceParameters.cs' HeldParameter, Lowerer.Strings.cs' HoldsStringParameter); not by an inline routine's
        // function that dcc64's expanded calls call, which reads the argument in place (Lowerer.InlineCalls.cs' ExpandedHere). A
        // template's of a type parameter of values where its argument is one of those (Lowerer.Templates.cs' TemplateHeld).
        foreach (var parameter in routine.BodyRoutine.Parameters)
            if (function.TryGetName(parameter, out var held) && (HoldsInterfaceParameter(parameter, at) || HoldsStringParameter(parameter, at))
                && !ExpandedHere(routine))
                statements.Add(HeldParameter(held, at));
            else if (function.TryGetName(parameter, out var heldValue) && TemplateHeld(parameter, at) is { } heldWhere)
                statements.Add(Where(heldWhere, HeldParameter(heldValue, at)));
        // Its managed records: initialized first, inside the try, finalized by a finally however the body ends, then its other
        // locals, the frame an anonymous method holds given up between them; then the value parameters it copies, then the
        // variables only its nested routines use (Lowerer.ManagedRecords.cs). Where a managed record's Initialize raises, the
        // finally finalizes those begun before it and the rest, the value parameters it copies among them, as dcc64 37.0 does.
        var guarded = ImmutableArray.CreateBuilder<Stmt>();
        var finalizers = InitializeLocals(routine, at, guarded, out int managedGroup, AnonymousFrameRelease());
        // A frame holding a managed record an anonymous method captures: made now, after the value parameters' copies and the
        // managed locals, as dcc64 37.0 makes it (Lowerer.Closures.cs' MakeFrame).
        if (function.DeferredFrame is { } frame) guarded.AddRange(frame);
        finalizers.AddRange(CopiedParametersRelease(routine, at, copies));
        finalizers.AddRange(NestedRelease(at));
        function.Results = [];
        function.ForIns = [];
        LowerStatement(block, guarded);
        if (templateResult is not null) guarded.Add(TemplateReturned(templateResult, block));
        // The discarded results its blocks kept, released before its locals, then the results of the calls in its expressions
        // and what its for-in loops left (Lowerer.ForIn.cs), after its managed records' group and before the frame an anonymous
        // method holds and its other locals, however it ends, as dcc64 37.0 releases them (Lowerer.DiscardedResults.cs).
        finalizers.InsertRange(managedGroup, [.. ResultsAtEnd(at), .. ForInsAtEnd(at)]);
        finalizers.InsertRange(0, DiscardedAtEnd(at));
        if (templateResult is not null) finalizers.Add(TemplateResultRaised(templateResult, at));
        if (finalizers.Count == 0) statements.AddRange(guarded);
        else
        {
            usesFinally = true;
            statements.Add(new Try(new H.Block(guarded.ToImmutable()), [], AtEnd(new H.Block([.. finalizers]), end)) { Span = end });
        }
        if (function.ExitLabel is { } exit) statements.Add(new H.Label(exit) { Span = end });
        if (function.ResultLocal is not null) statements.Add(new Return(function.ResultGiven ? null : ReturnedResult(at)) { Span = end });
    }

    /// <summary>A block of what runs as a routine ends, each of its statements on the routine's end (Spanned); as it is where the end has no span.</summary>
    static H.Block AtEnd(H.Block block, H.SourceSpan? end) => end is { } span ? SpannedBlock(block, span, every: true) : block;

    /// <summary>
    /// Result as the function returns it (its end, Exit): an interface's, a Native Pascal or a COM interface's, taken out of its
    /// place by HNIR's Take, its value the caller's, as a call's result is, the place left nil with no release, so that the
    /// reference is counted as dcc64 37.0 counts it, by what Result was given alone, where returning the place retained it and
    /// the place's end released it, an _AddRef and a _Release that a class with its own counting shows (TO-DO-PAS "Native
    /// Pascal: A Function's Interface Result Counted Once"; TO-DO-PAS "Platform: Telling a Native Pascal Interface From a COM
    /// One in a Template", whose Take replaced the atomic exchange of a Native Pascal interface's, of no COM interface, which a
    /// template could not tell apart); any other value, the place read: a template's Result of a type parameter of values too,
    /// which every Exit sends to the function's end (Leave, ReturnedFlag), where the platform's lifetime lowering hands the
    /// returning local on as it is, at whatever type the pass gives it (LNIR's FinalReturn: MovedAtEnd, an interface counted once
    /// as Take counts it, and KeptAtEnd, a struct over the backend's LargeStructBytes written at the caller's place with no copy,
    /// which a take would move through a result local; TO-DO-PAS "Native Pascal: Counted and Managed Values of Type Parameters
    /// in Generic Routines as Templates", ATLAS DevTools' review of Take).
    /// </summary>
    Expr ReturnedResult(SyntaxNode at)
    {
        var result = ResultRef(at);
        var type = current.Locals.FirstOrDefault(local => local.Name == current.ResultLocal)?.Type;
        return type is InterfaceType || type is TypeParameterType && current.ReturnedFlag is null ? new Take(result) { Span = SpanOf(at) } : result;
    }

    /// <summary>
    /// An external routine: a function of its library, an import the driver links, by the name given or its own (TO-DO-PAS
    /// "Native Pascal: External Routines of Other Libraries" and "Native Pascal: External Routines' Remaining Parameters").
    /// Where Delphi's Win64 call passes a parameter otherwise than an HNIR import takes it (primitives and pointers), the
    /// routine's function calls the import, Name$import, with the parameter as Delphi passes it: a var or out parameter, and
    /// one the routine takes as the caller's variable (one declared [Ref], a const record of more than 8 bytes, Lowerer.
    /// ConstReferences.cs), by its address; a record, a static array, a set, a Currency or a Comp of 1, 2, 4 or 8 bytes as
    /// the integer of its bytes, of another size by its address (a value parameter's, the copy the call made; NativeParameter); a string as its characters with a #0
    /// after them (PChar(S)), a byte string as its bytes (PAnsiChar(S)); a dynamic array as its first element's address, nil
    /// for an empty one; an object as its pointer; a plain procedural type's value as a routine's code, which the call gives
    /// (ExternalCode). A result of such a type of 1, 2, 4 or 8 bytes comes as the integer of its bytes, of another size where
    /// a hidden first parameter points, and an object as its pointer, as Windows x64 returns them. A WideString, a short
    /// string, an interface, a class reference, a method pointer or a method reference as a parameter, a var or out parameter
    /// of a string, a dynamic array or a procedural type, a result of another type and an external
    /// routine without a library are refused.
    /// </summary>
    IEnumerable<Function> External(RoutineSymbol routine, string name, ImmutableArray<Parameter> parameters, HType returns)
    {
        var declaration = ExternalHeading(routine);
        SyntaxNode at = (SyntaxNode?)declaration ?? routine.Declaration!;
        var (library, importName) = ExternalOf(routine);
        if (library is null) Refuse(declaration, "an external routine without a library");
        // The result: a record's, a static array's, a set's, a Currency's or a Comp's as the integer of its bytes or where a
        // hidden first parameter points; an object's as its pointer.
        var importReturns = returns;
        HType? resultBits = null;
        bool hiddenResult = false;
        if (returns is StructType && routine.ReturnType is { } resultType)
        {
            resultBits = RegisterBits(resultType.Size);
            hiddenResult = resultBits is null;
            importReturns = resultBits ?? HType.Void;
        }
        else if (returns is ClassType) importReturns = new PointerType(HType.Void);
        // A COM reference as it is, which the platform takes from the import (Lowerer.Com.cs).
        else if (returns is InterfaceType && IsComInterface(routine.ReturnType)) { }
        else if (returns is not (PrimitiveType or PointerType or VoidType))
            Refuse(declaration?.Heading.ReturnType ?? (SyntaxNode?)declaration, "an external routine's result of a string, a dynamic array, an interface or a procedural type");
        string? result = returns is StructType ? Temporary("result", returns) : null;
        var symbols = new Dictionary<string, ParameterSymbol>();
        foreach (var symbol in routine.BodyRoutine.Parameters)
            if (current.TryGetName(symbol, out var declared)) symbols[declared] = symbol;
        var own = ImmutableArray.CreateBuilder<Parameter>();
        var taken = ImmutableArray.CreateBuilder<Parameter>();
        var arguments = ImmutableArray.CreateBuilder<Expr>();
        if (hiddenResult)
        {
            taken.Add(new Parameter("result$", new PointerType(returns)));
            arguments.Add(new H.AddressOf(new LocalRef(result!)));
        }
        var anyPointer = new PointerType(HType.Void);
        foreach (var parameter in parameters)
        {
            var symbol = symbols.GetValueOrDefault(parameter.Name);
            var root = symbol?.Type is { } type ? TypeRelations.Root(type) : null;
            var kind = root?.TypeKind ?? TypeKind.Pointer;
            var refusal = kind switch
            {
                TypeKind.String or TypeKind.DynamicArray or TypeKind.Procedural when parameter.ByRef
                    => "an external routine's var or out parameter of a string, a dynamic array or a procedural type",
                TypeKind.String when root!.MaxLength is not null || root.Name.Equals("WideString", StringComparison.OrdinalIgnoreCase)
                    => "an external routine's parameter of a short string or a WideString",
                TypeKind.Procedural when root!.IsMethodPointer || root.IsReference => "an external routine's parameter of a method pointer or a method reference",
                // A COM reference by value or out, as the platform passes it; an IUnknown by value, a COM object's IUnknown (Lowerer.Com.cs).
                TypeKind.Interface when IsComInterface(symbol!.Type) && symbol.Modifier is not ParameterModifier.Var || IsUnknownParameter(symbol) => null,
                TypeKind.Interface or TypeKind.ClassReference => "an external routine's parameter of an interface or a class reference",
                TypeKind.Integer or TypeKind.Boolean or TypeKind.Char or TypeKind.Real or TypeKind.Enumeration or TypeKind.Subrange or TypeKind.Set
                    or TypeKind.Array or TypeKind.OpenArray or TypeKind.Record or TypeKind.Pointer or TypeKind.String or TypeKind.DynamicArray
                    or TypeKind.Class or TypeKind.Procedural => null,
                _ => "an external routine's parameter of this type",
            };
            Expr argument = new ParamRef(parameter.Name);
            var passed = parameter.Type;
            var given = parameter.Type;
            if (refusal is not null) Refuse(symbol?.Declaration ?? declaration, refusal);
            else if (kind == TypeKind.Interface && IsUnknownParameter(symbol!)) (passed, argument) = (ComUnknownType, ComUnknownArgument(argument));
            else if (kind == TypeKind.Interface) { }
            else if (parameter.ByRef)
                (passed, argument) = (new PointerType(parameter.Type), new H.AddressOf(argument));
            else if (kind == TypeKind.String && parameter.Type is StringType)
                (passed, argument) = (new PointerType(HType.Char), Coerce(argument, parameter.Type, new PointerType(HType.Char), at));
            else if (kind == TypeKind.String)
                (passed, argument) = (BytePointer, SystemCall("_LStrPChar", argument));
            else if (kind is TypeKind.DynamicArray or TypeKind.Class)
                (passed, argument) = (anyPointer, Coerce(argument, parameter.Type, anyPointer, at));
            else if (kind == TypeKind.Procedural)
                (passed, given, argument) = (anyPointer, anyPointer, new ParamRef(parameter.Name));
            else
            {
                // As Delphi's Win64 call passes it (Lowerer.RoutineAddresses.cs' NativeParameter): a [Ref] one by its address
                // whatever its type (InitCommonControlsEx's 8 bytes); a record, a static array, a set, a Currency or a Comp of
                // 1, 2, 4 or 8 bytes as the integer of its bytes, of another size, or holding counted references, by its address;
                // any other as it is.
                passed = NativeParameter(symbol, parameter.Type) ?? new PointerType(parameter.Type);
                argument = NativeArgument(argument, parameter.Type, passed);
            }
            own.Add(given == parameter.Type ? parameter : new Parameter(parameter.Name, given));
            // A COM reference as the routine takes it, an out one by reference, which the platform passes as its place's address.
            taken.Add(kind == TypeKind.Interface && passed == parameter.Type ? parameter : new Parameter(parameter.Name, passed));
            arguments.Add(argument);
        }
        var span = SpanOf(declaration);
        var importConvention = NativeCallingConvention(routine);
        bool direct = taken.SequenceEqual(own) && importReturns == returns && importConvention == CallConvention.Default;
        var import = new Function(direct ? name : name + "$import", FunctionKind.Static, null, taken.ToImmutable(), importReturns, [], H.Block.Of())
        {
            Span = span,
            ImportLibrary = library ?? "kernel32",
            ImportName = importName ?? routine.Name,
            CallingConvention = importConvention,
        };
        if (direct) return [import];
        var call = new H.Call(import.Name, arguments.ToImmutable()) { Span = span };
        var body = ImmutableArray.CreateBuilder<Stmt>();
        if (returns is VoidType) body.Add(new ExprStmt(call));
        else if (hiddenResult)
        {
            body.Add(new ExprStmt(call));
            body.Add(new Return(new LocalRef(result!)));
        }
        else if (resultBits is not null)
        {
            body.Add(new Assign(new Deref(new H.Convert(new H.AddressOf(new LocalRef(result!)), new PointerType(resultBits))), call));
            body.Add(new Return(new LocalRef(result!)));
        }
        else if (returns is ClassType) body.Add(new Return(Coerce(call, importReturns, returns, at)));
        else body.Add(new Return(call));
        return [import, new Function(name, FunctionKind.Static, null, own.ToImmutable(), returns, [.. current.Locals], new H.Block(body.ToImmutable())) { Span = span }];
    }

    /// <summary>Whether a type is a procedural type that is neither a method pointer nor a method reference: a routine's code.</summary>
    static bool IsRoutineCode(TypeSymbol? type) =>
        type is not null && TypeRelations.Root(type) is { TypeKind: TypeKind.Procedural, IsMethodPointer: false, IsReference: false };

    /// <summary>
    /// What a call gives an external routine's parameter of a plain procedural type (TO-DO-PAS "Native Pascal: External
    /// Routines' Remaining Parameters"): the code of the routine named, or @ and its name, through its thunk, as Delphi gives
    /// its address (Lowerer.RoutineAddresses.cs); nil as nil; the code a field of a procedural type of native code holds,
    /// a Pointer's bits, and the code a plain procedural value made at run time holds, as @P gives it (Lowerer.CodePointers.cs,
    /// CodeValue; TO-DO-PAS "Native Pascal: A Run-Time Procedural Value Stored in a Native Code Field").
    /// </summary>
    Expr ExternalCode(ExpressionSyntax argument, TypeSymbol type) =>
        CodeValue(argument, type) ?? Refused(argument, "a procedural value given to an external routine that is not a routine's name");

    /// <summary>
    /// An external routine's library, lower case and without .dll, and the name it gives, if any: string literals or
    /// constants (TO-DO-PAS "Native Pascal: External Routines of Other Libraries"); an import by index (<c>external
    /// 'lib.dll' index 3</c>) the export's ordinal as #3, which the platform imports by ordinal (TO-DO-PAS "Native Pascal: COM
    /// Interfaces and Imports by Index"), an index outside 1 to 65535 refused.
    /// </summary>
    (string? Library, string? Name) ExternalOf(RoutineSymbol routine)
    {
        string? library = null, importName = null, ordinal = null;
        foreach (var directive in ExternalDirectives(routine))
        {
            if (directive.Argument is { } argument) library = StringConstant(argument);
            foreach (var specifier in directive.Specifiers)
            {
                if (specifier.Values.Count != 1) continue;
                if (specifier.Keyword.Text.Equals("name", StringComparison.OrdinalIgnoreCase)) importName = StringConstant(specifier.Values[0]);
                else if (specifier.Keyword.Text.Equals("index", StringComparison.OrdinalIgnoreCase))
                {
                    // A comparison of its own, not a relational pattern of the boxed value: npas built natively refused
                    // index 2 with that (the root implementation.md's trap).
                    var value = compilation.GetConstantValue(specifier.Values[0]);
                    long index = value is long given ? given : 0;
                    if (index >= 1 && index <= 65535) ordinal = "#" + index;
                    else Refuse(specifier.Values[0], "an external routine's index outside 1 to 65535");
                }
            }
        }
        importName = ordinal ?? importName;
        library = library?.ToLowerInvariant();
        if (library is not null && library.EndsWith(".dll", StringComparison.Ordinal)) library = library[..^4];
        return (library, importName);
    }

    /// <summary>A routine's external directives: its declaration's, or those of the external heading that binds it (ExternalHeading).</summary>
    static IEnumerable<RoutineDirectiveSyntax> ExternalDirectives(RoutineSymbol routine) =>
        (ExternalHeading(routine)?.Directives ?? (IReadOnlyList<RoutineDirectiveSyntax>)[])
            .Where(directive => directive.Keyword.Text.Equals("external", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The declaration that makes a routine external: the external heading of the implementation that binds a routine of the
    /// interface (Binder.BindExternalImplementation), else its own declaration.
    /// </summary>
    static RoutineDeclarationSyntax? ExternalHeading(RoutineSymbol routine) =>
        routine.Implementation is { Body: null } bound ? bound : routine.Declaration as RoutineDeclarationSyntax;

    /// <summary>A string literal's or a string constant's text; null for another expression.</summary>
    string? StringConstant(ExpressionSyntax expression) =>
        expression is LiteralExpressionSyntax { Token.Value: string text } ? text : compilation.GetConstantValue(expression) as string;

    /// <summary>
    /// A routine declared external to '$hnir' in the System unit is one of HNIR's operations, which the call becomes:
    /// string-of (StringOf of a string or an array of characters), new-array (NewArray of the result's elements) and
    /// unique-string (UniqueString of a string's place, with a length or without). run-finalizers (_Finalize) is a statement,
    /// RunFinalizers, which its call statement becomes (LowerCallStatement); refused anywhere else; so are cleanup-instance and
    /// free-instance, EndInstance and Free with InstanceOnly.
    /// </summary>
    Expr? HnirOperation(RoutineSymbol routine, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        if (!routine.IsExternal || routine.Unit != compilation.System || ExternalOf(routine) is not ("$hnir", { } operation)) return null;
        switch (operation)
        {
            case "string-of" when arguments.Length == 3:
                return new StringOf(arguments[0], arguments[1], arguments[2]) { Span = SpanOf(at) };
            case "new-array" when arguments.Length == 1 && Lower(routine.ReturnType, at) is ArrayType array:
                return new NewArray(array.Element, arguments[0]) { Span = SpanOf(at) };
            case "unique-string" when arguments.Length is 1 or 2:
                return new UniqueString(arguments[0], arguments.Length == 2 ? arguments[1] : null) { Span = SpanOf(at) };
            case "as-is" when arguments.Length == 1:
                // A value of one type as another HNIR holds alike: a RawByteString as its array of bytes.
                return arguments[0];
            // An object's class reference, and a class reference's descriptor read (Lowerer.ClassReferences.cs; Documents/architecture/
            // object-model-v1-draft.md, section 4.2): its runtime name, its base's descriptor, its type information and its size.
            case "class-of" when arguments.Length == 1:
                return new ClassOf(arguments[0]) { Span = SpanOf(at) };
            case "class-name" when arguments.Length == 1:
                return new ClassHandleCall(ClassHandleOp.Name, [arguments[0]]) { Span = SpanOf(at) };
            case "class-parent" when arguments.Length == 1:
                return new H.Convert(new ClassHandleCall(ClassHandleOp.Parent, [arguments[0]]), Lower(routine.ReturnType, at)) { Span = SpanOf(at) };
            case "class-info" when arguments.Length == 1:
                return new ClassHandleCall(ClassHandleOp.TypeInfo, [arguments[0]]) { Span = SpanOf(at) };
            case "instance-size" when arguments.Length == 1:
                return new ClassHandleCall(ClassHandleOp.InstanceSize, [arguments[0]]) { Span = SpanOf(at) };
            case "identity-hash" when arguments.Length == 1:
                return new IdentityHash(arguments[0]) { Span = SpanOf(at) };
            // TObject's allocation (TO-DO-PAS "Native Pascal: A Constructor Calling Its Class's NewInstance, as Delphi"; Documents/architecture/
            // object-model-v1-draft.md, section 6.5, part C, item 2): NewInstance's and InitInstance's object of the class a reference holds,
            // HNIR's BeginInstance in memory the allocator takes or at the memory given, no constructor and no role run. CleanupInstance's
            // cleanup-instance and FreeInstance's free-instance are statements (Lowerer.Places.cs' LowerCallStatement), refused here.
            case "new-instance" when arguments.Length == 1:
                return new BeginInstance(arguments[0], null) { Span = SpanOf(at) };
            case "init-instance" when arguments.Length == 2:
                return new BeginInstance(arguments[0], arguments[1]) { Span = SpanOf(at) };
            // An interface found by its GUID in the interface tables of the object's class and its ancestors, its IID's address given
            // (Documents/architecture/object-model-v1-draft.md, section 4.7; Lowerer.Interfaces.cs).
            case "get-interface" when arguments.Length == 3:
                return new ClassHandleCall(ClassHandleOp.GetInterface, [arguments[0], AddressOfValue(arguments[1], Lower(routine.Parameters[1].Type, at)), arguments[2]])
                    { Span = SpanOf(at) };
            // The first COM interface the object's nearest class that lists one lists, its reference stored where the second argument
            // points (the draft's section 4.8; System's _ComUnknownOf, Lowerer.Com.cs).
            case "first-com-interface" when arguments.Length == 2:
                usesComSearch = true;
                return new ClassHandleCall(ClassHandleOp.FirstComInterface, [arguments[0], arguments[1]]) { Span = SpanOf(at) };
            // Whether a class or an ancestor lists an interface, from the class alone, by its interface tables; a nil class fails as a
            // null reference (the draft's section 4.8; Lowerer.Interfaces.cs).
            case "class-get-interface" when arguments.Length == 2:
                return new ClassHandleCall(ClassHandleOp.ClassGetInterface, [arguments[0], AddressOfValue(arguments[1], Lower(routine.Parameters[1].Type, at))])
                    { Span = SpanOf(at) };
            // TObject.Dispatch's message method found in the message tables of the object's class and its ancestors and called (the
            // draft's section 4.8; Lowerer.Messages.cs).
            case "dispatch-message" when arguments.Length == 3:
                usesDispatch = true;
                return new ClassHandleCall(ClassHandleOp.Dispatch, [arguments[0], arguments[1], arguments[2]]) { Span = SpanOf(at) };
            // An object freed by HNIR's Free of an object slot (System's _FreeObject; TO-DO-PAS "Native Pascal: A C# Exception in Pascal's
            // Handlers"): a Pascal object through TObject's Free role, another language's (a C# exception a catch of any object took)
            // through its own destructors, nothing for nil ($free.object, Lowerer.CSharp.cs' FreeFunctionOf).
            case "free-object" when arguments.Length == 1:
                return new H.Call(FreeFunctionOf(HType.Object), [new H.Convert(arguments[0], HType.Object)]) { Span = SpanOf(at) };
            case "stack-available" when arguments.Length == 0:
                return new SystemValue(SystemValueKind.StackAvailable) { Span = SpanOf(at) };
            default:
                return Refused(at, "the operation " + operation);
        }
    }
}

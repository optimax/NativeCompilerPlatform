// Anonymous methods (TO-DO-PAS "Native Pascal: Anonymous Methods and Method Pointers") and nested routines' use of the
// variables around them (TO-DO-PAS "Native Pascal: Nested Routines' Outer Variables"). An anonymous method is a static
// function of its own, named after the function it is written in ($anon1 and on), and its value a delegate of it (HNIR's
// MakeDelegate). A nested routine is a static function of its own too. The variables of the routines around either that
// it uses (their locals, value parameters, Result for a nested routine, and Self, an object, a class reference or a
// record's address) are
// captured: they live in a frame, a counted object of a class made for the routine or the anonymous method that declares
// them, which it makes at its start, copying its captured parameters and Self into it; a var or out parameter, which only
// a nested routine may use (E2555 for an anonymous method, Binder.Bodies.cs), is held as its place's address (an open
// string's High in a field beside it, CapturedHigh, Lowerer.OpenStrings.cs), an open array parameter, which only a nested
// routine may use too, as its elements' address with its High beside it (Lowerer.OpenArrays.cs' OpenParameter), and so is a
// record's Self, which its method takes by reference (and an anonymous method may not capture either), and, where no
// anonymous method uses it, a parameter its function takes as the caller's variable (Lowerer.ConstReferences.cs), a value
// parameter and a const one (CapturedByAddress). Every use of
// a captured variable, its routine's own and the others', reads and writes the frame's field, so that all share the
// variable, as Delphi's anonymous methods share what they capture and its nested routines use their outer routine's
// variables, and the variable lives as long as a delegate that captured it. An anonymous method or a nested routine takes
// the frame around it first: the delegate's target, which keeps the frame alive, or the hidden first argument of a nested
// routine's calls. Its own frame holds the one it was given (outer$), through which those inside it reach the variables
// further out. A with statement's object that an anonymous method inside the statement uses is kept in its frame too
// (Lowerer.With.cs). An untyped parameter, which only a nested routine may use (E2555 for an anonymous method), is held as the
// address it holds (Lowerer.Methods.cs' UntypedHeld). A managed record (TO-DO-PAS "Native Pascal: A Custom Managed Record
// Captured by an Anonymous Method or Used by a Nested Routine, as dcc64") that only nested routines use is its routine's own
// local or parameter, as any other, and a managed Result its function's ResultPlace, their addresses in the frame; one an
// anonymous method captures is a field of its frame, which the platform begins when it makes the frame and ends when the frame
// goes, as a class's field (InFrame, MakeFrame). An inline variable of a program's block or of a unit's section that an
// anonymous method captures is its block's frame's, which a global holds (a finalization section's a local; BlockVariable,
// MakeFrame; TO-DO-PAS "Native Pascal: An Inline Variable of a Program's Main Block Captured by an Anonymous Method").
// Refused: capturing a [Weak] or [Unsafe] variable.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The key of a routine's Self among its captured variables, which no symbol declares.</summary>
    static readonly object CapturedSelf = new();
    /// <summary>The class every frame derives from: a root class without fields, as a counted class's base must be.</summary>
    const string FrameRoot = "$frame";
    bool frameRootDefined;
    /// <summary>Each nested routine of a function lowered, with the function's closures, for when the nested routine is lowered.</summary>
    readonly Dictionary<RoutineSymbol, (Closures Closures, ClosureOwner Owner)> nestedClosures = [];
    /// <summary>The frames of programs' blocks and units' initialization sections held as globals, by unit, which their units release (MakeFrame).</summary>
    readonly List<(UnitSymbol Unit, string Global, HType Type)> blockFrames = [];

    /// <summary>A routine, the main block, an anonymous method or a nested routine, whose captured variables its frame holds.</summary>
    sealed class ClosureOwner(Symbol? routine, ClosureOwner? parent, int index)
    {
        /// <summary>What the variables it declares have as their Container; null for the main block.</summary>
        public Symbol? Routine { get; } = routine;
        /// <summary>The owner around it; null for the function lowered.</summary>
        public ClosureOwner? Parent { get; } = parent;
        /// <summary>Its place among its function's owners, which names its frame class.</summary>
        public int Index { get; } = index;
        /// <summary>Its captured variables, each by its symbol (CapturedSelf for Self), and their fields in its frame.</summary>
        public Dictionary<object, string> Fields { get; } = [];
        public string? FrameClass { get; set; }
        public bool HasFrame => Fields.Count > 0;
        /// <summary>The owner whose frame it is given: its parent if that has a frame, else what its parent is given; null for none.</summary>
        public ClosureOwner? Given => Parent is null ? null : Parent.HasFrame ? Parent : Parent.Given;
        /// <summary>Its Result where a nested routine uses it; null otherwise.</summary>
        public VariableSymbol? CapturedResult => Fields.Keys.OfType<VariableSymbol>().FirstOrDefault(v => v.VariableKind == VariableKind.Result);
        /// <summary>The variables of the routines around it that its body names, each once, in the order it first names them (NestedUses).</summary>
        public List<Symbol> Uses { get; } = [];
    }

    /// <summary>The anonymous methods and nested routines of a function, those inside them included, and the variables they capture.</summary>
    sealed class Closures(string function)
    {
        /// <summary>The function they are written in, after which they are named.</summary>
        public string Function { get; } = function;
        public List<ClosureOwner> Owners { get; } = [];
        public ClosureOwner Root => Owners[0];
        public Dictionary<AnonymousMethodExpressionSyntax, ClosureOwner> Anonymous { get; } = [];
        /// <summary>Each captured variable's owner.</summary>
        public Dictionary<Symbol, ClosureOwner> OwnerOf { get; } = [];
        /// <summary>The captured variables an anonymous method uses, which it holds as a copy where a nested routine would reach the place.</summary>
        public HashSet<Symbol> AnonymousCaptures { get; } = [];
        /// <summary>Each with statement's object that a frame keeps (Lowerer.With.cs), the owner of that frame and its key there.</summary>
        public Dictionary<ExpressionSyntax, (ClosureOwner Owner, CapturedWith Key)> WithOwners { get; } = [];
        /// <summary>
        /// The type of the function's Self where it is captured, whether it is a class reference, and whether it is held as
        /// its place's address (a record's).
        /// </summary>
        public HType? SelfType { get; set; }
        public bool SelfIsClass { get; set; }
        public bool SelfByAddress { get; set; }
        public int Count { get; set; }

        public ClosureOwner Add(Symbol? routine, ClosureOwner? parent)
        {
            var owner = new ClosureOwner(routine, parent, Owners.Count);
            Owners.Add(owner);
            return owner;
        }
    }

    /// <summary>
    /// The anonymous methods in a function's statements and the routines nested in it, those inside them included, and
    /// what they capture, the function's own frame made at the start of its statements; nothing where it has neither. A
    /// method's Self is captured: an object, a class reference, or a record's address (self a pointer type), as a var
    /// parameter is (TO-DO-PAS "Native Pascal: Fields of a Record in Nested Routines").
    /// </summary>
    void FindClosures(IEnumerable<SyntaxNode> bodies, string function, HType? self, ImmutableArray<Stmt>.Builder into, SyntaxNode? at)
    {
        var closures = new Closures(function);
        var scans = new List<(ClosureOwner Owner, SyntaxNode Body)>();
        AddOwners(closures, closures.Add(current.Routine, null), current.Routine as RoutineSymbol, bodies, scans);
        if (scans.Count == 0) return;
        if (self is not null)
        {
            closures.Root.Fields[CapturedSelf] = "Self";
            closures.SelfType = self;
            closures.SelfIsClass = current.SelfIsClass;
            closures.SelfByAddress = self is PointerType;
        }
        var bodyOwners = new Dictionary<SyntaxNode, ClosureOwner>();
        foreach (var (owner, body) in scans) bodyOwners[body] = owner;
        foreach (var (owner, body) in scans)
            foreach (var name in body.DescendantNodes<IdentifierNameSyntax>())
            {
                // A name of a with statement's object outside the body: the object kept in a frame, or its variable captured (Lowerer.With.cs).
                if (compilation.GetWith(name) is { } target && !Inside(target, body))
                {
                    if (CaptureWith(closures, target, bodyOwners) is { } withVariable) Capture(owner, withVariable);
                    continue;
                }
                Capture(owner, name);
            }
        current.Closures = closures;
        current.Owner = closures.Root;
        MakeFrame(closures.Root, into, at);

        // A local or a parameter of a routine around the owner that names it captured, in that routine's frame.
        void Capture(ClosureOwner owner, IdentifierNameSyntax name)
        {
            // The name of a function around it beginning an assignment's target (Outer := N, Outer.X := N): that function's
            // Result (Lowerer.Places.cs).
            var named = SymbolAt(name) is RoutineSymbol && BeginsTarget(name) ? ResultNamed(name, owner.Routine) : null;
            // A variable declared absolute: what it overlays, captured in its place (Lowerer.Absolute.cs); an inline constant whose
            // value is no constant expression, its local (Lowerer.InlineConstants.cs).
            var symbol = Storage(InlineConstantLocal(SymbolAt(name)) ?? SymbolAt(name));
            if (named is null && symbol is not (VariableSymbol { VariableKind: VariableKind.Local or VariableKind.Result } or ParameterSymbol)
                || (named ?? symbol) is not { } variable)
                return;
            // Its owner: the routine, anonymous method or nested routine around the one that names it; a program's block or a
            // unit's section, which no routine is, for an inline variable of its own (BlockVariable).
            ClosureOwner? declaring = null;
            for (var candidate = owner.Parent; candidate is not null && declaring is null; candidate = candidate.Parent)
                if (candidate.Routine is not null ? ReferenceEquals(candidate.Routine, variable.Container) : candidate.Parent is null && BlockVariable(variable))
                    declaring = candidate;
            if (declaring is null) return;
            if (!owner.Uses.Contains(variable)) owner.Uses.Add(variable);
            // Used by an anonymous method, or by a routine nested in one, inside the routine that declares it.
            for (var user = owner; user is not null && user != declaring; user = user.Parent)
                if (closures.Anonymous.ContainsValue(user))
                {
                    closures.AnonymousCaptures.Add(variable);
                    break;
                }
            // An open array parameter or an untyped one an anonymous method uses, which dcc64 refuses (E2555; Binder.Bodies.cs'
            // CheckCapture).
            if (variable is ParameterSymbol { Type: { } opened } && IsOpenArray(opened) && closures.AnonymousCaptures.Contains(variable))
            {
                Refuse(name, "capturing an open array parameter in an anonymous method");
                return;
            }
            if (variable is ParameterSymbol { Type: null } && closures.AnonymousCaptures.Contains(variable))
            {
                Refuse(name, "capturing an untyped parameter in an anonymous method");
                return;
            }
            if (declaring.Fields.ContainsKey(variable)) return;
            if (CaptureRefusal(variable) is { } refusal)
            {
                Refuse(name, refusal);
                return;
            }
            var field = variable.Name;
            for (int i = 2; declaring.Fields.ContainsValue(field); i++) field = variable.Name + "$" + i;
            declaring.Fields[variable] = field;
            closures.OwnerOf[variable] = declaring;
            // An open string parameter: its High beside its variable's address (Lowerer.OpenStrings.cs); an open array
            // parameter: its High beside its elements' address (Lowerer.OpenArrays.cs' OpenParameter).
            if (variable is ParameterSymbol open && (IsOpenString(open) || IsOpenArray(open.Type))) declaring.Fields[new CapturedHigh(open)] = field + "$high";
        }
    }

    /// <summary>
    /// The owners inside one: the anonymous methods of its statements, each after those around it, in source order, and the
    /// routines nested in it (in a generic instance's body, their copies with the arguments' types), with those inside them.
    /// </summary>
    void AddOwners(Closures closures, ClosureOwner parent, RoutineSymbol? routine, IEnumerable<SyntaxNode> bodies, List<(ClosureOwner, SyntaxNode)> scans)
    {
        foreach (var body in bodies)
            foreach (var method in body.DescendantNodes<AnonymousMethodExpressionSyntax>())
            {
                var around = method.Parent?.FirstAncestorOrSelf<AnonymousMethodExpressionSyntax>();
                var outer = around is not null && closures.Anonymous.TryGetValue(around, out var made) ? made : parent;
                // In a generic instance's body, the anonymous method's copy with the arguments' types (Lowerer.Generics.cs).
                var owner = closures.Anonymous[method] = closures.Add(SymbolAt(method), outer);
                scans.Add((owner, method.Block));
            }
        foreach (var symbol in routine?.Locals?.Symbols ?? [])
        {
            if (symbol is not RoutineSymbol { Intrinsic: Intrinsic.None, IsExternal: false } nested
                || (nested.Implementation ?? nested.Declaration) is not RoutineDeclarationSyntax { Body: { } nestedBody }) continue;
            var owner = closures.Add(nested.BodyRoutine, parent);
            nestedClosures[nested] = (closures, owner);
            scans.Add((owner, nestedBody.Block));
            AddOwners(closures, owner, nested.BodyRoutine, [nestedBody.Block], scans);
        }
    }

    /// <summary>
    /// Whether a variable is an inline variable of a program's block or of a unit's initialization or finalization section, its
    /// loops' too, not of an anonymous method in it: one that no routine declares, which the block's own frame holds where an
    /// anonymous method captures it, as dcc64 37.0 compiles it (TO-DO-PAS "Native Pascal: An Inline Variable of a Program's Main
    /// Block Captured by an Anonymous Method").
    /// </summary>
    static bool BlockVariable(Symbol variable) =>
        variable is VariableSymbol { VariableKind: VariableKind.Local, IsInline: true, Container: null, Declaration: { } declaration }
        && declaration.FirstAncestorOrSelf<AnonymousMethodExpressionSyntax>() is null;

    /// <summary>Why a variable cannot be captured; null where it can.</summary>
    string? CaptureRefusal(Symbol variable) => variable switch
    {
        VariableSymbol local when IsUncounted(local, out _) => "capturing a [Weak] or [Unsafe] variable",
        _ => null,
    };

    /// <summary>
    /// Whether a variable is a managed record (or a record or a static array holding one) that an anonymous method captures, a
    /// copy in its owner's frame (not CapturedByAddress): the frame's field, which the platform begins when it makes the frame,
    /// the last captured first, and ends when the frame goes, the first captured first, as a class's field (Lowerer.ManagedRecords.cs'
    /// ValueHooks), as dcc64 37.0 begins and ends it; the routine neither initializes nor finalizes it itself, an inline variable
    /// neither where it is declared nor where its block ends (TO-DO-PAS "Native Pascal: A Custom Managed Record Captured by an
    /// Anonymous Method or Used by a Nested Routine, as dcc64").
    /// </summary>
    bool InFrame(Symbol variable) =>
        IsManaged(TypeOfCaptured(variable)) && current.Closures is { } closures && closures.OwnerOf.ContainsKey(variable) && !CapturedByAddress(variable, closures);

    /// <summary>A captured variable's type: a variable's or a parameter's; null for another key.</summary>
    static TypeSymbol? TypeOfCaptured(object key) => key switch
    {
        VariableSymbol variable => variable.Type,
        ParameterSymbol parameter => parameter.Type,
        _ => null,
    };

    /// <summary>
    /// Whether a captured variable is held as its place's address: a var or out parameter's, and, where only nested routines
    /// use it, as they reach Delphi's in their outer routine's frame, a parameter its function takes as the caller's variable
    /// (Lowerer.ConstReferences.cs), a value parameter, a const parameter and a local. The routine keeps such a value parameter
    /// or local in its own place, owns it (its address taken) and finalizes it itself: one it holds (an interface, a dynamic
    /// array, an anonymous method: HeldType) among the parameters it holds, the first first (TO-DO-PAS "Native Pascal: An
    /// Interface Parameter a Nested Routine Uses Released in Its Place"), the others after the parameters it copies
    /// (NestedRelease; TO-DO-PAS "Native Pascal: A Parameter a Nested Routine Uses Beside an Anonymous Method's Frame"), as
    /// dcc64 37.0 does, which an anonymous method's frame, where the routine has one, no longer holds. A const parameter is
    /// read in place, uncounted, as dcc64 37.0 reads it, neither copied into the frame nor held for it (an interface's _AddRef
    /// and _Release, a string's count), the platform holding it only where something may write a counted value through its
    /// address (TO-DO "Platform: A Parameter's Address Taken Without Holding It"; TO-DO-PAS "Native Pascal: A Const Interface
    /// Parameter a Nested Routine Uses"). An anonymous method holds a copy of what it captures, made when the routine starts,
    /// as dcc64 37.0's does, a const parameter too; Result is a copy as well. An
    /// anonymous method names no nested routine, the binder's E2555 (Binder.Bodies.cs' BindAnonymousMethod), as dcc64's. An
    /// open array parameter, which only a nested routine may use (E2555 for an anonymous method), is held as its elements'
    /// address itself, which its routine never changes after its prologue (a value one's copy made there), beside its High
    /// (CapturedHigh), so that the nested routine reads and writes the elements the routine does (TO-DO-PAS "Native Pascal:
    /// An Outer Routine's Open Array Parameter in a Nested Routine"). An untyped parameter, var, const or out, is held as the
    /// address it is, which its routine never changes, so that the nested routine reads and writes the caller's variable
    /// (TO-DO-PAS "Native Pascal: An Untyped Parameter Used by a Nested Routine, as dcc64"). A function's Result of a managed
    /// record, which only a nested routine may use (E2555 for an anonymous method), is held as the address of its ResultPlace,
    /// the storage its caller gave, which the nested routine reads and writes, as dcc64 37.0's (TO-DO-PAS "Native Pascal: A
    /// Custom Managed Record Captured by an Anonymous Method or Used by a Nested Routine, as dcc64").
    /// </summary>
    bool CapturedByAddress(object key, Closures closures) =>
        !(key is ParameterSymbol opened && IsOpenArray(opened.Type)) && key is not ParameterSymbol { Type: null }
        && (key is ParameterSymbol { Modifier: ParameterModifier.Var or ParameterModifier.Out }
        || key is ParameterSymbol parameter && !closures.AnonymousCaptures.Contains(parameter)
            && (referencedParameters.Contains(parameter) || parameter.Modifier is ParameterModifier.Value or ParameterModifier.Const or ParameterModifier.ConstRef)
        || key is VariableSymbol { VariableKind: VariableKind.Local } local && !closures.AnonymousCaptures.Contains(local)
        || key is VariableSymbol { VariableKind: VariableKind.Result, Type: var result } && IsManaged(result));

    /// <summary>
    /// The variables an owner declares that only routines nested in it use (CapturedByAddress), in the order dcc64 37.0 first
    /// names them as it compiles those routines: each nested routine after the routines nested in it, siblings in their order,
    /// each one's names in its body's order (NestedRelease).
    /// </summary>
    List<Symbol> NestedUses(ClosureOwner owner, Closures closures)
    {
        var order = new List<Symbol>();
        Visit(owner);
        return order;

        void Visit(ClosureOwner around)
        {
            foreach (var inner in closures.Owners)
            {
                if (inner.Parent != around || closures.Anonymous.ContainsValue(inner)) continue;
                Visit(inner);
                foreach (var variable in inner.Uses)
                    if (closures.OwnerOf.TryGetValue(variable, out var declaring) && declaring == owner && CapturedByAddress(variable, closures) && !order.Contains(variable))
                        order.Add(variable);
            }
        }
    }

    /// <summary>
    /// A variable the function lowered declares that only its nested routines use (CapturedByAddress), as the function reaches
    /// it without its frame, which its end may have given up already: its local or its value parameter, and its Result of a
    /// managed record, its ResultPlace; null for any other.
    /// </summary>
    Expr? OwnPlace(Symbol variable, SyntaxNode at)
    {
        if (current.Closures is not { } closures || current.Owner is not { } owner || CapturedOwner(variable) != owner || !CapturedByAddress(variable, closures))
            return null;
        return variable switch
        {
            VariableSymbol { VariableKind: VariableKind.Result } when current.ResultGiven => new ResultPlace { Span = SpanOf(at) },
            VariableSymbol local when current.TryGetName(local, out var slot) => new LocalRef(slot) { Span = SpanOf(at) },
            ParameterSymbol { Modifier: ParameterModifier.Value } parameter when !referencedParameters.Contains(parameter) && current.TryGetName(parameter, out var name)
                => new ParamRef(name) { Span = SpanOf(at) },
            _ => null,
        };
    }

    /// <summary>
    /// A managed record (or a record or a static array holding one) that only the nested routines of the function lowered use,
    /// in that function: its own place (OwnPlace), not through its frame, so that the platform gives a call of a managed result
    /// assigned to it the place itself, as dcc64 37.0 gives a local, a value parameter and Result, where a nested routine's
    /// assignment through the frame goes through a temporary and Assign, as dcc64's does (TO-DO-PAS "Native Pascal: A Custom
    /// Managed Record Captured by an Anonymous Method or Used by a Nested Routine, as dcc64"); null for any other.
    /// </summary>
    Expr? OwnManaged(Symbol variable, SyntaxNode at) => IsManaged(TypeOfCaptured(variable)) ? OwnPlace(variable, at) : null;

    /// <summary>Whether a value parameter of a type is one a routine holds rather than copies, as dcc64 37.0 does: an interface, a dynamic array, an anonymous method.</summary>
    static bool HeldType(TypeSymbol? type) =>
        type is not null && TypeRelations.Root(type) is var root
        && (root.TypeKind is TypeKind.Interface or TypeKind.DynamicArray || root.TypeKind == TypeKind.Procedural && root.IsReference);

    /// <summary>
    /// An owner's frame, made at the start of its function: a new object, its captured parameters and Self copied in, and the
    /// frame it was given. One holding a managed record an anonymous method captures (InFrame), which the platform begins as it
    /// makes the frame, is made after the routine's value parameters are copied and its managed locals initialized, its
    /// statements kept until then (FunctionContext.DeferredFrame, LowerBody), and its managed value parameters are assigned their
    /// copies by the type's assignment (Assign) after it is made, in the parameters' order, as dcc64 37.0 makes it (TO-DO-PAS
    /// "Native Pascal: A Custom Managed Record Captured by an Anonymous Method or Used by a Nested Routine, as dcc64"); but not
    /// in the main block or a unit's section, which have no locals of their own. The frame of a program's block or of a unit's
    /// initialization section that holds its inline variables (BlockVariable) is a global of its unit's, made where the block
    /// or the section starts, after the unit's globals' Initialize (the program's class constructors and globals' Initialize
    /// before it, Lowerer.Context.cs' LowerMain), and released after the unit's other globals are finalized (blockFrames,
    /// Lowerer.ManagedRecords.cs' UnitGlobalsFinalization), before its class destructors, as dcc64 37.0 holds it (TO-DO-PAS
    /// "Native Pascal: An Inline Variable of a Program's Main Block Captured by an Anonymous Method"; a finalization section's,
    /// a local, given up as its statements end, Lowerer.Libraries.cs' LowerUnitSection).
    /// </summary>
    void MakeFrame(ClosureOwner owner, ImmutableArray<Stmt>.Builder into, SyntaxNode? at)
    {
        if (!owner.HasFrame || current.Closures is not { } closures) return;
        var frameClass = FrameOf(owner, closures, at);
        Expr frame;
        if (current.Routine is null && current.FrameUnit is { } unit && owner.Fields.Keys.Any(key => key is VariableSymbol))
        {
            var global = closures.Function + ".$frame";
            globals.Add(new Global(global, new ClassType(frameClass)) { Span = SpanOf(at) });
            blockFrames.Add((unit, global, new ClassType(frameClass)));
            current.FrameLocal = global;
            current.FrameIsGlobal = true;
            frame = new GlobalRef(global);
        }
        else
        {
            // Described by its own name, holding the variables it keeps for a debugger (Lowerer.DebugData.cs).
            var frameName = current.AddLocal("$frame", new ClassType(frameClass), FrameDebug("$frame", owner, closures, given: false));
            current.FrameLocal = frameName;
            frame = new LocalRef(frameName);
        }
        var made = into;
        if (current.Routine is not null && owner.Fields.Keys.Any(key => key is Symbol variable && InFrame(variable)))
        {
            made = ImmutableArray.CreateBuilder<Stmt>();
            current.DeferredFrame = made;
        }
        made.Add(new Assign(frame, new New(frameClass, frameClass + ".$new", [])));
        if (owner.Given is not null && current.GivenName is { } given) made.Add(new Assign(new FieldRef(frame, frameClass, "outer$"), new ParamRef(given)));
        foreach (var (key, field) in owner.Fields)
        {
            if (key == CapturedSelf && current.SelfName is { } self)
                made.Add(new Assign(new FieldRef(frame, frameClass, field), closures.SelfByAddress ? new AddressOf(new ParamRef(self)) : new ParamRef(self)));
            // A ShortString parameter that may be a shorter variable copied by its length (HoldsShorter, Lowerer.ConstReferences.cs).
            else if (key is ParameterSymbol shorter && !CapturedByAddress(key, closures) && HoldsShorter(shorter) && current.TryGetName(shorter, out var named)
                && Lower(shorter.Type, at) is StructType shortType)
                made.Add(new ExprStmt(SystemCall("_SStrAssign", FirstElement(new FieldRef(frame, frameClass, field), shortType), Int(255),
                    FirstElement(new ParamRef(named), shortType))));
            else if (key is ParameterSymbol parameter && !InFrame(parameter) && current.TryGetName(parameter, out var name))
                made.Add(new Assign(new FieldRef(frame, frameClass, field), CapturedByAddress(key, closures) ? new AddressOf(new ParamRef(name)) : new ParamRef(name)));
            // An open string parameter's High (Lowerer.OpenStrings.cs).
            else if (key is CapturedHigh open && current.TryGetHigh(open.Parameter, out var high))
                made.Add(new Assign(new FieldRef(frame, frameClass, field), new ParamRef(high)));
            // A function's Result of a managed record a nested routine uses: the address of the storage its caller gave, the
            // function's ResultPlace (OwnPlace; Lowerer.Declarations.cs' LowerBody).
            else if (key is VariableSymbol { VariableKind: VariableKind.Result } && CapturedByAddress(key, closures))
                made.Add(new Assign(new FieldRef(frame, frameClass, field), new AddressOf(new ResultPlace())));
            // A local only nested routines use: a local of the function's own, whose address the frame holds (OwnPlace).
            else if (key is VariableSymbol local && CapturedByAddress(key, closures))
            {
                var slot = current.AddLocal(local.Name, SlotType(local, local.Type, at), LocalDebug(local));
                current.Bind(local, slot);
                made.Add(new Assign(new FieldRef(frame, frameClass, field), new AddressOf(new LocalRef(slot))));
            }
        }
        // A managed value or const parameter an anonymous method captures: its frame's field, begun as the frame is made, assigned
        // the routine's copy (Lowerer.ManagedRecords.cs' CopyManagedParameter) or the caller's variable, in the parameters' order.
        foreach (var parameter in current.Routine?.BodyRoutine.Parameters ?? [])
            if (owner.Fields.TryGetValue(parameter, out var field) && InFrame(parameter) && current.TryGetName(parameter, out var name))
                AssignValue(new FieldRef(frame, frameClass, field), new ParamRef(name), parameter.Type!, (parameter.Declaration ?? at)!, made);
    }

    /// <summary>An owner's frame class, a counted class of its captured variables (and the frame it is given, outer$), defined when first named.</summary>
    string FrameOf(ClosureOwner owner, Closures closures, SyntaxNode? at)
    {
        if (owner.FrameClass is { } made) return made;
        if (!frameRootDefined)
        {
            frameRootDefined = true;
            classes.Add(new ClassDef(FrameRoot, null, [], []));
        }
        var name = closures.Function + "$frame" + (owner.Index == 0 ? "" : owner.Index.ToString());
        owner.FrameClass = name;
        var fields = ImmutableArray.CreateBuilder<Field>();
        foreach (var (key, field) in owner.Fields)
            fields.Add(new Field(field, key switch
            {
                // An untyped parameter: the address it is (CapturedByAddress), its function's parameter's type.
                ParameterSymbol { Type: null } => BytePointer,
                ParameterSymbol parameter when CapturedByAddress(parameter, closures) => new PointerType(Lower(parameter.Type, at)),
                ParameterSymbol parameter => Lower(parameter.Type, at),
                VariableSymbol variable when CapturedByAddress(variable, closures) => new PointerType(SlotType(variable, variable.Type, at)),
                VariableSymbol variable => SlotType(variable, variable.Type, at),
                CapturedWith with => with.Type,
                CapturedHigh => HType.I32,
                _ => closures.SelfType ?? HType.Object,
            }));
        // In the reverse of their order, since the platform releases an object's fields from the last: so the captured variables
        // are released in their order when the frame goes, as dcc64 37.0 releases them, after the frame it was given, the last
        // field, and a managed record's begun the last captured first (InFrame), as dcc64 begins them (TO-DO-PAS "Native Pascal:
        // A Custom Managed Record Captured by an Anonymous Method or Used by a Nested Routine, as dcc64").
        fields.Reverse();
        if (owner.Given is { } given) fields.Add(new Field("outer$", new ClassType(FrameOf(given, closures, at))));
        classes.Add(new ClassDef(name, FrameRoot, fields.ToImmutable(), []) { Counted = true });
        functions.Add(new Function(name + ".$new", FunctionKind.Constructor, name, [new Parameter("Self", new ClassType(name))], HType.Void, [], H.Block.Of()));
        return name;
    }

    /// <summary>The owner of a variable that an anonymous method or a nested routine captures; null for any other.</summary>
    ClosureOwner? CapturedOwner(Symbol variable) =>
        current.Closures is { } closures && closures.OwnerOf.TryGetValue(variable, out var owner) ? owner : null;

    /// <summary>A captured variable's place: its field in its owner's frame (the place it holds the address of, for a var or out parameter).</summary>
    Expr CapturedPlace(object key, ClosureOwner owner, SyntaxNode? at)
    {
        if (FrameAt(owner, at) is not { } frame || owner.FrameClass is null) return Refused(at, "a captured variable without its frame");
        Expr field = new FieldRef(frame, owner.FrameClass, owner.Fields[key]) { Span = SpanOf(at) };
        bool byAddress = current.Closures is { } closures && CapturedByAddress(key, closures) || key == CapturedSelf && current.Closures is { SelfByAddress: true };
        return byAddress ? new Deref(field) { Span = SpanOf(at) } : field;
    }

    /// <summary>
    /// An owner's frame as the function being lowered reaches it: its own frame, or the one it was given, through each
    /// frame's outer$ out to the owner's; null where it cannot.
    /// </summary>
    Expr? FrameAt(ClosureOwner owner, SyntaxNode? at)
    {
        if (current.Owner is not { } here) return null;
        Expr frame;
        ClosureOwner? reached;
        if (here.HasFrame && current.FrameLocal is { } local) (frame, reached) = (current.FrameIsGlobal ? (Expr)new GlobalRef(local) : new LocalRef(local), here);
        else if (current.GivenName is { } given) (frame, reached) = (new ParamRef(given), here.Given);
        else return null;
        while (reached is not null && reached != owner)
        {
            frame = new FieldRef(frame, reached.FrameClass!, "outer$") { Span = SpanOf(at) };
            reached = reached.Given;
        }
        return reached is null ? null : frame;
    }

    /// <summary>The frame a nested routine takes first, as the function calling it or naming it reaches it; null where it takes none.</summary>
    Expr? NestedFrame(RoutineSymbol routine, SyntaxNode at)
    {
        if (!nestedClosures.TryGetValue(routine, out var nested) || nested.Owner.Given is not { } given) return null;
        return FrameAt(given, at) ?? Refused(at, "a nested routine's call without the frame around it");
    }

    /// <summary>
    /// The function's Result as a place: its ResultPlace where its caller gives it, a managed record's too where a nested routine
    /// uses it (CapturedByAddress); else its local, or its frame's field where a nested routine uses it.
    /// </summary>
    Expr ResultRef(SyntaxNode? at) =>
        current.ResultGiven ? new ResultPlace { Span = SpanOf(at) }
        : current.Owner is { CapturedResult: { } captured } owner ? CapturedPlace(captured, owner, at) : new LocalRef(current.ResultLocal!);

    /// <summary>
    /// Self in the function being lowered: its parameter in a method, its frame's field in an anonymous method or a nested
    /// routine of one; null elsewhere. For a name a with statement's object has, that object (Lowerer.With.cs).
    /// </summary>
    Expr? SelfRef(SyntaxNode at) =>
        WithObjectOf(at) is { } with ? WithInstance(with, at)
        : current.SelfName is { } self ? new ParamRef(self)
        : current.Closures?.Root is { } root && root.Fields.ContainsKey(CapturedSelf) && current.Owner != root ? CapturedPlace(CapturedSelf, root, at) : null;

    /// <summary>An anonymous method as a delegate of a reference to type: its function, lowered now, bound to the frame around it.</summary>
    Expr AnonymousMethod(AnonymousMethodExpressionSyntax anonymous, TypeSymbol target)
    {
        if (current.Closures is not { } closures || !closures.Anonymous.TryGetValue(anonymous, out var owner)
            || SymbolAt(anonymous) is not RoutineSymbol routine)
            return Refused(anonymous, "this anonymous method");
        var type = Lower(target, anonymous);
        // One whose parameters or result name NativeInt where its type's name Int64 (NativeUInt and UInt64, a TArray<NativeInt>
        // and a TArray<Int64>), which the binder takes as dcc64 37.0 does (TO-DO-PAS "Native Pascal: NativeInt as Int64 in
        // Signatures"): its function's delegate (own) is not its type's. Where they pass alike, a delegate of its type made of
        // its function as it is (Lowerer.Procedural.cs' DelegatesPassAlike; TO-DO-PAS "Native Pascal: A Procedural Value
        // Assigned to a Variable of NativeInt's Other Type"); where an open array's elements differ, a delegate of its type
        // calls it through a thunk (Win64Adapted; TO-DO-PAS "Native Pascal: A Routine Given to a Procedural Type That Names
        // NativeInt's Other Type"); a generic instance of the other type argument refused (TBox<NativeInt> for TBox<Int64>).
        var own = TypeRelations.Root(target).Signature is { } signature && !TypeRelations.SameSignature(signature, routine) ? DelegateOfSignature(routine, anonymous) : null;
        if (own is not null && type is DelegateType alike && DelegatesPassAlike(own, alike)) own = null;
        if (own is not null && (type is not DelegateType typeDelegate || !Win64Delegates(own, typeDelegate)))
            return Refused(anonymous, "an anonymous method whose type names a generic instance of Int64 where it names one of NativeInt (or UInt64 and NativeUInt)");
        // The frame it is given, as the function that makes it holds it: its own, or the one it was given.
        Expr? given = owner.Given is { } frameOwner ? FrameAt(frameOwner, anonymous) : null;
        if (owner.Given is not null && given is null) return Refused(anonymous, "this anonymous method");
        var name = closures.Function + "$anon" + ++closures.Count;
        var saved = current;
        // Its variables described for a debugger as its routine's are (Lowerer.DebugData.cs).
        var function = new FunctionContext(routine) { Closures = closures, Owner = owner, SelfIsClass = closures.SelfIsClass, Described = saved.Described };
        current = function;
        try
        {
            var parameters = ImmutableArray.CreateBuilder<Parameter>();
            if (owner.Given is { } frameGiven)
            {
                function.GivenName = function.NewName("$given");
                parameters.Add(new Parameter(function.GivenName, new ClassType(FrameOf(frameGiven, closures, anonymous))));
            }
            var statements = ImmutableArray.CreateBuilder<Stmt>();
            // Its parameters as its type's delegate takes them, those passed by reference too (Lowerer.ConstReferences.cs).
            DeclareParameters(routine.Parameters, function, parameters, statements, TypeRelations.Root(target).Signature?.Parameters);
            MakeFrame(owner, statements, anonymous);
            var returns = routine.ReturnType is { } returnType ? Lower(returnType, anonymous.ReturnType) : HType.Void;
            LowerBody(routine, returns, anonymous.Block, anonymous, statements);
            functions.Add(new Function(name, FunctionKind.Static, null, WithDebug(parameters.ToImmutable(), routine.Parameters), returns, [.. function.Locals],
                new H.Block(statements.ToImmutable())) { Span = SpanOf(anonymous) });
        }
        finally
        {
            current = saved;
        }
        return Win64Adapted(new MakeDelegate(name, given, own ?? type) { Span = SpanOf(anonymous) }, own, type, SpanOf(anonymous));
    }
}

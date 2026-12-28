// COM interfaces (TO-DO-PAS "Native Pascal: COM Interfaces and Imports by Index"): an interface with a GUID that derives
// from IUnknown, directly or through COM interfaces, and declares each of its methods stdcall or safecall, as Windows'
// interfaces are declared in Delphi's units, is HNIR's COM interface (InterfaceDef.ComId, its GUID; TO-DO "Platform: COM
// Interface Pointers and Imports by Ordinal"): a reference is the COM object's pointer, whose table holds IUnknown's three
// methods, then its COM base's, then its own, each called in Windows x64's convention; its references are counted by the
// object's _AddRef and _Release, converted between COM interfaces by QueryInterface (as, EIntfCastError where the object
// refuses), and given to and taken from external routines, an out one released and cleared before the call, an untyped out
// one too (TO-DO-PAS "Native Pascal: COM's Remaining Parts"). Every other interface stays HNIR's counted interface
// (Lowerer.Interfaces.cs), so that a program's own interfaces keep TInterfacedObject's counting, as, Supports and
// GetInterface. A COM method's parameters are those Windows x64 passes natively: integers, characters, Booleans,
// enumerations, reals, pointers, dynamic arrays (by value or const, as their first element's address, nil for an empty
// one) and COM references by value, var and out ones of those (not dynamic arrays) and of records, and records by value
// (const ones among them) as Windows x64 passes them, one of 1, 2, 4 or 8 bytes as an integer of its size and any other as
// the address of a copy; its result one of those or a COM reference. A safecall method is the stdcall method Windows calls:
// its result an out parameter after the others, an HRESULT returned, which a call checks, a failure given to System's
// _SafeCallError (SafeCallErrorProc, then SysUtils' ESafecallException or runtime error 229, as Delphi's). A class
// implements COM interfaces as any (Lowerer.Interfaces.cs), and the platform's tables count a TInterfacedObject by its own
// _AddRef and _Release (TO-DO-PAS "Platform: COM Tables of Self-Counting Classes"), so that Windows' references keep it
// alive, and Windows' QueryInterface calls the class's own; its method of a safecall one returns the HRESULT of its
// SafeCallException where it raises. A COM reference converted to IInterface (IUnknown) is the program's object's own
// IInterface (ComAsUnknown), a COM object of another's wrapped by System's _TComObjectReference, whose QueryInterface asks
// the object, so that Supports and as find its interfaces; an object asked for a COM interface it implements by its GUID
// (GetInterface, QueryInterface, Supports, as) gives the platform's reference. A COM method's out IUnknown and a safecall
// method's IUnknown result are the COM object's IUnknown Windows stores, taken after the call with the count the method
// gave it, as the program's object's own IInterface or a COM object of another's wrapped, a variable assigned the result
// cleared before the call, as dcc64 37.0 counts them (TO-DO-PAS "Native Pascal: An out IUnknown Parameter and a safecall
// IUnknown Result as dcc64's"), and a COM method's out WideString and a safecall method's WideString result the BSTR it
// stores, taken as a string and freed; an IUnknown given to an untyped out parameter where a COM reference is stored
// (CoCreateInstance, IEnumUnknown.Next, Supports by a COM interface's GUID) goes through a COM temporary, wrapped after the
// call (CallWrites); a class's method of one gives Windows its object's IUnknown, the reference's count moved there, or a
// BSTR (TO-DO-PAS "Native Pascal: COM's Out IUnknowns and the Rest of Winapi.ActiveX"). A const
// [Ref] record, or a [Ref] const one, is passed by its address whatever its size, the caller's variable's own (a copy's for
// a function's result; TO-DO-PAS "Native Pascal: COM Methods' const [Ref] Records"), and so is a const managed record of a
// size other than 1, 2, 4 or 8 bytes (an OleVariant, IPropertyBag.Write's; TO-DO-PAS "Compile VCL: COM's Interfaces in
// Winapi.ActiveX"), as Delphi passes them.
// Refused: any other parameter or result.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    readonly Dictionary<TypeSymbol, bool> comInterfaces = [];
    /// <summary>The var and out record parameters of COM methods, which take their arguments' addresses.</summary>
    readonly HashSet<ParameterSymbol> comAddressed = [];
    /// <summary>The records by value of COM methods, each with the type Windows x64 passes it as: an integer of its size, or a copy's address.</summary>
    readonly Dictionary<ParameterSymbol, HType> comRecords = [];
    /// <summary>The COM interfaces' HNIR names, and the GUIDs of those GetInterface finds when a class lists them.</summary>
    readonly HashSet<string> comNames = [];
    readonly List<(string Name, Guid Guid)> comGuids = [];
    /// <summary>The COM methods whose functions differ from a Pascal method's (a record by value, a var or out one, safecall), which a class implements through a thunk.</summary>
    readonly HashSet<string> comAdapted = [];
    /// <summary>The safecall methods' functions, each with its result's out parameter's type (null for a procedure's).</summary>
    readonly Dictionary<string, HType?> comSafecalls = [];
    /// <summary>The IUnknown (IInterface) parameters by value of COM methods, which take a COM object's IUnknown.</summary>
    readonly HashSet<ParameterSymbol> comUnknowns = [];
    /// <summary>The dynamic array parameters by value or const of COM methods, passed as their first element's address (nil for an empty one).</summary>
    readonly HashSet<ParameterSymbol> comDynamicArrays = [];
    /// <summary>The COM methods that take a dynamic array parameter, which a Pascal class cannot implement from a raw pointer.</summary>
    readonly HashSet<string> comDynamicArrayMethods = new(StringComparer.Ordinal);
    /// <summary>The const parameters of COM methods of a COM interface type, given a place's reference uncounted (ArgumentsFor).</summary>
    readonly HashSet<ParameterSymbol> comConstInterfaces = [];
    /// <summary>The untyped parameters of COM methods.</summary>
    readonly HashSet<ParameterSymbol> comUntyped = [];
    /// <summary>The out IUnknown (IInterface) parameters of COM methods, where Windows stores a COM object's IUnknown.</summary>
    readonly HashSet<ParameterSymbol> comOutUnknowns = [];
    /// <summary>The out WideString parameters of COM methods, where Windows stores a BSTR.</summary>
    readonly HashSet<ParameterSymbol> comOutStrings = [];
    /// <summary>The safecall methods' functions whose result is an IUnknown (a COM object's), or a WideString (a BSTR).</summary>
    readonly HashSet<string> comUnknownResults = [];
    readonly HashSet<string> comStringResults = [];
    /// <summary>
    /// The name SafecallCall's temporaries of safecall IUnknown results begin with, by which AssignValue knows the call's
    /// value, whose variable it clears before the call.
    /// </summary>
    const string SafecallUnknownName = "safecallunknown";
    bool comUnknownUsed;

    /// <summary>System's _IComUnknown, the COM interface of a COM object's IUnknown.</summary>
    InterfaceType ComUnknownType => new(InterfaceOf(SystemTypeSymbol("_IComUnknown"), null));

    /// <summary>Whether a parameter of a COM method or an external routine is an IUnknown (IInterface) by value or const, which takes a COM object's IUnknown.</summary>
    bool IsUnknownParameter(ParameterSymbol parameter) => parameter.Type is { } type && parameter.Modifier is ParameterModifier.Value or ParameterModifier.Const
        && TypeRelations.Root(type) == TypeRelations.Root(IInterfaceType);

    /// <summary>Whether a type is IUnknown (IInterface), Delphi's IUnknown, which a COM object's IUnknown is wrapped as.</summary>
    bool IsUnknownType(TypeSymbol? type) => type is not null && TypeRelations.Root(type) == TypeRelations.Root(IInterfaceType);

    /// <summary>Whether a type is WideString, which COM's methods take as a BSTR.</summary>
    static bool IsWideString(TypeSymbol? type) => type is not null && TypeRelations.Root(type) is { TypeKind: TypeKind.String } root
        && root.Name.Equals("WideString", StringComparison.OrdinalIgnoreCase);

    /// <summary>COM's BSTR, a pointer to its characters.</summary>
    static PointerType BstrType => new(HType.Char);

    /// <summary>System's conversions of BSTRs, named while the lowering runs, for the calls and the thunks FinishInterfaces writes.</summary>
    void UseBstrs()
    {
        SystemFunction("_BstrToString");
        SystemFunction("_StringToBstr");
    }

    /// <summary>Whether a parameter is declared [Ref], which Delphi passes by reference whatever its size (a const record Windows takes by pointer).</summary>
    static bool IsRefParameter(ParameterSymbol parameter) => parameter.Declaration is ParameterSyntax syntax
        && syntax.Attributes.Concat(syntax.ModifierAttributes).SelectMany(list => list.Attributes)
            .Any(attribute => NameText(attribute.Name) is var name && (name.Equals("Ref", StringComparison.OrdinalIgnoreCase) || name.Equals("RefAttribute", StringComparison.OrdinalIgnoreCase)));

    /// <summary>
    /// An IInterface as a COM object's IUnknown that Windows keeps, counted (System's _ComUnknownOf): a COM method's out IUnknown
    /// and a safecall method's IUnknown result a class's method gives; nil as it is. A parameter is ComUnknownArgument's.
    /// </summary>
    Expr ComUnknownValue(Expr value)
    {
        if (value is H.Convert { Value: Const { Value: null } } or Const { Value: null }) return new H.Convert(NullConstant, ComUnknownType);
        UseComUnknown();
        return new H.Call(SystemFunction("_ComUnknownOf"), [value]);
    }

    /// <summary>
    /// System's _ComUnknownOf, named while the lowering runs, for the calls and the thunks FinishInterfaces writes: an IInterface as
    /// a COM object's IUnknown, nil as nil, a COM reference's object that _TComObjectReference wraps as it is, else the object's
    /// first COM interface by its descriptor (ClassHandleCall(FirstComInterface): the nearest class that lists one, its first),
    /// whose table answers QueryInterface for all of them; EIntfCastError where it has none (Documents/architecture/
    /// object-model-v1-draft.md, section 4.8).
    /// </summary>
    void UseComUnknown()
    {
        if (comUnknownUsed) return;
        comUnknownUsed = true;
        SystemFunction("_ComUnknownOf");
    }

    /// <summary>
    /// Whether an interface is a COM interface: a GUID, IUnknown or COM interfaces above it, and each method stdcall or
    /// safecall; TypeLayout's rule, which gives its references their size.
    /// </summary>
    bool IsComInterface(TypeSymbol? type)
    {
        if (type is null) return false;
        var root = TypeRelations.Root(type);
        if (root.TypeKind != TypeKind.Interface) return false;
        if (comInterfaces.TryGetValue(root, out var known)) return known;
        return comInterfaces[root] = TypeLayout.IsComInterface(root);
    }

    /// <summary>An interface's GUID as its declaration gives it; null for none.</summary>
    Guid? GuidOf(TypeSymbol root) =>
        (root.Definition ?? root.Declaration) is TypeDeclarationSyntax { Type: InterfaceTypeSyntax { Guid: { } guid } }
            && compilation.GetConstantValue(guid.Value) is string text && Guid.TryParse(text, out var parsed) ? parsed : null;

    /// <summary>Whether a routine's declaration has a directive (stdcall).</summary>
    static bool Declares(RoutineSymbol routine, string directive) => TypeLayout.Declares(routine, directive);

    /// <summary>A COM interface's HNIR interface: its COM base (IUnknown is implicit), its methods, its GUID as its ID.</summary>
    string ComInterfaceOf(TypeSymbol root, string name, SyntaxNode? at)
    {
        comNames.Add(name);
        ImmutableArray<InterfaceType> bases = root.BaseType is { } parent && IsComInterface(parent) ? [new InterfaceType(InterfaceOf(parent, at))] : [];
        var methods = ImmutableArray.CreateBuilder<string>();
        foreach (var symbol in root.Members?.Symbols ?? [])
            if (symbol is RoutineSymbol method) methods.Add(ComMethod(method, name));
        var guid = GuidOf(root)!.Value;
        comGuids.Add((name, guid));
        interfaceDefs.Add(new InterfaceDef(name, methods.ToImmutable()) { Bases = bases, ComId = guid.ToString("D").ToUpperInvariant() });
        return name;
    }

    /// <summary>
    /// A COM interface's method: an abstract function of the interface, its parameters and result native ones; a safecall
    /// one's result an out parameter after the others, its function's result the HRESULT.
    /// </summary>
    string ComMethod(RoutineSymbol method, string interfaceName)
    {
        var name = ModuleName(method);
        functionNames[method] = name;
        var parameters = ImmutableArray.CreateBuilder<Parameter>();
        parameters.Add(new Parameter("Self", new InterfaceType(interfaceName)));
        foreach (var parameter in method.Parameters)
        {
            var at = parameter.Declaration ?? method.Declaration;
            if (parameter.Type is null)
            {
                // An untyped const, var or out parameter: its argument's address, where Windows stores COM references (UntypedInterfaceArgument).
                comUntyped.Add(parameter);
                parameters.Add(new Parameter(parameter.Name, BytePointer));
                continue;
            }
            var type = Lower(parameter.Type, at);
            bool byReference = parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out;
            bool outUnknown = parameter.Modifier == ParameterModifier.Out && IsUnknownType(parameter.Type);
            bool dynamicArray = TypeRelations.Root(parameter.Type).TypeKind == TypeKind.DynamicArray
                && parameter.Modifier is ParameterModifier.Value or ParameterModifier.Const && !IsRefParameter(parameter);
            // A const [Ref] record (the binder's ConstRef) or a [Ref] const one, a const one of more than 8 bytes (dcc64 37.0's,
            // TO-DO-PAS "Native Pascal: A COM Method's const Record of 16 Bytes as the Caller's Variable"), and a const managed
            // one Windows x64 does not pass in a register (an OleVariant, as IPropertyBag.Write takes it): its address, the
            // caller's variable's, as Delphi passes it.
            bool constByAddress = type is StructType && (parameter.Modifier is ParameterModifier.Const or ParameterModifier.ConstRef)
                && (IsRefParameter(parameter) || parameter.Type.Size > 8 || parameter.Type.Size is not (1 or 2 or 4 or 8)
                    && (IsManaged(parameter.Type) || HoldsCounted(type, new HashSet<string>(StringComparer.Ordinal))));
            bool native = type switch
            {
                PrimitiveType or PointerType => true,
                ArrayType => dynamicArray,
                InterfaceType => IsComInterface(parameter.Type) && parameter.Modifier is not ParameterModifier.Var || IsUnknownParameter(parameter) || outUnknown,
                StructType => byReference || constByAddress || !IsManaged(parameter.Type) && !HoldsCounted(type, new HashSet<string>(StringComparer.Ordinal)),
                StringType => parameter.Modifier == ParameterModifier.Out && IsWideString(parameter.Type),
                _ => false,
            };
            if (!native || IsOpenArray(parameter.Type) || IsOpenString(parameter)) Refuse(at, "a COM method's parameter of this type");
            // A const COM interface, given a global's, a field's, an element's or a var parameter's reference where it is, not
            // counted for the call, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: A COM Interface Cast of an IInterface Given
            // to an External Routine", its probes; Lowerer.Names.cs' ArgumentsFor).
            if (type is InterfaceType && parameter.Modifier == ParameterModifier.Const && IsComInterface(parameter.Type)) comConstInterfaces.Add(parameter);
            if (type is InterfaceType && outUnknown)
            {
                // An out IUnknown: the COM object's IUnknown Windows stores, which the call wraps (ArgumentsFor's OutThroughCom); a
                // class's method gives it as its COM object's IUnknown (FinishInterfaces).
                comOutUnknowns.Add(parameter);
                comAdapted.Add(name);
                // Named now, while the lowering runs, for the calls and the thunks FinishInterfaces writes ($compointerof's).
                SystemFunction("_ComObjectReference");
                SystemFunction("_ComObjectPointer");
                UseComUnknown();
                parameters.Add(new Parameter(parameter.Name, ComUnknownType) { ByRef = true });
            }
            else if (type is StringType)
            {
                // An out WideString: the BSTR Windows stores, which the call takes as a string and frees (OutBstr); a class's
                // method gives it as a BSTR Windows frees.
                comOutStrings.Add(parameter);
                comAdapted.Add(name);
                UseBstrs();
                parameters.Add(new Parameter(parameter.Name, BstrType) { ByRef = true });
            }
            else if (type is InterfaceType && IsUnknownParameter(parameter))
            {
                // An IUnknown by value: the pointer the reference holds, not counted (ComUnknownArgument); a class's method takes it wrapped.
                comUnknowns.Add(parameter);
                comAdapted.Add(name);
                SystemFunction("_ComObjectReference");
                parameters.Add(new Parameter(parameter.Name, ComUnknownType));
            }
            else if (dynamicArray)
            {
                // A dynamic array by value or const: its first element's address, nil for an empty one, as Delphi and external
                // routines pass it (comDynamicArrays, ComDynamicArrayArgument; TO-DO-PAS "Compile VCL: IFileDialog.SetFileTypes
                // Given the VCL's Dynamic Array").
                comDynamicArrays.Add(parameter);
                comDynamicArrayMethods.Add(name);
                comAdapted.Add(name);
                parameters.Add(new Parameter(parameter.Name, VoidPointer));
            }
            else if (type is StructType && (byReference || constByAddress))
            {
                // A var or out record, or a const one by its address: its address, which the call gives (comAddressed, Lowerer.Names.cs's
                // ArgumentsFor); a class's virtual method of it, whose function takes the record by reference, through a thunk
                // too (TStreamAdapter.Stat, TO-DO-PAS "System.Classes for the VCL: Its Types, Constants and Small Classes").
                comAddressed.Add(parameter);
                comAdapted.Add(name);
                parameters.Add(new Parameter(parameter.Name, new PointerType(type)));
            }
            else if (type is StructType)
            {
                // A record by value, a const one too: as Windows x64 passes it (comRecords, ComRecordArgument).
                HType passed = parameter.Type.Size switch { 1 => HType.U8, 2 => HType.U16, 4 => HType.U32, 8 => HType.U64, _ => new PointerType(type) };
                comRecords[parameter] = passed;
                comAdapted.Add(name);
                parameters.Add(new Parameter(parameter.Name, passed));
            }
            else parameters.Add(new Parameter(parameter.Name, type) { ByRef = byReference });
        }
        var returns = method.ReturnType is { } returnType ? Lower(returnType, method.Declaration) : HType.Void;
        bool safecall = Declares(method, "safecall");
        if (safecall)
        {
            // A safecall method's result: an out parameter, a record's its address; the function's result the HRESULT. An
            // IUnknown is the COM object's IUnknown Windows stores, a WideString its BSTR, which the call converts (SafecallCall).
            HType? result = null;
            bool resultByReference = true;
            if (returns is StructType && !IsManaged(method.ReturnType) && !HoldsCounted(returns, new HashSet<string>(StringComparer.Ordinal)))
                (result, resultByReference) = (new PointerType(returns), false);
            else if (returns is PrimitiveType or PointerType || returns is InterfaceType && IsComInterface(method.ReturnType)) result = returns;
            else if (returns is InterfaceType && IsUnknownType(method.ReturnType))
            {
                result = ComUnknownType;
                comUnknownResults.Add(name);
                // Named now, for the calls and the thunks FinishInterfaces writes ($compointerof's).
                SystemFunction("_ComObjectReference");
                SystemFunction("_ComObjectPointer");
                UseComUnknown();
            }
            else if (returns is StringType && IsWideString(method.ReturnType))
            {
                result = BstrType;
                comStringResults.Add(name);
                UseBstrs();
            }
            else if (returns is not VoidType) Refuse(method.Declaration, "a COM method's result of this type");
            if (result is not null) parameters.Add(new Parameter("Result", result) { ByRef = resultByReference });
            comSafecalls[name] = result;
            comAdapted.Add(name);
            returns = HType.I32;
        }
        else if (returns is not (PrimitiveType or PointerType or VoidType) && !(returns is InterfaceType && IsComInterface(method.ReturnType)))
            Refuse(method.Declaration, "a COM method's result of this type");
        var function = new Function(name, FunctionKind.Virtual, interfaceName, parameters.ToImmutable(), returns, [], H.Block.Of())
        {
            IsAbstract = true,
            Span = SpanOf(method.Declaration),
        };
        functions.Add(function);
        interfaceMethods[name] = function;
        return name;
    }

    /// <summary>
    /// An untyped var or out parameter's argument (Lowerer.Methods.cs's UntypedArgument), where a reference of one kind of
    /// interface would be stored in a variable of the other, since a COM reference is one pointer and a Pascal interface's two:
    /// an IUnknown given to an untyped out parameter of an external routine or a COM method (CoCreateInstance, IEnumUnknown's
    /// Next), where Windows stores a COM reference, or where another argument of the call names a COM interface as the GUID
    /// it asks for (Supports(X, IStream, Unknown)), takes it through a COM temporary (OutThroughCom); refused for any other
    /// Pascal interface, a var one, and a COM reference asked for by a Pascal interface's GUID.
    /// </summary>
    Expr UntypedInterfaceArgument(ParameterSymbol parameter, IReadOnlyList<ArgumentSyntax> arguments, int index, bool external, CallWrites? writes)
    {
        var argument = arguments[index].Expression;
        var type = TypeOf(argument);
        if (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out && IsInterfaceType(type))
        {
            bool com = IsComInterface(type);
            bool throughCom = parameter.Modifier == ParameterModifier.Out && IsUnknownType(type) && writes is not null;
            if (external || comUntyped.Contains(parameter))
            {
                if (!com && throughCom) return OutThroughCom(argument, writes!, untyped: true);
                if (!com) return Refused(argument, "a Pascal interface given to an untyped parameter of an external routine or a COM method");
            }
            else
                foreach (var other in arguments)
                    if (other != arguments[index] && SymbolOf(other.Expression) is TypeSymbol named && IsInterfaceType(named) && IsComInterface(named) != com)
                        return !com && throughCom ? OutThroughCom(argument, writes!, untyped: true)
                            : Refused(argument, "an interface's reference asked for by the GUID of an interface of the other kind, COM or Pascal");
            if (!com && parameter.Modifier == ParameterModifier.Out && writes is not null)
            {
                if (AskedDescendant(arguments, index, type!) is { } asked) return QueriedThroughDescendant(argument, type!, Lower(asked, argument), writes);
                if (AskedByGuidValue(arguments, index)) return QueriedThroughDescendant(argument, type!, QueriedInterface(), writes);
            }
        }
        return UntypedArgument(argument, parameter.Modifier);
    }

    /// <summary>
    /// Whether a call asks for an interface by a TGUID that is a value, not an interface's name (QueryInterface(G, P),
    /// Supports(X, G, P), GetInterface(G, P) of a TGUID variable G): another argument than the one at index is of TGUID's
    /// type and no argument names an interface type.
    /// </summary>
    bool AskedByGuidValue(IReadOnlyList<ArgumentSyntax> arguments, int index)
    {
        var guid = TypeRelations.Root(SystemTypeSymbol("TGUID"));
        bool byValue = false;
        foreach (var other in arguments)
        {
            if (other == arguments[index]) continue;
            if (SymbolOf(other.Expression) is TypeSymbol named && IsInterfaceType(named)) return false;
            if (TypeOf(other.Expression) is { } given && TypeRelations.Root(given) == guid) byValue = true;
        }
        return byValue;
    }

    const string QueriedName = "$Queried";
    bool queriedDefined;

    /// <summary>
    /// $Queried, a counted interface of no methods and no bases that no class implements, defined once: the type of the
    /// temporary a query by a TGUID value stores its reference in (QueriedThroughDescendant), whatever interface the GUID
    /// names, so that its conversion to the variable's interface is the platform's dynamic one, which finds the object's
    /// table for that interface, not a base's table read from the table of the interface it holds.
    /// </summary>
    InterfaceType QueriedInterface()
    {
        if (!queriedDefined)
        {
            queriedDefined = true;
            interfaceDefs.Add(new InterfaceDef(QueriedName, []) { Counted = true });
        }
        return new InterfaceType(QueriedName);
    }

    /// <summary>
    /// The Native Pascal interface another argument of a call names as the GUID it asks for (QueryInterface(IPas2, P),
    /// Supports(X, IPas2, P), GetInterface(IPas2, P)) where it derives from the interface of the untyped out argument at
    /// index, a variable of its base; null for another call.
    /// </summary>
    TypeSymbol? AskedDescendant(IReadOnlyList<ArgumentSyntax> arguments, int index, TypeSymbol variable)
    {
        var root = TypeRelations.Root(variable);
        foreach (var other in arguments)
            if (other != arguments[index] && SymbolOf(other.Expression) is TypeSymbol named && IsInterfaceType(named) && !IsComInterface(named))
                for (var ancestor = TypeRelations.Root(named).BaseType; ancestor is not null; ancestor = TypeRelations.Root(ancestor).BaseType)
                    if (TypeRelations.Root(ancestor) == root) return named;
        return null;
    }

    /// <summary>
    /// A variable of a Native Pascal interface given to an untyped out parameter that a call asks for a descendant of it
    /// (AskedDescendant; TO-DO-PAS "Native Pascal: An Interface Asked Into a Variable of Its Base as dcc64's"), or for an
    /// interface a TGUID value names ($Queried, AskedByGuidValue; TO-DO-PAS "Native Pascal: An Interface's Descendant Asked by
    /// a TGUID Variable Into a Variable of Its Base"): dcc64 37.0 stores the asked interface's reference, whose table begins
    /// with its bases' methods, so that the variable calls them; a Native Pascal reference's table is its interface's alone,
    /// its bases' reached by a conversion. So the variable is cleared as an out argument is, a temporary of the descendant
    /// (or of $Queried) given in its place, and after the call the temporary's reference moved out of it by HNIR's atomic
    /// exchange with nil and converted into the variable, counted once, by the call that stored it, as dcc64 37.0 counts it.
    /// From $Queried the conversion is the platform's dynamic one, made only where the object implements the variable's
    /// interface (a type test); where it does not (a GUID of an unrelated interface), the variable stays nil and the
    /// temporary holds the reference until it is assigned again or the routine ends.
    /// </summary>
    Expr QueriedThroughDescendant(ExpressionSyntax argument, TypeSymbol variable, HType descendant, CallWrites writes)
    {
        var temporary = new LocalRef(Temporary("queried", descendant));
        var (clearing, place) = OutPlace(argument);
        var target = Lower(variable, argument);
        // A sequence holds no if: the test's other branch gives the variable nil, which it holds already.
        Expr moved = new H.Convert(new Atomic(AtomicOp.Exchange, temporary, new H.Convert(NullConstant, descendant), null), target);
        if (descendant is InterfaceType { Name: QueriedName })
        {
            // A GUID of a COM interface stores a COM reference, one pointer, its table word left nil: released as the COM
            // reference it is (System's _ComRelease), the temporary cleared without counting, the variable left nil, where
            // dcc64 37.0's variable holds the COM pointer.
            var words = new H.Convert(new H.AddressOf(temporary), new PointerType(VoidPointer));
            var first = new Deref(words);
            var com = new LocalRef(Temporary("queriedcom", HType.Bool));
            writes.After.Add(new Assign(com, new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ne, first, new H.Convert(NullConstant, VoidPointer)),
                new Binary(BinaryOp.Eq, new Deref(new Binary(BinaryOp.Add, words, Int(1))), new H.Convert(NullConstant, VoidPointer)))));
            writes.After.Add(new ExprStmt(new Conditional(com, new H.Call(SystemFunction("_ComRelease"), [first]), Int(0))));
            writes.After.Add(new Assign(first, new Conditional(com, new H.Convert(NullConstant, VoidPointer), first)));
            moved = new Conditional(new TypeTest(temporary, target), moved, new H.Convert(NullConstant, target));
        }
        writes.After.Add(new Assign(place, moved));
        return new Sequence([.. clearing, new Assign(temporary, new H.Convert(NullConstant, descendant))], new H.Convert(new H.AddressOf(temporary), BytePointer));
    }

    /// <summary>
    /// A COM method's var or out record, or a const one it takes by its address (comAddressed): the argument's address, the
    /// caller's variable's own, as Delphi gives it, an out one's counted parts cleared first; for an unmanaged const one that
    /// is no variable of the record's type (a function's result), a copy's, as Delphi gives a temporary's.
    /// </summary>
    Expr ComAddressArgument(ExpressionSyntax argument, ParameterSymbol parameter)
    {
        if (parameter.Modifier == ParameterModifier.Out)
        {
            // An out record's counted parts cleared first, as Delphi's caller clears them (Lowerer.OutParameters.cs).
            var (clearing, cleared) = OutPlace(argument);
            Expr address = new H.AddressOf(cleared);
            return clearing.IsEmpty ? address : new Sequence(clearing, address);
        }
        var type = Lower(parameter.Type, argument);
        bool place = parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out
            || IsManaged(parameter.Type) || HoldsCounted(type, new HashSet<string>(StringComparer.Ordinal))
            || IsPlace(argument) && TypeOf(argument) is { } given && Lower(given, argument) == type;
        return place ? new H.AddressOf(Place(argument)) : ComRecordArgument(argument, parameter.Type!, new PointerType(type));
    }

    /// <summary>A COM method's record by value: a copy of the argument, given as Windows x64 passes it (an integer of its size, or its address).</summary>
    Expr ComRecordArgument(ExpressionSyntax argument, TypeSymbol type, HType passed)
    {
        var copy = new LocalRef(Temporary("record", Lower(type, argument)));
        Expr address = new H.AddressOf(copy);
        return new Sequence([new Assign(copy, LowerAssigned(argument, type))], passed is PointerType ? address : new Deref(new H.Convert(address, new PointerType(passed))));
    }

    /// <summary>
    /// A COM method's dynamic array parameter by value or const (comDynamicArrays): its first element's address, nil for an
    /// empty or nil array, as Delphi and external routines pass it (Lowerer.Expressions.cs' ArrayType to PointerType coercion;
    /// TO-DO-PAS "Compile VCL: IFileDialog.SetFileTypes Given the VCL's Dynamic Array").
    /// </summary>
    Expr ComDynamicArrayArgument(ExpressionSyntax argument, TypeSymbol parameterType)
    {
        var value = LowerAssigned(argument, parameterType);
        if (value is H.Convert { Value: Const { Value: null } } or Const { Value: null })
            return new H.Convert(NullConstant, VoidPointer);
        return Coerce(value, Lower(parameterType, argument), VoidPointer, argument);
    }

    /// <summary>
    /// A call of a safecall method: its result's out parameter a temporary, the HRESULT a failure given to System's
    /// _SafeCallError, which raises (SafeCallErrorProc's exception, SysUtils' ESafecallException, or runtime error 229).
    /// </summary>
    Expr SafecallCall(string function, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        var span = SpanOf(at);
        LocalRef? result = null;
        if (comSafecalls[function] is { } resultType)
        {
            var parameter = interfaceMethods[function].Parameters[^1];
            result = new LocalRef(Temporary("safecall", resultType is PointerType && !parameter.ByRef ? ((PointerType)resultType).Element : resultType));
            arguments = arguments.Add(parameter.ByRef ? result : new H.AddressOf(result));
        }
        var checkedCall = new H.Call(SystemFunction("_CheckSafeCall"), [new VirtualCall(function, arguments) { Span = span }]) { Span = span };
        if (result is not null && comUnknownResults.Contains(function))
        {
            // The COM object's IUnknown the method stores, the temporary cleared before the call, put in a temporary of IInterface
            // with its count as an out IUnknown's place takes it (ComMovedIn), and moved out of it by HNIR's atomic exchange with
            // nil, a value of the caller's as a call's result is, so that an assignment takes its count, as dcc64 37.0's IUnknown
            // holds the pointer (TO-DO-PAS "Native Pascal: An out IUnknown Parameter and a safecall IUnknown Result as dcc64's",
            // its probes); a variable assigned it is cleared before the call (SafecallUnknownName, AssignValue), as dcc64 gives
            // the variable itself as the method's out parameter.
            var unknown = new InterfaceType(InterfaceOf(IInterfaceType, at));
            var moved = new LocalRef(Temporary(SafecallUnknownName, unknown));
            var taken = new Atomic(AtomicOp.Exchange, moved, new H.Convert(NullConstant, unknown), null);
            return new Sequence([
                new Assign(result, new H.Convert(NullConstant, ComUnknownType)),
                new ExprStmt(checkedCall),
                .. ComMovedIn(result, moved, ComUnknownType)], taken) { Span = span };
        }
        // A BSTR taken as a string, and freed.
        if (result is not null && comStringResults.Contains(function))
            return new Sequence([new ExprStmt(checkedCall)], new H.Call(SystemFunction("_BstrToString"), [result])) { Span = span };
        return new Sequence([new ExprStmt(checkedCall)], result is null ? Int(0) : result) { Span = span };
    }

    /// <summary>
    /// What a call does around itself for its arguments (ArgumentsFor, WithCallWrites): before it, the out arguments cleared
    /// and their temporaries; after it, each temporary's value stored in its argument's place, converted.
    /// </summary>
    sealed class CallWrites
    {
        public readonly List<Stmt> Before = [];
        public readonly List<Stmt> After = [];
    }

    /// <summary>A call with its arguments' writes before and after it: its result kept in a temporary while they run.</summary>
    Expr WithCallWrites(Expr call, TypeSymbol? returns, CallWrites writes, SyntaxNode at)
    {
        if (writes.Before.Count == 0 && writes.After.Count == 0) return call;
        var statements = new List<Stmt>(writes.Before);
        Expr value = Int(0);
        if (returns is null) statements.Add(new ExprStmt(call));
        else
        {
            var result = new LocalRef(Temporary("call", Lower(returns, at)));
            statements.Add(new Assign(result, call));
            value = result;
        }
        statements.AddRange(writes.After);
        return new Sequence([.. statements], value) { Span = SpanOf(at) };
    }

    /// <summary>
    /// An IUnknown given to an out IUnknown of a COM method, or to an untyped out parameter where Windows or a COM query stores a
    /// COM reference (UntypedInterfaceArgument): cleared, a temporary of the COM object's IUnknown given in its place, and
    /// after the call the temporary wrapped into it (System's _ComObjectReference) and released. A COM method's out IUnknown
    /// (not untyped) takes the program's object behind the pointer Windows stores as the pointer itself, as dcc64 37.0's
    /// IUnknown holds it (TO-DO-PAS "Native Pascal: An out IUnknown Parameter and a safecall IUnknown Result as dcc64's",
    /// its probes): the program's object, which FindNative finds, moved in with the pointer's count by HNIR's conversion to
    /// IInterface (ComMovedIn); a COM object of another's is wrapped.
    /// </summary>
    Expr OutThroughCom(ExpressionSyntax argument, CallWrites writes, bool untyped)
    {
        var unknown = ComUnknownType;
        var temporary = new LocalRef(Temporary("unknown", unknown));
        // Cleared here unless the call's arguments cleared it among their calls (Lowerer.OutParameters.cs).
        if (!TakeCleared(argument)) writes.Before.Add(new Assign(Place(argument), new H.Convert(NullConstant, Lower(TypeOf(argument), argument))));
        writes.Before.Add(new Assign(temporary, new H.Convert(NullConstant, unknown)));
        if (!untyped)
        {
            writes.After.AddRange(ComMovedIn(temporary, Place(argument), unknown));
            return temporary;
        }
        writes.After.Add(new Assign(Place(argument), ComObjectReference(temporary, unknown)));
        writes.After.Add(new Assign(temporary, new H.Convert(NullConstant, unknown)));
        return new H.Convert(new H.AddressOf(temporary), BytePointer);
    }

    /// <summary>A place's word at an index, read or written as a pointer where it is, which counts nothing.</summary>
    Deref WordOf(Expr place, int index)
    {
        Expr words = new H.Convert(new AddressOf(place), new PointerType(VoidPointer));
        return new Deref(index == 0 ? words : new Binary(BinaryOp.Add, words, Int(index)));
    }

    /// <summary>
    /// The COM object's IUnknown Windows stored in a temporary (temporary, of the COM interface com) put in an IUnknown's place
    /// as dcc64 37.0's IUnknown holds it (OutThroughCom), the place nil: the program's object, which FindNative finds, moved
    /// out of the temporary by HNIR's atomic exchange with nil into HNIR's conversion to IInterface, which takes the pointer's
    /// count and the table the class's COM table's interface counts by (TO-DO-PAS "Platform: Atomic Exchange of a COM
    /// Reference and a COM Reference Moved Into a Counted Interface"); a COM object of another's wrapped (System's
    /// _ComObjectReference), the COM temporary released. A sequence holds no if, so the two are a conditional's branches,
    /// each owned, as ComAsUnknown chooses.
    /// </summary>
    ImmutableArray<Stmt> ComMovedIn(LocalRef temporary, Expr place, InterfaceType com)
    {
        var unknown = new InterfaceType(InterfaceOf(IInterfaceType, null));
        var native = Temporary("native", new InterfaceType(ComIInterface()));
        var implements = new LocalRef(Temporary("implements", HType.Bool));
        var taken = new H.Convert(new Atomic(AtomicOp.Exchange, temporary, new H.Convert(NullConstant, com), null), unknown);
        return
        [
            .. FindNative(temporary, native),
            new Assign(implements, new Binary(BinaryOp.Ne, new LocalRef(native), NullConstant)),
            new Assign(place, new Conditional(implements, taken, ComObjectReference(temporary, com))),
            new Assign(temporary, new H.Convert(NullConstant, com)),
        ];
    }

    /// <summary>
    /// An IInterface a class's method gives Windows as a COM object's IUnknown that Windows keeps, in a local of the thunk
    /// (a COM method's out IUnknown, a safecall method's IUnknown result), put in Windows' place as the pointer the reference
    /// holds, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: An out IUnknown Parameter and a safecall IUnknown Result as
    /// dcc64's", its probes): for the program's object, whose class lists $ComQuery, the COM table that takes the IInterface
    /// methods of the reference's table ($compointerof), whose count is the reference's, moved there: the place's word set and
    /// the local's two words cleared, neither counted; for any other, the COM object's IUnknown counted (ComUnknownValue), the
    /// local released as the thunk ends.
    /// </summary>
    ImmutableArray<Stmt> ComUnknownMoved(Expr place, LocalRef local)
    {
        DefineComQuery();
        var moved = H.Block.Of(
            new Assign(WordOf(place, 0), new H.Call(ComPointerOfFunction(), [local])),
            new Assign(WordOf(local, 0), new H.Convert(NullConstant, VoidPointer)),
            new Assign(WordOf(local, 1), new H.Convert(NullConstant, VoidPointer)));
        var test = new TypeTest(new H.Convert(local, Lower(ObjectType, null)), new InterfaceType(ComQueryName));
        return [new If(test, moved, H.Block.Of(new Assign(place, ComUnknownValue(local))))];
    }

    /// <summary>
    /// A WideString given to an out WideString of a COM method: cleared before the call, as Delphi's caller clears it (unless
    /// the call's arguments cleared it among their calls, Lowerer.OutParameters.cs), a BSTR temporary in its place, taken as a
    /// string and freed after the call.
    /// </summary>
    Expr OutBstr(ExpressionSyntax argument, CallWrites writes)
    {
        var bstr = new LocalRef(Temporary("bstr", BstrType));
        if (!TakeCleared(argument)) writes.Before.Add(new Assign(Place(argument), new H.Default(Lower(TypeOf(argument), argument))));
        writes.Before.Add(new Assign(bstr, new H.Convert(NullConstant, BstrType)));
        writes.After.Add(new Assign(Place(argument), new H.Call(SystemFunction("_BstrToString"), [bstr])));
        return bstr;
    }

    /// <summary>System's routines a safecall thunk's handler calls, named while the lowering runs, for the thunks FinishInterfaces writes.</summary>
    void UseSafecallHandler()
    {
        SystemFunction("_TryCount");
        SystemFunction("_HandlerStarts");
        SystemFunction("_HandlerEnds");
        SystemFunction("ExceptAddr");
    }

    /// <summary>
    /// The thunk's body for a class's method of a safecall method: the method called and its result stored where the out
    /// parameter points, S_OK returned; where it raises, its object's SafeCallException's HRESULT, given the exception and
    /// its address in a handler of it, as Delphi's (Lowerer.Exceptions.cs' HandlerBody: ExceptObject and ExceptAddr its
    /// own there; TO-DO-PAS "Native Pascal: The Address a safecall Thunk Gives SafeCallException"), which frees it.
    /// </summary>
    H.Block SafecallThunkBody(string method, Expr call, ImmutableArray<Local>.Builder locals, List<Stmt> after)
    {
        var rootType = Lower(ObjectType, null);
        locals.Add(new Local("hresult$", HType.I32));
        locals.Add(new Local("exception$", rootType));
        locals.Add(new Local("raised$", HType.I32));
        var hresult = new LocalRef("hresult$");
        Stmt stored = new ExprStmt(call);
        if (comSafecalls[method] is not null)
        {
            // An IUnknown result given as the pointer the reference holds, moved from a local of the thunk (ComUnknownMoved), a
            // WideString as a BSTR Windows frees.
            var parameter = interfaceMethods[method].Parameters[^1];
            Expr place = parameter.ByRef ? new ParamRef(parameter.Name) : new Deref(new ParamRef(parameter.Name));
            if (comUnknownResults.Contains(method))
            {
                locals.Add(new Local("unknown$", new InterfaceType(InterfaceOf(IInterfaceType, null))));
                var local = new LocalRef("unknown$");
                stored = new H.Block([new Assign(local, call), .. ComUnknownMoved(place, local)]);
            }
            else stored = new Assign(place, comStringResults.Contains(method) ? new H.Call(SystemFunction("_StringToBstr"), [call]) : call);
        }
        var self = new H.Convert(new ParamRef("Self"), rootType);
        var handled = new VirtualCall(FunctionOf(ObjectMethod("SafeCallException")), [self, new LocalRef("exception$"), SystemCall("ExceptAddr")]);
        var handler = H.Block.Of(
            new ExprStmt(SystemCall("_HandlerStarts", new LocalRef("exception$"), new LocalRef("raised$"), new SystemValue(SystemValueKind.StackAvailable))),
            new Try(H.Block.Of(new Assign(hresult, handled)), [], H.Block.Of(new ExprStmt(SystemCall("_HandlerEnds", new LocalRef("exception$"))))));
        return H.Block.Of(
            new Assign(hresult, Int(0)),
            new Assign(new LocalRef("raised$"), SystemCall("_TryCount")),
            // A catch of any object, a C# exception too (Lowerer.Exceptions.cs' AnyHandler).
            new Try(new H.Block([stored, .. after]), [new Catch(ClassOf(ObjectType, null), "exception$", null, handler) { AnyObject = true }], null),
            new Return(hresult));
    }

    /// <summary>
    /// X as I where either is a COM interface (null otherwise): a COM reference to a COM interface, its own and its base's
    /// too, asked of its object's own QueryInterface once ($comas), as dcc64 37.0 asks it; from an object or a Pascal
    /// interface, the QueryInterface of its IInterface (QueryOf); a COM reference to a Pascal interface, IInterface too, its
    /// object's own QueryInterface asked once ($comaspas).
    /// </summary>
    Expr? ComAs(BinaryExpressionSyntax binary, TypeSymbol asked)
    {
        var from = TypeOf(binary.Left);
        bool fromCom = IsComInterface(from), toCom = IsComInterface(asked);
        if (!fromCom && !toCom) return null;
        var target = Lower(asked, binary);
        var span = SpanOf(binary);
        if (fromCom && toCom)
            return new H.Call(ComAsFunction((InterfaceType)Lower(from, binary), (InterfaceType)target, GuidOf(TypeRelations.Root(asked))!.Value),
                [ComSource(binary.Left)]) { Span = span };
        if (toCom) return QueryOf(binary.Left, asked, binary) ?? Refused(binary, "as from this type to a COM interface");
        var reference = (InterfaceType)target;
        bool unknown = TypeRelations.Root(asked) == TypeRelations.Root(IInterfaceType);
        if ((GuidOf(reference.Name) ?? (unknown ? IUnknownGuid : null)) is not { } guid) return Refused(binary, "as from a COM interface to an interface without a GUID");
        return new H.Call(ComAsPascalFunction((InterfaceType)Lower(from, binary), reference, guid, unknown), [ComSource(binary.Left)]) { Span = span };
    }

    // ----- The program's object behind a COM reference (TO-DO-PAS "Native Pascal: A COM Reference's as Asks Its Object's
    // QueryInterface") -----
    //
    // A COM reference to the program's object points into it (the platform's hidden field for the COM interface), and the
    // object's COM tables answer QueryInterface. dcc64 37.0's as, Supports and QueryInterface of a COM reference ask the
    // QueryInterface of the table it points to, and its conversion to IInterface is the same pointer, counted by that table.
    // So a class whose objects are COM objects lists the hidden interface $ComQuery, which is not counted: its method Query
    // is the query of the class's COM tables (InterfaceDef.Query), $comquery.Class, or $comquery.Class.Listed for a table
    // that takes other routines (ComTable), which answers the compiler's own interface ID (NativeObjectId) by storing in
    // System's _ComQueried the object as the uncounted _IComIInterface whose IInterface's methods are its table's (System's
    // own for the first COM interface's, a view of the table's otherwise, ComView) and refusing, and any other ID, IUnknown's
    // too, by the table's QueryInterface, as dcc64 37.0's table asks it for Windows; its method Ask is the class's own QueryInterface,
    // the first COM interface's. The compiler asks a COM reference for that ID by HNIR's type test, which counts nothing
    // where it is refused, finds the object's _IComIInterface or nil, and calls its QueryInterface itself, without counting
    // it, with a place of the size of the interface asked for, or converts it to IInterface; a COM object of another's is
    // asked through its table ($comqi).

    /// <summary>The interface ID by which the compiler finds the program's object behind a COM reference: no COM object's.</summary>
    static readonly Guid NativeObjectId = new("6E706173-6F62-4A51-9C2D-3E4F5A6B7C8D");
    /// <summary>The HNIR COM interface of NativeObjectId, which the type test asks for; nothing implements it.</summary>
    const string NativeObjectName = "$NativeObject";
    /// <summary>The hidden interface of a class whose objects are COM objects, its COM tables' query (InterfaceDef.Query) and its own QueryInterface.</summary>
    const string ComQueryName = "$ComQuery";
    const string ComQueryMethod = "$ComQuery.Query";
    const string ComAskMethod = "$ComQuery.Ask";
    const string ComPointerMethod = "$ComQuery.Pointer";
    static readonly Guid IUnknownGuid = new("00000000-0000-0000-C000-000000000046");
    /// <summary>
    /// The classes' COM tables' queries to write once every class is known: the function, the class, the routine it asks
    /// for a COM interface whose table takes another QueryInterface than the first COM interface's (ComTable), null for one
    /// that asks $ComQuery's Ask, and the view the table's _IComIInterface is (ComView), null for System's own.
    /// </summary>
    readonly List<(string Function, string Class, (string Function, bool Virtual)? Routine, string? View)> comQueries = [];
    /// <summary>The views of COM tables defined in the module (ComView).</summary>
    readonly HashSet<string> comViews = new(StringComparer.Ordinal);
    /// <summary>The COM interfaces made for tables of IInterface methods that no listed COM interface's table takes (SynthesizedComInterface).</summary>
    readonly HashSet<string> synthesizedComNames = new(StringComparer.Ordinal);
    /// <summary>The classes' $compointer functions to write once every class is known: the function, the class, its IInterface tables (FinishComQueries).</summary>
    readonly List<(string Function, string Class, ImmutableArray<ComUnknownTable> Tables)> comUnknownTables = [];
    bool comQueryDefined, nativeObjectDefined;

    /// <summary>
    /// A listed COM interface whose table takes another routine for one of IInterface's methods than the class's first COM
    /// interface's (ImplementationsOf): its HNIR interface; the implementations its table takes of IInterface's QueryInterface,
    /// _AddRef and _Release, which its view takes (ComView); and its QueryInterface's function, null where it is the first COM
    /// interface's, and whether that function is called virtually (a virtual method's own).
    /// </summary>
    readonly record struct ComTable(string Listed, ImmutableArray<Implementation> Unknown, string? Query, bool Virtual);

    /// <summary>
    /// A table of a class's IInterface methods that one of its COM tables takes, as a reference converted to IInterface holds it
    /// (ImplementationsOf, WithComQuery): the interface converted (System's _IComIInterface for the first COM interface's table,
    /// a COM table's view, or a Native Pascal interface the class or an ancestor lists, IInterface too), the ancestor whose own
    /// table of it GetInterface gives where the class does not list it itself (null for the class's), and the COM interface of
    /// that COM table, whose pointer Windows is given for it (ComUnknownArgument).
    /// </summary>
    readonly record struct ComUnknownTable(string Family, string? Lister, string Com);

    /// <summary>
    /// A class's interfaces and implementations, with $ComQuery where the class's objects are COM objects (it or an ancestor
    /// lists a COM interface): its Query by $comquery.Class, its Ask by the routine the class's first COM interface takes for
    /// IInterface's QueryInterface, which a COM interface derives from, the method's own implementation or ComUnknown's where
    /// it is not (TO-DO-PAS "Native Pascal: A Class's Own QueryInterface Asked Through Its Interfaces"; ImplementationsOf),
    /// whatever IInterface's own table takes (TInterfacedObject's, for its descendant that declares its own QueryInterface).
    /// Each COM interface whose table takes other IInterface methods (ComTables; dcc64 37.0's IBar.QueryInterface = BarQuery
    /// beside IFoo, or a descendant's own QueryInterface, _AddRef and _Release listing IBar beside an ancestor's IFoo) has a
    /// query of its own per routines, $comquery.Class.Listed, named by the first that takes them, which asks its
    /// QueryInterface where the class's asks Ask, and is $ComQuery's Query via the COM interface, which the platform's COM
    /// table takes (TO-DO-PAS "Native Pascal: Tables That Count or Ask by Their Own Methods"; HNIR's Implementation.Via); and
    /// a view, which the class lists unless an ancestor does, its routines implementing IInterface's methods via it, by which
    /// that query gives the compiler the object (TO-DO-PAS "Native Pascal: A COM Reference's Own Questions Asked Through Its
    /// Table"). A table made for a Native Pascal interface's IInterface methods that no COM table takes (SynthesizedComInterface)
    /// is listed so too. $ComQuery's Pointer is $compointer.Class, which gives the pointer of the COM table of an IInterface's
    /// table (ComUnknownTable; FinishComQueries, ComUnknownArgument).
    /// The slots of the class's tables (ClassDef.Slots; TO-DO-PAS "Native Pascal: A COM Reference Compared With Its IInterface
    /// as dcc64's"), those of the interfaces it lists (ListedSlots) given, with those of what it adds: _IComIInterface takes the
    /// first COM interface's, a made COM table the slot of the Native Pascal interface it is made for, and a view its COM
    /// interface's, a view listed again where an ancestor lists it of another slot; so that a COM reference converted to
    /// IInterface keeps the slot of its table, as dcc64 37.0's keeps its pointer. Each COM interface whose table takes the
    /// first COM interface's routines but whose slot is not _IComIInterface's (IOCom listed beside ICom, or the COM interfaces of
    /// a descendant that lists COM interfaces of its own) has a query of its own and a view, per slot, as a table that takes
    /// other routines has.
    /// </summary>
    (ImmutableArray<string> Interfaces, ImmutableArray<InterfaceType> ConstructedInterfaces, ImmutableArray<Implementation> Implementations, Dictionary<string, int> Slots) WithComQuery(string name,
        string? baseName, (ImmutableArray<string> Interfaces, ImmutableArray<InterfaceType> ConstructedInterfaces, ImmutableArray<Implementation> Implementations,
            ImmutableArray<Implementation> ComUnknown, ImmutableArray<ComTable> ComTables, ImmutableArray<ComUnknownTable> ComUnknowns) listed, Dictionary<string, int> slots)
    {
        var all = listed.Interfaces.ToList();
        for (string? ancestor = baseName; ancestor is not null && classDefinitions.TryGetValue(ancestor, out var definition); ancestor = definition.Base)
            all.AddRange(definition.Interfaces);
        if (!all.Any(comNames.Contains)) return (listed.Interfaces, listed.ConstructedInterfaces, listed.Implementations, slots);
        var query = InterfaceMethodName(IInterfaceType, "QueryInterface");
        if (listed.Implementations.FirstOrDefault(i => i.InterfaceMethod == query && i.Via is null) is not { } own)
            return (listed.Interfaces, listed.ConstructedInterfaces, listed.Implementations, slots);
        int SlotOf(string interfaceName) => slots.TryGetValue(interfaceName, out var slot) ? slot : InheritedSlot(baseName, interfaceName);
        DefineComQuery();
        var function = "$comquery." + name;
        comQueries.Add((function, name, null, null));
        var interfaces = listed.Interfaces.Contains(ComQueryName) ? listed.Interfaces : listed.Interfaces.Add(ComQueryName);
        var ask = listed.ComUnknown.FirstOrDefault(i => i.InterfaceMethod == query)?.Function;
        var unknown = "$compointer." + name;
        var implementations = listed.Implementations.Add(new Implementation(ComQueryMethod, function)).Add(new Implementation(ComAskMethod, ask ?? own.Function))
            .Add(new Implementation(ComPointerMethod, unknown));
        var unknowns = listed.ComUnknowns.ToBuilder();
        var comIInterface = ComIInterface();
        foreach (var table in listed.ComUnknowns)
            if (table.Family == comIInterface && table.Lister is null && !all.Contains(comIInterface) && SlotOf(table.Com) != 0) slots[comIInterface] = SlotOf(table.Com);
        foreach (var table in listed.ComTables)
            if (synthesizedComNames.Contains(table.Listed) && !all.Contains(table.Listed) && SlotOf(table.Listed.Substring("$comtable.".Length)) != 0)
                slots[table.Listed] = SlotOf(table.Listed.Substring("$comtable.".Length));
        // A view of a slot, listed by the class where no ancestor lists it of that slot.
        void Viewed(string view, int slot)
        {
            if (!interfaces.Contains(view) && (!all.Contains(view) || slot != 0 && InheritedSlot(baseName, view) != slot)) interfaces = interfaces.Add(view);
            if (interfaces.Contains(view) && slot != 0) slots[view] = slot;
        }
        foreach (var routines in listed.ComTables.GroupBy(t => string.Join("|", t.Unknown.Select(i => i.Function)) + "#" + SlotOf(t.Listed), StringComparer.Ordinal))
        {
            var table = routines.First();
            var tableQuery = function + "." + table.Listed;
            var view = ComView(table.Listed);
            foreach (var each in routines)
                if (synthesizedComNames.Contains(each.Listed) && !all.Contains(each.Listed) && !interfaces.Contains(each.Listed)) interfaces = interfaces.Add(each.Listed);
            Viewed(view, SlotOf(table.Listed));
            implementations = implementations.AddRange(table.Unknown.Select(i => i with { Via = view }));
            comQueries.Add((tableQuery, name, table.Query is { } asked ? (asked, table.Virtual) : null, view));
            foreach (var each in routines) implementations = implementations.Add(new Implementation(ComQueryMethod, tableQuery) { Via = each.Listed });
            unknowns.Add(new ComUnknownTable(view, null, table.Listed));
        }
        var tabled = new HashSet<string>(listed.ComTables.Select(t => t.Listed), StringComparer.Ordinal);
        var unknownSlot = SlotOf(comIInterface);
        var slotted = all.Where(i => comNames.Contains(i) && !synthesizedComNames.Contains(i) && !tabled.Contains(i)).Distinct().ToList();
        foreach (var group in slotted.GroupBy(i => SlotOf(i)))
        {
            if (group.Key == 0 || group.Key == unknownSlot) continue;
            var listedFirst = group.First();
            var tableQuery = function + "." + listedFirst;
            var view = ComView(listedFirst);
            Viewed(view, group.Key);
            implementations = implementations.AddRange(listed.ComUnknown.Select(i => i with { Via = view }));
            comQueries.Add((tableQuery, name, null, view));
            foreach (var each in group) implementations = implementations.Add(new Implementation(ComQueryMethod, tableQuery) { Via = each });
            unknowns.Add(new ComUnknownTable(view, null, listedFirst));
        }
        comUnknownTables.Add((unknown, name, unknowns.ToImmutable()));
        // A class whose objects are COM objects lists System's _IComIInterface (ComIInterface), unless an ancestor does, by
        // which a COM reference to its object converted to IInterface is the object's (ComAsUnknown), as dcc64 37.0's is the
        // same pointer, whose QueryInterface, _AddRef and _Release are its table's: the first COM interface's, whose routines
        // are the methods' own implementations, or ComUnknown's via _IComIInterface where IInterface's own differ
        // (ImplementationsOf), as the query's Ask is; another table's, through its view. A class that, with its ancestors,
        // lists no Native Pascal interface (each of which derives from IInterface) implements IInterface by it alone, the
        // methods its COM interfaces take from IUnknown, so that GetInterface, Supports and as still find no IInterface it
        // does not list, as Delphi's.
        if (!all.Contains(comIInterface)) interfaces = interfaces.Add(comIInterface);
        foreach (var taken in listed.ComUnknown) implementations = implementations.Add(taken with { Via = comIInterface });
        return (interfaces, listed.ConstructedInterfaces, implementations, slots);
    }

    /// <summary>
    /// System's _IComIInterface: an interface without a GUID or methods of its own whose base is IInterface, which every
    /// class whose objects are COM objects lists, and System's _TComObjectReference, so that ComAsUnknown converts either
    /// object through it to IInterface. A class that lists it implements IInterface, as a base of an interface it lists,
    /// which its descriptor's GUID table does not hold (Documents/architecture/object-model-v1-draft.md, section 4.7: a
    /// class's table has only the interfaces it lists), so that GetInterface of IInterface's GUID finds none in it where the
    /// class does not list IInterface, as Delphi's table has none. Not counted (Lowerer.Interfaces.cs' InterfaceOf), so that
    /// a class's query stores it and the compiler reads it without counting it, only the IInterface it converts to.
    /// </summary>
    string ComIInterface() => InterfaceOf(SystemTypeSymbol("_IComIInterface"), null);

    /// <summary>
    /// The view of a COM table (ComTable), $comview.Listed, named by the COM interface that first takes its routines, defined
    /// once: an interface without a GUID or methods, not counted, whose base is _IComIInterface, which a class lists for its
    /// table, its IInterface's methods implemented via it by that table's (WithComQuery), so that the object converted to it
    /// and then to _IComIInterface is what the table's query stores for the compiler (FinishComQueries), whose IInterface
    /// asks and counts as that table does, as dcc64 37.0's reference to it (TO-DO-PAS "Native Pascal: A COM Reference's Own
    /// Questions Asked Through Its Table"). Its descriptor's GUID table does not hold it, as _IComIInterface.
    /// </summary>
    string ComView(string listed)
    {
        var name = "$comview." + listed;
        if (comViews.Add(name)) interfaceDefs.Add(new InterfaceDef(name, []) { Bases = [new InterfaceType(ComIInterface())] });
        return name;
    }

    /// <summary>
    /// The COM interface of a COM table made for a Native Pascal interface's table of IInterface methods (family) that no COM
    /// interface the class lists takes (ImplementationsOf: dcc64 37.0's TInterfacedObject's IInterface of a descendant with
    /// its own QueryInterface, _AddRef and _Release that lists COM interfaces), $comtable.Family, defined once: no methods, an
    /// ID of its own made from its name, which nothing asks for. A class lists it unless an ancestor does (WithComQuery), so
    /// that its objects have a COM table of those methods, whose pointer Windows is given for such an IInterface, as dcc64's
    /// pointer of that table (TO-DO-PAS "Native Pascal: An IInterface Given to Windows as the Pointer It Holds").
    /// </summary>
    string SynthesizedComInterface(string family)
    {
        var name = "$comtable." + family;
        if (!synthesizedComNames.Add(name)) return name;
        comNames.Add(name);
        // Two FNV-1a hashes of the name, of different starting values, as its 16 bytes.
        ulong low = 14695981039346656037UL, high = 1099511628211UL * 31;
        foreach (var c in name)
        {
            low = (low ^ c) * 1099511628211UL;
            high = (high ^ c) * 1099511628211UL;
        }
        var bytes = new byte[16];
        for (int i = 0; i < 8; i++) (bytes[i], bytes[8 + i]) = ((byte)(low >> (8 * i)), (byte)(high >> (8 * i)));
        interfaceDefs.Add(new InterfaceDef(name, []) { ComId = GuidText(new Guid(bytes)) });
        return name;
    }

    /// <summary>$ComQuery and its methods, defined once; and what the classes' queries call, named while the lowering runs.</summary>
    void DefineComQuery()
    {
        if (comQueryDefined) return;
        comQueryDefined = true;
        var self = new Parameter("Self", new InterfaceType(ComQueryName));
        var guid = new PointerType(Lower(SystemTypeSymbol("TGUID"), null));
        functions.Add(new Function(ComQueryMethod, FunctionKind.Virtual, ComQueryName, [self, new Parameter("iid", guid), new Parameter("obj", BytePointer)], HType.I32,
            [], H.Block.Of()) { IsAbstract = true });
        var query = interfaceMethods[InterfaceMethodName(IInterfaceType, "QueryInterface")];
        functions.Add(new Function(ComAskMethod, FunctionKind.Virtual, ComQueryName, query.Parameters.SetItem(0, self), query.Return, [], H.Block.Of()) { IsAbstract = true });
        functions.Add(new Function(ComPointerMethod, FunctionKind.Virtual, ComQueryName, [self, new Parameter("table", VoidPointer)], VoidPointer, [], H.Block.Of())
            { IsAbstract = true });
        interfaceDefs.Add(new InterfaceDef(ComQueryName, [ComQueryMethod, ComAskMethod, ComPointerMethod]) { Query = ComQueryMethod });
        SystemFunction("_SameGUID");
        ComQueried();
    }

    /// <summary>System's _ComQueried, the thread's place where a class's query stores its object for the compiler, as an uncounted _IComIInterface.</summary>
    Expr ComQueried()
    {
        foreach (var symbol in compilation.System.Interface.Find("_ComQueried") ?? [])
            if (symbol is VariableSymbol variable) return new GlobalRef(GlobalOf(variable, variable.Type, null, null, threadLocal: true));
        throw new InvalidOperationException("the System unit has no _ComQueried");
    }

    /// <summary>
    /// The COM interfaces whose hidden fields a class's objects have, in the platform's order (its backend's
    /// AllComInterfaces): its ancestors' first, each class's in the order it lists them, one an ancestor lists not again.
    /// </summary>
    List<string> ComFieldsOf(string className)
    {
        var chain = new List<ClassDef>();
        for (string? c = className; c is not null && classDefinitions.TryGetValue(c, out var definition); c = definition.Base) chain.Insert(0, definition);
        var all = new List<string>();
        foreach (var definition in chain)
            foreach (var listed in definition.Interfaces)
                if (comNames.Contains(listed) && !all.Contains(listed)) all.Add(listed);
        return all;
    }

    /// <summary>
    /// The classes' COM tables' queries, once every class is known: $comquery.Class(Self, iid, obj), whose place obj points
    /// to gets nil first (Windows' caller need not clear it); for NativeObjectId the object stored in _ComQueried as the
    /// _IComIInterface of the table's routines (System's own, or through the table's view, ComView), not counted, and
    /// E_NOINTERFACE. For any other ID, IUnknown's too, the class's own QueryInterface (its $ComQuery's Ask), as dcc64 37.0's
    /// table calls it when Windows asks the object (TO-DO-PAS "Native Pascal: Windows' QueryInterface of a Program's Object
    /// Asks the Class's Own as dcc64's", "Native Pascal: Windows' QueryInterface for IUnknown of a Program's Object Asks the
    /// Class's Own"), asked into a local of two words ($Queried), since GetInterface stores a Native Pascal interface's two:
    /// a COM reference, one pointer (its second word nil), moved to where obj points without counting, counted once by the
    /// query, and its HRESULT returned; for IUnknown's ID, a Native Pascal interface's reference of a program's COM object
    /// (GetInterface's IInterface, which dcc64 gives Windows as the pointer of its entry), the pointer of the COM table that
    /// takes the IInterface methods of its table ($ComQuery's Pointer, as $compointerof gives it), the local's words cleared,
    /// so that its count, GetInterface's, moves there, and its HRESULT returned; any other Native Pascal interface's
    /// reference, which Windows cannot take, released as the local ends, and E_NOINTERFACE. A class whose QueryInterface
    /// refuses IUnknown (one that lists only COM interfaces, whose GetInterface finds no IInterface) refuses Windows, as
    /// dcc64's. A COM table's own query ($comquery.Class.Listed, WithComQuery) asks its routine there, virtually where it is
    /// a virtual method's own, in place of the class's Ask, where it takes another QueryInterface.
    /// </summary>
    void FinishComQueries()
    {
        if (comQueries.Count == 0) return;
        var guidPointer = new PointerType(Lower(SystemTypeSymbol("TGUID"), null));
        var comIInterface = new InterfaceType(ComIInterface());
        var comQuery = new InterfaceType(ComQueryName);
        var objectType = Lower(ObjectType, null);
        var refused = Int(unchecked((int)0x80004002));
        var query = interfaceMethods[InterfaceMethodName(IInterfaceType, "QueryInterface")];
        var queried = QueriedInterface();
        foreach (var (function, className, routine, view) in comQueries)
        {
            var self = new ParamRef("Self");
            Expr Same(Guid guid) => new H.Call(SystemFunction("_SameGUID"), [new Deref(new ParamRef("iid")), .. GuidParts(guid)]);
            var statements = ImmutableArray.CreateBuilder<Stmt>();
            var target = new Deref(new H.Convert(new ParamRef("obj"), new PointerType(BytePointer)));
            statements.Add(new Assign(target, new H.Convert(NullConstant, BytePointer)));
            var seen = new H.Convert(view is null ? self : new H.Convert(self, new InterfaceType(view)), comIInterface);
            statements.Add(new If(Same(NativeObjectId), H.Block.Of(new Assign(ComQueried(), seen), new Return(refused)), null));
            // The class's own QueryInterface into the local's two words: the ID as Windows gave it, by reference or as a value.
            var local = new LocalRef("queried");
            var words = new H.Convert(new H.AddressOf(local), new PointerType(BytePointer));
            Deref Second() => new(new Binary(BinaryOp.Add, words, Int(1)));
            Expr iid = new Deref(new ParamRef("iid"));
            var into = new H.Convert(new H.AddressOf(local), BytePointer);
            Expr hresult = routine switch
            {
                { Virtual: true } asked => new VirtualCall(asked.Function, [self, iid, into]),
                { } asked => new H.Call(asked.Function, [self, iid, into]),
                null => new VirtualCall(ComAskMethod, [new H.Convert(self, comQuery), iid, into]),
            };
            if (query.Return != HType.I32) hresult = new H.Convert(hresult, HType.I32);
            statements.Add(new Assign(local, new H.Convert(NullConstant, queried)));
            statements.Add(new Assign(new LocalRef("hresult"), hresult));
            statements.Add(new If(new Binary(BinaryOp.Eq, Second(), new H.Convert(NullConstant, BytePointer)), H.Block.Of(
                new Assign(target, new Deref(words)),
                new Assign(new Deref(words), new H.Convert(NullConstant, BytePointer)),
                new Return(new LocalRef("hresult"))), null));
            // IUnknown's ID answered by a Native Pascal interface's reference of a program's COM object: the pointer of the COM
            // table that takes its table's IInterface methods, its count moved there, neither word counted.
            var pointer = new VirtualCall(ComPointerMethod, [new H.Convert(new LocalRef("instance"), comQuery), new H.Convert(Second(), VoidPointer)]);
            statements.Add(new If(Same(IUnknownGuid), H.Block.Of(
                new Assign(new LocalRef("instance"), new H.Convert(new LocalRef("queried"), objectType)),
                new If(new TypeTest(new LocalRef("instance"), comQuery), H.Block.Of(
                    new Assign(target, new H.Convert(pointer, BytePointer)),
                    new Assign(new Deref(words), new H.Convert(NullConstant, BytePointer)),
                    new Assign(Second(), new H.Convert(NullConstant, BytePointer)),
                    new Return(new LocalRef("hresult"))), null)), null));
            statements.Add(new Return(refused));
            functions.Add(new Function(function, FunctionKind.Instance, className,
                [new Parameter("Self", new ClassType(className)), new Parameter("iid", guidPointer), new Parameter("obj", BytePointer)], HType.I32,
                [new Local("queried", queried), new Local("hresult", HType.I32), new Local("instance", objectType)], new H.Block(statements.ToImmutable())));
        }
        FinishComUnknowns();
    }

    /// <summary>
    /// The classes' $compointer.Class(Self, table), once every class is known: the pointer of the COM table that takes the
    /// IInterface methods of the IInterface table given (an IInterface's second word, ComPointerOfFunction), as Windows is
    /// given it (ComUnknownArgument), not counted. Each of the class's IInterface tables (ComUnknownTable) is the object
    /// converted to its interface, from the ancestor that lists it where one is named, and then to IInterface, as a
    /// reference converted so holds it; its table's second word read by $tableof, and the COM reference's bits by
    /// $combits.Com, so that neither is counted. A table none of them is, the first COM interface's.
    /// </summary>
    void FinishComUnknowns()
    {
        var unknown = new InterfaceType(InterfaceOf(IInterfaceType, null));
        foreach (var (function, className, tables) in comUnknownTables)
        {
            var self = new ParamRef("Self");
            var statements = ImmutableArray.CreateBuilder<Stmt>();
            Expr Pointer(string com) => new H.Call(ComBitsFunction(com), [new H.Convert(self, new InterfaceType(com))]);
            foreach (var (family, lister, com) in tables)
            {
                Expr holder = lister is null ? self : new H.Convert(self, new ClassType(lister));
                var converted = new H.Convert(family == unknown.Name ? holder : new H.Convert(holder, new InterfaceType(family)), unknown);
                statements.Add(new If(new Binary(BinaryOp.Eq, new ParamRef("table"), new H.Call(TableOfFunction(), [converted])),
                    H.Block.Of(new Return(Pointer(com))), null));
            }
            statements.Add(new Return(Pointer(tables.IsEmpty ? ComFieldsOf(className)[0] : tables[0].Com)));
            functions.Add(new Function(function, FunctionKind.Instance, className,
                [new Parameter("Self", new ClassType(className)), new Parameter("table", VoidPointer)], VoidPointer, [], new H.Block(statements.ToImmutable())));
        }
    }

    /// <summary>
    /// $tableof(source): an IInterface's second word, its table, read where the parameter is, which counts nothing
    /// (FinishComUnknowns).
    /// </summary>
    string TableOfFunction()
    {
        const string name = "$tableof";
        if (!queryNames.Add(name)) return name;
        var words = new H.Convert(new AddressOf(new ParamRef("source")), new PointerType(VoidPointer));
        functions.Add(new Function(name, FunctionKind.Static, null, [new Parameter("source", new InterfaceType(InterfaceOf(IInterfaceType, null)))], VoidPointer, [],
            H.Block.Of(new Return(new Deref(new Binary(BinaryOp.Add, words, Int(1)))))));
        return name;
    }

    /// <summary>$combits.Com(source): a COM reference's bits, read where the parameter is, which counts nothing (FinishComUnknowns).</summary>
    string ComBitsFunction(string com)
    {
        var name = "$combits." + com;
        if (!queryNames.Add(name)) return name;
        var bits = new Deref(new H.Convert(new AddressOf(new ParamRef("source")), new PointerType(VoidPointer)));
        functions.Add(new Function(name, FunctionKind.Static, null, [new Parameter("source", new InterfaceType(com))], VoidPointer, [], H.Block.Of(new Return(bits))));
        return name;
    }

    /// <summary>
    /// An IInterface given to Windows where it takes an IUnknown, an external routine's or a COM method's parameter by value or
    /// const (TO-DO-PAS "Native Pascal: An IInterface Given to Windows as the Pointer It Holds"): dcc64 37.0 gives the pointer
    /// the reference holds, not counted, whose table is the interface's it was taken from. So it is the pointer of the COM
    /// table that takes the IInterface methods of the reference's table ($compointerof), read through a temporary of a
    /// pointer as the COM object's IUnknown, which the call reads where it is, without counting it: a COM reference converted
    /// to IInterface (ComAsUnknown) gives the table it points to, an IInterface of the program's object any of its tables,
    /// one made for those no COM interface it lists takes among them (SynthesizedComInterface), a COM object of another's its
    /// own pointer; nil as nil.
    /// </summary>
    Expr ComUnknownArgument(Expr value)
    {
        if (value is H.Convert { Value: Const { Value: null } } or Const { Value: null }) return new H.Convert(NullConstant, ComUnknownType);
        var bits = new LocalRef(Temporary("unknownbits", VoidPointer));
        return new Sequence([new Assign(bits, new H.Call(ComPointerOfFunction(), [value]))], new Deref(new H.Convert(new AddressOf(bits), new PointerType(ComUnknownType))));
    }

    /// <summary>
    /// A Native Pascal interface cast to a COM interface (ICom(U); TO-DO-PAS "Native Pascal: A COM Interface Cast of an IInterface
    /// Given to an External Routine"): dcc64 37.0 reads the pointer the reference holds as the COM interface's, not counted, so
    /// it is the pointer Windows is given for the reference (ComUnknownArgument's, $compointerof: the COM table that takes its
    /// table's IInterface methods, of the slot it holds where a COM reference converted to IInterface gave it, a COM object of
    /// another's own pointer), read through a temporary of a pointer as a reference to the COM interface, which a store counts
    /// once and a const parameter not at all. A place is read where it is, so that nothing holds it for the call.
    /// </summary>
    Expr ComPointerAs(Expr value, InterfaceType from, InterfaceType com)
    {
        var unknown = new InterfaceType(InterfaceOf(IInterfaceType, null));
        var read = IsHnirPlace(value) ? ReadWhereItIs(value) : value;
        var bits = new LocalRef(Temporary("combits", VoidPointer));
        return new Sequence([new Assign(bits, new H.Call(ComPointerOfFunction(), [from == unknown ? read : new H.Convert(read, unknown)]))],
            new Deref(new H.Convert(new AddressOf(bits), new PointerType(com))));
    }

    /// <summary>
    /// $compointerof(given): the pointer an IInterface is given to Windows as (ComUnknownArgument), not counted: nil for nil;
    /// for the program's object, whose class lists $ComQuery, its $compointer.Class of the reference's table (its second word,
    /// read where the parameter is); otherwise System's _ComObjectPointer: a COM object of another's that _TComObjectReference
    /// wraps its own pointer, any other object EIntfCastError, as _ComUnknownOf refuses it.
    /// </summary>
    string ComPointerOfFunction()
    {
        const string name = "$compointerof";
        if (!queryNames.Add(name)) return name;
        DefineComQuery();
        var given = new ParamRef("given");
        var instance = new LocalRef("instance");
        var objectType = Lower(ObjectType, null);
        var query = new InterfaceType(ComQueryName);
        var table = new Deref(new Binary(BinaryOp.Add, new H.Convert(new AddressOf(given), new PointerType(VoidPointer)), Int(1)));
        var body = H.Block.Of(
            new If(new Binary(BinaryOp.Eq, given, NullConstant), H.Block.Of(new Return(new H.Convert(NullConstant, VoidPointer))), null),
            new Assign(instance, new H.Convert(given, objectType)),
            new If(new TypeTest(instance, query), H.Block.Of(new Return(new VirtualCall(ComPointerMethod, [new H.Convert(instance, query), table]))), null),
            new Return(new H.Call(SystemFunction("_ComObjectPointer"), [given])));
        functions.Add(new Function(name, FunctionKind.Static, null, [new Parameter("given", new InterfaceType(InterfaceOf(IInterfaceType, null)))], VoidPointer,
            [new Local("instance", objectType)], body));
        return name;
    }

    /// <summary>$NativeObject, the COM interface of NativeObjectId, defined once.</summary>
    InterfaceType NativeObjectInterface()
    {
        if (!nativeObjectDefined)
        {
            nativeObjectDefined = true;
            interfaceDefs.Add(new InterfaceDef(NativeObjectName, []) { ComId = NativeObjectId.ToString("D").ToUpperInvariant() });
        }
        return new InterfaceType(NativeObjectName);
    }

    /// <summary>
    /// The statements that put the program's object behind a COM reference in a local of _IComIInterface, as the table the
    /// reference points to stores it (FinishComQueries), nil for a COM object of another's and for nil: _ComQueried cleared,
    /// the reference asked for NativeObjectId by HNIR's type test (a class's query stores its object and refuses, so that
    /// nothing is counted), the object taken, and _ComQueried cleared again; none of it counted.
    /// </summary>
    ImmutableArray<Stmt> FindNative(Expr source, string local)
    {
        var comIInterface = new InterfaceType(ComIInterface());
        return
        [
            new Assign(ComQueried(), new H.Convert(NullConstant, comIInterface)),
            new ExprStmt(new TypeTest(source, NativeObjectInterface())),
            new Assign(new LocalRef(local), ComQueried()),
            new Assign(ComQueried(), new H.Convert(NullConstant, comIInterface)),
        ];
    }

    /// <summary>
    /// The QueryInterface of the table a COM reference to the program's object points to, through the object's
    /// _IComIInterface that FindNative found (converted to IInterface, which is not counted for the call), asked for an
    /// interface ID into the place address points to: whether it gives the interface, as dcc64 37.0's call through the table
    /// asks (TO-DO-PAS "Native Pascal: A COM Reference's Own Questions Asked Through Its Table"). The ID is put in the local
    /// iid first, which the query takes by reference or as a value.
    /// </summary>
    Expr NativeQuery(Expr native, Expr address)
    {
        var query = interfaceMethods[InterfaceMethodName(IInterfaceType, "QueryInterface")];
        return new Binary(BinaryOp.Eq, new VirtualCall(query.Name, [new H.Convert(native, new InterfaceType(InterfaceOf(IInterfaceType, null))), new LocalRef("iid"), address]),
            ConstantValue(0L, query.Return, null));
    }

    /// <summary>The local iid of TGUID, and the statement that sets it to an interface's GUID, for NativeQuery and ForeignQuery.</summary>
    Stmt SetIid(Guid guid, ImmutableArray<Local>.Builder locals)
    {
        locals.Add(new Local("iid", Lower(SystemTypeSymbol("TGUID"), null)));
        return new Assign(new LocalRef("iid"), new H.Call(SystemFunction("_MakeGUID"), GuidParts(guid)));
    }

    /// <summary>
    /// A COM object of another's asked for the interface ID in the local iid into the place address points to, through its
    /// table ($comqi.F): whether it gives the interface.
    /// </summary>
    Expr ForeignQuery(InterfaceType from, Expr source, Expr address) =>
        new Binary(BinaryOp.Eq, new H.Call(ForeignQueryFunction(from),
            [source, new H.Convert(new AddressOf(new LocalRef("iid")), VoidPointer), new H.Convert(address, VoidPointer)]), Int(0));

    /// <summary>Pascal's Pointer.</summary>
    static PointerType VoidPointer => new(HType.Void);

    /// <summary>
    /// $comqi.F(source, iid, obj): the COM reference's QueryInterface, the first entry of its object's table (System's
    /// _ComQuery), for the ID iid points to into the place obj points to, and its HRESULT. Its reference's bits are read where
    /// the parameter is, which the platform counts from the function's start to its end, an AddRef and a Release of the COM
    /// object, which the functions that ask the program's objects do not.
    /// </summary>
    string ForeignQueryFunction(InterfaceType from)
    {
        var name = "$comqi." + from.Name;
        if (!queryNames.Add(name)) return name;
        var bits = new Deref(new H.Convert(new AddressOf(new ParamRef("source")), new PointerType(VoidPointer)));
        var body = H.Block.Of(new Return(new H.Call(SystemFunction("_ComQuery"), [bits, new ParamRef("iid"), new ParamRef("obj")])));
        functions.Add(new Function(name, FunctionKind.Static, null,
            [new Parameter("source", from), new Parameter("iid", VoidPointer), new Parameter("obj", VoidPointer)], HType.I32, [], body));
        return name;
    }

    /// <summary>
    /// A COM reference given to the functions that ask it ($comas, $comaspas, $comqueryof): read where it is when it is a
    /// global, an element, an object's field or a var parameter, which the platform would count for the call, as dcc64 37.0
    /// gives it without counting it (Lowerer.InterfaceParameters.cs' RetainedRead).
    /// </summary>
    Expr ComSource(ExpressionSyntax source)
    {
        var lowered = LowerExpression(source);
        return RetainedRead(lowered, source) ? new Deref(new AddressOf(lowered)) { Span = lowered.Span } : lowered;
    }

    /// <summary>
    /// $comas.F.T(source): a COM reference as a COM interface, its own or a base too, asked of the QueryInterface of the
    /// table it points to once, as dcc64 37.0 asks it: the program's object's through its _IComIInterface (FindNative,
    /// NativeQuery), else its table's ($comqi.F), into a
    /// local, which gives the reference counted by QueryInterface, the local's end and its return counting it once more,
    /// an _AddRef and a _Release, where no place takes it ($comasinto.F.T, AssignValue); nil as nil; EIntfCastError where
    /// the object refuses (runtime error 228 without SysUtils).
    /// </summary>
    string ComAsFunction(InterfaceType from, InterfaceType target, Guid guid)
    {
        var name = "$comas." + from.Name + "." + target.Name;
        if (!queryNames.Add(name)) return name;
        comQueryInto[name] = (() => ComAsIntoFunction(from, target, guid), target.Name);
        var locals = ImmutableArray.CreateBuilder<Local>();
        locals.Add(new Local("result", target));
        locals.Add(new Local("native", new InterfaceType(ComIInterface())));
        var source = new ParamRef("source");
        var result = new LocalRef("result");
        var address = new H.Convert(new AddressOf(result), BytePointer);
        var body = new H.Block([
            new If(new Binary(BinaryOp.Eq, source, NullConstant), H.Block.Of(new Return(result)), null),
            SetIid(guid, locals),
            .. FindNative(source, "native"),
            new If(new Unary(UnaryOp.Not, new Conditional(new Binary(BinaryOp.Ne, new LocalRef("native"), NullConstant),
                    NativeQuery(new LocalRef("native"), address), ForeignQuery(from, source, address))),
                H.Block.Of(new ExprStmt(new H.Call(IntfCastErrorFunction(), []))), null),
            new Return(result)]);
        functions.Add(new Function(name, FunctionKind.Static, null, [new Parameter("source", from)], target, locals.ToImmutable(), body));
        return name;
    }

    /// <summary>
    /// $comasinto.F.T(source, dest): $comas.F.T asked into the place dest points to (AssignValue): the query into a word of
    /// the function's, whose bits then replace the place's reference uncounted, the reference it held released as the
    /// function's local old ends (MovedInto), so that the reference is counted once, by QueryInterface, as dcc64 37.0 counts
    /// it; nil where source is nil; EIntfCastError where the object refuses, the place unchanged.
    /// </summary>
    string ComAsIntoFunction(InterfaceType from, InterfaceType target, Guid guid)
    {
        var name = "$comasinto." + from.Name + "." + target.Name;
        if (!queryNames.Add(name)) return name;
        var locals = ImmutableArray.CreateBuilder<Local>();
        locals.Add(new Local("bits", BytePointer));
        locals.Add(new Local("old", target));
        locals.Add(new Local("native", new InterfaceType(ComIInterface())));
        var source = new ParamRef("source");
        var address = new H.Convert(new AddressOf(new LocalRef("bits")), BytePointer);
        var body = new H.Block([
            new If(new Binary(BinaryOp.Eq, source, NullConstant), new H.Block([.. MovedInto(new H.Default(BytePointer)), new Return(null)]), null),
            SetIid(guid, locals),
            .. FindNative(source, "native"),
            new If(new Unary(UnaryOp.Not, new Conditional(new Binary(BinaryOp.Ne, new LocalRef("native"), NullConstant),
                    NativeQuery(new LocalRef("native"), address), ForeignQuery(from, source, address))),
                H.Block.Of(new ExprStmt(new H.Call(IntfCastErrorFunction(), []))), null),
            .. MovedInto(new LocalRef("bits"))]);
        functions.Add(new Function(name, FunctionKind.Static, null, [new Parameter("source", from), new Parameter("dest", BytePointer)], HType.Void,
            locals.ToImmutable(), body));
        return name;
    }

    /// <summary>
    /// $comaspas.F.I(source): a COM reference as a Pascal interface, IInterface too, as dcc64 37.0 asks it (TO-DO-PAS "Native
    /// Pascal: A COM Reference's as to a Pascal Interface"): the program's object asked once into a local by the
    /// QueryInterface of the table the reference points to (FindNative, NativeQuery), whose reference, counted once by it,
    /// is moved out by HNIR's atomic exchange with nil, as $as.I moves it
    /// (QueryFunction); nil as nil; EIntfCastError where the object refuses. A COM object of another's, which has no Pascal
    /// interface, is wrapped as an IInterface (ComObjectReference), which is the IInterface asked for, and whose
    /// QueryInterface is asked for any other.
    /// </summary>
    string ComAsPascalFunction(InterfaceType from, InterfaceType target, Guid guid, bool unknown)
    {
        var name = "$comaspas." + from.Name + "." + target.Name;
        if (!queryNames.Add(name)) return name;
        var locals = ImmutableArray.CreateBuilder<Local>();
        locals.Add(new Local("result", target));
        locals.Add(new Local("native", new InterfaceType(ComIInterface())));
        var source = new ParamRef("source");
        var result = new LocalRef("result");
        var wrapped = ComObjectReference(source, from);
        var foreign = unknown ? wrapped : new H.Call(QueryFunction(target, guid), [wrapped]) { TypeArguments = target.TypeArguments };
        var body = new H.Block([
            new If(new Binary(BinaryOp.Eq, source, NullConstant), H.Block.Of(new Return(result)), null),
            SetIid(guid, locals),
            .. FindNative(source, "native"),
            new If(new Binary(BinaryOp.Eq, new LocalRef("native"), NullConstant), H.Block.Of(new Return(foreign)), null),
            new If(new Unary(UnaryOp.Not, NativeQuery(new LocalRef("native"), new H.Convert(new AddressOf(result), BytePointer))),
                H.Block.Of(new ExprStmt(new H.Call(IntfCastErrorFunction(), []))), null),
            new Return(new Atomic(AtomicOp.Exchange, result, new H.Convert(NullConstant, target), null))]);
        functions.Add(new Function(name, FunctionKind.Static, null, [new Parameter("source", from)], target, locals.ToImmutable(), body));
        return name;
    }

    /// <summary>Whether a call is QueryInterface (IInterface's, Delphi's IUnknown's) called on a COM reference (ComQueryCall).</summary>
    bool IsComQuery(RoutineSymbol routine, TypeSymbol owner, TypeSymbol? receiverType) =>
        string.Equals(routine.Name, "QueryInterface", StringComparison.OrdinalIgnoreCase) && TypeRelations.Root(owner) == TypeRelations.Root(IInterfaceType)
        && IsComInterface(receiverType);

    /// <summary>
    /// QueryInterface called on a COM reference (IsComQuery), its arguments lowered for IInterface's method, its out one
    /// cleared first: $comqueryof.F(source, IID, Obj), its object's own QueryInterface called once, as dcc64 37.0 calls it
    /// (TO-DO-PAS "Native Pascal: A COM Reference's Own QueryInterface Call"), where the reference made an IInterface would
    /// ask its wrapper.
    /// </summary>
    Expr ComQueryCall(Expr source, TypeSymbol receiverType, ImmutableArray<Expr> arguments, SyntaxNode at) =>
        new H.Call(ComQueryOfFunction((InterfaceType)Lower(receiverType, at)), [source, .. arguments]) { Span = SpanOf(at) };

    /// <summary>
    /// $comqueryof.F(source, IID, Obj): QueryInterface's parameters, the COM reference's for its Self; the program's object's
    /// QueryInterface of the table the reference points to (through its _IComIInterface, FindNative) given IID and Obj as
    /// they are, else the COM object's through its table ($comqi.F, ForeignQuery), and the HRESULT it returns; for nil, the
    /// table read through nil, an access violation, as Delphi's call through nil is.
    /// </summary>
    string ComQueryOfFunction(InterfaceType from)
    {
        var name = "$comqueryof." + from.Name;
        if (!queryNames.Add(name)) return name;
        var query = interfaceMethods[InterfaceMethodName(IInterfaceType, "QueryInterface")];
        var parameters = query.Parameters.SetItem(0, new Parameter("source", from));
        var source = new ParamRef("source");
        var iid = new ParamRef(parameters[1].Name);
        var obj = new ParamRef(parameters[2].Name);
        var locals = ImmutableArray.CreateBuilder<Local>();
        locals.Add(new Local("native", new InterfaceType(ComIInterface())));
        Expr foreign = new H.Call(ForeignQueryFunction(from), [source, new H.Convert(new AddressOf(iid), VoidPointer), new H.Convert(obj, VoidPointer)]);
        if (query.Return != HType.I32) foreign = new H.Convert(foreign, query.Return);
        var unknown = new InterfaceType(InterfaceOf(IInterfaceType, null));
        var body = new H.Block([
            .. FindNative(source, "native"),
            new If(new Binary(BinaryOp.Ne, new LocalRef("native"), NullConstant),
                H.Block.Of(new Return(new VirtualCall(query.Name, [new H.Convert(new LocalRef("native"), unknown), iid, obj]))), null),
            new Return(foreign)]);
        functions.Add(new Function(name, FunctionKind.Static, null, parameters, query.Return, locals.ToImmutable(), body));
        return name;
    }

    /// <summary>
    /// _AddRef or _Release (IInterface's, Delphi's IUnknown's) called on a COM reference: the COM object's AddRef or Release
    /// and the count it gives, as Delphi calls them through the object's table (System's _ComAddRef and _ComRelease), where the
    /// reference made an IInterface would count its wrapper; the reference's bits read without counting it. Null for another
    /// call (TO-DO-PAS "Native Pascal: A COM Reference's _Release Returns the Object's Count").
    /// </summary>
    Expr? ComCount(RoutineSymbol routine, TypeSymbol owner, ExpressionSyntax receiverSyntax, SyntaxNode at)
    {
        var receiverType = TypeOf(receiverSyntax);
        return IsComCount(routine, owner, receiverType) ? ComCountCall(routine, LowerExpression(receiverSyntax), receiverType!, at) : null;
    }

    /// <summary>
    /// Whether a call is _AddRef or _Release (IInterface's, Delphi's IUnknown's) called on a COM reference of the receiver's
    /// type, which ComCount and a with statement's bare name call through the object's table.
    /// </summary>
    bool IsComCount(RoutineSymbol routine, TypeSymbol owner, TypeSymbol? receiverType) =>
        (string.Equals(routine.Name, "_AddRef", StringComparison.OrdinalIgnoreCase) || string.Equals(routine.Name, "_Release", StringComparison.OrdinalIgnoreCase))
        && TypeRelations.Root(owner) == TypeRelations.Root(IInterfaceType) && IsComInterface(receiverType);

    /// <summary>
    /// _AddRef or _Release called on a COM reference, the receiver lowered (IsComCount): System's _ComAddRef or _ComRelease of
    /// its bits, read where it is when it is a place (a with statement's interface, Lowerer.With.cs, held or read again),
    /// through a temporary otherwise.
    /// </summary>
    Expr ComCountCall(RoutineSymbol routine, Expr value, TypeSymbol receiverType, SyntaxNode at)
    {
        bool addRef = string.Equals(routine.Name, "_AddRef", StringComparison.OrdinalIgnoreCase);
        var pointer = new PointerType(HType.Void);
        Expr bits = IsHnirPlace(value)
            ? new Deref(new H.Convert(new AddressOf(value), new PointerType(pointer)))
            : Reinterpret(value, Lower(receiverType, at), pointer);
        return new H.Call(SystemFunction(addRef ? "_ComAddRef" : "_ComRelease"), [bits]) { Span = SpanOf(at) };
    }

    /// <summary>
    /// A COM reference as IInterface, Delphi's IUnknown, without as (TO-DO-PAS "Native Pascal: A COM Reference Converted to
    /// IInterface Counted as dcc64's"): dcc64 37.0 gives the same pointer, whose _AddRef, _Release and QueryInterface are its
    /// table's, so that a store counts it once and a const parameter (Supports') not at all, and Supports asks the table's
    /// QueryInterface (TO-DO-PAS "Native Pascal: Supports of a COM Reference Asks Its Object's QueryInterface as dcc64's",
    /// "Native Pascal: A COM Reference's Own Questions Asked Through Its Table"). So the program's object behind the
    /// reference is found as the _IComIInterface the table it points to stores (FindNative): System's, which its class lists
    /// (WithComQuery), whose table asks and counts as the class's first COM interface's (TO-DO-PAS "Native Pascal: A
    /// Class's Own QueryInterface Asked Through Its Interfaces"), or a table's view (ComView); and converted to IInterface,
    /// HNIR's conversion to a base, which the platform borrows. A COM object of another's is wrapped (ComObjectReference)
    /// into a temporary of the routine's, which holds the wrapper until it is assigned again or the routine ends, and the
    /// wrapper, which lists _IComIInterface too, converted so; nil gives nil. One conversion for both, of an uncounted
    /// _IComIInterface, since a conditional of interfaces that are counted would count its value. The reference is read
    /// once: a variable where it is (ReadWhereItIs), a call's result kept by the routine (Lowerer.DiscardedResults.cs) in
    /// its local; an object cast to the COM interface (ICom(L), ObjectCastToCom), whose hidden field's address nothing
    /// counts, as a variable is, its object kept in a temporary where it is no place. Any other value, a call's result its assignment's target takes as it is (U := MakeCom(L)) among them, is
    /// the IInterface's own, as dcc64 37.0 gives the call U itself (TO-DO-PAS "Native Pascal: A Function's COM Result
    /// Counted as dcc64's"): put in a temporary, it is moved out of it by HNIR's atomic exchange with nil into HNIR's
    /// conversion to IInterface, which takes its count (TO-DO-PAS "Platform: Atomic Exchange of a COM Reference and a COM
    /// Reference Moved Into a Counted Interface"), where the object is the program's, and wrapped otherwise, the temporary
    /// holding the COM object's reference until it is assigned again or the routine ends; each branch owned, so a
    /// conditional of the two counts nothing more.
    /// </summary>
    Expr ComAsUnknown(Expr value, InterfaceType com, SyntaxNode at)
    {
        var objectType = Lower(ObjectType, null);
        var unknown = new InterfaceType(InterfaceOf(IInterfaceType, at));
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        Expr source;
        LocalRef? moved = null;
        if (AsKeptResult(value) is var (keeping, local))
        {
            statements.AddRange(keeping);
            source = local;
        }
        else if (IsHnirPlace(value)) source = ReadWhereItIs(value);
        else if (value is H.Convert converted && ObjectCastToCom(at) is { } cast)
        {
            // ICom(L), an object cast to the COM interface: its hidden field's address, which nothing counts, read again as a
            // place is, the object kept in a temporary where it is no place (a call's result), as dcc64 37.0 gives it
            // uncounted (TO-DO-PAS "Native Pascal: An IUnknown Argument of an External Routine Counted as dcc64's").
            var instance = converted.Value;
            if (!IsHnirPlace(instance))
            {
                var kept = new LocalRef(Temporary("object", Lower(TypeOf(cast), at)));
                statements.Add(new Assign(kept, instance));
                instance = kept;
            }
            source = converted with { Value = instance };
        }
        else
        {
            moved = new LocalRef(Temporary("com", com));
            statements.Add(new Assign(moved, value));
            source = moved;
        }
        var comIInterface = new InterfaceType(ComIInterface());
        var native = Temporary("native", comIInterface);
        var found = new LocalRef(native);
        statements.AddRange(FindNative(source, native));
        // A sequence holds no if: whether the object is the program's kept, then the wrapper made or cleared, and the
        // object's _IComIInterface the wrapper's where it is made.
        var implements = new LocalRef(Temporary("implements", HType.Bool));
        statements.Add(new Assign(implements, new Binary(BinaryOp.Ne, found, NullConstant)));
        if (moved is not null)
        {
            var taken = new H.Convert(new Atomic(AtomicOp.Exchange, moved, new H.Convert(NullConstant, com), null), unknown);
            var chosen = new Conditional(implements, taken, ComObjectReference(moved, com));
            return new Sequence(statements.ToImmutable(), chosen) { Span = SpanOf(at) };
        }
        var wrapped = new LocalRef(Temporary("unknown", unknown));
        statements.Add(new Assign(wrapped, new Conditional(implements, new H.Convert(NullConstant, unknown), ComObjectReference(source, com))));
        statements.Add(new Assign(found, new Conditional(implements, found, new H.Convert(new H.Convert(wrapped, objectType), comIInterface))));
        return new Sequence(statements.ToImmutable(), new H.Convert(found, unknown)) { Span = SpanOf(at) };
    }

    /// <summary>
    /// The object of ICom(L), a typecast of an object to a COM interface, where the expression a COM reference converted to
    /// IInterface was lowered from (ComAsUnknown's at) is one, in parentheses too; null for any other.
    /// </summary>
    ExpressionSyntax? ObjectCastToCom(SyntaxNode at)
    {
        var expression = at as ExpressionSyntax;
        while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
        return expression is InvocationExpressionSyntax { Arguments.Arguments: [var only] } cast && SymbolOf(cast.Expression) is TypeSymbol type
            && IsComInterface(type) && TypeOf(only.Expression) is { } given && TypeRelations.Root(given).TypeKind == TypeKind.Class ? only.Expression : null;
    }

    /// <summary>
    /// A place read as the platform borrows it, not retained for the expression it is in: a local or a value parameter as it
    /// is, any other place (a global, an object's field, an element, a record's field, a var or out parameter) through its
    /// address, as Lowerer.InterfaceParameters.cs' BorrowedRead reads one.
    /// </summary>
    Expr ReadWhereItIs(Expr place) =>
        place is LocalRef || place is ParamRef parameter && !IsReferenceParameter(parameter.Name) ? place : new Deref(new AddressOf(place)) { Span = place.Span };

    /// <summary>Whether a parameter of the function being lowered, by its name there, is the caller's place: a var or out one, or one Delphi passes by reference.</summary>
    bool IsReferenceParameter(string name) =>
        current.Routine?.BodyRoutine.Parameters.Any(p => current.TryGetName(p, out var given) && given == name
            && (p.Modifier is ParameterModifier.Var or ParameterModifier.Out || referencedParameters.Contains(p))) == true;

    /// <summary>
    /// A COM reference as IInterface, Delphi's IUnknown: its object's IUnknown wrapped by System's _TComObjectReference, whose
    /// QueryInterface asks the object; nil as nil.
    /// </summary>
    Expr ComObjectReference(Expr value, InterfaceType from)
    {
        var unknown = new InterfaceType(InterfaceOf(SystemTypeSymbol("_IComUnknown"), null));
        return new H.Call(SystemFunction("_ComObjectReference"), [from == unknown ? value : new H.Convert(value, unknown)]);
    }
}

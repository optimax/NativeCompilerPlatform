// TypeInfo (TO-DO-PAS "Native Pascal: Attributes and Run-Time Type Information"): TypeInfo(T) is the address of a global
// of System's _TTypeInfo (System.TypInfo's TTypeInfo), one for each type, filled by System's _InitTypeInfo: the type's kind
// (Delphi's TTypeKind), its name as its declaration gives it, an ordinal type's least and greatest values, and an
// enumeration's names, a literal of each name followed by #0, which lives as long as the program. In a generic instance's
// body, T is the instance's type argument (SymbolOf substitutes it), so that each instance has its type's information, as
// Delphi's. Through the module's type entries (TO-DO-PAS "Native Pascal: Type Information Through the Module's Type
// Entries"; Documents/architecture/generics-v1-draft.md, sections 12.5 and 12.11, item 6): TypeInfo(X) is HNIR's
// TypeFact(TypeInfo) of X as a type argument (TypeArgumentOf), and GetTypeKind(X) its TypeFact(Kind), which the platform's
// specialization pass makes the address of X's entry's global and its kind; a type's entry (Module.TypeInfos) is written by
// the module that declares it alone (WritesEntry), with its global, whose initializer fills it and which the pass lists
// among the data initializers the first time a fact reaches it (a class's, which its descriptor points to, listed by the
// module itself), or with none for a type Delphi gives no information (an enumeration of given values); a unit lowered for
// its .nlib writes the entries of the types its interface declares and of its types given as type arguments (EnterUnitTypes);
// System's code has the catch-all entry, of every type no entry describes, another language's (CatchAllEntry). A record's
// and a static array's information has its layout, by which CopyArray, InitializeArray and FinalizeArray take its values
// (LayoutTypeInfo).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The types whose entries this module writes, each with its information's global (null for a type without information).</summary>
    readonly Dictionary<TypeSymbol, string?> typeInfos = [];
    /// <summary>The module's type information (Module.TypeInfos), in the order written, and the global of each entry's key.</summary>
    readonly List<TypeInfoEntry> typeInfoEntries = [];
    readonly Dictionary<string, string?> typeInfoKeys = new(StringComparer.Ordinal);
    /// <summary>The initializers of the classes' information this module writes, which it lists among its data initializers.</summary>
    readonly List<string> classInfoInitializers = [];
    /// <summary>
    /// The initializers of the information this module writes, which read and write through no pointer of the program's, so that
    /// they are not marked NullPointersFault (ModuleFunctions): a unit of a record alone declares none of the language's features.
    /// </summary>
    readonly HashSet<string> typeInfoInitializers = new(StringComparer.Ordinal);
    /// <summary>Whether the module's code asks a type fact (TypeInfo, GetTypeKind), which the specialization pass resolves.</summary>
    bool usesTypeFacts;

    /// <summary>TypeInfo(T): the address of T's information, as an untyped pointer; of a template's type parameter its type fact (TypeQueryOf).</summary>
    Expr TypeInfoOf(SyntaxNode call, ExpressionSyntax argument)
    {
        var type = SymbolOf(argument) as TypeSymbol ?? TypeOf(argument);
        if (TypeQueryOf(Intrinsic.TypeInfo, call, type) is { } ofParameter) return ofParameter;
        if (type is null || type.TypeKind is TypeKind.TypeParameter or TypeKind.Error) return Refused(call, "TypeInfo of a type not known");
        var pointer = Lower(TypeOf((ExpressionSyntax)call), call);
        if (LaterConstantRange(argument, type) is > 0 and var place) return new H.Convert(new AddressOf(new GlobalRef(PlacedTypeInfo(type, place, call))), pointer);
        return new H.Convert(TypeInfoAddress(type, call), pointer);
    }

    /// <summary>
    /// A type's information's address, a void*: HNIR's TypeFact(TypeInfo) of the type as a type argument (TypeArgumentOf), which
    /// the platform's specialization pass makes its entry's global's address, null where the entry has none or no entry describes
    /// the type. The entry is this module's where it declares the type (TypeInfoGlobal), a unit's given as a .nlib in its code,
    /// another language's type System's catch-all's. Where the program uses System.Rtti, the type is given its table too
    /// (Lowerer.Rtti.cs).
    /// </summary>
    Expr TypeInfoAddress(TypeSymbol type, SyntaxNode? at)
    {
        TypeInfoGlobal(type, at);
        QueueRtti(type);
        usesTypeFacts = true;
        return new TypeFact(TypeFactKind.TypeInfo, TypeArgumentOf(type, at)) { Span = SpanOf(at) };
    }

    /// <summary>
    /// Whether this module writes a type's entry: a type it declares, of a unit compiled from its source or of the unit lowered
    /// for its .nlib; a generic instance, a type nested in one or made for one (an anonymous type's copy, SubstitutedFrom), a type
    /// a call's inference made, or an anonymous type declared nowhere, which the binder made (the constant subranges and shared
    /// sets of a bracketed list, Binder.ConstantRange and ListSetType, a short string a join gives, string[10]; System's by their
    /// unit), which each module that makes it writes alike, the join keeping one; not a type of a unit given as a .nlib, whose
    /// code has its entry, nor another language's (a C# library's view's), which the catch-all describes.
    /// </summary>
    static bool WritesEntry(TypeSymbol type)
    {
        if (type.Unit is { View: not null }) return false;
        if (!FromLibrary(type) || type is { Name.Length: 0, Declaration: null }) return true;
        for (Symbol? symbol = type; symbol is TypeSymbol made; symbol = made.Container)
            if (made.GenericDefinition is not null || made.SubstitutedFrom is not null || made.InferredAt is not null) return true;
        return false;
    }

    /// <summary>Whether TypeInfo describes a type: one of a kind (KindOf) but an enumeration of given values, which dcc64 37.0 gives none (nil).</summary>
    bool HasInformation(TypeSymbol type) =>
        KindOf(type) is not null && !(TypeRelations.Root(type) is { TypeKind: TypeKind.Enumeration } root && GivenValues(root));

    /// <summary>Whether an enumeration's values are its own, not 0, 1, 2 in order (Delphi gives it no TypeInfo).</summary>
    static bool GivenValues(TypeSymbol enumeration) =>
        enumeration.EnumMembers.Select((member, i) => member.Value is long value && value == i).Contains(false);

    /// <summary>The types given their tables since the program uses System.Rtti, each once (Lowerer.Rtti.cs).</summary>
    readonly HashSet<TypeSymbol> rttiQueued = [];

    void QueueRtti(TypeSymbol type)
    {
        if (UsesRtti && !Open(type) && rttiQueued.Add(type)) rttiPending.Enqueue(type);
    }

    /// <summary>
    /// The place among an instance's anonymous subranges of integer constants (IsConstantRange) of the one a type parameter
    /// named in its body is given, where it is the second or a later one (TPair&lt;T, U&gt;'s U given 300 beside a T given 5): 2,
    /// 3; else 0. dcc64 37.0 names such a type argument's information ':2' for the first, ':4' and ':6' for the next (TO-DO-PAS
    /// "Native Pascal: The Anonymous Integer Subranges' Instance: Class Variables of T, Shared Code and Names as dcc64's", its
    /// probes: TypeInfo(U) of TPair(5, 300) ':4', of TPair('a', 5) ':2').
    /// </summary>
    int LaterConstantRange(ExpressionSyntax argument, TypeSymbol type)
    {
        if (specialization is not { } made || !IsConstantRange(type)
            || compilation.GetSymbol(argument) is not TypeSymbol { TypeKind: TypeKind.TypeParameter } parameter) return 0;
        var parameters = parameter.Container switch { TypeSymbol owner => owner.TypeParameters, RoutineSymbol owner => owner.TypeParameters, _ => null };
        if (parameters is null) return 0;
        int place = 1;
        foreach (var other in parameters)
        {
            if (ReferenceEquals(other, parameter)) break;
            if (made.Map.TryGetValue(other, out var given) && IsConstantRange(given)) place++;
        }
        return place > 1 ? place : 0;
    }

    /// <summary>The globals of the anonymous subranges' information named after their place among an instance's (LaterConstantRange).</summary>
    readonly Dictionary<(TypeSymbol Type, int Place), string> placedTypeInfos = [];

    /// <summary>
    /// The information of an anonymous subrange of integer constants at a later place among an instance's (LaterConstantRange): a
    /// global of its own, named ':4' or ':6', filled in $init, without an entry or a table, since its type's entry is the first
    /// place's (':2').
    /// </summary>
    string PlacedTypeInfo(TypeSymbol type, int place, SyntaxNode? at)
    {
        if (placedTypeInfos.TryGetValue((type, place), out var global)) return global;
        global = TypeInfoName(type) + "$" + place;
        placedTypeInfos[(type, place)] = global;
        globals.Add(new Global(global, Lower(SystemTypeSymbol("_TTypeInfo"), at)) { Span = SpanOf(at) });
        initContext ??= new FunctionContext(null);
        initStatements.Add(InitTypeInfo(type, new AddressOf(new GlobalRef(global)), ":" + 2 * place, at));
        return global;
    }

    /// <summary>System's _InitTypeInfo of a type's information at an address: its kind (InfoKindOf), its name, its range and its names.</summary>
    ExprStmt InitTypeInfo(TypeSymbol type, Expr info, string name, SyntaxNode? at)
    {
        var (low, high) = Range(type);
        var kinds = SystemTypeSymbol("TTypeKind");
        var ordinal = kinds.EnumMembers.First(member => member.Name == InfoKindOf(type)).Value!;
        usesStrings = true;
        return new ExprStmt(SystemCall("_InitTypeInfo", info, ConstantValue(ordinal, Lower(kinds, at), at), new Const(name, HType.String),
            new Const(low, HType.I64), new Const(high, HType.I64), new Const(NamesOf(type, low, high), HType.String))) { Span = SpanOf(at) };
    }

    /// <summary>
    /// A type's entry in this module's type information (Module.TypeInfos), made where it is first asked for, where this module
    /// writes it (WritesEntry): of the type as a type argument (TypeArgumentOf), its kind (KindOf; tkUnknown for a type TypeInfo
    /// does not describe), its name (EntryNameOf), and its information's global, of System's _TTypeInfo, which its initializer
    /// ($typeinfo.init$ and the type's identity) fills: _InitTypeInfo, a class's class data and published properties
    /// (Lowerer.PublishedProperties.cs; the initializer listed among the module's data initializers, since the class's descriptor
    /// points to the global), a set's elements' information. The global, or null for a type without information (HasInformation:
    /// its entry has none, as dcc64 37.0 gives none) or whose entry another module writes. Two types of one HNIR type (two
    /// anonymous class references of one class) have one entry, the first's.
    /// </summary>
    string? TypeInfoGlobal(TypeSymbol type, SyntaxNode? at)
    {
        if (typeInfos.TryGetValue(type, out var known)) return known;
        if (!WritesEntry(type)) return null;
        // A generic class's or interface's instance that its template takes: its template's generic entry and global describe it
        // (Lowerer.ClassTemplates.cs' ClassTemplateTypeInfo, Lowerer.InterfaceTemplates.cs' InterfaceTemplateTypeInfo).
        if (IsClassType(type) && ClassTemplateInstance(ClassRoot(type), at) is not null) return null;
        if (IsInterfaceType(type) && InterfaceTemplateInstance(TypeRelations.Root(type), at) is not null) return null;
        var argument = TypeArgumentOf(type, at);
        var key = new TypeInfoEntry(argument).Key;
        if (typeInfoKeys.TryGetValue(key, out var same))
        {
            typeInfos[type] = same;
            return same;
        }
        var global = HasInformation(type) ? TypeInfoName(type) : null;
        typeInfos[type] = global;
        typeInfoKeys[key] = global;
        var kinds = SystemTypeSymbol("TTypeKind");
        var kind = KindOf(type) ?? "tkUnknown";
        var ordinal = (int)(long)kinds.EnumMembers.First(member => member.Name == kind).Value!;
        // Its name (EntryNameOf: 'Awesome.Text.TGreeter'), which a template's runtime name pattern reads ({N:d}); the platform's
        // renaming keeps it where it renames a twin unit's class apart (HnirRenaming.Rename; TO-DO-PAS "Platform: A Definition
        // Renamed Apart Keeps Its Type Entry's Name").
        typeInfoEntries.Add(new TypeInfoEntry(argument) { Global = global, Kind = ordinal, Name = EntryNameOf(type) });
        if (global is null) return null;
        var initializer = "$typeinfo.init$" + TypeIdentity(type);
        globals.Add(new Global(global, Lower(SystemTypeSymbol("_TTypeInfo"), at)) { Span = SpanOf(at), Initializer = initializer });
        var statements = new List<Stmt> { InitTypeInfo(type, new AddressOf(new GlobalRef(global)), RttiNameOf(type), at) };
        var root = TypeRelations.Root(type);
        if (root.TypeKind == TypeKind.Class)
        {
            ClassTypeData(root, global, at, statements);
            classInfoInitializers.Add(initializer);
        }
        else if (root is { TypeKind: TypeKind.Set, ElementType: { } element })
            statements.Add(new ExprStmt(SystemCall("_InitSetTypeInfo", new H.Convert(new AddressOf(new GlobalRef(global)), Lower(SystemTypeSymbol("_PTypeInfo"), at)),
                RttiTypeInfo(element, at))));
        else if (root.TypeKind is TypeKind.Record or TypeKind.Array)
            LayoutTypeInfo(type, global, at, statements);
        functions.Add(new Function(initializer, FunctionKind.Static, null, [], HType.Void, [], new H.Block([.. statements])) { Span = SpanOf(at), NoInline = true });
        typeInfoInitializers.Add(initializer);
        return global;
    }

    /// <summary>
    /// A record's, a static array's or a managed record's layout in its information, by which System's CopyArray,
    /// InitializeArray and FinalizeArray take its values (TO-DO-PAS "Native Pascal: CopyArray, InitializeArray and FinalizeArray
    /// of Records and Static Arrays"): its size (_InitLayoutTypeInfo), and where it holds a value the platform counts or a
    /// managed record (HoldsManaged: a plain procedural value's delegate too; NeedsFinalization) static functions of untyped
    /// pointers to its places (_InitManagedLayout), named after the type (TypeIdentity), so that the join keeps one:
    /// $typeinfo.copy$ assigns a value from another's place as an assignment does (AssignValue: a managed record's Assign, else
    /// its fields', the others copied); where Initialize and Finalize of the value do anything (NeedsFinalization),
    /// $typeinfo.initialize$ makes its counted parts nil without releasing what they held and calls its managed records'
    /// Initialize, their fields' first (InitializeParts), and $typeinfo.finalize$ calls their Finalize, their own first, then
    /// their fields' from the last, and makes its counted parts nil (FinalizeParts), as dcc64 37.0's routines do; a value
    /// holding none is copied as bytes, and left as it is otherwise. None for a static array whose elements are neither
    /// records nor managed (LaidOut), which dcc64's routines refuse (reInvalidPtr).
    /// </summary>
    void LayoutTypeInfo(TypeSymbol type, string global, SyntaxNode? at, List<Stmt> statements)
    {
        var root = TypeRelations.Root(type);
        if (!LaidOut(root) || (type.Declaration ?? root.Declaration ?? at) is not { } declared) return;
        var info = new H.Convert(new AddressOf(new GlobalRef(global)), Lower(SystemTypeSymbol("_PTypeInfo"), at));
        var lowered = Lower(type, at);
        statements.Add(new ExprStmt(SystemCall("_InitLayoutTypeInfo", info, new H.Convert(new SizeOf(lowered), HType.I32))));
        bool parts = NeedsFinalization(type);
        if (!parts && !HoldsManaged(type)) return;
        var pointer = new PointerType(lowered);
        Expr PlaceAt(Expr address) => new Deref(new H.Convert(address, pointer));
        var identity = TypeIdentity(type);
        var copy = RttiFunction("copy", "_TLayoutCopy", (parameters, _, _) =>
        {
            var into = ImmutableArray.CreateBuilder<Stmt>();
            if (IsManaged(type)) AssignValue(PlaceAt(parameters[0]), PlaceAt(parameters[1]), type, declared, into);
            else into.Add(new Assign(PlaceAt(parameters[0]), PlaceAt(parameters[1])) { Span = SpanOf(declared) });
            return into;
        }, "$typeinfo.copy$" + identity);
        var place = Lower(SystemTypeSymbol("_TLayoutPlace"), at);
        Expr initialize = new H.Convert(NullConstant, place), finalize = new H.Convert(NullConstant, place);
        if (parts)
        {
            initialize = RttiDelegate(RttiFunction("initialize", "_TLayoutPlace", (parameters, _, _) =>
            {
                var into = ImmutableArray.CreateBuilder<Stmt>();
                InitializeParts(PlaceAt(parameters[0]), type, declared, into);
                return into;
            }, "$typeinfo.initialize$" + identity), "_TLayoutPlace");
            finalize = RttiDelegate(RttiFunction("finalize", "_TLayoutPlace", (parameters, _, _) =>
            {
                var into = ImmutableArray.CreateBuilder<Stmt>();
                FinalizeParts(PlaceAt(parameters[0]), type, declared, into);
                return into;
            }, "$typeinfo.finalize$" + identity), "_TLayoutPlace");
        }
        statements.Add(new ExprStmt(SystemCall("_InitManagedLayout", info, RttiDelegate(copy, "_TLayoutCopy"), initialize, finalize)));
    }

    /// <summary>
    /// Whether a record's or a static array's information has a layout (LayoutTypeInfo): a record's always; a static array's
    /// where its innermost elements are records or values Delphi manages (strings but short ones, interfaces, dynamic arrays,
    /// variants, references to routines), as dcc64 37.0's CopyArray, InitializeArray and FinalizeArray take them.
    /// </summary>
    static bool LaidOut(TypeSymbol root)
    {
        if (root.TypeKind == TypeKind.Array) root = Shape(root).Element is { } element ? TypeRelations.Root(element) : root;
        return root.TypeKind switch
        {
            TypeKind.Record => true,
            TypeKind.String => !TypeRelations.IsShortString(root),
            TypeKind.Interface or TypeKind.DynamicArray or TypeKind.Variant => true,
            TypeKind.Procedural => root.IsReference,
            _ => false,
        };
    }

    /// <summary>
    /// In a unit lowered for its .nlib, the entries of its types that a client's instance can reach, which only the unit writes
    /// (the generics draft's section 12.5): each type its interface declares, a type nested in one too, but a generic definition
    /// and a type in one, which item 2's templates describe; and each of its types, of either section, that the build gives a
    /// generic type or routine as a type argument.
    /// </summary>
    void EnterUnitTypes(UnitSymbol unit)
    {
        foreach (var symbol in unit.Interface.Symbols)
            if (symbol is TypeSymbol type) EnterDeclared(type, unit, 0);
        foreach (var instance in compilation.Instances.Values.ToList())
        {
            IReadOnlyList<TypeSymbol> arguments = instance switch { TypeSymbol type => type.TypeArguments, RoutineSymbol routine => routine.TypeArguments, _ => [] };
            foreach (var argument in arguments)
                if (argument.Unit == unit && argument.TypeKind != TypeKind.Error && !MadeOfTypeParameter(argument, 0) && WritesEntry(argument))
                    TypeInfoGlobal(argument, argument.Declaration);
        }
    }

    /// <summary>
    /// Whether a type is made of a type parameter, as an instance a generic definition's body names is (TJar&lt;array of T&gt;):
    /// a type parameter, or a type whose type arguments or parts (PartsOf) are, or one declared in a generic type's or routine's
    /// definition; such a type's entry is item 2's templates'. An open array or an array of const has no identity of its own (it is
    /// lowered as its elements' pointer and High), so it depends on type parameters only where its element type does (OpenElementType).
    /// </summary>
    static bool MadeOfTypeParameter(TypeSymbol type, int depth)
    {
        if (depth > 16) return false;
        if (type.TypeKind is TypeKind.OpenArray or TypeKind.ArrayOfConst)
            return type.ElementType is { } opened && OpenElementType(opened, depth + 1);
        if (type.TypeKind == TypeKind.TypeParameter || InGenericDefinition(type)) return true;
        for (var container = type.Container; container is not null; container = container.Container)
            if (container is RoutineSymbol { TypeParameters.Count: > 0, TypeArguments.Count: 0 }) return true;
        return type.TypeArguments.Any(argument => MadeOfTypeParameter(argument, depth + 1)) || PartsOf(type).Any(part => MadeOfTypeParameter(part, depth + 1))
            || type.Container is TypeSymbol outer && MadeOfTypeParameter(outer, depth + 1);
    }

    /// <summary>
    /// Whether an open array's element type depends on a type parameter or names a generic definition (TDuo&lt;T&gt;, TNode&lt;T&gt;,
    /// TArray&lt;TDuo&lt;T&gt;&gt;): not a closed element type whose open array parameter is one HNIR pointer and High at every instance.
    /// </summary>
    static bool OpenElementType(TypeSymbol type, int depth) =>
        depth <= 16 && (MadeOfTypeParameter(type, depth) || type is { TypeParameters.Count: > 0, GenericDefinition: null }
            || type.TypeArguments.Any(argument => OpenElementType(argument, depth + 1))
            || PartsOf(type).Any(part => OpenElementType(part, depth + 1)));

    void EnterDeclared(TypeSymbol type, UnitSymbol unit, int depth)
    {
        if (depth > 16 || type.Unit != unit || type.TypeKind is TypeKind.TypeParameter or TypeKind.Error or TypeKind.Helper || type.IsForward) return;
        if (type.Arity > 0 && type.GenericDefinition is null || InGenericDefinition(type)) return;
        TypeInfoGlobal(type, type.Declaration);
        foreach (var member in TypeRelations.Root(type).Members?.Symbols ?? [])
            if (member is TypeSymbol nested && nested.Container == type) EnterDeclared(nested, unit, depth + 1);
    }

    /// <summary>
    /// System's catch-all entry (the generics draft's section 12.5), where this module lowers System: of its own one type
    /// parameter T, which describes every type no other entry describes, another language's (a C# class, a C# struct), never the
    /// line's own, each of which has an entry; its kind -1, so that GetTypeKind gives one by the type's form (KindByForm), and its
    /// global a generic one of T, whose initializer fills it from what the platform knows: the kind by the form, the type's
    /// runtime name (TypeName).
    /// </summary>
    void CatchAllEntry()
    {
        // System's own .nlib, which every program built against the run-time library's .nlib files joins; a program that lowers
        // System from its source and reaches C#, whose types are the only others it can meet.
        bool writes = unitMode ? compilation.MainUnit == compilation.System : !FromLibrary(compilation.System) && compilation.ReachesCSharp;
        if (!writes || typeInfoKeys.ContainsKey(TypeInfoEntry.CatchAll)) return;
        const string global = "$typeinfo$System.*", initializer = "$typeinfo.init$System.*";
        var parameter = new TypeParameterType("T");
        var parameters = ImmutableArray.Create(new TypeParameterDef("T"));
        typeInfoKeys[TypeInfoEntry.CatchAll] = global;
        typeInfoEntries.Add(new TypeInfoEntry(parameter) { Global = global, Kind = -1, TypeParameters = parameters });
        globals.Add(new Global(global, Lower(SystemTypeSymbol("_TTypeInfo"), null)) { TypeParameters = parameters, Initializer = initializer });
        var kinds = Lower(SystemTypeSymbol("TTypeKind"), null);
        usesStrings = true;
        usesTypeFacts = true;
        var info = new AddressOf(new GlobalRef(global) { TypeArguments = [parameter] });
        Stmt fill = new ExprStmt(SystemCall("_InitTypeInfo", info, new H.Convert(KindByForm(parameter), kinds), new TypeName(parameter),
            new Const(0L, HType.I64), new Const(0L, HType.I64), new Const("", HType.String)));
        functions.Add(new Function(initializer, FunctionKind.Static, null, [], HType.Void, [], new H.Block([fill])) { TypeParameters = parameters, NoInline = true });
        typeInfoInitializers.Add(initializer);
    }

    /// <summary>
    /// The kind (TTypeKind's ordinal, an i32) of a type no entry describes, by its form (TypeFact(Form); TypeForms): a string
    /// tkUString, an object or a class tkClass, a class handle tkClassRef, an interface or a delegate tkInterface (as a reference
    /// to a routine is), an array tkDynArray, a pointer tkPointer, a struct, a nullable or a vector tkRecord, an enum or a Boolean
    /// tkEnumeration, a character tkWChar, a real tkFloat, a 64-bit or native integer tkInt64, another integer tkInteger, else
    /// tkUnknown: conditions of facts and constants, which the specialization pass folds.
    /// </summary>
    Expr KindByForm(HType type)
    {
        var form = new TypeFact(TypeFactKind.Form, type);
        var kinds = SystemTypeSymbol("TTypeKind");
        int Ordinal(string name) => (int)(long)kinds.EnumMembers.First(member => member.Name == name).Value!;
        string? KindOfForm(int value) => value switch
        {
            TypeForms.String => "tkUString",
            TypeForms.Object or TypeForms.Class => "tkClass",
            TypeForms.ClassHandle => "tkClassRef",
            TypeForms.Interface or TypeForms.Delegate => "tkInterface",
            TypeForms.Array => "tkDynArray",
            TypeForms.Pointer => "tkPointer",
            TypeForms.Struct or TypeForms.Nullable or TypeForms.Vector => "tkRecord",
            >= TypeForms.Enum => "tkEnumeration",
            >= TypeForms.Primitive => (PrimitiveKind)(value - TypeForms.Primitive) switch
            {
                PrimitiveKind.Bool => "tkEnumeration",
                PrimitiveKind.Char => "tkWChar",
                PrimitiveKind.F32 or PrimitiveKind.F64 => "tkFloat",
                PrimitiveKind.I64 or PrimitiveKind.U64 or PrimitiveKind.NInt or PrimitiveKind.NUInt => "tkInt64",
                _ => "tkInteger",
            },
            _ => null,
        };
        Expr kind = new Const(Ordinal("tkUnknown"), HType.I32);
        var primitives = Enum.GetValues<PrimitiveKind>().Select(primitive => (int)primitive).ToList();
        var forms = Enumerable.Range(TypeForms.String, TypeForms.Vector)
            .Concat(primitives.Select(p => TypeForms.Primitive + p)).Concat(primitives.Select(p => TypeForms.Enum + p));
        foreach (var value in forms.Reverse())
            if (KindOfForm(value) is { } name)
                kind = new Conditional(new Binary(BinaryOp.Eq, form, new Const(value, HType.I32)), new Const(Ordinal(name), HType.I32), kind);
        return kind;
    }

    /// <summary>The name of a type's information's global, the same in each build that names the type (TypeIdentity).</summary>
    string TypeInfoName(TypeSymbol type) => "$typeinfo$" + TypeIdentity(type);

    /// <summary>The names TypeIdentity gave types, and the names taken.</summary>
    readonly Dictionary<TypeSymbol, string> typeIdentities = [];
    readonly HashSet<string> typeIdentityNames = new(StringComparer.Ordinal);

    /// <summary>
    /// A type's name in the names of its information and its table (Lowerer.Rtti.cs), the same in each build that lowers the
    /// type, since a unit's .nlib and a program built against it join their globals and functions by name (LibraryParts;
    /// TO-DO-PAS "Native Pascal: The Run-Time Library as .nlib Files"): its identity (IdentityOf); a number after it only where
    /// another type of this build has taken the name.
    /// </summary>
    string TypeIdentity(TypeSymbol type)
    {
        if (typeIdentities.TryGetValue(type, out var identity)) return identity;
        var name = IdentityOf(type);
        identity = name;
        for (int i = 2; !typeIdentityNames.Add(identity); i++) identity = name + "$" + i;
        typeIdentities[type] = identity;
        return identity;
    }

    /// <summary>
    /// A type's identity, the same in each build that names it and apart from every other type's in a program's modules: its
    /// unit (a type a call made by inference, the unit's whose code holds the call), then its path there (TypePath). A generic
    /// instance's HNIR names give its type arguments so (PathOf), so that instances of two types named alike made in a unit's
    /// .nlib and in its program are two, and the instance of one type that both make one, which the join takes once (TO-DO-PAS
    /// "Native Pascal: Generic Instances of Like-Named Types Apart Between Modules"; the generics draft's sections 12.2 and 12.5).
    /// </summary>
    static string IdentityOf(TypeSymbol type) => (IdentityUnit(type)?.CodeName ?? "System") + "." + TypePath(type);

    /// <summary>The unit a type's identity names: a copy's original's (TypeSymbol.SubstitutedFrom), else the call's whose inference made it (InferredIn), else its own.</summary>
    static UnitSymbol? IdentityUnit(TypeSymbol type) => type.SubstitutedFrom is { } original ? IdentityUnit(original) : type.InferredIn ?? type.Unit;

    /// <summary>
    /// A symbol's path in its unit for its identity (IdentityOf): what it is declared in, then its name; a generic instance's
    /// type arguments by their identities; an anonymous type's place in its source. A type a call made by inference is its
    /// call's argument's or list's place in the code of the unit that holds the call (TypeSymbol.InferredAt); a copy of an
    /// anonymous type made of a type parameter is that type's path with its parts' identities (SubstitutedFrom: array of
    /// T@120&lt;Unit.TCount&gt;); a subrange or a set declared nowhere (the constant subranges and shared sets of a bracketed
    /// list's inference, Binder.ConstantRange and ListSetType) is what it holds (0..127 of System.Integer).
    /// </summary>
    static string TypePath(Symbol symbol)
    {
        var name = symbol.Name;
        if (symbol is TypeSymbol type)
        {
            if (type.SubstitutedFrom is { } original) return TypePath(original) + "<" + string.Join(",", PartsOf(type).Select(IdentityOf)) + ">";
            if (type.InferredAt is { } argument) return TypeRelations.DisplayName(type) + "@" + argument.Span.Start;
            name = TypeRelations.DisplayName(type);
            if (type.TypeArguments.Count > 0) name += "<" + string.Join(",", type.TypeArguments.Select(IdentityOf)) + ">";
            if (type.Name.Length == 0 && type.Declaration is { } at) name += "@" + at.Span.Start;
            else if (type.Name.Length == 0)
                name = type.TypeKind switch
                {
                    TypeKind.Subrange when type.BaseType is { } host => Invariant(type.Low) + ".." + Invariant(type.High) + " of " + IdentityOf(host),
                    TypeKind.Set when type.ElementType is { } element => "set of " + IdentityOf(element),
                    _ => name,
                };
        }
        return (symbol.Container is null or UnitSymbol ? "" : TypePath(symbol.Container) + ".") + name;
    }

    /// <summary>The types an anonymous type is made of: a static array's index types, an element or target, a signature's parameters' and result's.</summary>
    static IEnumerable<TypeSymbol> PartsOf(TypeSymbol type)
    {
        foreach (var index in type.IndexTypes) yield return index;
        if (type.ElementType is { } element) yield return element;
        if (type.Signature is not { } signature) yield break;
        foreach (var parameter in signature.Parameters)
            if (parameter.Type is { } parameterType) yield return parameterType;
        if (signature.ReturnType is { } result) yield return result;
    }

    static string Invariant(decimal? value) => value?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "";

    /// <summary>
    /// GetTypeKind(T), IsManagedType(T) and HasWeakRef(T) (TO-DO-PAS "Native Pascal: The Run-Time Library"), of a value too,
    /// its type's (IsManagedType(S); TO-DO-PAS "Native Pascal: Default of a Value and IsManagedType of a Variable, as
    /// dcc64"): constants of the type, in
    /// a generic instance's body its type argument's, as Delphi's, so that a generic routine chooses by its type argument's
    /// kind (Generics.Defaults' comparers): its TTypeKind, its entry's kind, HNIR's TypeFact(Kind) of the type as a type argument,
    /// which the specialization pass makes a constant, else, of a type no entry describes but the catch-all (another language's),
    /// one by its form (KindByForm), the pass keeping only the branch it takes (KindOf's; tkUnknown where TypeInfo describes
    /// none; the generics draft's section 12.5); whether the compiler counts or initializes its values (HoldsManaged); whether it
    /// holds a [Weak] reference, which a record or an array of Native Pascal's never does (the frontend refuses [Weak] fields of
    /// records), so never.
    /// </summary>
    Expr TypeConstant(Intrinsic intrinsic, SyntaxNode call, ExpressionSyntax argument)
    {
        var type = SymbolOf(argument) as TypeSymbol ?? TypeOf(argument);
        // Of a template's type parameter: its type facts (Lowerer.Templates.cs).
        if (TypeQueryOf(intrinsic, call, type) is { } ofParameter) return ofParameter;
        // Of an untyped parameter's value, in parentheses too, which has no type: False, False and tkUnknown, as dcc64 37.0
        // gives them (TO-DO-PAS "Native Pascal: Default of a Value and IsManagedType of a Variable, as dcc64"; a value's
        // type is its own, the binder's).
        if (type is null && SymbolOf(WithoutParentheses(argument)) is ParameterSymbol { Type: null })
        {
            if (intrinsic != Intrinsic.GetTypeKind) return new Const(false, HType.Bool);
            var kinds = SystemTypeSymbol("TTypeKind");
            var unknown = (int)(long)kinds.EnumMembers.First(member => member.Name == "tkUnknown").Value!;
            return new H.Convert(new Const(unknown, HType.I32), Lower(kinds, call)) { Span = SpanOf(call) };
        }
        if (type is null || type.TypeKind is TypeKind.TypeParameter or TypeKind.Error) return Refused(call, intrinsic + " of a type not known");
        if (intrinsic != Intrinsic.GetTypeKind) return new Const(intrinsic == Intrinsic.IsManagedType && HoldsManaged(type), HType.Bool);
        TypeInfoGlobal(type, call);
        usesTypeFacts = true;
        var described = TypeArgumentOf(type, call);
        var kind = new TypeFact(TypeFactKind.Kind, described) { Span = SpanOf(call) };
        Expr chosen = new Conditional(new Binary(BinaryOp.Ge, kind, new Const(0, HType.I32)), kind, KindByForm(described));
        return new H.Convert(chosen, Lower(SystemTypeSymbol("TTypeKind"), call)) { Span = SpanOf(call) };
    }

    /// <summary>
    /// Whether a type's values are counted or initialized by the compiler, as Delphi's IsManagedType tells: strings but short
    /// ones, dynamic arrays, interfaces, references to methods and variants, managed records, and records and static arrays
    /// holding any of them. A record or a static array holding a method pointer or a plain procedural value that is a delegate
    /// (held; not a record's field of native code, a code pointer: IsCodeField) is too: the platform counts the delegate, so
    /// that its values are never copied as bytes, where dcc64 37.0 says False (the generics draft's section 12.7, as
    /// TypeFact(Managed) answers; the user's answer A7 (b) to question 7 of TO-DO "Platform: Object Model Part 1, the Class
    /// Side and HNIR's Class Handle"; the Language Reference's section 16, item 195). A method pointer's or a plain procedural
    /// type's own answer stays False, Delphi's for the kinds tkMethod and tkProcedure.
    /// </summary>
    bool HoldsManaged(TypeSymbol type, bool held = false)
    {
        var root = TypeRelations.Root(type);
        return root.TypeKind switch
        {
            TypeKind.String => root.MaxLength is null,
            TypeKind.DynamicArray or TypeKind.Interface or TypeKind.Variant => true,
            TypeKind.Procedural => root.IsReference || held,
            TypeKind.Array => root.ElementType is { } element && HoldsManaged(element, held: true),
            TypeKind.Record => IsManaged(root)
                || AllFields(root).Any(field => field.Type is { } fieldType && !IsCodeField(field) && HoldsManaged(fieldType, held: true)),
            _ => false,
        };
    }

    /// <summary>A type's kind, the name of TTypeKind's member; null for a type TypeInfo does not describe.</summary>
    string? KindOf(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        return root.TypeKind switch
        {
            TypeKind.Integer => root.Size == 8 ? "tkInt64" : "tkInteger",
            TypeKind.Boolean or TypeKind.Enumeration => "tkEnumeration",
            TypeKind.Char => root.Size == 1 ? "tkChar" : "tkWChar",
            TypeKind.Real => "tkFloat",
            TypeKind.String => root.MaxLength is not null ? "tkString" : root.Name == "WideString" ? "tkWString" : root.CodePage is not null ? "tkLString" : "tkUString",
            TypeKind.Set => "tkSet",
            TypeKind.Array => "tkArray",
            TypeKind.DynamicArray => "tkDynArray",
            // tkMRecord for a record that declares a management operator itself, as dcc64 37.0's GetTypeKind gives it; its
            // information's kind is tkMRecord for any managed record (InfoKindOf).
            TypeKind.Record => ManagementOperator(root, "Initialize") is not null || ManagementOperator(root, "Finalize") is not null
                || ManagementOperator(root, "Assign") is not null ? "tkMRecord" : "tkRecord",
            TypeKind.Class => "tkClass",
            TypeKind.ClassReference => "tkClassRef",
            TypeKind.Interface => "tkInterface",
            TypeKind.Pointer => "tkPointer",
            // A reference to a routine is an interface, as Delphi's anonymous methods' types are.
            TypeKind.Procedural => root.IsReference ? "tkInterface" : root.IsMethodPointer ? "tkMethod" : "tkProcedure",
            TypeKind.Variant => "tkVariant",
            _ => null,
        };
    }

    /// <summary>
    /// The kind a type's information gives (TTypeInfo.Kind): its kind (KindOf), but tkMRecord for a record managed at all
    /// (IsManaged: one holding a custom managed record too), as dcc64 37.0's information gives it, where its GetTypeKind is
    /// tkRecord (TO-DO-PAS "Native Pascal: CopyArray, InitializeArray and FinalizeArray of Records and Static Arrays", its
    /// probes).
    /// </summary>
    string? InfoKindOf(TypeSymbol type) => KindOf(type) is "tkRecord" && IsManaged(type) ? "tkMRecord" : KindOf(type);

    /// <summary>An ordinal type's least and greatest values (a Boolean's 0 and 1, UInt64's greatest as -1, Delphi's), 0 and 0 for another type.</summary>
    static (long Low, long High) Range(TypeSymbol type)
    {
        if (TypeRelations.Root(type).TypeKind == TypeKind.Boolean) return (0, 1);
        if (type.Low is not { } low || type.High is not { } high) return (0, 0);
        static long Of(decimal value) => value > long.MaxValue ? unchecked((long)(ulong)value) : (long)value;
        return (Of(low), Of(high));
    }

    /// <summary>An enumeration's names from its least value to its greatest, each followed by #0; '' for another type.</summary>
    static string NamesOf(TypeSymbol type, long low, long high)
    {
        var root = TypeRelations.Root(type);
        if (root.TypeKind == TypeKind.Boolean) return "False\0True\0";
        if (root.TypeKind != TypeKind.Enumeration) return "";
        var names = new System.Text.StringBuilder();
        foreach (var member in root.EnumMembers)
            if (member.Value is long ordinal && ordinal >= low && ordinal <= high) names.Append(member.Name).Append('\0');
        return names.ToString();
    }
}

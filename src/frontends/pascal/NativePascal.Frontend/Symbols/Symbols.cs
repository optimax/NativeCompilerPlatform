// The symbols of Native Pascal's semantic model (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"): what a name in a
// Delphi program stands for. The binder makes them from Aster's trees in the order DCC reads the source, one pass, a name
// declared before it is used; the type system's sizes, identity and constant values come with TO-DO-PAS "Native Pascal:
// Types and Constant Expressions", and expressions' types and overloads with "Native Pascal: Expressions, Overloads and
// Conversions". A symbol is mutable while its declaration is bound, and read only after.
using NativePascal.Aster.Syntax;

namespace NativePascal.Frontend.Symbols;

public enum SymbolKind
{
    Unit,
    Type,
    Constant,
    Variable,
    Field,
    Parameter,
    Routine,
    Property,
    Label,
}

/// <summary>A name's meaning: a unit, type, constant, variable, field, parameter, routine, property or label.</summary>
public abstract class Symbol
{
    protected Symbol(string name, SyntaxNode? declaration)
    {
        Name = name;
        Declaration = declaration;
    }

    /// <summary>The name as it is declared (Delphi's names are case-insensitive; this is the declaration's spelling).</summary>
    public string Name { get; }
    public abstract SymbolKind Kind { get; }
    /// <summary>The node that declares it, or null for the System unit's built-in symbols.</summary>
    public SyntaxNode? Declaration { get; }
    /// <summary>The unit, type or routine it is declared in; null for a unit.</summary>
    public Symbol? Container { get; internal set; }
    /// <summary>Its visibility in a class, record or interface; public elsewhere.</summary>
    public Visibility Visibility { get; internal set; } = Visibility.Public;
    /// <summary>
    /// What it stands for in a generic instance (TO-DO-PAS "Native Pascal: Generics"): a constructed type's member, its
    /// generic definition's member; a generic routine's instance, the generic routine. Null for any other symbol.
    /// </summary>
    public Symbol? Original { get; internal set; }

    /// <summary>The unit it is declared in.</summary>
    public UnitSymbol? Unit
    {
        get
        {
            for (Symbol? symbol = this; symbol is not null; symbol = symbol.Container)
                if (symbol is UnitSymbol unit) return unit;
            return null;
        }
    }

    /// <summary>The name with its containers' names: <c>TFoo.Bar</c>, as DCC names a method in E2065.</summary>
    public string QualifiedName => Container is TypeSymbol type ? type.QualifiedName + "." + Name : Name;

    public override string ToString() => QualifiedName;
}

public enum Visibility { StrictPrivate, Private, StrictProtected, Protected, Public, Published, Automated }

public enum UnitKind { Program, Library, Unit, Package }

/// <summary>One source file participating in a multi-file partial unit.</summary>
public sealed class UnitPart
{
    internal UnitPart(UnitSyntax syntax, string path)
    {
        Syntax = syntax;
        Path = path;
    }

    public UnitSyntax Syntax { get; }
    public string Path { get; }
    public List<UnitSymbol> InterfaceUses { get; } = [];
    public List<UnitSymbol> ImplementationUses { get; } = [];
    internal UsesScope? InterfaceUsesScope { get; set; }
    internal UsesScope? ImplementationUsesScope { get; set; }
}

/// <summary>A program, library, unit or package: its sections' scopes, the units it uses, and its initialization.</summary>
public sealed class UnitSymbol : Symbol
{
    internal UnitSymbol(string name, UnitKind unitKind, CompilationUnitSyntax? syntax) : base(name, syntax)
    {
        UnitKind = unitKind;
        Syntax = syntax;
        Interface = new SymbolTable();
        Implementation = new SymbolTable();
    }

    public override SymbolKind Kind => SymbolKind.Unit;
    public UnitKind UnitKind { get; }
    /// <summary>The target pointer size in bytes (4 on Win32, 8 on 64-bit targets).</summary>
    internal int PointerSize { get; set; } = 8;
    /// <summary>The .nlib the unit is bound from, its view's interface without bodies, its code joined (UnitLibrary); null for a unit compiled from its source.</summary>
    public UnitLibrary? Library { get; internal set; }
    /// <summary>
    /// The Pascal view of a C# namespace the unit is (TO-DO-PAS "Native Pascal: The Pascal View of a C# Library"; Binding/
    /// CSharpViews.cs): its interface generated from the build's C# libraries' declarations, its code theirs; null for every
    /// other unit.
    /// </summary>
    public Binding.NamespaceView? View { get; internal set; }
    /// <summary>
    /// The C# library or the core whose place in the order of initialization the unit stands for, in a program or library that
    /// reaches C# (PascalCompilation.InitializationOrder; TO-DO-PAS "Native Pascal: C# Libraries' Parts and Their Order in a
    /// Pascal Build"): the program lists its initializers there, and the join joins its code; null for every other unit.
    /// </summary>
    public DeclaredLibrary? CSharpLibrary { get; internal set; }
    /// <summary>
    /// The prefix of the unit's names in HNIR where the build has another unit of its name (TO-DO-PAS "Native Pascal: Units of
    /// One Name From Two Modules"): its module's, so that its code and its client's name its definitions alike and apart from
    /// the other's; null for every other unit.
    /// </summary>
    public string? CodePrefix { get; internal set; }
    /// <summary>The unit's name in the names of its definitions in HNIR: its name, after its CodePrefix and :: where it has one.</summary>
    public string CodeName => CodePrefix is null ? Name : CodePrefix + "::" + Name;
    public CompilationUnitSyntax? Syntax { get; internal set; }
    /// <summary>Ordered parts of a partial unit (empty for an ordinary single-file unit).</summary>
    public List<UnitPart> Parts { get; } = [];
    /// <summary>Whether this unit is declared with <c>partial unit</c>.</summary>
    public bool IsPartial => Syntax is UnitSyntax { PartialKeyword: not null } || Parts.Count > 0;
    /// <summary>Non-call address/delegate references to partial methods, checked after all parts' implementations are bound (NP0014).</summary>
    internal List<(RoutineSymbol Routine, SyntaxNode At)> PartialAddressUses { get; } = [];
    /// <summary>The interface section's declarations: what the units that use it see. A program's declarations are here too.</summary>
    public SymbolTable Interface { get; }
    /// <summary>The implementation section's declarations.</summary>
    public SymbolTable Implementation { get; }
    /// <summary>The units the interface section uses (a program's uses clause), System first, in their order.</summary>
    public List<UnitSymbol> InterfaceUses { get; } = [];
    /// <summary>The units the implementation section uses, in their order.</summary>
    public List<UnitSymbol> ImplementationUses { get; } = [];
    /// <summary>The routines and methods declared without their body yet: forward, in the interface, or in a class.</summary>
    internal List<RoutineSymbol> PendingBodies { get; } = [];
    /// <summary>
    /// The names H2219 hints at its end, or at the end of the routine that declares their type, as dcc64 37.0 hints them (the
    /// binder's ReportPrivateNeverUsed), in their order: its interfaces' fields' (no member), and its types' private and strict
    /// private members', each where nothing uses it.
    /// </summary>
    internal List<(Symbol? Member, SyntaxToken Name)> PrivateNames { get; } = [];
    /// <summary>
    /// The names its code has named bare so far that a unit it uses declares (the binder's BindIdentifier), which a nested type's
    /// method finds before an enclosing type's instance member it has no object for, as dcc64 37.0 finds them (TO-DO-PAS
    /// "Compile VCL: The VCL's Errors in npas's Binding", its probes).
    /// </summary>
    internal HashSet<string> NamesFromUsedUnits { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Whether its interface is being bound: a unit that uses it in its interface then is a circular reference.</summary>
    internal bool BindingInterface { get; set; }
    internal bool InterfaceBound { get; set; }
    internal bool ImplementationBound { get; set; }
    /// <summary>The units the interface uses, System first: what the interface's code sees after the interface itself.</summary>
    internal UsesScope? InterfaceUsesScope { get; set; }
    /// <summary>
    /// Its finalization as a procedure, Finalization, which dcc64 37.0 gives every unit (U.finalization, &amp;finalization;
    /// Binder.FinalizationOf), made where it is first named; null before.
    /// </summary>
    internal RoutineSymbol? FinalizationRoutine { get; set; }
    /// <summary>Its initialization procedure, named after the unit, which dcc64 37.0 finds as U.U where a type should be (Binder.LookupName); null before.</summary>
    internal RoutineSymbol? InitializationRoutine { get; set; }
}

public enum TypeKind
{
    /// <summary>A type that could not be bound; nothing is reported on it twice.</summary>
    Error,
    Integer,
    Boolean,
    Char,
    Real,
    String,
    Enumeration,
    Subrange,
    Set,
    Array,
    DynamicArray,
    OpenArray,
    ArrayOfConst,
    Record,
    Class,
    ClassReference,
    Interface,
    Helper,
    Pointer,
    Procedural,
    File,
    Variant,
    TypeParameter,
    /// <summary>nil's: compatible with every pointer, class, class reference, interface, procedural type and dynamic array.</summary>
    Nil,
}

/// <summary>A type parameter's constraints that are not types (TO-DO-PAS "Native Pascal: Generics").</summary>
[Flags]
public enum TypeConstraints { None = 0, Class = 1, Record = 2, Constructor = 4 }

/// <summary>A type: its kind, the types it is made of, and the members of a class, record, interface or helper.</summary>
public sealed class TypeSymbol : Symbol
{
    internal TypeSymbol(string name, TypeKind typeKind, SyntaxNode? declaration) : base(name, declaration)
    {
        TypeKind = typeKind;
    }

    public override SymbolKind Kind => SymbolKind.Type;
    public TypeKind TypeKind { get; internal set; }
    /// <summary>A class's ancestor, an interface's parent, a helper's base helper, or a distinct type's (<c>type Integer</c>) original.</summary>
    public TypeSymbol? BaseType { get; internal set; }
    /// <summary>The interfaces a class implements.</summary>
    public List<TypeSymbol> Interfaces { get; } = [];
    /// <summary>The element type of an array, set, pointer, file or class reference, and the type a helper extends.</summary>
    public TypeSymbol? ElementType { get; internal set; }
    /// <summary>
    /// A file type's layout: the System unit's TFileRec, which a file variable is, also as a record's field or an array's
    /// element (TO-DO-PAS "Native Pascal: Files in Records and Arrays"); null for other types, and for a file type of System's own.
    /// </summary>
    internal TypeSymbol? FileRecord { get; set; }
    /// <summary>The index types of a static array, in order.</summary>
    public List<TypeSymbol> IndexTypes { get; } = [];
    /// <summary>The members of a class, record, interface or helper, its own; the ancestors' are their own types'.</summary>
    public SymbolTable? Members { get; internal set; }
    /// <summary>A procedural type's signature.</summary>
    public RoutineSymbol? Signature { get; internal set; }
    /// <summary>A reference to type's Invoke, made when first asked for (TypeRelations.ReferenceInvoke); null until then and for other types.</summary>
    internal RoutineSymbol? InvokeMethod { get; set; }
    /// <summary>
    /// An old-style object type (<c>object</c>; TO-DO-PAS "Native Pascal: Old-Style object Types"): a record (TypeKind.Record)
    /// whose BaseType is its ancestor object type, its Fields its ancestors' first, then its own.
    /// </summary>
    public bool IsObject { get; internal set; }
    /// <summary>
    /// A class declared sealed (<c>class sealed</c>), or an old-style object type (<c>object sealed</c>), from which no type
    /// derives (the binder's E2353; HNIR's ClassDef.Sealed), a generic one's constructed types too; a C# class whose
    /// declarations carry NlibModifiers.Sealed among them, which its view declares <c>class sealed</c> (CSharpViews), so that
    /// one check serves both (TO-DO-PAS "Native Pascal: A Sealed Class Marked So in the Declarations, Both Ways").
    /// </summary>
    public bool IsSealed => GenericDefinition?.IsSealed == true
        || (PartDefinitions.Count > 0
            ? PartDefinitions.Exists(d => d.Type is ClassTypeSyntax s && s.Modifiers.Any(modifier => modifier.Is(SyntaxKind.SealedKeyword)))
            : ((Definition ?? Declaration) is TypeDeclarationSyntax declaration ? declaration.Type : Definition ?? Declaration) is ClassTypeSyntax syntax
                && syntax.Modifiers.Any(modifier => modifier.Is(SyntaxKind.SealedKeyword)));
    /// <summary>Whether a class is declared <c>abstract</c> on any of its declarations.</summary>
    public bool IsAbstractClass => GenericDefinition?.IsAbstractClass == true
        || (PartDefinitions.Count > 0
            ? PartDefinitions.Exists(d => d.Type is ClassTypeSyntax s && s.Modifiers.Any(modifier => modifier.Is(SyntaxKind.AbstractKeyword)))
            : ((Definition ?? Declaration) is TypeDeclarationSyntax declaration ? declaration.Type : Definition ?? Declaration) is ClassTypeSyntax syntax
                && syntax.Modifiers.Any(modifier => modifier.Is(SyntaxKind.AbstractKeyword)));
    /// <summary>Whether this class is declared <c>partial class</c>.</summary>
    public bool IsPartial { get; internal set; }
    /// <summary>Whether any part of a partial class specified an explicit base class in its heritage clause.</summary>
    internal bool HasExplicitBase { get; set; }
    /// <summary>All <c>partial class</c> declaration nodes in deterministic order (empty for non-partial types).</summary>
    public List<TypeDeclarationSyntax> PartDefinitions { get; } = [];
    /// <summary>
    /// A distinct class type (<c>TDistinct = type TA</c>), its BaseType its original: for is and as a class beside its original
    /// with its original's parent (the binder's InClassLine), at run time its original's class (the lowering's ClassOf;
    /// TDistinct.ClassName is 'TA'), as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: is and as With a Class Reference Type's
    /// Name, as dcc64", its probes).
    /// </summary>
    public bool IsDistinctClass => TypeKind == TypeKind.Class && BaseType is not null
        && Declaration is TypeDeclarationSyntax { TypeKeyword: not null, Type: NameSyntax };
    /// <summary>
    /// System.Object of a C# library's view, the values' root (TO-DO-PAS "Native Pascal: Lowering Against a C# Library's Code";
    /// Documents/architecture/pascal-csharp-across-draft.md, section 8.7): HNIR's object slot, to which an object of any class, an
    /// interface's reference and a value of a type C# boxes convert (TypeRelations.IsAssignable).
    /// </summary>
    internal bool IsValuesRoot => TypeKind == TypeKind.Class && BaseType is null && Unit?.View is { } view && view.DeclarationOf(this) is { } declared
        && Binding.CSharpViews.IsValuesRoot(declared);
    /// <summary>
    /// Whether this class is reference-counted (a C# [NativeCounted] class from a .nlib, or a class deriving from one;
    /// gui-framework-v1.md, Prereq P1). Counted classes are released with their last reference, never by Free.
    /// </summary>
    internal bool IsCountedClass
    {
        get
        {
            if (TypeKind != TypeKind.Class) return false;
            int guard = 0;
            for (TypeSymbol? current = GenericDefinition ?? this; current is { TypeKind: TypeKind.Class } && guard < 256; current = current.BaseType, guard++)
            {
                var orig = current.GenericDefinition ?? current;
                if (orig.Unit?.View is { } view && view.DeclarationOf(orig) is { } declared && declared.Modifiers.HasFlag(NativeCompiler.Modules.NlibModifiers.Counted))
                    return true;
            }
            return false;
        }
    }
    /// <summary>
    /// An object type's hidden pointer to its table of virtual methods, which the first type of its line that declares a virtual
    /// method holds after its fields (TypeLayout lays it out); null for any other type, an object type's descendants among them.
    /// </summary>
    internal FieldSymbol? TableField { get; set; }
    /// <summary>An enumeration's members, in order.</summary>
    public List<ConstantSymbol> EnumMembers { get; } = [];
    /// <summary>A generic type's parameters; empty for a type that is not generic.</summary>
    public List<TypeSymbol> TypeParameters { get; } = [];
    public int Arity => TypeParameters.Count;
    /// <summary>A constructed type's generic definition (<c>TList&lt;T&gt;</c> of <c>TList&lt;Integer&gt;</c>), and its type arguments; null and empty for any other type.</summary>
    public TypeSymbol? GenericDefinition { get; internal set; }
    public List<TypeSymbol> TypeArguments { get; } = [];
    /// <summary>A type parameter's constraints: <c>class</c>, <c>record</c>, <c>constructor</c>; its class constraint is its BaseType, its interfaces its Interfaces.</summary>
    public TypeConstraints Constraints { get; internal set; }
    /// <summary>A class or interface declared forward (<c>TFoo = class;</c>) and not yet completed.</summary>
    public bool IsForward { get; internal set; }
    /// <summary>The declaration that defines it: a class's or interface's full one where it was declared forward first (whose is Declaration).</summary>
    public SyntaxNode? Definition { get; internal set; }
    /// <summary>A class reference's or a method pointer's <c>of object</c>; a procedural type's <c>reference to</c>.</summary>
    public bool IsMethodPointer { get; internal set; }
    public bool IsReference { get; internal set; }
    /// <summary>
    /// A typed pointer declared under <c>{$POINTERMATH ON}</c>, which moves by + and - wherever it is used, as Delphi's PByte
    /// (TO-DO-PAS "Native Pascal: Delphi's Windows Units' Assignments, Pointers and Lookups").
    /// </summary>
    public bool PointerMath { get; internal set; }
    /// <summary>
    /// The anonymous pointer type a generic routine's call gave a type parameter, which inference made this pointer type of its
    /// own of, as dcc64 37.0 makes one each time (Binder.InferredPointer; TO-DO-PAS "Native Pascal: Anonymous Pointer Types in
    /// Generic Instances, as dcc64's"), or the anonymous static array of no managed elements it made this static array type of
    /// its own of (Binder.InferredArray; TO-DO-PAS "Native Pascal: Anonymous Static Arrays in Generic Instances, as dcc64's"):
    /// one type with it for a var parameter (TypeRelations.SameType), a value of it taken (TypeRelations.IsAssignable,
    /// Conversions.Classify); null for every other type.
    /// </summary>
    internal TypeSymbol? InferredFrom { get; set; }
    /// <summary>
    /// The type of @X under <c>{$T+}</c>, a pointer of no name to X's type (Binder.AddressType; TO-DO-PAS "Native Pascal: {$T+}
    /// and the Type of @X"), which goes to a pointer to X's type before an untyped Pointer among overloads, as dcc64 37.0
    /// chooses (Conversions.Cost); false for every other type.
    /// </summary>
    internal bool IsTypedAddress { get; set; }
    /// <summary>
    /// The argument, or the bracketed list, of a generic routine's call that inference made this type of its own for
    /// (Binder.InferredPointer, InferredArray, ListSetType), and the unit or program whose code holds the call: its identity in
    /// HNIR's names is theirs (Lowering\Lowerer.TypeInfo.cs' IdentityOf), so that a unit's call made in its .nlib and its
    /// program's of one text name two types (TO-DO-PAS "Native Pascal: Generic Instances of Like-Named Types Apart Between
    /// Modules"); null for every other type.
    /// </summary>
    internal SyntaxNode? InferredAt { get; set; }
    internal UnitSymbol? InferredIn { get; set; }
    /// <summary>
    /// The anonymous type made of a type parameter (array of T, ^T, a static array or a procedural type of T) that this copy is
    /// with an instance's type arguments in place of the parameters (Binder.Substitute): its identity in HNIR's names is that
    /// type's with its parts' (Lowering\Lowerer.TypeInfo.cs' TypePath), so that the copies for two types named alike in two
    /// modules are named apart; null for every other type.
    /// </summary>
    internal TypeSymbol? SubstitutedFrom { get; set; }
    /// <summary>
    /// System's OpenString, the type of a var parameter declared OpenString, or ShortString under <c>{$P+}</c>, which any short
    /// string variable is given to, its greatest length passed beside it (Binder.BindParameters; TO-DO-PAS "Native Pascal: A var
    /// ShortString Parameter as an Open String").
    /// </summary>
    public bool IsOpenString { get; internal set; }
    /// <summary>A generic type's parameters by name, which its members' declarations and its methods' bodies see.</summary>
    internal SymbolTable? TypeParameterTable { get; set; }

    // ----- The type system (TO-DO-PAS "Native Pascal: Types and Constant Expressions") -----

    /// <summary>A record's or class's own fields in order (not its class vars, nor its variant part's).</summary>
    public List<FieldSymbol> Fields { get; } = [];
    /// <summary>A record's variant part: its tag, and its variants, whose fields overlay one another.</summary>
    public VariantPart? VariantPart { get; internal set; }

    /// <summary>An ordinal type's least value (an integer type, Boolean, a character type, an enumeration, a subrange); null for others.</summary>
    public decimal? Low { get; internal set; }
    /// <summary>An ordinal type's greatest value; null for others.</summary>
    public decimal? High { get; internal set; }
    public bool IsOrdinal => Low is not null;
    /// <summary>Declared <c>packed</c>, or a record or array laid out under <c>{$A1}</c>: no padding between its parts.</summary>
    public bool IsPacked { get; internal set; }
    /// <summary>A record's alignment as Delphi 13's <c>end align N</c> gives it (1, 2, 4, 8 or 16); null without one.</summary>
    public int? DeclaredAlignment { get; internal set; }
    /// <summary>A short string's greatest length: N of <c>string[N]</c>, 255 for ShortString; null for other types.</summary>
    public int? MaxLength { get; internal set; }
    /// <summary>
    /// The number dcc64 37.0 gives a type of no name of its own among those of its scope it numbers (Binder.NumberAnonymous),
    /// by which E2010 and E2014 name an enumeration or a record of no name (TypeRelations.MessageName: ':2'); null for others.
    /// </summary>
    internal int? AnonymousNumber { get; set; }
    /// <summary>
    /// A byte string type's code page: 0 for AnsiString (the system's, CP_ACP), 65001 for UTF8String, $FFFF for
    /// RawByteString, N for AnsiString(N); null for other types and for a type declared as one of these, whose original has it.
    /// </summary>
    public int? CodePage { get; internal set; }
    /// <summary>The compiler's switches where the type is declared: its fields' alignment (<c>{$A}</c>), an enumeration's least size (<c>{$Z}</c>).</summary>
    internal NativePascal.Aster.CompilerSettings? Settings { get; set; }
    /// <summary>A class declared outside the <c>{$M+}</c> state that a published section gave it (W1055), as if declared in it, for its descendants (Binder.HasTypeInfoState).</summary>
    internal bool TypeInfoAdded { get; set; }

    /// <summary>Its size in bytes on Win64, as <c>SizeOf</c> gives it (a file type's TFileRec's); null where Native Pascal does not know it (a type parameter).</summary>
    public int? Size => TypeLayout.Of(this).Size;
    /// <summary>Its alignment in a record laid out under <c>{$A8}</c>.</summary>
    public int Alignment => TypeLayout.Of(this).Alignment;

    /// <summary>Optional target pointer size for anonymous types whose Container is null.</summary>
    internal int? PointerSizeOverride { get; set; }

    internal (int? Size, int Alignment)? Layout { get; set; }
    internal bool LayingOut { get; set; }
}

/// <summary>A record's <c>case Tag: T of</c>: its tag field (null where it has only a type), and its variants.</summary>
public sealed class VariantPart
{
    public FieldSymbol? Tag { get; internal set; }
    public List<RecordVariant> Variants { get; } = [];
}

/// <summary>A variant of a record: its fields, laid out from the variant part's start, and a variant part of its own.</summary>
public sealed class RecordVariant
{
    public List<FieldSymbol> Fields { get; } = [];
    public VariantPart? VariantPart { get; internal set; }
}

/// <summary>A true constant, a typed constant, an enumeration's member or a resource string.</summary>
public sealed class ConstantSymbol : Symbol
{
    internal ConstantSymbol(string name, SyntaxNode? declaration) : base(name, declaration) { }

    public override SymbolKind Kind => SymbolKind.Constant;
    /// <summary>Its declared type, or the enumeration of a member; null for a true constant until its value is typed.</summary>
    public TypeSymbol? Type { get; internal set; }
    /// <summary>A typed constant (<c>X: Integer = 1</c>), which is a variable to the program (Delphi's <c>{$J}</c> aside).</summary>
    public bool IsTyped { get; internal set; }
    /// <summary>
    /// A resource string (<c>resourcestring S = 'Text';</c>): a string, no constant expression's operand, but an initialized
    /// variable's value and, by @S, the address of its TResStringRec (TO-DO-PAS "Native Pascal: Delphi's Windows Units'
    /// Assignments, Pointers and Lookups").
    /// </summary>
    public bool IsResourceString { get; internal set; }
    /// <summary>
    /// A true constant of a generic body whose value is each instance's (<c>const K = SizeOf(T) * 2;</c>), as dcc64 37.0
    /// takes it: no value of its own, its expression lowered where it is named, with the instance's type arguments
    /// (Binder.ByInstance; TO-DO-PAS "Native Pascal: SizeOf(T) in a True Constant Inside a Generic Body, as dcc64").
    /// </summary>
    public bool IsByInstance { get; internal set; }
    /// <summary>
    /// A typed constant of a generic body whose value, or one of its record's fields' or array's elements', is each instance's
    /// (<c>TC: Integer = SizeOf(T)</c>, <c>TA: array[0..1] of Integer = (K, 1)</c> of <c>K = SizeOf(T)</c>), as dcc64 37.0
    /// takes it: no value of its own, each instance's global set to the instance's (Binder.CheckTypedValue; TO-DO-PAS "Native
    /// Pascal: A Generic Body's Typed Constants Per Instance, as dcc64").
    /// </summary>
    public bool ValuedByInstance { get; internal set; }
    /// <summary>
    /// Its value where it is a constant expression's (TO-DO-PAS "Native Pascal: Types and Constant Expressions"): a
    /// <c>long</c> (or a <c>ulong</c> beyond Int64) for an integer, an enumeration's member or a typed ordinal, a
    /// <c>double</c>, a <c>bool</c>, a <c>char</c>, a <c>string</c>, a <see cref="SetValue"/>, <see cref="NilValue"/>; null
    /// where it has none (a typed constant of a structured type, an expression that is no constant's).
    /// </summary>
    public object? Value { get; internal set; }
    /// <summary>The expression it is declared with; null for an enumeration's member without one and for built-in constants.</summary>
    public ExpressionSyntax? ValueSyntax { get; internal set; }
}

public enum VariableKind { Global, Local, ThreadVar, Result, Self }

/// <summary>A global or local variable, a thread variable, a function's <c>Result</c> or a method's <c>Self</c>.</summary>
public sealed class VariableSymbol : Symbol
{
    internal VariableSymbol(string name, VariableKind variableKind, SyntaxNode? declaration) : base(name, declaration)
    {
        VariableKind = variableKind;
    }

    public override SymbolKind Kind => SymbolKind.Variable;
    public VariableKind VariableKind { get; }
    public TypeSymbol? Type { get; internal set; }
    /// <summary>A variable declared among statements (<c>var X := 1;</c>), whose type may come from its value.</summary>
    public bool IsInline { get; internal set; }
    /// <summary>
    /// The global variable a global variable is declared absolute over, of its type (<c>HInstance: HINST absolute
    /// System.HInstance</c>, SysInit's): the same variable, whose global the lowering takes (Binder.BindVariable); null otherwise.
    /// </summary>
    internal VariableSymbol? AbsoluteOf { get; set; }
    /// <summary>
    /// The variable, parameter or typed constant a variable is declared absolute over (<c>B: Byte absolute I</c>), whose
    /// storage it is, seen as its own type, without storage, a first value or a finalization of its own (Binder.BindAbsolute;
    /// the lowering's Overlay); null for any other variable.
    /// </summary>
    internal Symbol? Overlays { get; set; }
}

/// <summary>A field of a record or class, or a class's <c>class var</c>.</summary>
public sealed class FieldSymbol : Symbol
{
    internal FieldSymbol(string name, SyntaxNode? declaration) : base(name, declaration) { }

    public override SymbolKind Kind => SymbolKind.Field;
    public TypeSymbol? Type { get; internal set; }
    public bool IsClassVar { get; internal set; }
    /// <summary>
    /// Its offset in bytes from a record's start (an old-style object type's too); null for a class's field, which the
    /// platform places (Lowerer.ClassLayouts.cs), for a class var, or until its type is laid out (<see cref="TypeSymbol.Size"/>
    /// lays it out).
    /// </summary>
    public int? Offset { get; internal set; }
}

public enum ParameterModifier { Value, Const, Var, Out, ConstRef }

public sealed class ParameterSymbol : Symbol
{
    internal ParameterSymbol(string name, ParameterModifier modifier, SyntaxNode? declaration) : base(name, declaration)
    {
        Modifier = modifier;
    }

    public override SymbolKind Kind => SymbolKind.Parameter;
    public ParameterModifier Modifier { get; }
    /// <summary>Its type; null for an untyped <c>var</c>, <c>const</c> or <c>out</c> parameter.</summary>
    public TypeSymbol? Type { get; internal set; }
    public ExpressionSyntax? DefaultValue { get; internal set; }
}

public enum RoutineKind { Procedure, Function, Constructor, Destructor, Operator }

/// <summary>A procedure, function, constructor, destructor, operator or method, or a procedural type's signature.</summary>
public sealed class RoutineSymbol : Symbol
{
    internal RoutineSymbol(string name, RoutineKind routineKind, SyntaxNode? declaration) : base(name, declaration)
    {
        RoutineKind = routineKind;
    }

    public override SymbolKind Kind => SymbolKind.Routine;
    public RoutineKind RoutineKind { get; }
    public List<ParameterSymbol> Parameters { get; } = [];
    public TypeSymbol? ReturnType { get; internal set; }
    public List<TypeSymbol> TypeParameters { get; } = [];
    public int Arity => TypeParameters.Count;
    /// <summary>A generic routine's instance's type arguments (its Original the generic routine); empty for any other routine.</summary>
    public List<TypeSymbol> TypeArguments { get; } = [];
    /// <summary>A class method (<c>class procedure</c>), a class operator, or a <c>static</c> one.</summary>
    public bool IsClassMethod { get; internal set; }
    public bool IsStatic { get; internal set; }
    public bool IsOverload { get; internal set; }
    public bool IsForward { get; internal set; }
    public bool IsExternal { get; internal set; }
    public bool IsAbstract { get; internal set; }
    public bool IsVirtual { get; internal set; }
    public bool IsOverride { get; internal set; }
    /// <summary>A virtual method or an override declared final, which no descendant overrides (E2352).</summary>
    public bool IsFinal { get; internal set; }
    /// <summary>A <c>partial procedure</c> declared in a partial class whose calls are erased if no part implements it.</summary>
    public bool IsPartial { get; internal set; }
    /// <summary>Set when bound from a <c>.nlib</c> whose code implements this <c>partial</c> method.</summary>
    internal bool IsImplementedInLibrary { get; set; }
    /// <summary>Whether this is a partial method with no implementation body in any part.</summary>
    public bool IsUnimplementedPartial => Original is RoutineSymbol orig ? orig.IsUnimplementedPartial : IsPartial && Implementation is null && !IsImplementedInLibrary;
    /// <summary>
    /// A message method's message (<c>message WM_PAINT</c>), which TObject.Dispatch finds it by (TO-DO-PAS "Native Pascal:
    /// Message Methods and TObject.Dispatch"); null for any other routine.
    /// </summary>
    public long? MessageId { get; internal set; }
    /// <summary>The System unit's routine the compiler implements itself (<c>WriteLn</c>, <c>Inc</c>, <c>SizeOf</c>).</summary>
    public Intrinsic Intrinsic { get; internal set; }
    /// <summary>
    /// The declaration with its body: the implementation of a routine declared in the interface, in a class or forward; or
    /// the external heading without a body that binds such a routine to a library (Binder.BindExternalImplementation).
    /// </summary>
    public RoutineDeclarationSyntax? Implementation { get; internal set; }
    /// <summary>Its locals: parameters, Result, Self, variables, constants, types, nested routines, labels.</summary>
    public SymbolTable? Locals { get; internal set; }
    /// <summary>
    /// The routine whose parameters and locals its body is bound with: for one declared without its body, the routine of
    /// its implementation's heading (unless the implementation leaves the parameters out); itself otherwise.
    /// </summary>
    public RoutineSymbol BodyRoutine { get => bodyRoutine ?? this; internal set => bodyRoutine = value; }
    RoutineSymbol? bodyRoutine;
    /// <summary>
    /// The parent's constructor a constructor of a class with a C# ancestor runs at its body's start, where its body calls no
    /// constructor on Self (the across draft's section 8.6, "Its constructors are HNIR's"; Binder.Views.cs' CheckConstruction), set on
    /// the routine its body is bound with; null where its body calls one, and for any other routine.
    /// </summary>
    public RoutineSymbol? ImplicitParentConstructor { get; internal set; }
}

/// <summary>A property of a class, record or interface, with its accessors.</summary>
public sealed class PropertySymbol : Symbol
{
    internal PropertySymbol(string name, SyntaxNode? declaration) : base(name, declaration) { }

    public override SymbolKind Kind => SymbolKind.Property;
    public TypeSymbol? Type { get; internal set; }
    public List<ParameterSymbol> Parameters { get; } = [];
    public Symbol? Reader { get; internal set; }
    public Symbol? Writer { get; internal set; }
    public bool IsDefault { get; internal set; }
    public bool IsClassProperty { get; internal set; }
    /// <summary>Its index specifier's constant (<c>index 2</c>), which its reader and writer are given before its value; null for none.</summary>
    public ExpressionSyntax? IndexSpecifier { get; internal set; }
}

public sealed class LabelSymbol : Symbol
{
    internal LabelSymbol(string name, SyntaxNode? declaration) : base(name, declaration) { }

    public override SymbolKind Kind => SymbolKind.Label;
}

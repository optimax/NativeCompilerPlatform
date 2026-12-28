// Delphi's relations between types (TO-DO-PAS "Native Pascal: Types and Constant Expressions"), as the Language Guide's
// "Type Compatibility and Identity" gives them:
//   identity: one type is identical only to itself and its aliases (TFoo = Integer); a distinct type (TFoo = type
//   Integer) and two anonymous types written alike are types of their own;
//   compatibility, which operators need: the same type, both reals or integers or characters or strings, a subrange
//   and its host, sets of compatible elements, a pointer and untyped Pointer or nil, classes or interfaces one of which
//   descends from the other, procedural types of one signature, Variant and any simple type;
//   assignment compatibility, which assignments, typed constants and value parameters need: compatibility in the
//   direction of the assignment (a real from an integer, a string from a character, a class from a descendant, an
//   interface from a class that implements it); records, static arrays and dynamic arrays only from the identical type.
// Overload resolution and implicit conversions (TO-DO-PAS "Native Pascal: Expressions, Overloads and Conversions") rank
// what these allow.
namespace NativePascal.Frontend.Symbols;

public static class TypeRelations
{
    /// <summary>
    /// The type a type's values are of for compatibility: a subrange's host, a distinct type's original, followed to the
    /// end. A class, an interface, a helper and an object type are their own, their base types being ancestors.
    /// </summary>
    public static TypeSymbol Root(TypeSymbol type)
    {
        var current = type;
        for (int guard = 0; guard < 256 && current.BaseType is { } next; guard++)
        {
            if (current.TypeKind is TypeKind.Class or TypeKind.Interface or TypeKind.Helper || current.IsObject) break;
            current = next;
        }
        return current;
    }

    public static bool IsIdentical(TypeSymbol a, TypeSymbol b) => a == b;

    public static bool IsNumeric(TypeSymbol type) => Root(type).TypeKind is TypeKind.Integer or TypeKind.Real;

    /// <summary>A string type or a character type: what a string's operators take.</summary>
    public static bool IsTextual(TypeSymbol type) => Root(type).TypeKind is TypeKind.String or TypeKind.Char;

    /// <summary>A short string type: ShortString, string[N].</summary>
    public static bool IsShortString(TypeSymbol type) => Root(type) is { TypeKind: TypeKind.String, MaxLength: not null };

    /// <summary>A string of bytes, whose characters are AnsiChar: AnsiString, UTF8String, RawByteString, AnsiString(N) and the types declared as them.</summary>
    public static bool IsByteString(TypeSymbol type) =>
        Root(type) is { TypeKind: TypeKind.String, MaxLength: null, Name: "AnsiString" or "RawByteString" or "UTF8String" };

    /// <summary>
    /// Whether + joins an AnsiString and a value as bytes into an AnsiString, as dcc64 37.0 joins them: an AnsiChar, a
    /// PAnsiChar, an array of AnsiChar, an open one too, a short string or an AnsiString after an AnsiString. Concat's
    /// join after the AnsiString a Variant beside a character pointer or an array of AnsiChar makes takes it (Concat(V, PA,
    /// PA), Concat(AA, V, AA) of an open AA an AnsiString; Binder.JoinedConcatType, Lowerer.JoinedConcat; TO-DO-PAS "Native
    /// Pascal: UTF8String Joins, Concat of a Variant and AnsiChars Beside UTF-16 Strings, Checked After the Join Tasks",
    /// "Native Pascal: What Section 16, Item 6 Still Lists of Open Arrays of Characters, as dcc64").
    /// </summary>
    public static bool JoinsAnsiBytes(TypeSymbol joined, TypeSymbol given)
    {
        static bool IsAnsiString(TypeSymbol type) => IsByteString(type) && CodePageOf(type) == 0;
        var root = Root(given);
        return IsAnsiString(joined) && (root is { TypeKind: TypeKind.Char, Size: 1 } || CharPointerElement(root) is { Size: 1 }
            || TextArrayElement(root) is { Size: 1 } || IsShortString(root) || IsAnsiString(root));
    }

    /// <summary>
    /// ByteBool, WordBool or LongBool: a Boolean type other than Boolean, whose True is all ones, as dcc64 37.0 stores it
    /// (TO-DO-PAS "Native Pascal: ByteBool, WordBool and LongBool's True as All Ones").
    /// </summary>
    public static bool IsWideBoolean(TypeSymbol? type) =>
        type is not null && Root(type) is { TypeKind: TypeKind.Boolean } root && !root.Name.Equals("Boolean", StringComparison.OrdinalIgnoreCase);

    /// <summary>A byte string type's code page, the nearest its declarations give (AnsiString(N) N, UTF8String 65001, RawByteString $FFFF); 0 (CP_ACP) for AnsiString.</summary>
    public static int CodePageOf(TypeSymbol type)
    {
        int guard = 0;
        for (TypeSymbol? current = type; current is not null && guard < 256; current = current.BaseType, guard++)
            if (current.CodePage is { } codePage) return codePage;
        return 0;
    }

    /// <summary>Whether a value can be nil: a pointer, a class, a class reference, an interface, a procedural type, a dynamic array.</summary>
    public static bool AcceptsNil(TypeSymbol type) => Root(type).TypeKind is TypeKind.Pointer or TypeKind.Class or TypeKind.ClassReference
        or TypeKind.Interface or TypeKind.Procedural or TypeKind.DynamicArray or TypeKind.Nil;

    /// <summary>
    /// Pascal System.SysUtils exception classes that unify with NativeCore's System.* exception classes in a mixed build
    /// ("Across" slice 8, Documents/architecture/pascal-csharp-across-draft.md, section 10).
    /// </summary>
    static readonly Dictionary<string, string> PascalToCSharpException = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Exception"] = "System.Exception",
        ["EAccessViolation"] = "System.NullReferenceException",
        ["EDivByZero"] = "System.DivideByZeroException",
        ["EIntOverflow"] = "System.OverflowException",
        ["ERangeError"] = "System.IndexOutOfRangeException",
        ["EInvalidCast"] = "System.InvalidCastException",
        ["EArgumentOutOfRangeException"] = "System.ArgumentOutOfRangeException",
        ["EArgumentException"] = "System.ArgumentException",
        ["EArgumentNilException"] = "System.ArgumentNullException",
        ["EOutOfMemory"] = "System.OutOfMemoryException",
        ["EInvalidOpException"] = "System.InvalidOperationException",
        ["ENotSupportedException"] = "System.NotSupportedException",
        ["ENotImplemented"] = "System.NotImplementedException",
        ["EObjectDisposed"] = "System.ObjectDisposedException",
        ["EOperationCancelled"] = "System.OperationCanceledException",
    };

    static string? CSharpExceptionParent(string hnir) => hnir switch
    {
        "System.SystemException" => "System.Exception",
        "System.ArithmeticException" or "System.ArgumentException" or "System.InvalidOperationException" => "System.SystemException",
        "System.NullReferenceException" or "System.IndexOutOfRangeException" or "System.InvalidCastException"
            or "System.OutOfMemoryException" or "System.NotSupportedException" or "System.NotImplementedException"
            or "System.OperationCanceledException" => "System.SystemException",
        "System.DivideByZeroException" or "System.OverflowException" => "System.ArithmeticException",
        "System.ArgumentOutOfRangeException" or "System.ArgumentNullException" => "System.ArgumentException",
        "System.ObjectDisposedException" => "System.InvalidOperationException",
        _ => null,
    };

    /// <summary>
    /// The unified C# HNIR class name for a C# class or a unified Pascal System.SysUtils exception class; null for any other class.
    /// </summary>
    public static string? UnifiedExceptionHnir(TypeSymbol type)
    {
        var r = Root(type);
        if (r.TypeKind != TypeKind.Class) return null;
        if (r.Unit?.View is { } view) return view.HnirName(r);
        if (r.Unit is not null && r.Unit.Name.Equals("System.SysUtils", StringComparison.OrdinalIgnoreCase)
            && PascalToCSharpException.TryGetValue(r.Name, out var cs))
            return cs;
        return null;
    }

    /// <summary>Whether a Pascal unified exception class satisfies a C# exception base constraint (including C#'s parent chain).</summary>
    public static bool UnifiedExceptionMatches(TypeSymbol type, string constraint)
    {
        if (UnifiedExceptionHnir(type) is not { } hnir) return false;
        for (string? cur = hnir; cur is not null; cur = CSharpExceptionParent(cur))
            if (cur == constraint) return true;
        return false;
    }

    static bool IsSystemTObject(TypeSymbol type) =>
        type.Unit is not null && type.Unit.Name.Equals("System", StringComparison.OrdinalIgnoreCase)
        && type.Name.Equals("TObject", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether a class or interface is the other or descends from it (including unified cross-language exceptions).</summary>
    public static bool DescendsFrom(TypeSymbol type, TypeSymbol ancestor)
    {
        int guard = 0;
        for (var current = type; current is not null && guard < 256; current = current.BaseType, guard++)
            if (current == ancestor) return true;
        var rootType = Root(type);
        var rootAnc = Root(ancestor);
        if (rootType.TypeKind != TypeKind.Class || rootAnc.TypeKind != TypeKind.Class) return false;
        // Cross-language unified exception hierarchy: System.Exception is rebased onto System.TObject and unified with
        // System.SysUtils.Exception, and shared failure/exception classes take C#'s parent chain in a mixed join.
        bool ancIsTObject = IsSystemTObject(rootAnc);
        string? ancHnir = ancIsTObject ? "System.Exception" : UnifiedExceptionHnir(rootAnc);
        if (ancHnir is null) return false;
        guard = 0;
        for (TypeSymbol? cur = rootType; cur is not null && guard < 256; cur = cur.BaseType is { } next ? Root(next) : null, guard++)
        {
            if (UnifiedExceptionHnir(cur) is not { } curHnir) continue;
            // Walk C#'s parent chain from curHnir (when cur is a unified Pascal exception, or a C# class).
            for (string? c = curHnir; c is not null; c = CSharpExceptionParent(c))
                if (c == ancHnir) return true;
            // For a C# subclass of a C# exception, keep walking its BaseType to reach System.Exception / unified classes.
            if (cur.Unit?.View is null) return false;
        }
        return false;
    }

    /// <summary>
    /// Whether a class has a C# class among its ancestors, a class of a C# library's view (the across draft's section 8.6, "A Pascal
    /// class derived from a C# class"): its constructors are HNIR's (IsHnirConstructor).
    /// </summary>
    public static bool HasCSharpAncestor(TypeSymbol type)
    {
        int guard = 0;
        for (var current = Root(type).BaseType; current is not null && guard < 256; current = Root(current).BaseType, guard++)
            if (Root(current).Unit?.View is not null) return true;
        return false;
    }

    /// <summary>
    /// Whether a routine is an HNIR constructor, which runs only through New or from a constructor of its class or a derived one on
    /// that constructor's receiver (the verifier's NCP0016): a C# class's constructor, or a constructor of a class with a C#
    /// ancestor (the across draft's section 8.6, "Its constructors are HNIR's"); not a class constructor.
    /// </summary>
    public static bool IsHnirConstructor(RoutineSymbol routine) =>
        routine is { RoutineKind: RoutineKind.Constructor, IsClassMethod: false } && routine.Container is TypeSymbol owner && Root(owner).TypeKind == TypeKind.Class
        && (Root(owner).Unit?.View is not null || HasCSharpAncestor(owner));

    /// <summary>Whether a class's root is C#'s System.Object, not TObject: a C# class's, or a Pascal class's derived from one under no Pascal class.</summary>
    public static bool RootedInValues(TypeSymbol type)
    {
        int guard = 0;
        var current = Root(type);
        while (current.BaseType is { } parent && guard++ < 256) current = Root(parent);
        return current.IsValuesRoot;
    }

    /// <summary>
    /// Whether a routine is a destructor HNIR runs as it frees an object, its class's bases' after it (the across draft's section 8.6,
    /// "Destruction"; TO-DO-PAS "Native Pascal: The Destructor of a Class Derived From C#"): System.Object's view's virtual Destroy,
    /// which stands for the destructors of the classes under it, or a destructor of a Pascal class derived from a C# class whose root
    /// is System.Object, its class's HNIR destructor; not a class destructor.
    /// </summary>
    public static bool IsHnirDestructor(RoutineSymbol routine) =>
        routine is { RoutineKind: RoutineKind.Destructor, IsClassMethod: false } && routine.Container is TypeSymbol owner && Root(owner) is { TypeKind: TypeKind.Class } root
        && (root.IsValuesRoot || HasCSharpAncestor(root) && RootedInValues(root));

    /// <summary>
    /// The parent's constructor a constructor of a class with a C# ancestor runs at its body's start where its body calls none, as
    /// C#'s implicit base() (the across draft's section 8.6, "Its constructors are HNIR's"): the constructor named Create of no
    /// parameters, not strict private (a C# class's hidden one) nor private to another unit, that Pascal's lookup finds from the
    /// parent: a Pascal class's own, then its ancestors' where each of its own is overload; a C# class's own alone, since C#
    /// does not inherit constructors. Null where there is none.
    /// </summary>
    public static RoutineSymbol? ParameterlessParentConstructor(TypeSymbol type)
    {
        int guard = 0;
        for (var current = Root(type).BaseType; current is not null && guard < 256; current = Root(current).BaseType, guard++)
        {
            var parent = Root(current);
            var constructors = (parent.Members?.Find("Create") ?? []).OfType<RoutineSymbol>()
                .Where(routine => routine is { RoutineKind: RoutineKind.Constructor, IsClassMethod: false }).ToList();
            foreach (var constructor in constructors)
                if (constructor.Parameters.Count == 0 && constructor.Visibility != Visibility.StrictPrivate
                    && (constructor.Visibility != Visibility.Private || parent.Unit == Root(type).Unit))
                    return constructor;
            if (parent.Unit?.View is not null || constructors.Any(constructor => !constructor.IsOverload)) return null;
        }
        return null;
    }

    /// <summary>Whether an old-style object type descends from another, not being it (TO-DO-PAS "Native Pascal: Old-Style object Types").</summary>
    public static bool IsObjectDescendant(TypeSymbol? type, TypeSymbol? ancestor) =>
        type is not null && ancestor is not null && Root(type) is { IsObject: true } descendant && Root(ancestor) is { IsObject: true } root
        && descendant != root && DescendsFrom(descendant, root);

    /// <summary>Whether a type's root is System's IInterface (IUnknown), the root of every interface.</summary>
    public static bool IsSystemIInterface(TypeSymbol type) =>
        Root(type) is { TypeKind: TypeKind.Interface, BaseType: null } root && root.Name == "IInterface" && root.Unit?.Name == "System";

    /// <summary>
    /// Whether a class implements an interface or a reference to type: the class or one of its ancestors lists it itself, as
    /// dcc64 37.0 takes it, so that a class listing only a descendant of IInterface gives no IInterface (TO-DO-PAS "Native
    /// Pascal: E2010 for a Class Given to an Interface It Lists Only Through a Descendant Interface"). A C# interface (a
    /// view's) through any interface listed that descends from it too, as C# implements an interface's bases.
    /// </summary>
    public static bool Implements(TypeSymbol type, TypeSymbol interfaceType)
    {
        var wanted = Root(interfaceType);
        bool throughDescendants = wanted.Unit?.View is not null;
        int guard = 0;
        for (var current = type; current is not null && guard < 256; current = current.BaseType, guard++)
            foreach (var implemented in current.Interfaces)
                if (Root(implemented) == wanted || throughDescendants && DescendsFrom(implemented, wanted)) return true;
        return false;
    }

    /// <summary>
    /// A reference to type's Invoke, the method of Delphi's interface of the type, which a class that lists the type implements
    /// (TO-DO-PAS "Native Pascal: A Class Implementing a Reference-to Type Given to It"): the type's signature's parameters and
    /// result, made when first asked for; null for any other type.
    /// </summary>
    public static RoutineSymbol? ReferenceInvoke(TypeSymbol type)
    {
        if (Root(type) is not { TypeKind: TypeKind.Procedural, IsReference: true, Signature: { } signature } root) return null;
        if (root.InvokeMethod is { } made) return made;
        var invoke = new RoutineSymbol("Invoke", signature.RoutineKind, signature.Declaration) { Container = root, ReturnType = signature.ReturnType };
        invoke.Parameters.AddRange(signature.Parameters);
        root.InvokeMethod = invoke;
        return invoke;
    }

    /// <summary>The methods an interface declares itself, and a reference to type's Invoke (ReferenceInvoke), which a class that lists it implements.</summary>
    public static IEnumerable<Symbol> InterfaceMembers(TypeSymbol listed)
    {
        if (ReferenceInvoke(listed) is { } invoke) return new Symbol[] { invoke };
        return listed.Members?.Symbols ?? Enumerable.Empty<Symbol>();
    }

    /// <summary>
    /// Whether {$T+} ({$TYPEDADDRESS ON}) is in force where the binder takes a value now, where dcc64 37.0's reading has got to
    /// after the statement, the condition or the declaration being bound (Binder.Bodies.cs' BindStatement, Binder.Calls.cs'
    /// BindCondition, Binder.cs' BindDeclarations), as its probes show (TO-DO-PAS "Native Pascal: E2010 for Typed Pointers of
    /// One Target Declared Apart"): X := {$T+}PI{$T-} is read under {$T-}, X := PI{$T+} under {$T+} (PointsAlike).
    /// </summary>
    [ThreadStatic] internal static bool TypedPointers;

    /// <summary>
    /// Whether a typed pointer goes to another typed pointer type of its target, of another root or a distinct type's (PC =
    /// type PInteger) and its original's, as dcc64 37.0 gives them (TO-DO-PAS "Native Pascal: E2010 for Typed Pointers of One
    /// Target Declared Apart", its probes): under {$T+} (TypedPointers); @X under {$T+} (TypeSymbol.IsTypedAddress) whatever
    /// the switch where it is given; else not, {$T-} being Delphi's default: X := PI of a PA = ^Integer and a PInteger is
    /// E2010 ('PA' and 'PInteger'), Q := PI of a Q: ^Integer E2010 ('Pointer' and 'PInteger'), Q := Q2 of two ^Integer declared
    /// apart E2008, Take(V) of a V: ^NativeInt given to a PNativeInt E2010. A pointer type goes to an alias of it (PB =
    /// PInteger), to one declared with it (Q3, Q4: ^Integer) and to Pointer under both switches. Compared they stay
    /// compatible (AreCompatible), where dcc64 refuses X = PI under {$T-} too, with TO-DO-PAS "Native Pascal: Typed Pointers
    /// of Different Types Compared".
    /// </summary>
    static bool PointsAlike(TypeSymbol target, TypeSymbol source) => TypedPointers || target.IsTypedAddress || source.IsTypedAddress;

    /// <summary>
    /// Whether two typed pointers of one target are a generic instance's anonymous pointer to its type argument (^T of a
    /// TBox&lt;Integer&gt;'s field, Binder.Substitute's copy) and another anonymous pointer (a Q: ^Integer, another field's ^T,
    /// another generic's ^U), which dcc64 37.0 gives to each other under {$T-} too, where it refuses a declared one (a
    /// PInteger, E2010 '^T' and 'PInteger') and two anonymous ones declared apart outside generics (E2008; TO-DO-PAS "Native
    /// Pascal: E2010 for a Value Given to a Generic Instance's Field of a Pointer to Its Type Parameter", its probes).
    /// </summary>
    static bool SubstitutedBesideAnonymous(TypeSymbol a, TypeSymbol b) =>
        a.SubstitutedFrom is not null && b.Name.Length == 0 || b.SubstitutedFrom is not null && a.Name.Length == 0;

    /// <summary>Whether the operands of an operator are compatible: the Language Guide's type compatibility.</summary>
    public static bool AreCompatible(TypeSymbol a, TypeSymbol b)
    {
        if (a == b) return true;
        var x = Root(a);
        var y = Root(b);
        if (x == y || x.TypeKind is TypeKind.Error || y.TypeKind is TypeKind.Error) return true;
        if (x.TypeKind == TypeKind.Variant) return IsSimple(y);
        if (y.TypeKind == TypeKind.Variant) return IsSimple(x);
        if (x.TypeKind == TypeKind.Nil) return AcceptsNil(y);
        if (y.TypeKind == TypeKind.Nil) return AcceptsNil(x);
        if (IsNumeric(x) && IsNumeric(y)) return true;
        if (IsTextual(x) && IsTextual(y)) return true;
        if (x.TypeKind != y.TypeKind) return false;
        return x.TypeKind switch
        {
            TypeKind.Boolean => true,
            TypeKind.Set => x.ElementType is null || y.ElementType is null || AreCompatible(x.ElementType, y.ElementType),
            TypeKind.Pointer => x.ElementType is null || y.ElementType is null || x.ElementType == y.ElementType,
            TypeKind.Class or TypeKind.Interface => DescendsFrom(x, y) || DescendsFrom(y, x),
            TypeKind.ClassReference => x.ElementType is null || y.ElementType is null
                || DescendsFrom(x.ElementType, y.ElementType) || DescendsFrom(y.ElementType, x.ElementType),
            TypeKind.Procedural => SameProcedural(x, y),
            _ => false,
        };
    }

    /// <summary>Whether a value of type <paramref name="source"/> can be assigned to a variable of type <paramref name="target"/>.</summary>
    public static bool IsAssignable(TypeSymbol target, TypeSymbol source)
    {
        if (target == source) return target.TypeKind != TypeKind.File;
        // A static array or pointer type inference made of an anonymous one (Binder.InferredArray, InferredPointer) takes a value
        // of that one, as dcc64 37.0 passes the argument to the instance's parameter (Infer(SA) of Infer<T>(const X: T)); an
        // array not back, as no anonymous array is another's (SA := Same(SA) E2008).
        if (target.InferredFrom == source) return true;
        var x = Root(target);
        var y = Root(source);
        if (x.TypeKind is TypeKind.Error || y.TypeKind is TypeKind.Error) return true;
        // A record, array or file type and its distinct copy (type TRec) share a root, but no assignment joins them; a typed
        // pointer type and its distinct copy (type PInteger) only where pointers of one target go to each other (PointsAlike).
        if (x == y) return x.TypeKind is not (TypeKind.File or TypeKind.Record or TypeKind.Array or TypeKind.DynamicArray)
            && (x is not { TypeKind: TypeKind.Pointer, ElementType: not null } || PointsAlike(target, source));
        // A generic type's dynamic array (TArray<Integer>, TMy<Integer>) and an anonymous one or another generic type's of the
        // same element type are one type to dcc64 37.0 (D := G, G := M, Insert(G, D, 0)); a declared one (TInts) and two
        // anonymous ones declared apart are not.
        if (x.TypeKind == TypeKind.DynamicArray && y.TypeKind == TypeKind.DynamicArray) return SameDynamicArray(x, y);
        if (y.TypeKind == TypeKind.Nil) return AcceptsNil(x);
        // A method reference no name reads (V := PR^, V := GetRI) to a variant, as dcc64 37.0 takes it, an interface
        // (TO-DO-PAS "Native Pascal: A Variant From a Reference-to Value"); not back.
        if (x.TypeKind == TypeKind.Variant) return IsSimple(y) || y.TypeKind is TypeKind.Interface or TypeKind.DynamicArray || y is { TypeKind: TypeKind.Procedural, IsReference: true };
        // Not to a character, which dcc64 37.0 refuses (C := V and TakeChar(V) E2010; of overloads of string and Char a Variant
        // takes the string one: TO-DO-PAS "Native Pascal: Overloads of a Variant and a Narrower Integer or String"). To a dynamic
        // array (D := V, an argument too), converted as TDyn(V) is, as dcc64 37.0 converts it (TO-DO-PAS "Native Pascal: A
        // Variant Given to a Dynamic Array Without a Typecast"), not to an open array (E2010). Of the interfaces to IInterface
        // (IUnknown) and IDispatch alone, not to a dispinterface or another interface, which dcc64 37.0 refuses (D := V and D :=
        // OV E2010 'ID' and 'Variant'; TO-DO-PAS "Native Pascal: Two Dispinterfaces Compared and a Variant Assigned to a
        // Dispinterface, E2010 as dcc64", its probes; Dual := V of an interface descending from IDispatch and P := V of one
        // descending from IInterface E2010 too, TO-DO-PAS "Native Pascal: A Variant of an IDispatch as dcc64's", its probes).
        if (y.TypeKind == TypeKind.Variant)
            return IsSimple(x) && x.TypeKind != TypeKind.Char || x.TypeKind is TypeKind.Interface && (IsSystemIInterface(x) || TypeLayout.IsDispatch(x))
                || x.TypeKind is TypeKind.DynamicArray;
        switch (x.TypeKind)
        {
            case TypeKind.Integer:
                return y.TypeKind == TypeKind.Integer;
            case TypeKind.Real:
                return y.TypeKind is TypeKind.Real or TypeKind.Integer;
            case TypeKind.Boolean:
                return y.TypeKind == TypeKind.Boolean;
            case TypeKind.Char:
                return y.TypeKind == TypeKind.Char;
            // An array of characters of one index, whatever its bounds (CharArrayElement), as dcc64 37.0 takes it (TO-DO-PAS
            // "Native Pascal: Character Arrays Assigned to a String as dcc64"), an open one too, as an array from 0 (TO-DO-PAS
            // "Native Pascal: An Open Array of Characters Given to a String, as dcc64"); a short string only one of AnsiChar.
            case TypeKind.String:
                return y.TypeKind is TypeKind.String or TypeKind.Char
                    || y is { TypeKind: TypeKind.Pointer, ElementType.TypeKind: TypeKind.Char }
                    || TextArrayElement(y) is { } characters && (x.MaxLength is null || characters.Size == 1);
            case TypeKind.Set:
                return y.TypeKind == TypeKind.Set && (y.ElementType is null || x.ElementType is null || AreCompatible(x.ElementType, y.ElementType));
            case TypeKind.Pointer:
                return y.TypeKind == TypeKind.Pointer && (x.ElementType is null || y.ElementType is null
                        || x.ElementType == y.ElementType && (PointsAlike(target, source) || SubstitutedBesideAnonymous(target, source))
                        || IsObjectDescendant(y.ElementType, x.ElementType))
                    || y.TypeKind is TypeKind.Class or TypeKind.ClassReference or TypeKind.Interface or TypeKind.DynamicArray && x.ElementType is null
                    || x.ElementType is { } pointed && (ZeroBasedCharElement(y) ?? OpenCharElement(y)) is { } element && Root(pointed) == element;
            // An old-style object type from a descendant's value, its ancestor's part copied, as dcc64 37.0 assigns it (TO-DO-PAS
            // "Native Pascal: Old-Style object Types"); a pointer to one from a pointer to a descendant, above.
            case TypeKind.Record:
                return IsObjectDescendant(y, x);
            // An untyped pointer too, to a class, and any pointer to a class reference, as Delphi takes them (TList's items:
            // TO-DO-PAS "npas: Untyped Pointers Assigned to Classes and Class References").
            // C#'s System.Object from any value it holds (HeldByObject).
            case TypeKind.Class:
                return y.TypeKind == TypeKind.Class && DescendsFrom(y, x) || y is { TypeKind: TypeKind.Pointer, ElementType: null } || x.IsValuesRoot && HeldByObject(y);
            case TypeKind.ClassReference:
                return y.TypeKind == TypeKind.ClassReference && (x.ElementType is null || y.ElementType is not null && DescendsFrom(y.ElementType, x.ElementType))
                    || y.TypeKind == TypeKind.Pointer;
            // A method reference no name reads (I := PR^, I := GetRI) to IInterface, IUnknown, as dcc64 37.0 takes it, Delphi's
            // reference an interface (TO-DO-PAS "Native Pascal: IInterface From a Reference-to Value"); to no other interface,
            // and not back.
            // A dispinterface to IInterface, IUnknown and IDispatch, its reference an IDispatch's, as dcc64 37.0 takes it (TO-DO-PAS
            // "Native Pascal: A Dispinterface Assigned to an IUnknown"); to no other interface.
            case TypeKind.Interface:
                return y.TypeKind == TypeKind.Interface && DescendsFrom(y, x) || y.TypeKind == TypeKind.Class && Implements(y, x)
                    || y is { TypeKind: TypeKind.Procedural, IsReference: true } && IsSystemIInterface(x)
                    || TypeLayout.IsDispinterface(y) && (IsSystemIInterface(x) || TypeLayout.IsDispatch(x));
            case TypeKind.Procedural:
                // An untyped pointer too, to a plain procedural type, as Delphi's _ImageList_ReadEx := GetProcAddress(…)
                // (TO-DO-PAS "Native Pascal: Delphi's Windows Units' Assignments, Pointers and Lookups"). An object to a
                // reference to type its class implements, Delphi's interface of the type (TO-DO-PAS "Native Pascal: A Class
                // Implementing a Reference-to Type Given to It").
                return y.TypeKind == TypeKind.Procedural && (x.IsReference || x.IsMethodPointer == y.IsMethodPointer && !y.IsReference)
                    && SameDelegateSignature(x.Signature, y.Signature)
                    || y is { TypeKind: TypeKind.Pointer, ElementType: null } && !x.IsMethodPointer && !x.IsReference
                    || x.IsReference && y.TypeKind == TypeKind.Class && Implements(y, x);
            default:
                return false;
        }
    }

    /// <summary>
    /// Whether a value of a type converts to C#'s System.Object (TypeSymbol.IsValuesRoot), HNIR's object slot, as C# holds one
    /// (TO-DO-PAS "Native Pascal: Lowering Against a C# Library's Code"; Documents/architecture/pascal-csharp-across-draft.md,
    /// section 8.7): an object of a class of either language, an interface's reference, a string and a dynamic array as they are;
    /// an integer, a real, a Boolean, a character, an enumeration and a record boxed. Not a value whose representation C# would
    /// read as another type's: an AnsiString or a short string, a Currency, a Comp or a Real48, a ByteBool, a WordBool or a
    /// LongBool, an AnsiChar, an old-style object.
    /// </summary>
    public static bool HeldByObject(TypeSymbol type)
    {
        var root = Root(type);
        return root.TypeKind switch
        {
            TypeKind.Class or TypeKind.Interface or TypeKind.DynamicArray or TypeKind.Integer or TypeKind.Enumeration => true,
            TypeKind.String => root.MaxLength is null && !IsByteString(root),
            TypeKind.Real => root.Name is not ("Currency" or "Comp" or "Real48"),
            TypeKind.Boolean => !IsWideBoolean(root),
            TypeKind.Char => root.Size != 1,
            TypeKind.Record => !root.IsObject,
            _ => false,
        };
    }

    /// <summary>
    /// Two dynamic array types dcc64 37.0 takes as one, for an assignment and a var parameter alike (D := G, TakeVarG(D)): a
    /// generic type's (TArray&lt;Integer&gt;, TMy&lt;Integer&gt;) and an anonymous one or another generic type's, of one
    /// element type (SameElementType: an array of array of Integer and a TArray&lt;TArray&lt;Integer&gt;&gt; too).
    /// </summary>
    public static bool SameDynamicArray(TypeSymbol a, TypeSymbol b)
    {
        var x = Root(a);
        var y = Root(b);
        return x.TypeKind == TypeKind.DynamicArray && y.TypeKind == TypeKind.DynamicArray && (x.GenericDefinition is not null || y.GenericDefinition is not null)
            && IsStructural(x) && IsStructural(y) && SameElementType(x.ElementType, y.ElementType);
    }

    /// <summary>
    /// Whether two dynamic arrays are one generic type's instances that dcc64 37.0 makes one instance on Win64, where NativeInt
    /// is Int64 and NativeUInt UInt64 (IsWin64Identical): TArray&lt;NativeInt&gt; is TArray&lt;Int64&gt;, its identity among
    /// overloads (Conversions.Classify: of overloads of TArray&lt;Int64&gt; and array of NativeInt a TArray&lt;NativeInt&gt; takes
    /// the first), and so TArray&lt;TArray&lt;NativeInt&gt;&gt; and TArray&lt;TArray&lt;Int64&gt;&gt; (TO-DO-PAS "Native Pascal:
    /// TArray&lt;NativeInt&gt; as TArray&lt;Int64&gt;, as dcc64's"). Not a generic class's instances, which npas keeps apart
    /// (TBox&lt;NativeInt&gt;, the Language Reference's section 16, item 32).
    /// </summary>
    public static bool IsWin64SameInstance(TypeSymbol a, TypeSymbol b)
    {
        var x = Root(a);
        var y = Root(b);
        return x != y && x.TypeKind == TypeKind.DynamicArray && y.TypeKind == TypeKind.DynamicArray && x.GenericDefinition is { } definition
            && definition == y.GenericDefinition && x.TypeArguments.Count == y.TypeArguments.Count
            && x.TypeArguments.Zip(y.TypeArguments).All(pair => pair.First == pair.Second || IsWin64Identical(pair.First, pair.Second)
                || IsWin64SameInstance(pair.First, pair.Second));
    }

    /// <summary>
    /// Two dynamic arrays' element types dcc64 37.0 takes as one (TO-DO-PAS "Native Pascal: An Anonymous array of X as
    /// TArray&lt;X&gt; in Generic Instances, as dcc64's", its probes): one type (SameType), or two dynamic arrays each anonymous or
    /// a generic type's, of one element type, two anonymous ones too (array of Integer and TArray&lt;Integer&gt;, in AA := TT of
    /// an array of array of Integer and a TArray&lt;TArray&lt;Integer&gt;&gt;; array of Integer twice, in TA := AA of a
    /// TArray&lt;array of Integer&gt;); NativeInt and Int64, NativeUInt and UInt64 (IsWin64Identical), one type to it on Win64,
    /// so that TArray&lt;NativeInt&gt; is TArray&lt;Int64&gt; (TO-DO-PAS "Native Pascal: TArray&lt;NativeInt&gt; as
    /// TArray&lt;Int64&gt;, as dcc64's"; the lowering's Convert between HNIR's nint[] and i64[], the same array), not a type
    /// declared as one (TArray&lt;TN&gt; of TN = type NativeInt).
    /// </summary>
    static bool SameElementType(TypeSymbol? a, TypeSymbol? b) =>
        SameType(a, b) || IsWin64Identical(a, b)
        || a is not null && b is not null && IsStructuralArray(a) && IsStructuralArray(b) && SameElementType(a.ElementType, b.ElementType);

    /// <summary>A type dcc64 37.0 knows by its structure: an anonymous one, or a generic type's instance.</summary>
    static bool IsStructural(TypeSymbol type) => type.Name.Length == 0 || type.GenericDefinition is not null;

    /// <summary>A dynamic array dcc64 37.0 knows by its structure: an anonymous one, or a generic type's instance (TArray&lt;Integer&gt;, TMy&lt;Integer&gt;).</summary>
    public static bool IsStructuralArray(TypeSymbol type) => type.TypeKind == TypeKind.DynamicArray && IsStructural(type);

    /// <summary>
    /// Whether a type argument given makes the instance made of another, as dcc64 37.0's generic instances do (TO-DO-PAS
    /// "Native Pascal: An Anonymous array of X as TArray&lt;X&gt; in Generic Instances, as dcc64's", its probes): the same type,
    /// or two dynamic arrays it takes as one (as SameDynamicArray does), each anonymous or a generic type's, at least one a
    /// generic type's, of one element type (OneElementType): TBox&lt;array of Integer&gt; is TBox&lt;TArray&lt;Integer&gt;&gt;,
    /// and so is TBox&lt;TMy&lt;Integer&gt;&gt;; not two anonymous ones, each a type of its own (TBox&lt;array of Integer&gt;
    /// written twice is two instances), nor a named one (TInts) or a type copy.
    /// </summary>
    public static bool OneTypeArgument(TypeSymbol given, TypeSymbol made) =>
        given == made || IsStructuralArray(given) && IsStructuralArray(made) && (given.GenericDefinition is not null || made.GenericDefinition is not null)
            && OneElementType(given.ElementType, made.ElementType);

    /// <summary>
    /// Whether an instance's type argument is one with what System's TArray&lt;X&gt; of a given type argument's structure
    /// would be, as OneTypeArgument takes them: where the given one is an anonymous dynamic array or a generic type's, a
    /// dynamic array of either kind of one element type (OneElementType), an anonymous one too; else the same type.
    /// </summary>
    public static bool OneWithSystemArray(TypeSymbol given, TypeSymbol made) =>
        IsStructuralArray(given) ? IsStructuralArray(made) && OneElementType(given.ElementType, made.ElementType) : given == made;

    /// <summary>
    /// Two element types of dynamic arrays one in a generic instance's arguments: one type, or two dynamic arrays each anonymous
    /// or a generic type's, of one element type, two anonymous ones too (SameElementType, but a type parameter only itself, not
    /// another definition's of its name, so that TBox&lt;TArray&lt;T&gt;&gt; in two generic types is two instances).
    /// </summary>
    static bool OneElementType(TypeSymbol? a, TypeSymbol? b) =>
        a == b || a is not null && b is not null && IsStructuralArray(a) && IsStructuralArray(b) && OneElementType(a.ElementType, b.ElementType);

    /// <summary>
    /// A zero-based array of characters, Delphi's null-terminated string under its extended syntax (TO-DO-PAS "Native Pascal:
    /// Zero-Based Character Arrays as Null-Terminated Strings"): an array of one index whose least value is 0 and whose
    /// elements are Char or AnsiChar; its element type's root, which a PChar or a PAnsiChar must point to; null for any
    /// other type, an array from 1 among them, as in Delphi.
    /// </summary>
    public static TypeSymbol? ZeroBasedCharElement(TypeSymbol type)
    {
        var root = Root(type);
        if (root.TypeKind != TypeKind.Array || root.IndexTypes.Count != 1 || root.ElementType is not { } element) return null;
        if (root.IndexTypes[0].Low is not { } low || low != 0m) return null;
        var character = Root(element);
        return character.TypeKind == TypeKind.Char ? character : null;
    }

    /// <summary>
    /// An open array of characters (array of Char, of AnsiChar, of WideChar), which dcc64 37.0 takes as a pointer to its
    /// first character in pointer arithmetic and beside pointers (TO-DO-PAS "Native Pascal: A + 1 of an Open Array of Char
    /// as a Pointer, as dcc64"): its element type's root; null for any other type.
    /// </summary>
    public static TypeSymbol? OpenCharElement(TypeSymbol type) =>
        Root(type) is { TypeKind: TypeKind.OpenArray, ElementType: { } element } && Root(element) is { TypeKind: TypeKind.Char } character ? character : null;

    /// <summary>
    /// An array of characters beside a string or a character in + or a comparison: one of one index (CharArrayElement) or an
    /// open array of characters (OpenCharElement), whose characters dcc64 37.0 takes as a zero-based array's, up to its
    /// first #0 or all of them (TO-DO-PAS "Native Pascal: An Open Array of Characters Beside a String or a Character, as
    /// dcc64", its probes); its element type's root; null for any other type.
    /// </summary>
    public static TypeSymbol? TextArrayElement(TypeSymbol type) => CharArrayElement(type) ?? OpenCharElement(type);

    /// <summary>
    /// An array of characters that a string's operators take beside a string and a string takes, as dcc64 37.0 takes one
    /// (TO-DO-PAS "Native Pascal: Strings Compared With PChars and Character Arrays", "Native Pascal: Character Arrays
    /// Assigned to a String as dcc64"): an array of one index, of any ordinal type, whose
    /// elements are Char or AnsiChar; its element type's root; null for any other type. One whose index starts at 0 is a
    /// null-terminated string, its characters up to its first #0 (ZeroBasedCharElement); another is all its characters.
    /// </summary>
    public static TypeSymbol? CharArrayElement(TypeSymbol type)
    {
        var root = Root(type);
        if (root.TypeKind != TypeKind.Array || root.IndexTypes.Count != 1 || root.ElementType is not { } element) return null;
        if (root.IndexTypes[0].Low is null || root.IndexTypes[0].High is null) return null;
        var character = Root(element);
        return character.TypeKind == TypeKind.Char ? character : null;
    }

    /// <summary>A pointer to a character type (PChar, PWideChar, PAnsiChar): its character type's root; null for any other type.</summary>
    public static TypeSymbol? CharPointerElement(TypeSymbol type) =>
        Root(type) is { TypeKind: TypeKind.Pointer, ElementType: { } target } && Root(target) is { TypeKind: TypeKind.Char } character ? character : null;

    /// <summary>
    /// The static array a pointer points to, which P[I] indexes as P^[I] whatever {$POINTERMATH} says, as dcc64 37.0 indexes
    /// it (PByteArray(P)[I]; TO-DO-PAS "Native Pascal: A Pointer to an Array Indexed as the Array"); null for any other type,
    /// a pointer to a dynamic array, a string or another pointer among them.
    /// </summary>
    public static TypeSymbol? IndexedArray(TypeSymbol? type) =>
        type is not null && Root(type) is { TypeKind: TypeKind.Pointer, ElementType: { } target } && Root(target).TypeKind == TypeKind.Array ? target : null;

    /// <summary>The types Variant converts to and from: ordinal, real and string types.</summary>
    static bool IsSimple(TypeSymbol root) => root.TypeKind is TypeKind.Integer or TypeKind.Real or TypeKind.Boolean or TypeKind.Char
        or TypeKind.String or TypeKind.Enumeration or TypeKind.Variant;

    static bool SameProcedural(TypeSymbol a, TypeSymbol b) =>
        a.IsMethodPointer == b.IsMethodPointer && a.IsReference == b.IsReference && SameDelegateSignature(a.Signature, b.Signature);

    /// <summary>
    /// Whether a procedural type's value is a value of another's signature, as dcc64 37.0 gives one to the other (PI := PN, a
    /// value argument, a result, a field, either way): SameSignature's parameters, their modifiers, and result, and the types
    /// it takes as one on Win64 (PassesAlike): NativeInt as Int64 and NativeUInt as UInt64, a dynamic array's or an open
    /// array's element too (TO-DO-PAS "Native Pascal: A Procedural Value Assigned to a Variable of NativeInt's Other Type",
    /// its probes), which the lowering gives as the same delegate (Lowerer.Procedural.cs' ProceduralConversion). Not a var
    /// argument's type, which dcc64 takes only as itself (E2033), nor a generic class's instances of them, which npas keeps
    /// apart (TBox&lt;NativeInt&gt; and TBox&lt;Int64&gt;, E2010; the Language Reference's section 16, item 32).
    /// </summary>
    static bool SameDelegateSignature(RoutineSymbol? a, RoutineSymbol? b)
    {
        if (a is null || b is null) return a == b;
        if (a.Parameters.Count != b.Parameters.Count || a.Arity != b.Arity) return false;
        for (int i = 0; i < a.Parameters.Count; i++)
        {
            var x = a.Parameters[i];
            var y = b.Parameters[i];
            bool constX = x.Modifier is ParameterModifier.Const or ParameterModifier.ConstRef;
            bool constY = y.Modifier is ParameterModifier.Const or ParameterModifier.ConstRef;
            if (x.Modifier != y.Modifier && !(constX && constY) || !PassesAlike(x.Type, y.Type)) return false;
        }
        return PassesAlike(a.ReturnType, b.ReturnType);
    }

    /// <summary>
    /// Two types of procedural types' parameters or results dcc64 37.0 takes as one (SameDelegateSignature): one type
    /// (SameType); NativeInt and Int64, NativeUInt and UInt64 (IsWin64Identical); two dynamic arrays it takes as one
    /// (SameDynamicArray: TArray&lt;NativeInt&gt; and TArray&lt;Int64&gt;, nested ones, TArray&lt;Integer&gt; and a generic
    /// type's TMy&lt;Integer&gt;); two open arrays of such elements. HNIR's DelegateType.PassesAlike takes their delegates' as
    /// one, but an open array's, whose elements' addresses it keeps apart (Lowerer.Procedural.cs' Win64Delegates).
    /// </summary>
    internal static bool PassesAlike(TypeSymbol? a, TypeSymbol? b) =>
        SameType(a, b) || IsWin64Identical(a, b) || a is not null && b is not null
            && (SameDynamicArray(a, b) || a.TypeKind == TypeKind.OpenArray && b.TypeKind == TypeKind.OpenArray && PassesAlike(a.ElementType, b.ElementType));

    /// <summary>Whether two routines have the same parameters (modifiers and types) and result: an implementation's and its declaration's.</summary>
    public static bool SameSignature(RoutineSymbol? a, RoutineSymbol? b) => SameSignature(a, b, false);

    /// <summary>
    /// Whether two overloads of one name are one routine to dcc64 37.0, which refuses the second (E2004, a method E2252):
    /// SameSignature's parameters and result, NativeInt taken as Int64 and NativeUInt as UInt64 wherever they stand
    /// (IsWin64Identical), an open array's, a dynamic array's or a generic instance's element too, as dcc64 37.0 takes them on
    /// Win64 (TO-DO-PAS "Native Pascal: NativeInt as Int64 for var Parameters, Arrays and Overloads, as dcc64's": P(Int64)
    /// and P(NativeInt), P(TArray&lt;Int64&gt;) and P(TArray&lt;NativeInt&gt;) E2004 at the second), though a PInt64 and a
    /// PNativeInt, and a type declared as one (type NativeInt), are types of their own to it.
    /// </summary>
    public static bool SameOverload(RoutineSymbol a, RoutineSymbol b) => SameSignature(a, b, true);

    /// <summary>
    /// Whether two overloads of one name have one key to dcc64 37.0, by which it refuses the second and finds the declaration
    /// an implementation implements (TO-DO-PAS "Native Pascal: Overload Declaration Errors as dcc64 Reports Them", its probes):
    /// SameOverload's parameters' types whatever the results (function F: Int64 and function F: Byte, procedure M and function
    /// M) and whatever the parameters' modifiers (P(A: Integer), P(const A: Integer) and P(var A: Integer) E2252, E2004 for
    /// routines; TO-DO-PAS "Native Pascal: E2037 for an Implementation's Parameter Names Other Than Its Declaration's", its
    /// probes), a conversion operator's (Implicit, Explicit) result too, as its key holds it.
    /// </summary>
    public static bool SameOverloadKey(RoutineSymbol a, RoutineSymbol b) =>
        IsConversionOperator(a) || IsConversionOperator(b) ? SameOverload(a, b) : SameParameters(a, b, true, false);

    /// <summary>Whether a routine is a conversion operator, class operator Implicit or Explicit.</summary>
    public static bool IsConversionOperator(RoutineSymbol routine) =>
        routine.RoutineKind == RoutineKind.Operator && (string.Equals(routine.Name, "Implicit", StringComparison.OrdinalIgnoreCase)
            || string.Equals(routine.Name, "Explicit", StringComparison.OrdinalIgnoreCase));

    static bool SameSignature(RoutineSymbol? a, RoutineSymbol? b, bool win64)
    {
        if (a is null || b is null) return a == b;
        return SameParameters(a, b, win64, true) && SameType(a.ReturnType, b.ReturnType, win64, a, b);
    }

    /// <summary>
    /// Whether two routines have the same type parameters' count and parameters: types, their own type parameters by their
    /// places (SameType), and where <paramref name="modifiers"/> is set modifiers (const and constref one).
    /// </summary>
    static bool SameParameters(RoutineSymbol a, RoutineSymbol b, bool win64, bool modifiers)
    {
        if (a.Parameters.Count != b.Parameters.Count || a.Arity != b.Arity) return false;
        for (int i = 0; i < a.Parameters.Count; i++)
        {
            var x = a.Parameters[i];
            var y = b.Parameters[i];
            bool constX = x.Modifier is ParameterModifier.Const or ParameterModifier.ConstRef;
            bool constY = y.Modifier is ParameterModifier.Const or ParameterModifier.ConstRef;
            if (modifiers && x.Modifier != y.Modifier && !(constX && constY)) return false;
            if (!SameType(x.Type, y.Type, win64, a, b)) return false;
        }
        return true;
    }

    /// <summary>
    /// Whether two types are the same as a heading compares them: one symbol, the same anonymous array of one element type, or an
    /// anonymous pointer or static array type and the one inference made of it.
    /// </summary>
    public static bool SameType(TypeSymbol? a, TypeSymbol? b) => SameType(a, b, false);

    /// <summary>
    /// SameType, NativeInt as Int64 and NativeUInt as UInt64 wherever they stand, as SameOverload compares a parameter's and a
    /// result's (a routine's result of TArray&lt;NativeInt&gt; given to a procedural type's of TArray&lt;Int64&gt;; TO-DO-PAS "Native
    /// Pascal: A Routine Given to a Procedural Type That Names NativeInt's Other Type").
    /// </summary>
    public static bool SameOverloadType(TypeSymbol? a, TypeSymbol? b) => SameType(a, b, true);

    /// <summary>
    /// SameType, and where <paramref name="win64"/> is set NativeInt as Int64 and NativeUInt as UInt64 (IsWin64Identical), an
    /// element's and a type argument's too; two type parameters of two routines' own (<paramref name="left"/>'s and
    /// <paramref name="right"/>'s, a generic method's declaration and its implementation, M&lt;U&gt;(X: U) of M&lt;T&gt;(X:
    /// T), as dcc64 37.0 finds it) by their places, others by their names.
    /// </summary>
    static bool SameType(TypeSymbol? a, TypeSymbol? b, bool win64, RoutineSymbol? left = null, RoutineSymbol? right = null)
    {
        if (a == b) return true;
        if (a is null || b is null) return false;
        if (a.TypeKind == TypeKind.Error || b.TypeKind == TypeKind.Error) return true;
        if (win64 && IsWin64Identical(a, b)) return true;
        if (a.TypeKind == TypeKind.TypeParameter && b.TypeKind == TypeKind.TypeParameter)
            return left is not null && right is not null && left.TypeParameters.IndexOf(a) is >= 0 and var place && right.TypeParameters.IndexOf(b) >= 0
                ? place == right.TypeParameters.IndexOf(b) : string.Equals(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        // A pointer or static array type inference made of an anonymous one (Binder.InferredPointer, InferredArray), and that
        // one, as dcc64 37.0 passes the argument's variable to the instance's var parameter (Change(Q) of Change<T>(var X: T)).
        if (a.InferredFrom is { } made && (made == b || made == b.InferredFrom) || b.InferredFrom == a) return true;
        // A generic type's instances for the same arguments (a generic method's heading names its own type parameters again).
        if (a.GenericDefinition is { } definition && definition == b.GenericDefinition)
            return a.TypeArguments.Count == b.TypeArguments.Count
                && a.TypeArguments.Zip(b.TypeArguments).All(pair => SameType(pair.First, pair.Second, win64, left, right));
        if (a.Name.Length == 0 && b.Name.Length == 0 && a.TypeKind == b.TypeKind)
            return a.TypeKind is TypeKind.OpenArray or TypeKind.DynamicArray or TypeKind.ArrayOfConst && SameType(a.ElementType, b.ElementType, win64, left, right);
        return false;
    }

    /// <summary>
    /// Whether two types are one to dcc64 37.0 on Win64, where System's NativeInt is Int64 and NativeUInt UInt64 (TO-DO-PAS
    /// "Native Pascal: NativeInt as Int64 for var Parameters, Arrays and Overloads, as dcc64's", its probes): the same type, or
    /// NativeInt (IntPtr) and Int64, or NativeUInt (UIntPtr) and UInt64; not a type declared as one of them (type NativeInt),
    /// a type of its own to dcc64 too, nor an array or a generic instance of them (SameOverload's). npas lowers NativeInt
    /// to HNIR's nint and Int64 to i64 (Lowerer.Types.cs' NativeInteger), so that where they meet as one the lowering
    /// converts their places' addresses (Lowerer.Objects.cs' Win64Place, Lowerer.OpenArrays.cs' OpenArgument).
    /// </summary>
    public static bool IsWin64Identical(TypeSymbol? a, TypeSymbol? b) =>
        a == b || a is not null && b is not null && Win64Integer(a) is { } x && x == Win64Integer(b);

    /// <summary>System's native-width signed and unsigned integer identity ("Int64"/"UInt64" on 64-bit, "Integer"/"Cardinal" on 32-bit); null for another type.</summary>
    static string? Win64Integer(TypeSymbol type) => type.Container is UnitSymbol { Name: "System" } unit
        ? (unit.PointerSize == 4
            ? type.Name switch { "Integer" or "NativeInt" => "Integer", "Cardinal" or "NativeUInt" => "Cardinal", _ => null }
            : type.Name switch { "Int64" or "NativeInt" => "Int64", "UInt64" or "NativeUInt" => "UInt64", _ => null })
        : null;

    /// <summary>
    /// A type's name as dcc64 37.0 gives it in E2010 and E2014 (TO-DO-PAS "Native Pascal: NativeInt, NativeUInt and PChar
    /// Named as dcc64 Names Them"): System's NativeInt, NativeUInt and PChar, which are Int64, UInt64 and PWideChar on Win64,
    /// by those names (an alias of them too: IntPtr, UIntPtr, PWideChar), an open array's of them too ('array of Int64');
    /// a type without a name as dcc64 names it (TO-DO-PAS "Native Pascal: Unnamed Types Named in E2010 as dcc64 Names Them"):
    /// a typed pointer 'Pointer', whatever it points to; a short string 'ShortString'; a dynamic or an open array 'array
    /// of' its element's name, a static array 'array[0..1] of' it for each dimension (StaticArrayName); a procedural type
    /// 'Procedure', a function's too, a method pointer 'Procedure of object'; an enumeration or a record ':' and its number
    /// (AnonymousName), a class or an interface too (E2058's; TO-DO-PAS "Native Pascal: E2058 for a Class or Interface as an
    /// Anonymous Variable Type"); a typed file 'Text'. Any other type as DisplayName names it,
    /// which the lowering's names keep (TypeInfo, the .nlib files), but a generic type's instance with its arguments' Win64
    /// names ('TArray&lt;Int64&gt;' of a TArray&lt;NativeInt&gt;; NamedTypeName). A type another unit than System and the one the binder
    /// reads declares after that unit's name ('U9.TRec', 'U8.:3', 'U8.:TB.:1', 'array of U8.:5'; UnitPrefix).
    /// </summary>
    public static string MessageName(TypeSymbol type) => MessageName(type, false, false);

    /// <summary>
    /// A parameter's or a result's type as dcc64 37.0 names it in an E2251's related methods' lines (E2494; TO-DO-PAS "Native
    /// Pascal: E2494 Lines and W1057 or W1058 Beside E2251", its probes): as MessageName names it, another unit's after the
    /// unit's name ('P4U.TArr'), but System's PChar by its own name, and a parameter's NativeInt and NativeUInt too (a
    /// result's 'Int64' and 'UInt64'); an array of const 'array of const'.
    /// </summary>
    public static string SignatureName(TypeSymbol type, bool result)
    {
        if (type.TypeKind == TypeKind.ArrayOfConst) return "array of const";
        if (type.Container is UnitSymbol { Name: "System" } && (type.Name == "PChar" || !result && type.Name is "NativeInt" or "NativeUInt"))
            return type.Name;
        return MessageName(type);
    }

    /// <summary>
    /// A type's name as dcc64 37.0 gives it in E2014 (TO-DO-PAS "Native Pascal: Local Types Qualified in E2014"): as
    /// MessageName gives it, but a type declared in a routine after the routine's path ('P4.Local.TLR', 'TC.Meth.TML';
    /// RoutinePath), one of no name its routine numbers so too ('P8.Loc.:1'), a type declared in a class or a record after
    /// that type's name ('TC.TN'), and an element type so ('array of P4.Local.TLR'). A type of the program's or a unit's
    /// is named as MessageName names it ('TG', ':1'), another unit's too but without the unit's name ('TRec', ':3').
    /// </summary>
    public static string StatementName(TypeSymbol type) => MessageName(type, true, true);

    /// <summary>
    /// A type's name as dcc64 37.0 gives it in E2033, after "must be identical:" (TO-DO-PAS "Native Pascal: E2033 Naming the
    /// Two Types", its probes): as E2014 names it (StatementName: another unit's type without the unit's name, 'TURec',
    /// 'TUC.TUN', ':2'; a routine's local type after the routine's path, 'P.Local.TLR', ':TC.:1'), but a subrange of no name
    /// as dcc64 names it there (SubrangeName).
    /// </summary>
    public static string VarParameterName(TypeSymbol type) =>
        type is { TypeKind: TypeKind.Subrange, Name.Length: 0 } && SubrangeName(type) is { } subrange ? subrange : StatementName(type);

    /// <summary>
    /// A subrange of no name as dcc64 37.0 names it in E2033 (VarParameterName, its probes): of integers 'signed N-bit integer'
    /// for -2^(N-1)..2^(N-1)-1 and 0..2^(N-1)-1 (N 8, 16 or 32; 64 for the whole range only), 'unsigned N-bit integer' for
    /// 0..2^N-1 (N 8, 16 or 32), else its bounds ('1..100000'); of an enumeration its least member's name twice and the
    /// enumeration's ('eB..eB of TEnum' of eB..eD); of Boolean 'Boolean' for False..True, else its bounds' ordinals and 'of
    /// Boolean' ('1..1 of Boolean'); of characters its bounds' ordinals and 'of Char' where its least is #128 to #255, else 'of
    /// AnsiChar' ('97..122 of AnsiChar' of 'a'..'z'), but 'AnsiChar' for #0..#65535; null for another.
    /// </summary>
    static string? SubrangeName(TypeSymbol type)
    {
        if (type is not { BaseType: { } host, Low: { } low, High: { } high }) return null;
        switch (Root(host).TypeKind)
        {
            case TypeKind.Integer:
                foreach (var bits in new[] { 8, 16, 32 })
                {
                    decimal half = (decimal)Math.Pow(2, bits - 1);
                    if ((low == -half || low == 0) && high == half - 1) return $"signed {bits}-bit integer";
                    if (low == 0 && high == 2 * half - 1) return $"unsigned {bits}-bit integer";
                }
                return low == long.MinValue && high == long.MaxValue ? "signed 64-bit integer" : $"{low}..{high}";
            case TypeKind.Enumeration when Root(host).EnumMembers.FirstOrDefault(m => m.Value is long ordinal && ordinal == low) is { } least:
                return $"{least.Name}..{least.Name} of {VarParameterName(host)}";
            case TypeKind.Boolean:
                return low == 0 && high == 1 ? "Boolean" : $"{low}..{high} of Boolean";
            case TypeKind.Char:
                return low == 0 && high == 65535 ? "AnsiChar" : $"{low}..{high} of {(low >= 128 && low <= 255 ? "Char" : "AnsiChar")}";
        }
        return null;
    }

    /// <summary>
    /// The unit or program the binder reads (Binder.BindInterface, BindImplementation, BindProgram), whose own types E2010
    /// names without its name (UnitPrefix); null where none is read. One for each thread, as a compilation runs on one.
    /// </summary>
    [ThreadStatic] internal static UnitSymbol? MessageUnit;

    /// <summary>
    /// The unit's name and '.' that E2010 puts before a type of another unit than System and the one the binder reads
    /// (MessageUnit), as dcc64 37.0 names it (TO-DO-PAS "Native Pascal: Another Unit's Unnamed Type Named as dcc64", its
    /// probes: 'U9.TRec', 'System.Classes.TList', 'U8.:3' of a type of no name, 'U8.:TB.:1' of one a record holds): a type
    /// the unit declares, or one of no name in a type it declares; none for a generic type's instance ('TList<Integer>'),
    /// a type parameter, a type a class or a routine declares, and where the binder reads no unit.
    /// </summary>
    static string UnitPrefix(TypeSymbol type)
    {
        if (MessageUnit is not { } current || type.GenericDefinition is not null || type.TypeKind == TypeKind.TypeParameter) return "";
        if (type.Name.Length > 0 && type.Container is not UnitSymbol) return "";
        return type.Unit is { Name: not "System" } unit && unit != current ? unit.Name + "." : "";
    }

    /// <summary>MessageName's (statement false) and StatementName's (statement true) name of a type, without UnitPrefix's where unqualified (a type of no name's owner, ':TB.:1').</summary>
    static string MessageName(TypeSymbol type, bool statement, bool unqualified)
    {
        if (Win64Name(type) is { } win64) return win64;
        // The binder's type of no name in error ("?", an undeclared type's name's) as dcc64 37.0 names it (E2033 'erroneous type
        // and Integer', E2010 'array of erroneous type'; TO-DO-PAS "Native Pascal: E2033 Naming 'erroneous type' for a
        // Parameter of an Undeclared Type", its probes).
        if (type is { TypeKind: TypeKind.Error, Name: "?" }) return "erroneous type";
        if (type.Name.Length == 0)
        {
            // A dynamic or a static array's element is named after its unit only where the array is another unit's, as dcc64
            // 37.0 names it (TO-DO-PAS "Native Pascal: Nested Types Named After Their Outer Class in E2010", its probes:
            // 'array of TList' and 'array of TUC.TUN' of the program's, 'array of System.Classes.TList' and 'array of
            // U4.TUC.TUN' of another unit's variable); an open array's always (a routine's path in E2014, 'Ov(array of
            // U9.TRec)').
            bool elementUnqualified = unqualified || UnitPrefix(type).Length == 0;
            switch (type.TypeKind)
            {
                // A generic instance's anonymous pointer to its type argument by its definition's name ('^T' of a TBox<Integer>'s
                // field), as dcc64 37.0 names it (TO-DO-PAS "Native Pascal: E2010 for a Value Given to a Generic Instance's
                // Field of a Pointer to Its Type Parameter").
                case TypeKind.Pointer when type.SubstitutedFrom is { TypeKind: TypeKind.Pointer } original:
                    return DisplayName(original);
                case TypeKind.Pointer when type.ElementType is not null:
                    return "Pointer";
                case TypeKind.String when type.MaxLength is not null:
                    return "ShortString";
                case TypeKind.OpenArray when type.ElementType is { } element:
                    return "array of " + MessageName(element, statement, unqualified);
                case TypeKind.DynamicArray when type.ElementType is { } element:
                    return "array of " + MessageName(element, statement, elementUnqualified);
                case TypeKind.Array when type.IndexTypes.Count > 0 && type.ElementType is { } element:
                    return StaticArrayName(type.IndexTypes, 0, element, statement, elementUnqualified);
                case TypeKind.Procedural:
                    return type.IsMethodPointer ? "Procedure of object" : "Procedure";
                // A typed file of no name ('file of Integer') as dcc64 37.0 names it in E2010, E2014 and E2033, 'Text' (TO-DO-PAS
                // "Native Pascal: A Statement After a Call Ended at a Semicolon, and Item 38's Older Cases, as dcc64", its
                // probes: Move(B, B, F) E2010 'Int64' and 'Text', J := A of an array of file of Byte 'array of Text').
                case TypeKind.File:
                    return "Text";
                case TypeKind.Enumeration or TypeKind.Record or TypeKind.Class or TypeKind.Interface when type.AnonymousNumber is { } number:
                    return (unqualified ? "" : UnitPrefix(type)) + AnonymousName(type, number, statement);
                // A class's name as a value, its class's name as a type's is ('class of TC.TK', 'class of U3.TUK').
                case TypeKind.ClassReference when !statement && type.ElementType is { } referenced:
                    return "class of " + MessageName(referenced, false, unqualified);
            }
            return DisplayName(type);
        }
        if (statement && type.TypeKind != TypeKind.TypeParameter) return QualifiedTypeName(type);
        // An enumeration, a subrange or a set a generic type declares, each instance's its own (Binder.ParametersOf): the
        // definition's after the generic type's name with its type parameters ('TDuo<T>.TKind'), an instance's set after its outer
        // instance's name with its type arguments' units ('TDuo<System.Integer>.TKinds'), as dcc64 37.0 names them in E2010
        // (TO-DO-PAS "Native Pascal: TypeInfo of a Generic Record's Own Enumeration, and Its Instances' Nested Types Told Apart,
        // as dcc64", its probes).
        if (type.TypeKind is TypeKind.Enumeration or TypeKind.Subrange or TypeKind.Set
            && type.Container is TypeSymbol { TypeParameters.Count: > 0, GenericDefinition: null } generic)
            return generic.Name + "<" + string.Join(",", generic.TypeParameters.Select(parameter => parameter.Name)) + ">." + type.Name;
        if (type is { TypeKind: TypeKind.Set, GenericDefinition: { } nestedSet }
            && type.Container is TypeSymbol { GenericDefinition: { } outerDefinition } outerInstance)
        {
            var arguments = outerInstance.TypeArguments.Select(argument => (argument.Unit?.Name ?? "System") + "." + NamedTypeName(argument));
            return outerDefinition.Name + "<" + string.Join(",", arguments) + ">." + nestedSet.Name;
        }
        // A type a class or a record declares after that type's name, as E2014's (QualifiedTypeName), and so another unit's
        // after the unit's name ('TC.TN', 'TC.TInner.TDeep', 'U3.TUC.TUN'; TO-DO-PAS "Native Pascal: Nested Types Named
        // After Their Outer Class in E2010").
        if (type.TypeKind != TypeKind.TypeParameter && type.Container is TypeSymbol outer && IsPlainOuter(outer))
            return MessageName(outer, false, unqualified) + "." + NamedTypeName(type);
        return (unqualified ? "" : UnitPrefix(type)) + NamedTypeName(type);
    }

    /// <summary>System's NativeInt, NativeUInt and PChar by the types they are on the target, Int64/UInt64 (64-bit) or Integer/Cardinal (32-bit) and PWideChar; null for another type.</summary>
    static string? Win64Name(TypeSymbol type) => type.Container is UnitSymbol { Name: "System" } unit
        ? type.Name switch
        {
            "NativeInt" => unit.PointerSize == 4 ? "Integer" : "Int64",
            "NativeUInt" => unit.PointerSize == 4 ? "Cardinal" : "UInt64",
            "PChar" => "PWideChar",
            _ => null,
        }
        : null;

    /// <summary>
    /// A named type's own name in E2010 and E2014: a generic type's instance's with its type arguments named as dcc64 37.0
    /// names them, System's NativeInt, NativeUInt and PChar by the types they are on Win64, however deep ('TArray&lt;Int64&gt;',
    /// 'TDictionary&lt;string,Int64&gt;', 'TArray&lt;TArray&lt;Int64&gt;&gt;', 'TArray&lt;PWideChar&gt;', a nested type's
    /// 'TG&lt;Int64&gt;.TGN'; Win64Name; TO-DO-PAS "Native Pascal: E2010 Naming a TArray&lt;NativeInt&gt; as dcc64's
    /// TArray&lt;Int64&gt;", its probes), 'TBox&lt;Int64&gt;' too, though npas keeps TBox&lt;NativeInt&gt; an instance of its
    /// own (the Language Reference's section 16, item 32), each other argument as the instance's name has it (DisplayName,
    /// Binder.Construct); any other type as DisplayName names it, which the lowering's names keep (TypeInfo, the .nlib files).
    /// </summary>
    static string NamedTypeName(TypeSymbol type)
    {
        if (type.GenericDefinition is not { } definition) return DisplayName(type);
        if (definition.Arity == 0 && type.Container is TypeSymbol { GenericDefinition: not null } outer) return NamedTypeName(outer) + "." + definition.Name;
        return definition.Name + "<" + string.Join(",", type.TypeArguments.Select(argument => Win64Name(argument) ?? NamedTypeName(argument))) + ">";
    }

    /// <summary>
    /// An enumeration's or a record's name where it has none of its own, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal:
    /// Unnamed Enumerations and Records Named as dcc64"): ':' and the digits of its number in its scope (Binder.NumberAnonymous)
    /// from the last (':2', ':01' for 10, ':21' for 12), after ':', the name of the record, object type or class it is a
    /// field's type of or a method's local of, a routine's nested in a method too (NumberingType), and '.' (':TB.:1',
    /// '::31.:1' in a record of no name numbered 13). In E2014 (statement) that type is named after the types it is
    /// declared in (':TC.TN.:1'), and a routine's local after the routine's path ('P8.Loc.:1'; TO-DO-PAS "Native Pascal:
    /// Local Types Qualified in E2014").
    /// </summary>
    static string AnonymousName(TypeSymbol type, int number, bool statement)
    {
        var digits = "";
        for (; number > 0; number /= 10) digits += (char)('0' + number % 10);
        if (NumberingType(type.Container) is { } owner) return ":" + (statement ? NestedName(owner, false) : MessageName(owner, false, true)) + ".:" + digits;
        return statement && type.Container is RoutineSymbol routine ? RoutinePath(routine) + ".:" + digits : ":" + digits;
    }

    /// <summary>
    /// The record, object type or class whose numbering a type of no name of its own takes, as dcc64 37.0 numbers it
    /// (Binder.NumberAnonymous): the type it is declared in, or the type of the method it is a local of, or of the method a
    /// routine it is a local of is nested in, however deep ('::TR.:2' of a routine's nested in TR.RM; TO-DO-PAS "Native
    /// Pascal: Local Types Qualified in E2014"); null for another, a routine's outside methods and a unit's.
    /// </summary>
    internal static TypeSymbol? NumberingType(Symbol? container)
    {
        if (container is TypeSymbol type) return type;
        for (var routine = container as RoutineSymbol; routine is not null; routine = routine.Container as RoutineSymbol)
            if (routine.Container is TypeSymbol owner) return owner;
        return null;
    }

    /// <summary>
    /// A named type's name in E2014 (StatementName), as dcc64 37.0 gives it: after its routine's path where a routine
    /// declares it ('P4.Local.TLR'), after the name of the class or record that declares it ('TC.TN'), else its own.
    /// </summary>
    static string QualifiedTypeName(TypeSymbol type) =>
        type.Container is RoutineSymbol routine ? RoutinePath(routine) + "." + DisplayName(type)
        : type.Container is TypeSymbol outer && IsPlainOuter(outer) ? QualifiedTypeName(outer) + "." + NamedTypeName(type)
        : NamedTypeName(type);

    /// <summary>
    /// A type's name after the names of the classes and records it is declared in, as dcc64 37.0 names a method's type in
    /// E2014 ('TC.TN'; RoutinePath), after UnitPrefix's where qualified (a parameter's type, 'U9.TRec').
    /// </summary>
    static string NestedName(TypeSymbol type, bool qualified) =>
        type.Name.Length > 0 && type.Container is TypeSymbol outer && IsPlainOuter(outer) ? NestedName(outer, qualified) + "." + NamedTypeName(type)
        : MessageName(type, false, !qualified);

    /// <summary>A class or record that is neither generic nor a generic one's instance, whose nested types dcc64's E2014 names after it.</summary>
    static bool IsPlainOuter(TypeSymbol outer) => outer.Name.Length > 0 && outer.TypeParameters.Count == 0 && outer.GenericDefinition is null;

    /// <summary>
    /// A routine's path as dcc64 37.0 gives it before its local types' names in E2014 (StatementName; TO-DO-PAS "Native
    /// Pascal: Local Types Qualified in E2014"): its unit's or program's name, or its method's type ('TC.TN', no unit), or the
    /// path of the routine it is nested in, then its name; a routine declared overload, its implementation too, with its
    /// parameters' types in parentheses, without spaces ('P3.Ov2(Integer,string,array of Integer,TG,Pointer)', 'P3.Ov2()',
    /// 'TC.OM(Integer)'), an untyped parameter 'procedure, untyped pointer or untyped parameter', a type of another unit's
    /// after the unit's name, as E2010 names it ('P11.Ov(U9.TRec,System.Classes.TList)').
    /// </summary>
    static string RoutinePath(RoutineSymbol routine)
    {
        var name = routine.Name;
        if (routine.IsOverload)
        {
            name += "(";
            bool first = true;
            foreach (var parameter in routine.Parameters)
            {
                if (!first) name += ",";
                first = false;
                name += parameter.Type is { } type ? NestedName(type, true) : "procedure, untyped pointer or untyped parameter";
            }
            name += ")";
        }
        return routine.Container switch
        {
            RoutineSymbol outer => RoutinePath(outer) + "." + name,
            TypeSymbol type => NestedName(type, false) + "." + name,
            UnitSymbol unit => unit.Name + "." + name,
            _ => name,
        };
    }

    /// <summary>
    /// A static array without a name from one of its dimensions on, as dcc64 37.0 names it: 'array[L..H] of' the rest, the
    /// bounds the index type's ordinals' low 32 bits, signed ('array[97..122] of Integer' of array['a'..'z'], 'array[-2..-1]'
    /// of array[4294967294..4294967295]), 'array of' the rest where the high bound is below 0 (array[-2..-1] of Byte is
    /// 'array of Byte'); a dimension after another, or an array element, 'array[0..1] of array[0..2] of Integer'; its
    /// element named as E2014 names it there (statement, StatementName).
    /// </summary>
    static string StaticArrayName(List<TypeSymbol> indexes, int at, TypeSymbol element, bool statement, bool unqualified)
    {
        var rest = at + 1 < indexes.Count ? StaticArrayName(indexes, at + 1, element, statement, unqualified) : MessageName(element, statement, unqualified);
        if (indexes[at] is not { Low: { } low, High: { } high } || high < 0) return "array of " + rest;
        return "array[" + Low32(low) + ".." + Low32(high) + "] of " + rest;

        static int Low32(decimal value) => unchecked((int)(value < 0 ? (ulong)(long)value : (ulong)value));
    }

    /// <summary>A type's name in a message, as DCC writes it: its declared name, or what an anonymous type is.</summary>
    public static string DisplayName(TypeSymbol type)
    {
        // nil's type as dcc64 37.0 names it, E2010 Incompatible types: 'string' and 'Pointer' (TO-DO-PAS "Native Pascal: nil's
        // Type Named Pointer in E2010").
        if (type.TypeKind == TypeKind.Nil) return "Pointer";
        if (type.Name.Length > 0) return type.Name;
        return type.TypeKind switch
        {
            TypeKind.String when type.MaxLength is { } length => $"string[{length}]",
            // A named enumeration's subrange of no name as an anonymous one's, 'Enumeration', as dcc64 37.0 names it (TO-DO-PAS
            // "Native Pascal: A Record Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64",
            // its probes: J: eA..eB of a TE, J := 'a').
            TypeKind.Subrange when type.BaseType is { } host =>
                Root(host).TypeKind == TypeKind.Enumeration ? "Enumeration" : DisplayName(host),
            TypeKind.Set => "Set",
            // An open array parameter's type, an array of const's too, as dcc64 37.0 names it in E2010: 'array of Integer',
            // 'array of TVarRec' (TO-DO-PAS "Native Pascal: A Single Value Given to an Open Array Parameter").
            // A dynamic array type without a name too (Insert('a', D, 0) of a D: array of Integer is E2010 'Char' and 'array
            // of Integer'; TO-DO-PAS "Native Pascal: A System Routine's Arguments Checked Past One in Error").
            TypeKind.OpenArray or TypeKind.ArrayOfConst or TypeKind.DynamicArray when type.ElementType is { } element => "array of " + DisplayName(element),
            TypeKind.Array or TypeKind.DynamicArray or TypeKind.OpenArray => "Array",
            TypeKind.Record => "Record",
            TypeKind.Enumeration => "Enumeration",
            TypeKind.Pointer => type.ElementType is { } target ? "^" + DisplayName(target) : "Pointer",
            TypeKind.Procedural => type.Signature?.RoutineKind == RoutineKind.Function ? "Function" : "Procedure",
            TypeKind.ClassReference => "class of " + (type.ElementType is { } c ? DisplayName(c) : "?"),
            _ => type.TypeKind.ToString(),
        };
    }
}

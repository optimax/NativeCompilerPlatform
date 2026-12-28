// Conversions between types (TO-DO-PAS "Native Pascal: Expressions, Overloads and Conversions"): whether a value of one
// type converts to another implicitly (assignment compatibility, TypeRelations.IsAssignable) or only by a typecast, and
// for an implicit one its cost, by which overload resolution ranks candidates as dcc64 37.0 ranks them: the identical
// type first; then a subrange's or distinct type's host; an integer to a type of its size and sign (a subrange taken by
// its own size and sign, one of 4 or 8 bytes within an Integer's or an Int64's bounds signed), then to one that holds all
// its values, the smallest first and a signed one before an unsigned one, then to a real (an integer constant the binder
// ranks by its value); a real widened, the smallest first; a character to the other character type, then to a string; a
// string to one of its characters' size; a class to its nearest ancestor first, to an interface it implements after its
// ancestors; a class reference to its nearest ancestor's first, then to an untyped pointer as an object; then a value to
// a Variant (VariantCost), a Variant's value to an interface; then a conversion that loses values (LossyRank: an integer
// narrowed, the largest first; a real narrowed or to or from a Currency or a Comp, the largest first; UTF-16 text to
// bytes, a long string to a short one), a Variant's value to another type and a typed pointer to a class reference among
// them; then an interface's value to an untyped pointer; then an integer constant beyond the type
// (IntegerConstantBeyondCost). CompareCosts says which two costs dcc64 does not rank against each other, CostClass and
// KeepsRepresentation the classes the binder's Beats ranks overloads by first. A record's Implicit and Explicit
// operators are chosen here as dcc64 chooses them (Operator), and ranked among a call's overloads by the binder.
namespace NativePascal.Frontend.Symbols;

public enum ConversionKind { None, Identity, Implicit, Explicit }

/// <summary>A conversion's kind and, for an implicit one, its cost: the lower, the better a match.</summary>
public readonly record struct Conversion(ConversionKind Kind, int Cost)
{
    public static Conversion None => new(ConversionKind.None, int.MaxValue);
    public static Conversion Identity => new(ConversionKind.Identity, 0);
    public static Conversion Explicit => new(ConversionKind.Explicit, int.MaxValue);
    public static Conversion Implicit(int cost) => new(ConversionKind.Implicit, cost);

    public bool IsImplicit => Kind is ConversionKind.Identity or ConversionKind.Implicit;
    public bool Exists => Kind != ConversionKind.None;
}

public static class Conversions
{
    /// <summary>The conversion of a value of type <paramref name="source"/> to type <paramref name="target"/>.</summary>
    public static Conversion Classify(TypeSymbol target, TypeSymbol source)
    {
        // A type inference made of an anonymous static array or pointer (TypeSymbol.InferredFrom) is that one's to the argument; a
        // TArray<NativeInt> a TArray<Int64>, one instance to dcc64 37.0 on Win64 (TypeRelations.IsWin64SameInstance).
        if (target == source || target.InferredFrom == source || TypeRelations.IsWin64SameInstance(target, source)) return Conversion.Identity;
        if (target.TypeKind == TypeKind.Error || source.TypeKind == TypeKind.Error) return Conversion.Identity;
        if (TypeRelations.IsAssignable(target, source)) return Conversion.Implicit(Cost(target, source));
        return IsExplicit(target, source) ? Conversion.Explicit : Conversion.None;
    }

    static int Cost(TypeSymbol target, TypeSymbol source)
    {
        var x = TypeRelations.Root(target);
        var y = TypeRelations.Root(source);
        if (y.TypeKind == TypeKind.Nil) return NilCost(x);
        if (x.TypeKind == TypeKind.Integer && y.TypeKind == TypeKind.Integer) return IntegerCost(target, source);
        // An AnsiString(N) and an AnsiString of another code page, whose root is one, as two byte strings (StringCost).
        if (x == y && TypeRelations.IsByteString(x) && TypeRelations.CodePageOf(target) != TypeRelations.CodePageOf(source))
            return StringCost(target, x, y, 10);
        if (x == y) return 1;
        if (x.TypeKind == TypeKind.Variant) return VariantCost;
        // A Variant's value to an IInterface or an IDispatch before every other type it converts to and a record's operator
        // that takes the Variant, as dcc64 37.0 ranks it (TO-DO-PAS "Native Pascal: Operators Ranked Beside Standard
        // Conversions": V to overloads of IInterface and Integer the first, of IDispatch and such a record the first).
        if (y.TypeKind == TypeKind.Variant)
            return TypeRelations.IsSystemIInterface(x) || TypeLayout.IsDispatch(x) ? VariantCost : VariantCost + LossyRank(x);
        // To C#'s System.Object (TypeRelations.HeldByObject): a class's object under it as to any ancestor, any other value as to a
        // Variant, after every conversion that keeps it what it is (Console.WriteLine(42) Int32's, not Object's).
        if (x.IsValuesRoot && !(y.TypeKind == TypeKind.Class && TypeRelations.DescendsFrom(y, x))) return VariantCost;
        switch (x.TypeKind)
        {
            // An integer of 8 bytes loses values to a real but a Comp (RealLosesValues).
            case TypeKind.Real when y.TypeKind == TypeKind.Integer:
                return IntegerSizeAndSign(source).Size == 8 && x.Name != "Comp" ? VariantCost + LossyRank(x) : IntegerToRealCost + WideningRealRank(x);
            case TypeKind.Real:
                return RealLosesValues(x, y) ? VariantCost + LossyRank(x) : 5 + WideningRealRank(x);
            case TypeKind.Char:
                return (x.Size ?? 2) >= (y.Size ?? 2) ? 5 : 25;
            case TypeKind.String when y.TypeKind is TypeKind.Char or TypeKind.Pointer:
                return StringCost(target, x, y, y.TypeKind == TypeKind.Char ? 40 : 45);
            // An array of characters: a zero-based one to a pointer to its characters first, then any to a string of them, a
            // byte string first for AnsiChar's, by its code page as a byte string's characters rank (ByteStringRank: a
            // UTF8String, then an AnsiString or a RawByteString, then an AnsiString(N)), as dcc64 37.0 ranks them (TO-DO-PAS
            // "Native Pascal: Zero-Based Character Arrays as Null-Terminated Strings", "Native Pascal: Character Arrays
            // Assigned to a String as dcc64", "Native Pascal: Byte String Overload Choices as dcc64's"), an open one as one
            // from 0 (TO-DO-PAS "Native Pascal: An Open Array of Characters Given to a String, as dcc64"), but to a pointer
            // to its characters between the long strings of its characters' size and the other strings (OpenArrayPointerCost).
            case TypeKind.String when y.TypeKind is TypeKind.Array or TypeKind.OpenArray:
                bool byteElement = TypeRelations.TextArrayElement(y)?.Size == 1;
                if (byteElement && TypeRelations.IsByteString(x)) return 44 + ByteStringRank(target);
                return 45 + (TypeRelations.IsByteString(x) == byteElement ? 0 : 4) + StringRank(x);
            case TypeKind.String:
                return StringCost(target, x, y, 10);
            // A class reference to an untyped pointer after every class reference of an ancestor, however far up, as dcc64 37.0
            // ranks them (TO-DO-PAS "Native Pascal: A Class Reference of a Descendant's Class Reference Type"), as an object's
            // below, before a record's operator that takes it and before a conversion that loses values (TO-DO-PAS "Native
            // Pascal: Operators Ranked Beside Standard Conversions": of (Pointer, Integer) and (TClass, Byte) a TBaseClass and an
            // Integer take the first). An interface's value after a Variant and conversions that lose values (an I1 to overloads
            // of Pointer and Variant takes the Variant's, to (Pointer, Integer) and (IInterface, Byte) the second); an object
            // after every class of an ancestor, however far up, and after an interface it implements (the binder's ArgumentClass
            // ranks it after both: of (Pointer, Integer) and (IInterface, Int64) an object and an Integer are E2251), as dcc64
            // 37.0 ranks them, between arguments and between a record's Implicit operators (TO-DO-PAS "Native Pascal: An Object
            // Given to Overloads of Pointer and a Distant Ancestor").
            case TypeKind.Pointer when y.TypeKind == TypeKind.Interface && x.ElementType is null:
                return 260;
            case TypeKind.Pointer when y.TypeKind is TypeKind.Class or TypeKind.ClassReference && x.ElementType is null:
                return ObjectToPointerCost;
            // A typed pointer to a class reference (C := PC, as dcc64 37.0 takes it) as a conversion that loses values, after a
            // record's operator that takes the pointer as it is.
            case TypeKind.ClassReference when y.TypeKind == TypeKind.Pointer && y.ElementType is not null:
                return VariantCost + LossyRank(x);
            case TypeKind.Pointer when y.TypeKind == TypeKind.OpenArray:
                return OpenArrayPointerCost;
            // @X under {$T+} (TypeSymbol.IsTypedAddress) to a pointer to X's type before an untyped one, as dcc64 37.0 ranks them
            // (Take(@I) of overloads of Pointer and PInteger takes PInteger's; TO-DO-PAS "Native Pascal: {$T+} and the Type of @X"),
            // and so a pointer of another type of one target, which goes to it only under {$T+} (TypeRelations.PointsAlike;
            // TO-DO-PAS "Native Pascal: E2010 for Typed Pointers of One Target Declared Apart": Take(X) of a PA = ^Integer).
            case TypeKind.Pointer when x.ElementType is not null && (y.IsTypedAddress || y.ElementType == x.ElementType):
                return 5;
            case TypeKind.Pointer:
                return 10;
            case TypeKind.Class or TypeKind.Interface when y.TypeKind == x.TypeKind:
                return 1 + Distance(y, x);
            case TypeKind.Interface:
                return 50;
            case TypeKind.ClassReference when y.TypeKind == TypeKind.ClassReference && x.ElementType is not null && y.ElementType is not null:
                return 1 + Distance(y.ElementType, x.ElementType);
            default:
                return 50;
        }
    }

    /// <summary>
    /// nil to a type that takes it, as dcc64 37.0 ranks them among overloads (TO-DO-PAS "Native Pascal: Supports of nil"):
    /// an untyped pointer first, then a typed pointer, a procedural type or a method pointer, a class, an interface or a
    /// reference to type, a class reference, a dynamic array; two of one rank tie but where one descends from the other
    /// (NilSpecificity), so that Supports(nil, IFoo) takes SysUtils' overload of a TObject.
    /// </summary>
    static int NilCost(TypeSymbol root) => root.TypeKind switch
    {
        TypeKind.Pointer => root.ElementType is null ? 1 : 2,
        TypeKind.Procedural => root.IsReference ? 5 : 3,
        TypeKind.Class => 4,
        TypeKind.Interface => 5,
        TypeKind.ClassReference => 6,
        _ => 7,
    };

    /// <summary>
    /// Of two parameter types nil costs alike to (NilCost), which dcc64 37.0 prefers: -1 for the first, 1 for the second, 0
    /// for neither. A class, an interface or a class reference that descends from the other is preferred (TObject's
    /// descendant before TObject, IFoo before IInterface, class of TFoo before TClass), a reference to type before
    /// IInterface, which it descends from in Delphi; types neither descends from tie (TFoo and TBar, IFoo and a reference to
    /// type), as do typed pointers, procedural types and method pointers, and dynamic arrays.
    /// </summary>
    public static int NilSpecificity(TypeSymbol first, TypeSymbol second)
    {
        var a = TypeRelations.Root(first);
        var b = TypeRelations.Root(second);
        if (a == b || NilCost(a) != NilCost(b)) return 0;
        if (Descends(a, b)) return -1;
        if (Descends(b, a)) return 1;
        return 0;

        static bool Descends(TypeSymbol type, TypeSymbol ancestor) => (type.TypeKind, ancestor.TypeKind) switch
        {
            (TypeKind.Class, TypeKind.Class) or (TypeKind.Interface, TypeKind.Interface) => TypeRelations.DescendsFrom(type, ancestor),
            (TypeKind.ClassReference, TypeKind.ClassReference) => type.ElementType is { } element && ancestor.ElementType is { } other
                && element != other && TypeRelations.DescendsFrom(element, other),
            (TypeKind.Procedural, TypeKind.Interface) => type.IsReference && ancestor.BaseType is null,
            _ => false,
        };
    }

    /// <summary>
    /// An integer type's value to another integer type, as Delphi's dcc64 ranks them: each type taken by its size and sign
    /// (a subrange by its own, 0..200 as a Byte, -100..40000 and 1..70000 as an Integer, IntegerSizeAndSign); one of the same size and sign as its host is;
    /// then those that hold all its values, the smallest first, a signed one before an unsigned one of its size, and a
    /// UInt64 to one of 4 bytes at most as one that holds them (after an Int64, as dcc64 37.0 ranks it); then those that do
    /// not, which lose values (after a Variant, LossyRank), the largest first, an unsigned one before a signed one of its
    /// size, a SmallInt before a Byte (a Word's or an Integer's value, as dcc64 chooses between overloads and between
    /// Implicit operators from the two).
    /// </summary>
    static int IntegerCost(TypeSymbol target, TypeSymbol source)
    {
        var (targetSize, targetSigned, targetLow, targetHigh) = IntegerShape(target);
        var (sourceSize, sourceSigned, sourceLow, sourceHigh) = IntegerShape(source);
        if (targetSize == sourceSize && targetSigned == sourceSigned) return 1;
        if (targetLow <= sourceLow && targetHigh >= sourceHigh || targetSize == 8 && !targetSigned && sourceSize < 8) return HoldingCost(targetSize, targetSigned);
        return VariantCost + LossyRank(target);
    }

    /// <summary>A type narrowed to, in dcc64's order: the largest first, an unsigned one before a signed one of its size, a SmallInt before a Byte.</summary>
    static int NarrowingRank(int size, bool signed) => (8 - size) + (size == 1 ? 1 : 0) + (signed ? 1 : 0);

    /// <summary>
    /// An integer constant's value to an integer type that does not hold it, which dcc64 37.0 passes cut to the type's size
    /// with W1012 (TO-DO-PAS "Native Pascal: W1012 for an Integer Constant Beyond Every Overload's Range"): after every
    /// other conversion, a Variant's too, the types in the order a narrowing takes them (Random(10000000000) calls
    /// Random(Integer); of overloads of Byte and Word, 70000 takes the Word one, of Integer and Variant the Variant one).
    /// </summary>
    public static int IntegerConstantBeyondCost(TypeSymbol target)
    {
        var (size, signed, _, _) = IntegerShape(target);
        return 300 + NarrowingRank(size, signed);
    }

    /// <summary>
    /// An integer constant's value to an integer type that holds it (the binder's, which knows whether a typecast gave the
    /// constant its type): the smallest type first, a signed one before an unsigned one of its size, as dcc64 ranks them.
    /// </summary>
    public static int IntegerConstantCost(TypeSymbol target)
    {
        var (size, signed, _, _) = IntegerShape(target);
        return HoldingCost(size, signed);
    }

    /// <summary>A type that holds all a value's values: ShortInt 4, Byte 5, SmallInt 6, Word 7, Integer 10 … UInt64 19.</summary>
    static int HoldingCost(int size, bool signed) => 2 + 2 * size + (signed ? 0 : 1);

    /// <summary>An integer type's size, sign and bounds: a subrange's own, another's its root's; its sign as IntegerSizeAndSign gives it.</summary>
    static (int Size, bool Signed, decimal Low, decimal High) IntegerShape(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        decimal low = type.Low ?? root.Low ?? long.MinValue, high = type.High ?? root.High ?? ulong.MaxValue;
        var (size, signed) = IntegerSizeAndSign(type);
        return (size, signed, low, high);
    }

    /// <summary>
    /// An integer type's size and sign as dcc64 37.0 takes it among overloads and in operations (TO-DO-PAS "Native Pascal:
    /// The Types of Integer Operations as dcc64's"): a subrange's own size, signed where its low bound is below 0 or, of 4
    /// or 8 bytes, where its high bound is within an Integer's or an Int64's (1..70000 an Integer, 0..5000000000 an Int64,
    /// 0..200 a Byte, 0..$80000000 a Cardinal); another type's root's.
    /// </summary>
    public static (int Size, bool Signed) IntegerSizeAndSign(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        decimal low = type.Low ?? root.Low ?? long.MinValue, high = type.High ?? root.High ?? ulong.MaxValue;
        int size = TypeLayout.Of(type).Size ?? TypeLayout.Of(root).Size ?? 8;
        return (size, low < 0 || size == 4 && high <= int.MaxValue || size == 8 && high <= long.MaxValue);
    }

    /// <summary>
    /// A value to a Variant, and a conversion that loses values (LossyRank) after it, as dcc64 37.0 ranks conversions among
    /// overloads and a record's operators (TO-DO-PAS "Native Pascal: Overloads of a Variant and a Narrower Real", "Native
    /// Pascal: Overloads of a Variant and a Narrower Integer or String"): every other conversion before it.
    /// </summary>
    const int VariantCost = 100;

    /// <summary>
    /// An object to an untyped pointer (Cost): after every class of an ancestor and every interface, before a Variant; the
    /// binder's ArgumentClass ranks it in a class of its own after an interface's.
    /// </summary>
    public const int ObjectToPointerCost = 90;

    /// <summary>
    /// Whether a real (root <paramref name="y"/>) converted to another (root <paramref name="x"/>) loses values as dcc64 37.0
    /// ranks the conversion, after a Variant among overloads and a record's operators (TO-DO-PAS "Native Pascal: Overloads of
    /// a Variant and a Narrower Real"): one of Single, Real48, Double and Extended to a smaller one (an Extended to a Double
    /// too, though both have 8 bytes on Win64: FloatPrecision), any to a Currency or a Comp, and a Currency or a Comp to any
    /// other; so a Double given to overloads of a Single and a Variant takes the Variant's, a Single the Single's. An integer
    /// of 8 bytes to a real but a Comp loses values too (Cost).
    /// </summary>
    static bool RealLosesValues(TypeSymbol x, TypeSymbol y)
    {
        int target = FloatPrecision(x), source = FloatPrecision(y);
        return target < 0 || source < 0 || target < source;
    }

    /// <summary>
    /// A real an integer or another real converts to without losing values, as dcc64 37.0 ranks them (TO-DO-PAS "Native
    /// Pascal: An Integer Given to Single and Double Overloads"): the smallest first, a Single, a Real48, a Double, an
    /// Extended; a Currency or a Comp (ScaledRealCost) ranks alike with each (an Integer given to overloads of Single and
    /// Double takes the Single one, to overloads of Single and Currency is E2251). A Real ranks as a Double, a type of its
    /// own of that precision (an Integer, a Single or an Extended given to overloads of Real and Double E2251, a Double to
    /// overloads of Real and Single or Extended takes the Real one; TO-DO-PAS "Native Pascal: Real as a Type of Its Own").
    /// </summary>
    static int WideningRealRank(TypeSymbol real) => real.Name switch
    {
        "Single" => 0,
        "Real48" => 1,
        "Double" or "Real" => 2,
        "Extended" => 3,
        _ => ScaledRealRank,
    };

    /// <summary>A Currency's or a Comp's rank among the reals a value converts to (WideningRealRank, LossyRank), alike with each of the four floats' (CompareCosts).</summary>
    const int ScaledRealRank = 5;

    /// <summary>What an integer of 4 bytes at most costs to a real, WideningRealRank added.</summary>
    const int IntegerToRealCost = 30;

    /// <summary>
    /// An open array of characters to a pointer to its characters, as dcc64 37.0 ranks it among overloads (TO-DO-PAS "Native
    /// Pascal: An Open Array of Characters Given to a String, as dcc64", its probes): after a long string of its characters'
    /// size (an array of Char's string and WideString, an array of AnsiChar's byte strings; Cost, 44 to 47), before a
    /// string of the other size or a short string (49 on): of overloads of PChar and string an array of Char takes string's,
    /// of PChar and AnsiString PChar's; of PAnsiChar and AnsiString an array of AnsiChar takes AnsiString's, of PAnsiChar
    /// and string or ShortString PAnsiChar's. A zero-based static array takes the pointer first (5).
    /// </summary>
    const int OpenArrayPointerCost = 48;

    /// <summary>CompareCosts' result for two conversions dcc64 37.0 does not rank against each other.</summary>
    public const int Incomparable = 2;

    /// <summary>
    /// Two argument costs compared as dcc64 37.0 ranks the conversions (-1 the first before the second, 1 after it, 0 alike):
    /// by their order, but a Currency's or a Comp's (rank ScaledRealRank) Incomparable with a Single's, a Real48's, a
    /// Double's or an Extended's of its kind, from an integer (IntegerToRealCost) or losing values (VariantCost +
    /// LossyRank), so that an Integer given to overloads of Double and Currency, and a Double to overloads of Single and
    /// Currency, are E2251 (TO-DO-PAS "Native Pascal: E2251 for Two Real Overloads That Lose Values"), though of overloads
    /// of Single and Double an Integer takes the Single one; and a Variant's value to a number, to a string and to another
    /// type Incomparable (LossyKind), so that a Variant given to overloads of Integer and string is E2251, of Integer and
    /// Double takes the Double one.
    /// </summary>
    public static int CompareCosts(long first, long second)
    {
        if (first != second && (ScaledRealTie(first, second) || ScaledRealTie(second, first)
            || LossyKind(first) > 0 && LossyKind(second) > 0 && LossyKind(first) != LossyKind(second))) return Incomparable;
        return first.CompareTo(second);

        static bool ScaledRealTie(long scaled, long other) =>
            scaled == IntegerToRealCost + ScaledRealRank && other >= IntegerToRealCost && other < scaled
            || scaled == VariantCost + ScaledRealRank && other > VariantCost && other < scaled;
    }

    /// <summary>
    /// The class of an argument's conversion by its cost, by which dcc64 37.0 ranks overloads before it ranks their
    /// conversions themselves (the binder's Best; TO-DO-PAS "Native Pascal: E2251 for Overloads Neither of Which Wins on
    /// Every Argument"): 0 a conversion that loses no values (the identity, an integer to one that holds it or to a real, a
    /// real widened, a string to one of its characters' size, a class to its ancestor, a record's operator), 1 one to a
    /// Variant, 2 one that loses values or reads a Variant (VariantCost + LossyRank), 3 an interface's value to an untyped
    /// pointer, 4 an integer constant beyond the type (IntegerConstantBeyondCost).
    /// </summary>
    public static int CostClass(long cost) =>
        cost < VariantCost ? 0 : cost == VariantCost ? 1 : cost < 2 * VariantCost ? 2 : cost < 3 * VariantCost ? 3 : 4;

    /// <summary>
    /// Whether a conversion that loses no values keeps the value's representation, which dcc64 37.0 ranks with the identity
    /// in the class before every other such (the binder's Beats; TO-DO-PAS "Native Pascal: E2251 for Overloads Neither of
    /// Which Wins on Every Argument"): an integer to one of its size and sign, a string to another of its characters'
    /// (string and WideString, AnsiString, UTF8String and RawByteString), a character to a string of its own (Char to string,
    /// AnsiChar to a byte string or a short string), a Double or a Real to an Extended and to each other (a Real given to
    /// overloads of Double and Extended takes the Double one), an Int64 to a Comp, a class, an interface or a
    /// class reference to its ancestor's; so of (Integer, WideString) and (Int64, string) an Integer and a string take the
    /// first, where of (Integer, string) and (Int64, AnsiString) an Integer and an AnsiString are E2251.
    /// </summary>
    public static bool KeepsRepresentation(TypeSymbol target, TypeSymbol source)
    {
        var x = TypeRelations.Root(target);
        var y = TypeRelations.Root(source);
        // A subrange by its own size and sign, not its root's (0..200 a Byte's, which an Integer does not keep).
        if (x == y && x.TypeKind != TypeKind.Integer) return true;
        switch (x.TypeKind, y.TypeKind)
        {
            case (TypeKind.Integer, TypeKind.Integer):
            {
                // Each tuple's parts compared apart: a tuple compared with == is refused natively.
                var (targetSize, targetSigned) = IntegerSizeAndSign(target);
                var (sourceSize, sourceSigned) = IntegerSizeAndSign(source);
                return targetSize == sourceSize && targetSigned == sourceSigned;
            }
            case (TypeKind.String, TypeKind.String):
                return x.MaxLength is null && y.MaxLength is null && TypeRelations.IsByteString(x) == TypeRelations.IsByteString(y);
            case (TypeKind.String, TypeKind.Char):
                return y.Size == 1 ? x.MaxLength is not null || TypeRelations.IsByteString(x) : x.MaxLength is null && !TypeRelations.IsByteString(x);
            case (TypeKind.Real, TypeKind.Real):
                return FloatPrecision(y) == 2 && FloatPrecision(x) is 2 or 3;
            case (TypeKind.Real, TypeKind.Integer):
            {
                var (size, signed) = IntegerSizeAndSign(source);
                return x.Name == "Comp" && size == 8 && signed;
            }
            case (TypeKind.Class, TypeKind.Class) or (TypeKind.Interface, TypeKind.Interface):
                return TypeRelations.DescendsFrom(y, x);
            case (TypeKind.ClassReference, TypeKind.ClassReference):
                return x.ElementType is { } ancestor && y.ElementType is { } descendant && TypeRelations.DescendsFrom(descendant, ancestor);
            default:
                return false;
        }
    }

    /// <summary>The kind of the type a cost of a conversion that loses values or reads a Variant ranks (VariantCost + LossyRank): 1 a number, 2 a string, 3 another type; 0 for another cost.</summary>
    static int LossyKind(long cost) =>
        cost <= VariantCost || cost >= VariantCost + 40 ? 0 : cost < VariantCost + 20 ? 1 : cost < VariantCost + 30 ? 2 : 3;

    /// <summary>
    /// The order dcc64 37.0 ranks the types a value converts to while losing values (after a Variant: VariantCost), and a
    /// Variant's value converts to: reals first, an Extended, a Double, a Real48, a Single, and a Currency or a Comp alike
    /// with each of those (ScaledRealRank, CompareCosts; TO-DO-PAS "Native Pascal: E2251 for Two Real Overloads That Lose
    /// Values": a Double given to overloads of a Single and a Currency is E2251); then integers, the largest first, an
    /// unsigned one before a signed one of its size, a SmallInt before a Byte (NarrowingRank); then strings, from a Variant
    /// a WideString, a string, the byte strings alike, a short string (StringCost ranks those from strings); any other type
    /// last. Each at least 1, so that a conversion that loses values ranks after one to a Variant.
    /// </summary>
    static int LossyRank(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        switch (root.TypeKind)
        {
            case TypeKind.Real:
                return root.Name switch { "Extended" => 1, "Double" or "Real" => 2, "Real48" => 3, "Single" => 4, _ => ScaledRealRank };
            case TypeKind.Integer:
                var (size, signed) = IntegerSizeAndSign(type);
                return 10 + NarrowingRank(size, signed);
            case TypeKind.String:
                return 20 + (root.MaxLength is not null ? 3 : TypeRelations.IsByteString(root) ? 2 : IsWideString(root) ? 0 : 1);
            default:
                return 30;
        }
    }

    static bool IsWideString(TypeSymbol root) => root.Name.Equals("WideString", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A string, a character or a pointer to characters (root <paramref name="y"/>) to a string (<paramref name="target"/>,
    /// root <paramref name="x"/>), as dcc64 37.0 ranks them, from its probes (TO-DO-PAS "Native Pascal: Overloads of a
    /// Variant and a Narrower Integer or String", "Native Pascal: Byte String Overload Choices as dcc64's"): of UTF-16
    /// (string, WideString, Char, PChar), a string, then a WideString; to a byte string, then a short string, it loses
    /// values (after a Variant). Of bytes (an AnsiString of any code page, UTF8String, RawByteString, a short string,
    /// AnsiChar, PAnsiChar), an AnsiChar or a short string to a short string that holds it first, short strings alike
    /// (string[10] to string[20] and to ShortString E2251); then a byte string by its code page (ByteStringRank: a
    /// UTF8String, then an AnsiString or a RawByteString, then an AnsiString(N), those alike), the binder's Beats ranking a
    /// RawByteString beside every other (ByteStringsAlike); then a string, then a WideString; a long string to a short
    /// string loses values, as a short string to a shorter one does and a PAnsiChar to one (after a record's operator that
    /// takes the PAnsiChar as it is, as dcc64 37.0 ranks it; TO-DO-PAS "Native Pascal: Operators Ranked Beside Standard
    /// Conversions"). <paramref
    /// name="from"/>: the source's base cost, a string's 10, a character's 40, a pointer's 45.
    /// </summary>
    static int StringCost(TypeSymbol target, TypeSymbol x, TypeSymbol y, int from)
    {
        bool bytes = y.TypeKind switch
        {
            TypeKind.Char => y.Size == 1,
            TypeKind.Pointer => TypeRelations.CharPointerElement(y) is { Size: 1 },
            _ => TypeRelations.IsByteString(y) || TypeRelations.IsShortString(y),
        };
        bool toShort = x.MaxLength is not null;
        if (!bytes)
        {
            if (toShort) return VariantCost + LossyRank(x);
            return TypeRelations.IsByteString(x) ? VariantCost + LossyRank(x) : from + (IsWideString(x) ? 1 : 0);
        }
        if (toShort)
            return y.TypeKind switch
            {
                TypeKind.Char => from,
                TypeKind.Pointer => VariantCost + LossyRank(x),
                _ => y.MaxLength is { } length && length <= x.MaxLength ? from : VariantCost + LossyRank(x),
            };
        if (TypeRelations.IsByteString(x)) return from + ByteStringRank(target);
        return from + (IsWideString(x) ? 5 : 4);
    }

    /// <summary>
    /// A byte string's rank among those bytes convert to (StringCost), by its code page, as dcc64 37.0 ranks them: 1 a
    /// UTF8String (65001), 2 an AnsiString (0) or a RawByteString ($FFFF), 3 an AnsiString(N) of another code page.
    /// </summary>
    static int ByteStringRank(TypeSymbol target) => TypeRelations.CodePageOf(target) switch { 65001 => 1, 0 or 0xFFFF => 2, _ => 3 };

    /// <summary>Among strings an array of characters converts to, string (UnicodeString) first, then the other long strings, then short strings.</summary>
    static int StringRank(TypeSymbol text) => text.MaxLength is not null ? 4 : text.Name.Equals("string", StringComparison.OrdinalIgnoreCase) ? 0 : 2;

    /// <summary>How many ancestors up a class or interface finds another; 0 where it is the same.</summary>
    static int Distance(TypeSymbol type, TypeSymbol ancestor)
    {
        int distance = 0;
        for (var current = type; current is not null && distance < 256; current = current.BaseType, distance++)
            if (current == ancestor) return distance;
        return 256;
    }

    /// <summary>
    /// Whether a typecast T(X) converts a value of <paramref name="source"/> to <paramref name="target"/>: ordinals to each
    /// other, strings and characters to strings, a reference and an ordinal as dcc64 37.0 casts them (ReferenceOrdinalCast),
    /// reals to each other and integers to reals, references (pointers, objects, class references, interfaces, procedural
    /// types, dynamic arrays, long strings) to each other, Variant to and from simple types, and any two types of one size (a
    /// variable typecast) but a real to an integer, which dcc64 37.0 refuses whatever their sizes (Integer(S) of a Single,
    /// Int64(C) of a Currency: E2089).
    /// </summary>
    public static bool IsExplicit(TypeSymbol target, TypeSymbol source)
    {
        var x = TypeRelations.Root(target);
        var y = TypeRelations.Root(source);
        if (IsOrdinal(x) && IsOrdinal(y)) return true;
        if (x.TypeKind == TypeKind.String && y.TypeKind is TypeKind.String or TypeKind.Char) return true;
        if (ReferenceOrdinalCast(target, source) is { } cast) return cast;
        if (x.TypeKind == TypeKind.Real && y.TypeKind is TypeKind.Real or TypeKind.Integer) return true;
        // string(nil), a short string's too, is E2089 in dcc64 37.0 (S := nil is E2010); an interface and a real of 8 bytes,
        // Double(I) and IInterface(D), are its 8 bytes either way, as an 8-byte integer's (TO-DO-PAS "Native Pascal:
        // string(nil), and Interfaces and Reals of 8 Bytes").
        if (x.TypeKind == TypeKind.String && y.TypeKind == TypeKind.Nil) return false;
        if ((x.TypeKind, y.TypeKind) is (TypeKind.Interface, TypeKind.Real) or (TypeKind.Real, TypeKind.Interface))
            return (x.TypeKind == TypeKind.Real ? x : y).Size == 8;
        if (IsReference(x) && (IsReference(y) || y.TypeKind == TypeKind.Nil)) return true;
        // string(Buffer) of an array of characters and PChar(Buffer) of a zero-based one, as their implicit conversions;
        // ShortString(Buffer) of an array of Char too, which dcc64 37.0 casts though it gives no such array to a short string.
        // An open array of characters cast to a string is as one from 0 (TO-DO-PAS "Native Pascal: An Open Array of
        // Characters Given to a String, as dcc64", its probes: string(A), ShortString(A); Binder.BindTypecast's PChar(A)
        // E2089).
        if (x.TypeKind is TypeKind.String or TypeKind.Pointer && TypeRelations.IsAssignable(target, source)) return true;
        if (x.TypeKind == TypeKind.String && TypeRelations.TextArrayElement(y) is not null) return true;
        if (x.TypeKind == TypeKind.Variant || y.TypeKind == TypeKind.Variant) return true;
        if (x.TypeKind == TypeKind.Integer && y.TypeKind == TypeKind.Real) return false;
        return TypecastSize(x) is { } size && size == TypecastSize(y);
    }

    /// <summary>
    /// A type's size as dcc64 37.0's typecasts compare it, for two types of one size: a method pointer's (of object) TMethod's
    /// 16 bytes, where it takes the platform's 8 (TypeLayout; TO-DO-PAS "Native Pascal: SizeOf of a Method Pointer Type
    /// Beside Its Value's Bytes"), so that TMethod(E) and TNotifyEvent(M) are typecasts, which the lowering converts
    /// (Lowerer.MethodPointers.cs), and TRec8(E) is E2089, as in Delphi; any other type's root's own size.
    /// </summary>
    public static int? TypecastSize(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        return root is { TypeKind: TypeKind.Procedural, IsMethodPointer: true, IsReference: false } ? TypeLayout.PointerSizeOf(root) * 2 : TypeLayout.Of(root).Size;
    }

    /// <summary>
    /// The class operator by which a value of type <paramref name="from"/> converts to type <paramref name="to"/> where
    /// either is a record, as dcc64 37.0 chooses it (TO-DO-PAS "Native Pascal: A Record's Implicit Operators Beside One to
    /// a Set"): of either record's Implicit operators (and Explicit ones in a typecast), one whose parameter takes the value
    /// implicitly and whose result converts implicitly to the type, the value to an Implicit operator from Cardinal and a
    /// TFlags to a Word through one to Cardinal; the one whose conversions rank first, the value's to the parameter as an
    /// argument's (an untyped integer constant by its value, <paramref name="untypedConstant"/>: 5 to one from ShortInt
    /// before one from Integer), the result's to the type by dcc64's order of the types it converts from (ResultRank: the
    /// one to the type itself first, so that of operators to a set and to Cardinal a Cardinal takes the one to Cardinal),
    /// an Explicit one before an Implicit one that ranks alike, and of two reals that rank alike the larger of Single,
    /// Real48, Double and Extended (RealResultRank). The one that ranks before each of the others; null where none applies,
    /// and where none does, an Implicit operator to Cardinal and one to a distinct type of it given to an Integer, or
    /// operators to Single and to Comp given to a Currency, which dcc64 reports as E2010 (a typecast falls back to its own
    /// conversion, else E2089). A Variant's value to operators from types of two kinds (a number, a string, another type:
    /// LossyKind) ranks neither before the other, so that R := V of operators from Integer and from string is E2010, and
    /// D - V of a TDuo's E2015, as dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: An Operand Converted by a Class
    /// Operator Implicit, as dcc64", its probes), though of operators from Integer and from Double it takes the Double's.
    /// Only the wanted record's operators where <paramref name="targetOnly"/> (a routine's name cast to a record, which
    /// dcc64 takes as the routine, not a value of its result).
    /// </summary>
    public static RoutineSymbol? Operator(TypeSymbol from, TypeSymbol to, bool typecast, decimal? untypedConstant = null, bool targetOnly = false)
    {
        if (TypeRelations.Root(from) == TypeRelations.Root(to)) return null;
        var found = new List<(RoutineSymbol Candidate, long Rank, int Precision, int Taken)>();
        foreach (var side in targetOnly ? (TypeSymbol[])[to] : [from, to])
        {
            if (TypeRelations.Root(side) is not { TypeKind: TypeKind.Record, Members: { } members }) continue;
            foreach (var name in typecast ? (string[])["Explicit", "Implicit"] : ["Implicit"])
                foreach (var symbol in members.Find(name) ?? [])
                {
                    if (symbol is not RoutineSymbol { RoutineKind: RoutineKind.Operator, Parameters.Count: 1, ReturnType: { } result } candidate
                        || candidate.Parameters[0].Type is not { } parameter
                        || ParameterRank(parameter, from, untypedConstant) is not { } taken || ResultRank(to, result) is not { } given) continue;
                    long rank = 2L * (taken + given) + (name == "Explicit" ? 0 : 1);
                    found.Add((candidate, rank, TypeRelations.Root(to).TypeKind == TypeKind.Real ? FloatPrecision(TypeRelations.Root(result)) : -1, taken));
                }
        }
        foreach (var (candidate, rank, precision, taken) in found)
            if (found.TrueForAll(other => other.Candidate == candidate
                || (LossyKind(taken) == 0 || LossyKind(other.Taken) == 0 || LossyKind(taken) == LossyKind(other.Taken))
                    && (rank < other.Rank || rank == other.Rank && precision > other.Precision && other.Precision >= 0)))
                return candidate;
        return null;
    }

    /// <summary>
    /// What an operator's conversion costs beside a call's other conversions (the binder's ArgumentCost adds it to an
    /// operator's own): the value's conversion to its parameter and its result's to the type, each nothing where it is the identity.
    /// </summary>
    public static int OperatorSideCost(RoutineSymbol conversion, TypeSymbol from, TypeSymbol to, decimal? untypedConstant = null)
    {
        int taken = conversion.Parameters[0].Type is { } parameter ? ParameterRank(parameter, from, untypedConstant) ?? 0 : 0;
        int given = conversion.ReturnType is { } result && Classify(to, result) is { IsImplicit: true } back ? back.Cost : 0;
        return taken + given;
    }

    /// <summary>
    /// Of two overloads' parameter types that a record's value converts to by its class operators Implicit, each to its own
    /// type as it is, the one dcc64 37.0 takes (-1 the first, 1 the second, 0 neither: E2251), as its probes found (TO-DO-PAS
    /// "Native Pascal: Operators Ranked Beside Standard Conversions"): of two integers the larger, an unsigned one before a
    /// signed one of its size; an integer before a real, but a Comp before an integer of 8 bytes; of two reals the larger of
    /// Single, Real48 and Double or Extended (those two alike), a Currency or a Comp beside another real neither; a string
    /// before a character or a pointer to characters of its own kind (OwnText), a character or a pointer to characters
    /// before a string of the other kind, a PChar beside a short string neither; of two strings by TextOrder, a RawByteString
    /// beside another long byte string neither; a typed pointer before an untyped one; a class or an interface before its
    /// descendant. Neither for any other two: two characters, a Variant beside any type.
    /// </summary>
    public static int OperatorTargetOrder(TypeSymbol first, TypeSymbol second)
    {
        var x = TypeRelations.Root(first);
        var y = TypeRelations.Root(second);
        if (x == y) return 0;
        switch (x.TypeKind, y.TypeKind)
        {
            case (TypeKind.Integer, TypeKind.Integer):
                return IntegerClass(second).CompareTo(IntegerClass(first));
            case (TypeKind.Integer, TypeKind.Real):
                return y.Name == "Comp" && IntegerShape(first).Size == 8 ? 1 : -1;
            case (TypeKind.Real, TypeKind.Integer):
                return -OperatorTargetOrder(second, first);
            case (TypeKind.Real, TypeKind.Real):
                int a = FloatPrecision(x), b = FloatPrecision(y);
                return a < 0 || b < 0 ? 0 : Math.Min(b, 2).CompareTo(Math.Min(a, 2));
            case (TypeKind.String, TypeKind.String):
                bool raw = x.Name == "RawByteString" || y.Name == "RawByteString";
                return raw && TypeRelations.IsByteString(x) && TypeRelations.IsByteString(y) ? 0 : TextOrder(x).CompareTo(TextOrder(y));
            case (TypeKind.Char or TypeKind.Pointer, TypeKind.String):
                return OwnText(x, y) is { } own ? (own ? 1 : -1) : 0;
            case (TypeKind.String, TypeKind.Char or TypeKind.Pointer):
                return -OperatorTargetOrder(second, first);
            case (TypeKind.Pointer, TypeKind.Pointer):
                return (x.ElementType is null).CompareTo(y.ElementType is null);
            case (TypeKind.Class, TypeKind.Class) or (TypeKind.Interface, TypeKind.Interface):
                return TypeRelations.DescendsFrom(y, x) ? -1 : TypeRelations.DescendsFrom(x, y) ? 1 : 0;
            default:
                return 0;
        }
    }

    /// <summary>
    /// Whether a string (root <paramref name="text"/>) is of a character's or a pointer to characters' (root <paramref
    /// name="character"/>) own kind, which dcc64 37.0 takes first of the two (OperatorTargetOrder): a Char's string or
    /// WideString, an AnsiChar's byte string or short string, a PChar's string or WideString, a PAnsiChar's long byte string;
    /// null for a PChar beside a short string, which dcc64 ranks neither, and for a pointer to no character.
    /// </summary>
    static bool? OwnText(TypeSymbol character, TypeSymbol text)
    {
        bool pointer = character.TypeKind == TypeKind.Pointer;
        if ((pointer ? TypeRelations.CharPointerElement(character) : character) is not { } element) return null;
        bool bytes = element.Size == 1, shortText = text.MaxLength is not null;
        if (pointer && shortText) return bytes ? false : null;
        return bytes == (shortText || TypeRelations.IsByteString(text));
    }

    /// <summary>
    /// A string's place among those a record's operators convert to (OperatorTargetOrder), the lower first: a string, a
    /// WideString, a UTF8String, another long byte string, a short string.
    /// </summary>
    static int TextOrder(TypeSymbol root) => root.MaxLength is not null ? 4 : IsWideString(root) ? 1 : root.Name == "UTF8String" ? 2
        : TypeRelations.IsByteString(root) ? 3 : 0;

    /// <summary>
    /// A value's conversion to an operator's parameter, ranked as an argument's: an untyped integer constant to an integer
    /// type that holds it by its value, the smallest first (to one that does not, narrowed, as dcc64 takes it with W1012);
    /// another by its type; null where it does not convert implicitly.
    /// </summary>
    static int? ParameterRank(TypeSymbol parameter, TypeSymbol from, decimal? untypedConstant)
    {
        var conversion = Classify(parameter, from);
        if (untypedConstant is { } value && conversion.IsImplicit && TypeRelations.Root(parameter).TypeKind == TypeKind.Integer)
        {
            var (_, _, low, high) = IntegerShape(parameter);
            if (value >= low && value <= high) return IntegerConstantCost(parameter);
        }
        return conversion.IsImplicit ? conversion.Cost : null;
    }

    /// <summary>
    /// An operator's result converted to the type a value is converted to, ranked as dcc64 ranks the operators: the type
    /// itself first; an integer to an integer type, one of its size and sign (a distinct type and its host) next, then in
    /// dcc64's order of the integer types for that type (IntegerResultOrders); an integer or a real to a real as
    /// RealResultRank ranks it; others by their conversion's cost; null where it does not convert implicitly.
    /// </summary>
    static int? ResultRank(TypeSymbol to, TypeSymbol result)
    {
        var conversion = Classify(to, result);
        if (!conversion.IsImplicit) return null;
        if (conversion.Kind == ConversionKind.Identity) return 0;
        var x = TypeRelations.Root(to);
        var y = TypeRelations.Root(result);
        if (x.TypeKind == TypeKind.Integer && y.TypeKind == TypeKind.Integer)
        {
            int target = IntegerClass(to), source = IntegerClass(result);
            return target == source ? 1 : 2 + IntegerResultOrders[target].IndexOf((char)('0' + source));
        }
        if (x.TypeKind == TypeKind.Real && y.TypeKind is TypeKind.Integer or TypeKind.Real) return RealResultRank(x, y, result);
        return conversion.Cost;
    }

    /// <summary>
    /// An operator's result, an integer or a real, converted to a real (<paramref name="x"/>, the result's root <paramref
    /// name="y"/>), ranked as dcc64 37.0 ranks the operators (TO-DO-PAS "Native Pascal: A Record's Implicit Operators to
    /// Single and Extended Given to a Double"), the type itself (or a distinct type of it) first: to a Single, a Real48, a
    /// Double or an Extended, a smaller one of those four (widened; Extended larger than Double, as dcc64 takes it, though
    /// both have 8 bytes on Win64) next, then an integer of 4 bytes at most, then a larger one of the four (narrowed), then
    /// a Currency or a Comp, then an integer of 8 bytes; to a Currency, an integer of 4 bytes at most, then the other reals,
    /// then an integer of 8 bytes; to a Comp, an integer of 8 bytes, then one of 4 bytes at most, then the other reals.
    /// Integers of one of these ranks rank alike; of two reals that do, the larger of the four first (Operator, by
    /// FloatPrecision), a Currency or a Comp beside any other alike, so that operators to Single and to Extended given to a
    /// Double take the Single one, and operators to Single and to Comp given to a Currency are E2010.
    /// </summary>
    static int RealResultRank(TypeSymbol x, TypeSymbol y, TypeSymbol result)
    {
        if (x == y) return 1;
        if (y.TypeKind == TypeKind.Integer)
        {
            bool wide = IntegerShape(result).Size == 8;
            return x.Name == "Comp" ? (wide ? 30 : 31) : wide ? 34 : 30;
        }
        int target = FloatPrecision(x), source = FloatPrecision(y);
        if (target < 0) return 32;
        if (source < 0) return 33;
        return source < target ? 10 : 32;
    }

    /// <summary>A real's place among Single, Real48, Double and Extended, the larger the higher, as dcc64 37.0 ranks them (RealResultRank); -1 for a Currency or a Comp.</summary>
    static int FloatPrecision(TypeSymbol root) => root.Name switch
    {
        "Single" => 0,
        "Real48" => 1,
        "Double" or "Real" => 2,
        "Extended" => 3,
        _ => -1,
    };

    /// <summary>An integer type's place among ShortInt, Byte, SmallInt, Word, Integer, Cardinal, Int64 and UInt64, by its size and sign.</summary>
    static int IntegerClass(TypeSymbol type)
    {
        var (size, signed, _, _) = IntegerShape(type);
        int step = size switch { 1 => 0, 2 => 1, 4 => 2, _ => 3 };
        return 2 * step + (signed ? 0 : 1);
    }

    /// <summary>
    /// For each integer type (by IntegerClass: ShortInt 0, Byte 1, SmallInt 2, Word 3, Integer 4, Cardinal 5, Int64 6, UInt64
    /// 7), the other integer types an operator's result may be, in the order dcc64 37.0 chooses among them for a value of
    /// it, as its probes found (the same in either order of the operators' declarations): to a Word, a Byte's first, then
    /// UInt64's, Int64's, Cardinal's, Integer's, SmallInt's and ShortInt's; to an Int64, Cardinal's first and UInt64's last.
    /// </summary>
    static readonly string[] IntegerResultOrders =
    [
        "7642531", // ShortInt
        "7654320", // Byte
        "1076453", // SmallInt
        "1765420", // Word
        "3210765", // Integer
        "3176420", // Cardinal
        "5432107", // Int64
        "5432106", // UInt64
    ];

    static bool IsOrdinal(TypeSymbol root) => root.IsOrdinal && root.TypeKind is TypeKind.Integer or TypeKind.Boolean or TypeKind.Char or TypeKind.Enumeration;

    static bool IsReference(TypeSymbol root) => root.TypeKind is TypeKind.Pointer or TypeKind.Class or TypeKind.ClassReference or TypeKind.Interface
        or TypeKind.Procedural or TypeKind.DynamicArray || root.TypeKind == TypeKind.String && root.MaxLength is null;

    /// <summary>
    /// A typecast between a reference and an ordinal, as dcc64 37.0 takes it, a value's or a variable's (TO-DO-PAS "Native
    /// Pascal: Typecasts Between Ordinals and Objects" and "Native Pascal: E2089 for Integers Cast to Strings and Procedural
    /// Values"): a pointer, an object, a class reference, a dynamic array or a plain procedural type and an ordinal of any
    /// size and kind, an integer, a character, a Boolean, an enumeration, both ways (TObject(W), Boolean(O), TArr(S32),
    /// TProc(C), Char(P), Integer(GetProc) of a function's TProc result); a long string, an interface or a method reference
    /// (reference to) and an ordinal of 8 bytes only, Delphi's size of them (string(NI), NativeInt(S), IInterface(N),
    /// TRef(N); string(S32), Integer(S), Integer(I), TRef(S32) are E2089), of a variable only (IsPointerSizedCast); a method
    /// pointer (of object) and none (TMeth(NI)). Null where the two are not a reference and an ordinal.
    /// </summary>
    static bool? ReferenceOrdinalCast(TypeSymbol target, TypeSymbol source)
    {
        var x = TypeRelations.Root(target);
        var y = TypeRelations.Root(source);
        TypeSymbol reference, ordinal;
        if (IsReference(x) && IsOrdinal(y))
        {
            reference = x;
            ordinal = source;
        }
        else if (IsOrdinal(x) && IsReference(y))
        {
            reference = y;
            ordinal = target;
        }
        else return null;
        if (reference is { TypeKind: TypeKind.Procedural, IsMethodPointer: true }) return false;
        return !IsPointerSized(reference) || TypeLayout.Of(ordinal).Size == TypeLayout.PointerSizeOf(reference);
    }

    /// <summary>A long string, an interface or a method reference: a reference a typecast joins to an ordinal of pointer size only.</summary>
    static bool IsPointerSized(TypeSymbol root) =>
        root.TypeKind is TypeKind.Interface || root.TypeKind == TypeKind.String && root.MaxLength is null || root is { TypeKind: TypeKind.Procedural, IsReference: true };

    /// <summary>
    /// Whether a typecast T(X) is one of a long string, an interface or a method reference and an ordinal of pointer size, either
    /// way (string(NI), NativeInt(S), IInterface(N), TRef(N)), which dcc64 37.0 takes of a variable, a typed constant and an
    /// expression but not of a constant: string(NativeInt(0)), NativeInt('abc') and IInterface(cNI) of a true constant are
    /// E2089, as the binder reports them (BindTypecast; TO-DO-PAS "Native Pascal: E2089 for Integers Cast to Strings and
    /// Procedural Values").
    /// </summary>
    public static bool IsPointerSizedCast(TypeSymbol target, TypeSymbol source)
    {
        var x = TypeRelations.Root(target);
        var y = TypeRelations.Root(source);
        return IsPointerSized(x) && IsOrdinal(y) && TypeLayout.Of(source).Size == TypeLayout.PointerSizeOf(x) || IsOrdinal(x) && IsPointerSized(y) && TypeLayout.Of(target).Size == TypeLayout.PointerSizeOf(y);
    }
}

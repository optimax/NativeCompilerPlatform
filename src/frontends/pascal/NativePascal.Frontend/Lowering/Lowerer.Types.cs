// Pascal's types as HNIR's (TO-DO-PAS "Native Pascal: The First Programs"): an ordinal type by its Win64 size and sign
// (Boolean is HNIR's bool, Char its char, AnsiChar a byte; an enumeration or a subrange the integer of its size; NativeInt
// and NativeUInt HNIR's native integers, nint and nuint, C#'s, NativeInteger), Single
// and the other reals (Double, Extended and Real, all 8 bytes on Win64), string (UnicodeString) HNIR's counted string,
// AnsiString and the other byte strings HNIR's counted array of bytes, a short string a struct of its bytes
// (Lowerer.AnsiStrings.cs), and pointers; a dynamic array of a named enumeration or of a ByteBool, WordBool or LongBool HNIR's
// array of its EnumType, as C#'s array of an enum (ArrayElementOf). The other types come with their tasks and are refused until then.
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The HNIR type of a Pascal type; refused (and I32 given) where it is not lowered yet.</summary>
    HType Lower(TypeSymbol? type, SyntaxNode? at)
    {
        if (type is null)
        {
            Refuse(at, "a value without a type");
            return HType.I32;
        }
        // A type parameter of the template being lowered, or of a template class's or interface's helpers, one
        // constrained to a class too, which Root would give as its class (Lowerer.Templates.cs, Lowerer.ClassTemplates.cs, Lowerer.InterfaceTemplates.cs).
        if ((template is not null || definingClassTemplates > 0 || definingRecordTemplates > 0 || definingInterfaceTemplates > 0 || definingTypeConstants > 0) && type.TypeKind == TypeKind.TypeParameter) return new TypeParameterType(type.Name);
        var root = TypeRelations.Root(type);
        switch (root.TypeKind)
        {
            case TypeKind.Boolean:
                if (root.Name.Equals("Boolean", StringComparison.OrdinalIgnoreCase)) return HType.Bool;
                // ByteBool, WordBool and LongBool signed, their True all ones, as dcc64's (Lowerer.WideBooleans.cs).
                return Integer(root.Size ?? 4, signed: true);
            case TypeKind.Char:
                return root.Size == 1 ? HType.U8 : HType.Char;
            // A C# enumeration: its declaration's integer (Lowerer.CSharp.cs).
            case TypeKind.Enumeration when CSharpInteger(root) is { } csharp:
                return csharp;
            // System's NativeInt and NativeUInt, and a type declared as one (type NativeInt), not a subrange: HNIR's native integers.
            case TypeKind.Integer when type.TypeKind == TypeKind.Integer && NativeInteger(root) is { } native:
                return native;
            case TypeKind.Integer or TypeKind.Enumeration:
                return Integer(type.Size ?? root.Size ?? 4, signed: (type.Low ?? root.Low) is { } least && least < 0);
            case TypeKind.Real:
                if (root.Name.Equals("Single", StringComparison.OrdinalIgnoreCase)) return HType.F32;
                // Currency and Comp: an Int64 each, in a struct of its own (Lowerer.Currency.cs).
                if (root.Name is "Currency") return ScaledType(CurrencyName);
                if (root.Name is "Comp") return ScaledType(CompName);
                // Real48: its 6 bytes in a struct of its own (Lowerer.Real48.cs).
                if (root.Name is "Real48") return Real48Type();
                return HType.F64;
            case TypeKind.String when root.MaxLength is null && IsUnicodeString(root):
                usesStrings = true;
                return HType.String;
            case TypeKind.String when root.MaxLength is { } maxLength:
                return ShortStringType(maxLength);
            case TypeKind.String when TypeRelations.IsByteString(root):
                usesArrays = true;
                return BytesType;
            case TypeKind.Pointer:
                return new PointerType(root.ElementType is { } element ? Lower(element, at) : HType.Void);
            case TypeKind.Array:
                return StaticArrayType(type, at);
            case TypeKind.Set:
                return LowerSetType(type, at);
            case TypeKind.OpenArray or TypeKind.ArrayOfConst when root.ElementType is { } opened:
                // The parameter's part that holds the elements' address; its High is a parameter of its own.
                return new PointerType(Lower(opened, at));
            case TypeKind.Variant:
                // System's TVarData (Lowerer.Variants.cs).
                return VariantType(at);
            case TypeKind.DynamicArray when root.ElementType is { } item:
            {
                usesArrays = true;
                var itemType = Lower(item, at);
                // A managed record's elements end by its finalizer, which the platform calls, and so do a record's whose fields
                // dcc64 releases from the last (Lowerer.ManagedArrays.cs).
                FinalizedElement(item, itemType, at);
                return new ArrayType(ArrayElementOf(item, itemType));
            }
            case TypeKind.Record:
                return RecordType(type, at);
            // C#'s System.Object, the values' root: HNIR's object slot (Lowerer.CSharp.cs).
            case TypeKind.Class when root.IsValuesRoot:
                return HType.Object;
            // A generic class's instance that its template takes: the template's class at its type arguments (Lowerer.ClassTemplates.cs).
            case TypeKind.Class:
                return ClassTypeOf(type, at);
            case TypeKind.Interface:
                return InterfaceTypeOf(type, at);
            // A class reference: the class's handle, its descriptor (Lowerer.ClassReferences.cs).
            case TypeKind.ClassReference when root.ElementType is { } referenced:
                return HandleType(referenced, at);
            case TypeKind.Nil:
                return HType.Null;
            case TypeKind.Procedural:
                // A procedural type, a method pointer or a reference to type: a delegate (Lowerer.Procedural.cs).
                return DelegateOf(root, at);
            case TypeKind.File:
                // Text, file of T and file: the System unit's TFileRec (Lowerer.Files.cs).
                return Lower(SystemTypeSymbol("TFileRec"), at);
            default:
                Refuse(at, "the type " + TypeRelations.DisplayName(type));
                return HType.I32;
        }
    }

    /// <summary>
    /// A dynamic array's element as HNIR's array holds it (Documents/architecture/pascal-csharp-across-draft.md, section 6.14): a
    /// named enumeration's EnumType, of a subrange of one too where its integer is the enumeration's, and ByteBool's, WordBool's or
    /// LongBool's, each named as the declarations name it (EnumName), so that an array of one is the very HNIR type of C#'s array of
    /// the enum, its elements' values the integer (ArrayType.Value); any other element its own type, an anonymous enumeration's its
    /// integer.
    /// </summary>
    HType ArrayElementOf(TypeSymbol item, HType lowered)
    {
        if (lowered is not PrimitiveType integer || !integer.IsInteger) return lowered;
        var root = TypeRelations.Root(item);
        bool named = root.TypeKind == TypeKind.Enumeration && root.Name.Length > 0 || TypeRelations.IsWideBoolean(root);
        // A C# enumeration's by its HNIR name, its library's code's (Lowerer.CSharp.cs).
        return named && Lower(root, root.Declaration) == lowered ? new EnumType(CSharpName(root) ?? EnumName(root), integer) : lowered;
    }

    /// <summary>
    /// HNIR's native integer of System's NativeInt (nint) and NativeUInt (nuint), C#'s nint and nuint, where the root of a type
    /// is one of them (the user's answer (b) to TO-DO-PAS "Native Pascal: C#'s int* and nint as One Type With Pascal's PInteger
    /// and NativeInt in Generics"): their values are the platform's native integers wherever they stand, so that TBox&lt;NativeInt&gt;
    /// is C#'s Box&lt;nint&gt; and C#'s view of a unit shows a NativeInt parameter as nint. Null for another type.
    /// </summary>
    PrimitiveType? NativeInteger(TypeSymbol root) => root.Name switch
    {
        "NativeInt" when root == SystemType("NativeInt") => HType.Primitive(PrimitiveKind.NInt),
        "NativeUInt" when root == SystemType("NativeUInt") => HType.Primitive(PrimitiveKind.NUInt),
        _ => null,
    };

    /// <summary>
    /// The integer of fixed size an HNIR integer type computes as where the lowering's checks and helpers take fixed-width
    /// integers: nint as i32/i64 and nuint as u32/u64 matching target pointer width; any other type itself.
    /// </summary>
    HType Sized(HType type) => type is PrimitiveType { Kind: PrimitiveKind.NInt } ? NativeSigned : type is PrimitiveType { Kind: PrimitiveKind.NUInt } ? NativeUnsigned : type;

    static HType Integer(int size, bool signed) => (size, signed) switch
    {
        (1, true) => HType.I8,
        (1, false) => HType.U8,
        (2, true) => HType.I16,
        (2, false) => HType.U16,
        (4, true) => HType.I32,
        (4, false) => HType.U32,
        (_, true) => HType.I64,
        _ => HType.U64,
    };

    /// <summary>
    /// string, UnicodeString, WideString and the types declared as them; AnsiString and RawByteString are not. A WideString,
    /// which Delphi makes COM's BSTR (not counted, copied on assignment), is HNIR's counted string, whose values are the
    /// same: a string is never written where another variable holds it (TO-DO-PAS "Native Pascal: WideString").
    /// </summary>
    static bool IsUnicodeString(TypeSymbol root) =>
        root.Name.Equals("string", StringComparison.OrdinalIgnoreCase) || root.Name.Equals("UnicodeString", StringComparison.OrdinalIgnoreCase)
        || root.Name.Equals("WideString", StringComparison.OrdinalIgnoreCase);
}

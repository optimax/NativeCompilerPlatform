// Arrays of const (TO-DO-PAS "Native Pascal: The Run-Time Library"): a parameter array of const is an open array of
// System's TVarRec (Lowerer.OpenArrays.cs), and [A, B, C] given to it a new array of TVarRecs, each with VType, Delphi's
// vt constant of its value's kind, and the value in that kind's field: an integer of 32 bits or less, a Cardinal too, in
// VInteger, as dcc64 37.0 gives it; Int64 and UInt64 in VInt64, a real in VExtended and a currency in VCurrency, each the address of a
// temporary the caller keeps for the call, as Delphi's are; a character in VChar or VWideChar, a Boolean in VBoolean; a
// string in VUnicodeString, a WideString in VWideString, a byte string in VAnsiString, a short string's address in
// VString; PAnsiChar and PWideChar in VPChar and VPWideChar, any other pointer and nil in VPointer; an object in VObject,
// a class reference in VClass, an
// interface in VInterface, a variant in VVariant, the address of a copy the caller keeps. A record, an enumeration, a set
// or an array is E2150, as Delphi's (Binder.Calls.cs); any other value (a procedure) is refused.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>[A, B, C] for an array of const: a new array of TVarRecs, the address of its first and High.</summary>
    (Expr Elements, Expr High) ConstArgument(SetConstructorSyntax list, TypeSymbol parameterType)
    {
        var varRec = SystemTypeSymbol("TVarRec");
        var element = Lower(varRec, list);
        if (list.Elements.Count == 0) return (new H.Convert(NullConstant, new PointerType(element)), Int(-1));
        var made = new LocalRef(StatementArray("const", new ArrayType(element)));
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        statements.Add(new Assign(made, new NewArray(element, Int(list.Elements.Count))));
        for (int i = 0; i < list.Elements.Count; i++)
        {
            if (list.Elements[i] is RangeExpressionSyntax range) return (Refused(range, "a range in an array constructor"), Int(0));
            VarRecOf(list.Elements[i], new ArrayElement(made, Int(i)), varRec, statements);
        }
        return (new Sequence(statements.ToImmutable(), new H.AddressOf(new ArrayElement(made, Int(0)))), Int(list.Elements.Count - 1));
    }

    /// <summary>A TVarRec's VType and value field set from a value, in its place.</summary>
    void VarRecOf(ExpressionSyntax value, Expr place, TypeSymbol varRec, ImmutableArray<Stmt>.Builder into)
    {
        var type = TypeOf(value);
        var root = type is null ? null : TypeRelations.Root(type);
        // nil, a constant without a type of its own, and a class's name, its class reference.
        bool isNil = compilation.GetConstantValue(value) is NilValue;
        bool isClassName = root is null && ClassTypeName(value) is not null;
        Expr Field(string name) => FieldOf(place, varRec, (FieldSymbol)varRec.Members!.Find(name)!.First(symbol => symbol is FieldSymbol), value);
        void Set(int kind, string field, Expr lowered)
        {
            into.Add(new Assign(Field("VType"), new Const((byte)kind, HType.U8)));
            into.Add(new Assign(Field(field), lowered) { Span = SpanOf(value) });
        }
        // A value the caller keeps for the call, whose address the field holds.
        Expr Kept(string system, string name)
        {
            var kept = new LocalRef(Temporary(name, Lower(SystemTypeSymbol(system), value)));
            into.Add(new Assign(kept, LowerTo(value, SystemTypeSymbol(system))));
            return new H.AddressOf(kept);
        }
        switch (root?.TypeKind)
        {
            case TypeKind.Integer when root.Size == 8:
                Set(VtInt64, "VInt64", Kept("Int64", "int64"));
                break;
            // An integer of 32 bits or fewer, a Cardinal's too (3000000000 as -1294967296), a vtInteger of its 32 bits, as dcc64
            // 37.0 gives it (TO-DO-PAS "Native Pascal: A Cardinal in an Array of Const as vtInteger").
            case TypeKind.Integer:
                Set(VtInteger, "VInteger", LowerTo(value, SystemTypeSymbol("Integer")));
                break;
            case TypeKind.Boolean:
                Set(VtBoolean, "VBoolean", LowerTo(value, SystemTypeSymbol("Boolean")));
                break;
            case TypeKind.Char when root.Size == 1:
                Set(VtChar, "VChar", LowerTo(value, SystemTypeSymbol("AnsiChar")));
                break;
            case TypeKind.Char:
                Set(VtWideChar, "VWideChar", LowerTo(value, SystemTypeSymbol("WideChar")));
                break;
            case TypeKind.Real when root.Name == "Currency":
                Set(VtCurrency, "VCurrency", Kept("Currency", "currency"));
                break;
            case TypeKind.Real:
                Set(VtExtended, "VExtended", Kept("Extended", "extended"));
                break;
            case TypeKind.String when root.MaxLength is not null:
                Set(VtString, "VString", new H.Convert(ShortAddress(value), Lower(SystemTypeSymbol("PShortString"), value)));
                break;
            case TypeKind.String when root.CodePage is not null:
                Set(VtAnsiString, "VAnsiString", LowerTo(value, SystemTypeSymbol("AnsiString")));
                break;
            // A WideString, a typed constant's, a typecast's and Copy's of one too, a vtWideString in VWideString, as dcc64
            // 37.0 gives it (TO-DO-PAS "Native Pascal: A WideString in an array of const as vtWideString").
            case TypeKind.String when IsWideString(root):
                Set(VtWideString, "VWideString", LowerTo(value, SystemTypeSymbol("WideString")));
                break;
            case TypeKind.String:
                Set(VtUnicodeString, "VUnicodeString", LowerTo(value, SystemTypeSymbol("string")));
                break;
            case TypeKind.Pointer when root.ElementType is { TypeKind: TypeKind.Char } character:
                if (character.Size == 1) Set(VtPChar, "VPChar", LowerTo(value, SystemTypeSymbol("PAnsiChar")));
                else Set(VtPWideChar, "VPWideChar", LowerTo(value, SystemTypeSymbol("PWideChar")));
                break;
            case TypeKind.Pointer or TypeKind.Nil:
            case null when isNil:
                Set(VtPointer, "VPointer", LowerTo(value, SystemTypeSymbol("Pointer")));
                break;
            case TypeKind.Class:
                Set(VtObject, "VObject", LowerTo(value, ObjectType));
                break;
            case TypeKind.ClassReference:
            case null when isClassName:
                Set(VtClass, "VClass", LowerTo(value, SystemTypeSymbol("TClass")));
                break;
            case TypeKind.Interface:
                Set(VtInterface, "VInterface", LowerTo(value, SystemTypeSymbol("IInterface")));
                break;
            case TypeKind.Variant:
                // A variant's address, of a copy the caller keeps for the call (Lowerer.Variants.cs).
                Set(VtVariant, "VVariant", Kept("Variant", "variant"));
                break;
            default:
                into.Add(new ExprStmt(Refused(value, "an array of const's element of the type " + (type is null ? "?" : TypeRelations.DisplayName(type)))));
                break;
        }
    }

    // Delphi's vt constants (System.pas).
    const int VtInteger = 0, VtBoolean = 1, VtChar = 2, VtExtended = 3, VtString = 4, VtPointer = 5, VtPChar = 6, VtObject = 7, VtClass = 8,
        VtWideChar = 9, VtPWideChar = 10, VtAnsiString = 11, VtCurrency = 12, VtVariant = 13, VtInterface = 14, VtWideString = 15,
        VtInt64 = 16, VtUnicodeString = 17;
}

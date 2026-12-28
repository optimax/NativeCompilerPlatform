// The System unit's built-in part (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"): the types, constants and
// routines DCC knows itself, which Delphi's System.pas does not declare in Pascal. The binder makes them before it binds
// the run-time library's System.pas (NativePascal.Helpers\Units), whose declarations (TObject, IInterface, TArray<T>) join
// them in the same unit. Each routine here is an intrinsic: its calls are checked and lowered by the frontend, not by
// overload resolution over a declaration (TO-DO-PAS "Native Pascal: Expressions, Overloads and Conversions"). Random,
// Randomize and RandSeed are System.pas's own, overloads and a variable as Delphi's System declares them (TO-DO-PAS
// "Native Pascal: System's Random"), and so are ParamCount and ParamStr, ordinary functions that a procedural value takes
// (TO-DO-PAS "Native Pascal: ParamCount Given as a Procedural Value").
namespace NativePascal.Frontend.Symbols;

/// <summary>A routine of the System unit that the compiler implements itself.</summary>
public enum Intrinsic
{
    None,
    Abs, Addr, Append, ArcTan, Assert, Assign, AssignFile, Assigned, AtomicCmpExchange, AtomicDecrement, AtomicExchange,
    AtomicIncrement, BlockRead, BlockWrite, Break, Chr, Close, CloseFile, Concat, Continue, Copy, Cos, Dec, Default, Delete,
    Dispose, Eof, Eoln, Erase, Exclude, Exit, Exp, Fail, FilePos, FileSize, FillChar, Finalize, Frac, FreeMem, GetDir, GetMem,
    GetTypeKind, Halt, HasWeakRef,
    Hi, High, Inc, Include, Initialize, Insert, Int, IsManagedType, Length, Ln, Lo, Low, Move, New, Odd, Ord,
    Pi, Pos, Pred, Ptr, Read, ReadLn, ReallocMem, Rename, Reset, Rewrite, Round, RunError, Seek, SeekEof, SeekEoln,
    SetLength, SetString, SetTextBuf, Sin, SizeOf, Slice, Sqr, Sqrt, Str, Succ, Swap, Trunc, Truncate, TypeInfo, TypeOf,
    UniqueString, UpCase, Val, Write, WriteLn,
}

internal static class SystemUnit
{
    /// <summary>Whether a System routine the compiler implements itself is a procedure, whose call gives no value.</summary>
    public static bool IsProcedure(Intrinsic intrinsic) =>
        intrinsic is Intrinsic.Write or Intrinsic.WriteLn or Intrinsic.Read or Intrinsic.ReadLn or Intrinsic.Inc
            or Intrinsic.Dec or Intrinsic.Include or Intrinsic.Exclude or Intrinsic.Exit or Intrinsic.Break or Intrinsic.Continue
            or Intrinsic.Fail or Intrinsic.Halt or Intrinsic.Assert or Intrinsic.New or Intrinsic.Dispose or Intrinsic.SetLength or Intrinsic.Insert
            or Intrinsic.Delete or Intrinsic.FillChar or Intrinsic.Move or Intrinsic.GetMem or Intrinsic.FreeMem or Intrinsic.Str
            or Intrinsic.Val or Intrinsic.Initialize or Intrinsic.Finalize or Intrinsic.Assign
            or Intrinsic.AssignFile or Intrinsic.Reset or Intrinsic.Rewrite or Intrinsic.Append or Intrinsic.Close
            or Intrinsic.CloseFile or Intrinsic.Erase or Intrinsic.Rename or Intrinsic.Seek or Intrinsic.BlockRead
            or Intrinsic.BlockWrite or Intrinsic.ReallocMem or Intrinsic.RunError or Intrinsic.SetString
            or Intrinsic.UniqueString or Intrinsic.GetDir or Intrinsic.Truncate or Intrinsic.SetTextBuf;

    /// <summary>The System unit with its built-in types, constants and routines, before its source's declarations join them.</summary>
    public static UnitSymbol Create(out BuiltinTypes types) => Create(8, out types);

    /// <summary>The System unit with its built-in types, constants and routines for the given pointer size (4 on Win32, 8 on 64-bit).</summary>
    public static UnitSymbol Create(int pointerSize, out BuiltinTypes types)
    {
        var unit = new UnitSymbol("System", UnitKind.Unit, null) { PointerSize = pointerSize };
        var table = unit.Interface;

        // Each built-in type with its size and alignment on the target (TO-DO-PAS "Native Pascal: Types and Constant Expressions").
        TypeSymbol Type(string name, TypeKind kind, int? size = null, int? alignment = null)
        {
            int actualSize = size ?? pointerSize;
            int actualAlign = alignment ?? actualSize;
            var type = new TypeSymbol(name, kind, null) { Container = unit, Layout = (actualSize, actualAlign) };
            table.Add(type);
            return type;
        }

        TypeSymbol UnsizedType(string name, TypeKind kind, int alignment)
        {
            var type = new TypeSymbol(name, kind, null) { Container = unit, Layout = (null, alignment) };
            table.Add(type);
            return type;
        }

        TypeSymbol Ordinal(string name, TypeKind kind, int size, decimal low, decimal high)
        {
            var type = Type(name, kind, size, size);
            type.Low = low;
            type.High = high;
            return type;
        }

        void Alias(string name, TypeSymbol type) => table.Add(name, type);

        TypeSymbol Pointer(string name, TypeSymbol target)
        {
            var type = Type(name, TypeKind.Pointer);
            type.ElementType = target;
            return type;
        }

        Ordinal("ShortInt", TypeKind.Integer, 1, sbyte.MinValue, sbyte.MaxValue);
        Ordinal("SmallInt", TypeKind.Integer, 2, short.MinValue, short.MaxValue);
        var integer = Ordinal("Integer", TypeKind.Integer, 4, int.MinValue, int.MaxValue);
        var int64 = Ordinal("Int64", TypeKind.Integer, 8, long.MinValue, long.MaxValue);
        Ordinal("Byte", TypeKind.Integer, 1, 0, byte.MaxValue);
        Ordinal("Word", TypeKind.Integer, 2, 0, ushort.MaxValue);
        var cardinal = Ordinal("Cardinal", TypeKind.Integer, 4, 0, uint.MaxValue);
        var uint64 = Ordinal("UInt64", TypeKind.Integer, 8, 0, ulong.MaxValue);
        if (pointerSize == 4)
        {
            Ordinal("NativeInt", TypeKind.Integer, 4, int.MinValue, int.MaxValue);
            Ordinal("NativeUInt", TypeKind.Integer, 4, 0, uint.MaxValue);
        }
        else
        {
            Ordinal("NativeInt", TypeKind.Integer, 8, long.MinValue, long.MaxValue);
            Ordinal("NativeUInt", TypeKind.Integer, 8, 0, ulong.MaxValue);
        }
        // Integer's and Cardinal's other names on Windows, as Delphi's System declares them (TO-DO-PAS "Native Pascal: System's
        // and System.Types' Declarations for Delphi's Windows Units": System.Types' DWORD is a FixedUInt, which a var
        // parameter of Cardinal takes).
        Alias("FixedInt", integer);
        Alias("FixedUInt", cardinal);
        Alias("LongInt", integer);
        Alias("Int32", integer);
        var find = (string name) => (TypeSymbol)table.Find(name)![0];
        Alias("LongWord", cardinal);
        Alias("UInt32", cardinal);
        Alias("Int8", find("ShortInt"));
        Alias("UInt8", find("Byte"));
        Alias("Int16", find("SmallInt"));
        Alias("UInt16", find("Word"));

        var boolean = Ordinal("Boolean", TypeKind.Boolean, 1, 0, 1);
        Ordinal("ByteBool", TypeKind.Boolean, 1, 0, 1);
        Ordinal("WordBool", TypeKind.Boolean, 2, 0, 1);
        Ordinal("LongBool", TypeKind.Boolean, 4, 0, 1);

        var character = Ordinal("Char", TypeKind.Char, 2, 0, char.MaxValue);
        Alias("WideChar", character);
        var ansiChar = Ordinal("AnsiChar", TypeKind.Char, 1, 0, byte.MaxValue);
        // UTF8Char is AnsiChar and PUTF8Char PAnsiChar, as dcc64 37.0's System declares them (an overload of each is E2004;
        // TO-DO-PAS "Native Pascal: Pointer Arithmetic as dcc64 Allows It").
        Alias("UTF8Char", ansiChar);

        Type("Single", TypeKind.Real, 4, 4);
        foreach (var name in (string[])["Double", "Extended", "Currency", "Comp"]) Type(name, TypeKind.Real, 8, 8);
        // Turbo Pascal's real of 6 bytes, aligned as its three words (Lowerer.Real48.cs).
        Type("Real48", TypeKind.Real, 6, 2);
        // Real, a type of its own of 8 bytes beside Double, as dcc64 37.0 takes it: a var parameter of Double does not take
        // it (E2033), overloads of both are declared, E2010 names it 'Real'; ranked as a Double among overloads (Conversions'
        // WideningRealRank, LossyRank, FloatPrecision), lowered as one (TO-DO-PAS "Native Pascal: Real as a Type of Its Own").
        Type("Real", TypeKind.Real, 8, 8);

        // string is UnicodeString, and DCC names it string.
        var unicodeString = Type("string", TypeKind.String);
        Alias("UnicodeString", unicodeString);
        Type("AnsiString", TypeKind.String).CodePage = 0;
        Type("RawByteString", TypeKind.String).CodePage = 0xFFFF;
        Type("UTF8String", TypeKind.String).CodePage = 65001;
        Type("WideString", TypeKind.String);
        Type("ShortString", TypeKind.String, 256, 1).MaxLength = 255;
        // A var parameter's open string (Binder.BindParameters), a short string of 255 to the routine, of its argument's
        // greatest length at run time (TO-DO-PAS "Native Pascal: A var ShortString Parameter as an Open String").
        var openString = Type("OpenString", TypeKind.String, 256, 1);
        openString.MaxLength = 255;
        openString.IsOpenString = true;

        var pointer = Type("Pointer", TypeKind.Pointer);
        // PChar and PAnsiChar move by + and - and are indexed (P[I]) where {$POINTERMATH} is off too, as Delphi's are; a
        // pointer to a character type a program declares is not indexed so (TO-DO-PAS "Native Pascal: A Pointer to an
        // Array Indexed as the Array", its probes of dcc64).
        var pChar = Pointer("PChar", character);
        pChar.PointerMath = true;
        Alias("PWideChar", pChar);
        Pointer("PAnsiChar", ansiChar).PointerMath = true;
        Alias("PUTF8Char", find("PAnsiChar"));
        foreach (var target in (string[])["Byte", "Word", "Integer", "Cardinal", "Int64", "UInt64", "NativeInt", "NativeUInt",
            "Single", "Double", "Extended", "Boolean", "ShortInt", "SmallInt"])
            Pointer("P" + target, find(target));
        // PByte moves by + and -, as Delphi's System declares it under {$POINTERMATH ON}.
        find("PByte").PointerMath = true;
        Pointer("PPointer", pointer);
        Pointer("PUnicodeString", unicodeString);
        Alias("PString", find("PUnicodeString"));
        // System's other pointers of built-in types (TO-DO-PAS "Native Pascal: System's Remaining Pointer Types"), as dcc64
        // 37.0's System declares them: PLongint, PLongWord, PFixedInt, PFixedUInt, WordBool's and LongBool's, the byte
        // strings', WideString's and Comp's each a type of its own; PUInt32 PCardinal. Its System declares no PInt8, PUInt8,
        // PInt16, PUInt16, PInt32, PByteBool or PText (E2003; TO-DO-PAS "Native Pascal: Pointer Arithmetic as dcc64 Allows It").
        Pointer("PLongint", integer);
        Pointer("PLongWord", cardinal);
        foreach (var target in (string[])["FixedInt", "FixedUInt", "WordBool", "LongBool", "AnsiString", "RawByteString", "UTF8String",
            "WideString", "Comp"])
            Pointer("P" + target, find(target));
        Alias("PUInt32", find("PCardinal"));

        // 32 bytes on 64-bit, 24 bytes on Win32, matching TVarData in memory (VRef at offset 16, two words wide).
        Type("Variant", TypeKind.Variant, pointerSize == 4 ? 24 : 32, 8);
        Type("OleVariant", TypeKind.Variant, pointerSize == 4 ? 24 : 32, 8);
        var text = UnsizedType("Text", TypeKind.File, pointerSize);
        Alias("TextFile", text);
        // The untyped file type, which the keyword file names (Binder.ResolveType), System.file and &file too, one type
        // wherever it is written, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: System.file as the Untyped File Type").
        UnsizedType("file", TypeKind.File, pointerSize);

        void Constant(string name, TypeSymbol type, object value) =>
            table.Add(new ConstantSymbol(name, null) { Container = unit, Type = type, Value = value });

        Constant("False", boolean, false);
        Constant("True", boolean, true);
        Constant("MaxInt", integer, (long)int.MaxValue);
        Constant("MaxLongInt", integer, (long)int.MaxValue);
        Constant("CompilerVersion", find("Extended"), 37.0);
        Constant("RTLVersion", find("Extended"), 37.0);
        Constant("sLineBreak", unicodeString, "\r\n");

        for (var intrinsic = Intrinsic.Abs; intrinsic <= Intrinsic.WriteLn; intrinsic++)
        {
            var kind = IsProcedure(intrinsic) ? RoutineKind.Procedure : RoutineKind.Function;
            table.Add(new RoutineSymbol(intrinsic.ToString(), kind, null) { Container = unit, Intrinsic = intrinsic });
        }

        var nil = new TypeSymbol("nil", TypeKind.Nil, null) { Container = unit, Layout = (pointerSize, pointerSize) };
        types = new BuiltinTypes(integer, boolean, character, unicodeString, pointer, find("Extended"), int64, cardinal, uint64,
            ansiChar, nil);
        return unit;
    }
}

/// <summary>The built-in types the binder gives expressions it types itself (literals, constants, typecasts), and nil's.</summary>
internal sealed record BuiltinTypes(TypeSymbol Integer, TypeSymbol Boolean, TypeSymbol Char, TypeSymbol String, TypeSymbol Pointer,
    TypeSymbol Extended, TypeSymbol Int64, TypeSymbol Cardinal, TypeSymbol UInt64, TypeSymbol AnsiChar, TypeSymbol Nil);

// Delphi's types and constant expressions (TO-DO-PAS "Native Pascal: Types and Constant Expressions"): the sizes,
// alignments and field offsets DCC gives on Win64, ordinal types' bounds, the values and types of constant expressions,
// and type identity, compatibility and assignment compatibility, checked on a program compiled from memory.
using NativePascal.Aster.Text;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;

namespace PascalSemantics;

static class TypeChecks
{
    const string Program = """
        program Types;
        const
          AnsiA = AnsiChar(97);
          AnsiZ = AnsiChar(122);
        type
          TColor = (Red, Green, Blue);
          TBig = (Small, Large = 300);
          {$Z4}
          TWide = (W0, W1);
          {$Z1}
          TDigit = 0..9;
          TLetters = 'a'..'z';
          TPrimary = Red..Blue;
          TNegative = -200..200;
          THuge = 0..5000000000;
          TByteSet = set of Byte;
          TSmallSet = set of 0..7;
          TMidSet = set of 8..23;
          TStraddle = set of 7..8;
          TThree = set of 5..20;
          TSix = set of 0..47;
          TLetterSet = set of TLetters;
          TControlSet = set of #0..#7;
          THighSet = set of #128..#255;
          TAnsiLetterSet = set of AnsiA..AnsiZ;
          TDescending = (Ten = 10, One = 1);
          TColorSet = set of TColor;
          TName = string[10];
          TPair = record A: Byte; B: Integer; end;
          TPacked = packed record A: Byte; B: Integer; end;
          TMixed = record A: Byte; D: Double; end;
          TByteInt64 = record A: Byte; B: Int64; end;
          TVector = record Low, High: Int64; end align 16;
          TEntry = record Next: Pointer; end align(16);
          THolder = record B: Byte; E: TEntry; C: Byte; end;
          TEntries = record B: Byte; Items: array[0..1] of TEntry; end;
          TPackedHolder = packed record B: Byte; E: TEntry; end;
          TAligned16 = record A: Byte; end align 16;
          TInt64Aligned4 = record A: Int64; end align 4;
          TInt64Holder = record B: Byte; I: TInt64Aligned4; end;
          TPackedAligned = packed record A: Byte; B: Int64; end align 8;
          {$A4}
          TAligned4 = record A: Byte; D: Double; end;
          {$A8}
          TVariant = record
            Tag: Byte;
            case Kind: Byte of
              0: (I: Integer);
              1: (D: Double; W: Word);
          end;
          TFlags = array[Boolean] of Integer;
          TMatrix = array[0..2, 0..3] of Word;
          TMethod = procedure of object;
          TFunc = reference to function: Integer;
          TCallback = reference to procedure;
          TProc = procedure;
          TEmpty = record end;
          TChars = record C: AnsiChar; W: WideChar; end;
          TBase = class X: Byte; end;
          TDerived = class(TBase) Y: Integer; end;
          TDistinct = type Integer;
          TDistinctPair = type TPair;
          PByteValue = ^Byte;
          PIntegerValue = ^Integer;
          HIconValue = type NativeUInt;
          TIconPair = record hIconValue: HIconValue; hIconSmall: HIconValue; end;
          TPriority = (PriorityHigh, PriorityLow, PriorityCount = PriorityLow, PriorityAfter);
        const
          I1 = 1 + 2 * 3;
          I2 = 7 div 2;
          I3 = -7 mod 3;
          I4 = 1 shl 31;
          I5 = $FFFFFFFF;
          I6 = High(Int64);
          I7 = High(UInt64);
          I8 = not 0;
          I9 = Byte(300);
          I10 = Integer($FFFFFFFF);
          I11 = SizeOf(TPair);
          I12 = Ord(High(TColor));
          I13 = Length('hello');
          I14 = Low(TDigit);
          I15 = $FF and $0F;
          I16 = Int64(MaxInt) + 1;
          I17 = Succ(Red);
          I18 = Round(2.5);
          I19 = Trunc(-2.7);
          I20 = Hi($1234);
          I21 = Swap($1234);
          I22 = Ord('A');
          I23 = Length(TFlags);
          I24 = High(TName);
          I26 = -1 shr 28;
          I27 = Int64(1) shl 40;
          R1 = 1 / 4;
          R2 = Pi * 2;
          S1 = 'abc' + 'def';
          S2 = 'x';
          S3 = Chr(65) + #66;
          B1 = Red < Blue;
          B2 = 'abc' < 'abd';
          B3 = 3 in [1..5];
          B4 = not (Green in [Red, Blue]);
          B5 = [1, 2] <= [1, 2, 3];
          B6 = Green not in [Red, Blue];
          P1 = PChar(10);
          P2 = PByteValue(0);
          P3 = Integer(P1);
          P4 = P1 = PChar(10);
          C1 = ^H;
          C2 = ^m;
          E1 = Ord(PriorityCount);
          E2 = Ord(PriorityAfter);
          Primaries = [Red, Blue];
          Typed: Integer = 5;
          Real1: Double = 3;
        begin
        end.
        """;

    public static void Run(Checks c)
    {
        var compilation = PascalCompilation.Create(SourceText.From(Program, @"C:\PascalSemantics\Types.dpr"), new CompilationOptions());
        // W1050 for the sets of WideChar subranges from #127 or below, TLetterSet and TControlSet, as dcc64 37.0 warns (TO-DO-PAS
        // "Native Pascal: W1050 as dcc64 Gives It"); THighSet's from #128 none.
        var unexpected = compilation.Diagnostics.Where(d => d.Id != "W1050").ToList();
        c.Check(unexpected.Count == 0, "Types.dpr: no diagnostics but W1050: " + string.Join("; ", unexpected));
        c.Check(compilation.Diagnostics.Count(d => d.Id == "W1050") == 2, "Types.dpr: W1050 for TLetterSet and TControlSet alone");
        var unit = compilation.MainUnit!;
        var system = compilation.System;
        TypeSymbol Type(string name) => (TypeSymbol)(unit.Interface.Find(name) ?? system.Interface.Find(name))!.First(s => s is TypeSymbol);
        ConstantSymbol Constant(string name) => (ConstantSymbol)unit.Interface.Find(name)![0];

        Sizes(c, Type);
        Records(c, Type);
        Bounds(c, Type);
        Values(c, Constant, Type);
        Relations(c, Type, Constant);
        SystemPointers(c, system);
    }

    /// <summary>System's pointer types and their targets (TO-DO-PAS "Native Pascal: System's Remaining Pointer Types").</summary>
    static void SystemPointers(Checks c, UnitSymbol system)
    {
        TypeSymbol SystemType(string name) => (TypeSymbol)system.Interface.Find(name)!.First(s => s is TypeSymbol);
        (string Pointer, string Target)[] pointers =
        [
            ("PLongint", "Integer"), ("PLongWord", "Cardinal"), ("PUInt32", "Cardinal"), ("PFixedInt", "FixedInt"), ("PFixedUInt", "FixedUInt"),
            ("PWordBool", "WordBool"), ("PLongBool", "LongBool"), ("PUCS2Char", "Char"), ("PAnsiString", "AnsiString"),
            ("PRawByteString", "RawByteString"), ("PUTF8String", "UTF8String"), ("PWideString", "WideString"), ("PDateTime", "TDateTime"),
            ("PComp", "Comp"), ("PInterface", "IInterface"), ("PMethod", "TMethod"), ("PTextBuf", "TTextBuf"), ("PUTF8Char", "AnsiChar"),
        ];
        foreach (var (pointer, target) in pointers)
        {
            var type = TypeRelations.Root(SystemType(pointer));
            c.Check(type.TypeKind == TypeKind.Pointer && type.ElementType is { } element && TypeRelations.Root(element) == TypeRelations.Root(SystemType(target)),
                pointer + " points to " + target);
            c.Equal<int?>(8, type.Size, "SizeOf(" + pointer + ")");
        }
        // dcc64 37.0's System declares none of these (TO-DO-PAS "Native Pascal: Pointer Arithmetic as dcc64 Allows It"; PObject,
        // which System.Generics.Collections declares, and PFileRec: TO-DO-PAS "Native Pascal: System's PObject and PFileRec
        // Beside dcc64's System", the run-time library's own _PObject and _PFileRec in their stead).
        foreach (var absent in (string[])["PInt8", "PUInt8", "PInt16", "PUInt16", "PInt32", "PByteBool", "PText", "PExtended80", "PClass", "PObject", "PFileRec"])
            c.Check(system.Interface.Find(absent) is null || !system.Interface.Find(absent)!.Any(s => s is TypeSymbol), "System declares no " + absent);
        c.Equal(SystemType("PAnsiChar"), SystemType("PUTF8Char"), "PUTF8Char is PAnsiChar");
        c.Equal(SystemType("AnsiChar"), SystemType("UTF8Char"), "UTF8Char is AnsiChar");
        c.Equal(SystemType("PCardinal"), SystemType("PUInt32"), "PUInt32 is PCardinal");
        c.Check(SystemType("PLongint") != SystemType("PInteger"), "PLongint is a type of its own, as Delphi's");
        c.Equal<int?>(10, SystemType("Extended80").Size, "SizeOf(Extended80)");
        c.Equal<int?>(16, SystemType("TMethod").Size, "SizeOf(TMethod)");
        c.Equal<int?>(128, SystemType("TTextBuf").Size, "SizeOf(TTextBuf)");

        // What Delphi's Windows units and the VCL take from System (TO-DO-PAS "Native Pascal: System's and System.Types'
        // Declarations for Delphi's Windows Units").
        (string Pointer, string Target)[] windowsPointers =
        [
            ("PPWideChar", "PWideChar"), ("PPAnsiChar", "PAnsiChar"), ("PPChar", "PChar"), ("PMarshaledString", "MarshaledString"),
            ("PMarshaledAString", "MarshaledAString"), ("PResStringRec", "TResStringRec"), ("PLibModule", "TLibModule"),
        ];
        foreach (var (pointer, target) in windowsPointers)
        {
            var type = TypeRelations.Root(SystemType(pointer));
            c.Check(type.TypeKind == TypeKind.Pointer && type.ElementType is { } element && TypeRelations.Root(element) == TypeRelations.Root(SystemType(target)),
                pointer + " points to " + target);
        }
        (string Alias, string Type)[] aliases =
        [
            ("IntPtr", "NativeInt"), ("UIntPtr", "NativeUInt"), ("HMODULE", "NativeUInt"), ("HRSRC", "NativeUInt"), ("MarshaledString", "PChar"),
            ("MarshaledAString", "PAnsiChar"),
        ];
        foreach (var (alias, type) in aliases)
            c.Equal(TypeRelations.Root(SystemType(type)), TypeRelations.Root(SystemType(alias)), alias + " is " + type);
        c.Check(SystemType("TDate") != SystemType("TDateTime") && TypeRelations.Root(SystemType("TDate")).TypeKind == TypeKind.Real,
            "TDate is a real type of its own");
        c.Equal<int?>(16, SystemType("TResStringRec").Size, "SizeOf(TResStringRec)");
        c.Equal<int?>(56, SystemType("TLibModule").Size, "SizeOf(TLibModule)");
        var dispatch = TypeRelations.Root(SystemType("IDispatch"));
        c.Check(dispatch.TypeKind == TypeKind.Interface && dispatch.BaseType is { } parent && TypeRelations.Root(parent) == TypeRelations.Root(SystemType("IInterface")),
            "IDispatch is an interface of IUnknown's");
        SystemTypesUnit(c);
    }

    /// <summary>
    /// What Delphi's Windows units and the VCL take from System.Types (TO-DO-PAS "Native Pascal: System's and System.Types'
    /// Declarations for Delphi's Windows Units"): DWORD and PByte as System's, Windows' names of the records, and the
    /// layouts of TSmallPoint, TRect (its corners over its edges), TPointF and TRectF.
    /// </summary>
    static void SystemTypesUnit(Checks c)
    {
        var compilation = PascalCompilation.Create(SourceText.From("program P; uses System.Types; begin end.", @"C:\PascalSemantics\P.dpr"), new CompilationOptions());
        c.Check(compilation.Diagnostics.Count == 0, "uses System.Types: no diagnostics: " + string.Join("; ", compilation.Diagnostics));
        var types = compilation.Units.First(u => u.Name.Equals("System.Types", StringComparison.OrdinalIgnoreCase));
        TypeSymbol Type(string name) => (TypeSymbol)(types.Interface.Find(name) ?? compilation.System.Interface.Find(name))!.First(s => s is TypeSymbol);
        c.Equal(TypeRelations.Root(Type("Cardinal")), TypeRelations.Root(Type("DWORD")), "System.Types' DWORD is a Cardinal");
        c.Equal(Type("Integer"), Type("FixedInt"), "FixedInt is Integer, as Delphi's on Windows");
        c.Equal(Type("Cardinal"), Type("FixedUInt"), "FixedUInt is Cardinal, as Delphi's on Windows");
        c.Equal(TypeRelations.Root((TypeSymbol)compilation.System.Interface.Find("PByte")!.First(s => s is TypeSymbol)), TypeRelations.Root(Type("PByte")),
            "System.Types' PByte is System's");
        c.Equal(TypeRelations.Root(Type("TPoint")), TypeRelations.Root(Type("tagPOINT")), "tagPOINT is TPoint");
        c.Equal(TypeRelations.Root(Type("TSize")), TypeRelations.Root(Type("SIZE")), "SIZE is TSize");
        void Layout(string name, int size, params (string Field, int Offset)[] fields)
        {
            var type = TypeRelations.Root(Type(name));
            c.Equal<int?>(size, type.Size, "SizeOf(" + name + ")");
            foreach (var (field, offset) in fields)
                c.Equal<int?>(offset, type.Members?.Find(field)?.OfType<FieldSymbol>().FirstOrDefault()?.Offset, name + "." + field + "'s offset");
        }
        Layout("TSmallPoint", 4, ("x", 0), ("y", 2));
        Layout("TRect", 16, ("Left", 0), ("Top", 4), ("Right", 8), ("Bottom", 12), ("TopLeft", 0), ("BottomRight", 8));
        Layout("TPointF", 8, ("X", 0), ("Y", 4));
        Layout("TRectF", 16, ("Left", 0), ("Bottom", 12), ("TopLeft", 0), ("BottomRight", 8));
    }

    static void Sizes(Checks c, Func<string, TypeSymbol> type)
    {
        (string Name, int Size)[] sizes =
        [
            ("ShortInt", 1), ("Byte", 1), ("SmallInt", 2), ("Word", 2), ("Integer", 4), ("Cardinal", 4), ("Int64", 8), ("UInt64", 8),
            ("NativeInt", 8), ("NativeUInt", 8), ("Pointer", 8), ("string", 8), ("AnsiString", 8), ("WideString", 8), ("ShortString", 256),
            ("TName", 11), ("Char", 2), ("AnsiChar", 1), ("Boolean", 1), ("ByteBool", 1), ("WordBool", 2), ("LongBool", 4),
            ("Single", 4), ("Double", 8), ("Extended", 8), ("Currency", 8), ("Comp", 8), ("Variant", 32), ("IInterface", 16), ("TGUID", 16), ("TObject", 8),
            ("TByteSet", 32), ("TSmallSet", 1), ("TMidSet", 2), ("TStraddle", 2), ("TThree", 4), ("TSix", 8), ("TLetterSet", 32), ("TControlSet", 32), ("THighSet", 16), ("TAnsiLetterSet", 4), ("TColorSet", 1), ("TColor", 1), ("TBig", 2), ("TWide", 4),
            ("TDigit", 1), ("TLetters", 2), ("TPrimary", 1), ("TNegative", 2), ("THuge", 8), ("TFlags", 8), ("TMatrix", 24),
            ("TMethod", 8), ("TFunc", 8), ("TProc", 8), ("TEmpty", 0), ("TDistinct", 4), ("TDistinctPair", 8), ("PByteValue", 8),
        ];
        foreach (var (name, size) in sizes) c.Equal<int?>(size, type(name).Size, "SizeOf(" + name + ")");
        c.Equal(type("TFileRec").Size, type("Text").Size, "SizeOf(Text) is the System unit's TFileRec's");
        c.Equal(type("TFileRec").Alignment, type("Text").Alignment, "Text's alignment is TFileRec's");
        // A set of 3 bytes held in 4 and of 5 to 7 in 8, and a set of a subrange of WideChar from #127 or below laid out over
        // #0..#255 (one of AnsiChar keeping its bounds), as dcc64 37.0 lays them out (TO-DO-PAS "Native Pascal:
        // System.UITypes for the VCL"); every set aligned as bytes, whatever its size (TO-DO-PAS "Native Pascal: Sets
        // Aligned as Bytes").
        c.Equal(1, type("TThree").Alignment, "a 3-byte set's alignment");
        c.Equal(1, type("TSix").Alignment, "a 6-byte set's alignment");
        c.Equal(1, type("TStraddle").Alignment, "a 2-byte set's alignment");
        c.Equal(1, type("TByteSet").Alignment, "a 32-byte set's alignment");
    }

    static void Records(Checks c, Func<string, TypeSymbol> type)
    {
        void Layout(string name, int size, int alignment, params (string Field, int Offset)[] fields)
        {
            var record = type(name);
            c.Equal<int?>(size, record.Size, "SizeOf(" + name + ")");
            c.Equal(alignment, record.Alignment, name + "'s alignment");
            foreach (var (field, offset) in fields)
            {
                var symbol = record.Members!.Find(field)?[0] as FieldSymbol;
                c.Equal<int?>(offset, symbol?.Offset, name + "." + field + "'s offset");
            }
        }

        Layout("TPair", 8, 4, ("A", 0), ("B", 4));
        Layout("TPacked", 5, 1, ("A", 0), ("B", 1));
        Layout("TMixed", 16, 8, ("A", 0), ("D", 8));
        Layout("TByteInt64", 16, 8, ("B", 8));
        Layout("TAligned4", 12, 4, ("D", 4));
        // A field's type named as an earlier field (TO-DO-PAS "Native Pascal: Delphi's Windows Units' Smaller Constructs").
        Layout("TIconPair", 16, 8, ("hIconValue", 0), ("hIconSmall", 8));
        // Delphi 13's end align N: the record's alignment N, above or below its fields', its size a multiple of it, nothing
        // for a packed record, and a record holding one capping it at {$A} as any type, as dcc64 37.0 lays them out (TO-DO-PAS
        // "Native Pascal: An end align N Record's Field Capped by {$A}").
        Layout("TVector", 16, 16, ("Low", 0), ("High", 8));
        Layout("TEntry", 16, 16, ("Next", 0));
        Layout("THolder", 32, 8, ("B", 0), ("E", 8), ("C", 24));
        Layout("TEntries", 40, 8, ("B", 0), ("Items", 8));
        Layout("TPackedHolder", 17, 1, ("B", 0), ("E", 1));
        Layout("TAligned16", 16, 16, ("A", 0));
        Layout("TInt64Aligned4", 8, 4, ("A", 0));
        Layout("TInt64Holder", 12, 4, ("B", 0), ("I", 4));
        Layout("TPackedAligned", 9, 1, ("A", 0), ("B", 1));
        Layout("TVariant", 24, 8, ("Tag", 0), ("Kind", 1), ("I", 8), ("D", 8), ("W", 16));
        Layout("TChars", 4, 2, ("C", 0), ("W", 2));
        Layout("TGUID", 16, 4, ("D1", 0), ("D2", 4), ("D3", 6), ("D4", 8));
    }

    static void Bounds(Checks c, Func<string, TypeSymbol> type)
    {
        void Range(string name, decimal low, decimal high)
        {
            c.Equal<decimal?>(low, type(name).Low, "Low(" + name + ")");
            c.Equal<decimal?>(high, type(name).High, "High(" + name + ")");
        }

        Range("Integer", int.MinValue, int.MaxValue);
        Range("UInt64", 0, ulong.MaxValue);
        Range("Char", 0, 65535);
        Range("Boolean", 0, 1);
        Range("TColor", 0, 2);
        Range("TBig", 0, 300);
        Range("TDescending", 1, 10);
        Range("TDigit", 0, 9);
        Range("TLetters", 97, 122);
        Range("TNegative", -200, 200);
        Range("TDistinct", int.MinValue, int.MaxValue);
        c.Check(type("TPrimary") is { TypeKind: TypeKind.Subrange, BaseType.Name: "TColor" }, "TPrimary is a subrange of TColor");
        c.Check(type("TLetters").BaseType?.Name == "Char", "TLetters is a subrange of Char");
        c.Check(type("THuge").BaseType?.Name == "Int64", "THuge is a subrange of Int64");
        c.Check(!type("Double").IsOrdinal && !type("string").IsOrdinal, "Double and string are not ordinal");
    }

    static void Values(Checks c, Func<string, ConstantSymbol> constant, Func<string, TypeSymbol> type)
    {
        void Value(string name, object expected, string typeName)
        {
            var symbol = constant(name);
            c.Equal(expected, symbol.Value, name + "'s value");
            c.Equal(typeName, symbol.Type?.Name, name + "'s type");
        }

        Value("I1", 7L, "Integer");
        Value("I2", 3L, "Integer");
        Value("I3", -1L, "Integer");
        Value("I4", (long)int.MinValue, "Integer");
        Value("I5", (long)uint.MaxValue, "Cardinal");
        Value("I6", long.MaxValue, "Int64");
        Value("I7", ulong.MaxValue, "UInt64");
        Value("I8", -1L, "Integer");
        Value("I9", 44L, "Byte");
        Value("I10", -1L, "Integer");
        Value("I11", 8L, "Integer");
        Value("I12", 2L, "ShortInt");
        Value("I13", 5L, "Integer");
        Value("I14", 0L, "TDigit");
        Value("I15", 15L, "Integer");
        Value("I16", 2147483648L, "Int64");
        Value("I17", 1L, "TColor");
        Value("I18", 2L, "Int64");
        Value("I19", -2L, "Int64");
        Value("I20", 0x12L, "Byte");
        Value("I21", 0x3412L, "Integer");
        Value("I22", 65L, "Word");
        Value("I23", 2L, "Integer");
        Value("I24", 10L, "Integer");
        // No I25: a conditional expression is no constant, dcc64 37.0's E2026 for I25 = if I1 > 5 then 10 else 20 (TO-DO-PAS
        // "Native Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64", its probe; the corpus's
        // ConditionalNotConstant).
        Value("I26", 15L, "Integer");
        Value("I27", 1L << 40, "Int64");
        Value("R1", 0.25, "Extended");
        Value("R2", Math.PI * 2, "Extended");
        Value("S1", "abcdef", "string");
        Value("S2", 'x', "Char");
        Value("S3", "AB", "string");
        Value("B1", true, "Boolean");
        Value("B2", true, "Boolean");
        Value("B3", true, "Boolean");
        Value("B4", true, "Boolean");
        Value("B5", true, "Boolean");
        Value("B6", true, "Boolean");
        // TO-DO-PAS "Native Pascal: Delphi's Windows Units' Smaller Constructs": constant pointers, control characters,
        // an enumeration's element given by another.
        Value("P1", new PointerValue(10), "PChar");
        Value("P2", NilValue.Instance, "PByteValue");
        Value("P3", 10L, "Integer");
        Value("P4", true, "Boolean");
        Value("C1", (char)8, "Char");
        Value("C2", (char)13, "Char");
        Value("E1", 1L, "ShortInt");
        Value("E2", 2L, "ShortInt");
        c.Equal("[0, 2]", constant("Primaries").Value?.ToString(), "Primaries' value");
        c.Check(constant("Primaries").Type?.ElementType?.Name == "TColor", "Primaries is a set of TColor");
        c.Check(constant("Typed") is { IsTyped: true, Value: 5L }, "Typed is a typed constant of 5");
        c.Check(constant("Real1").Value is 3.0, "Real1, a Double, holds 3 as a real");
    }

    static void Relations(Checks c, Func<string, TypeSymbol> type, Func<string, ConstantSymbol> constant)
    {
        void Assignable(string target, string source, bool expected) =>
            c.Equal(expected, TypeRelations.IsAssignable(type(target), type(source)), target + " := " + source);

        Assignable("Integer", "Byte", true);
        Assignable("Byte", "Integer", true);
        Assignable("Integer", "Double", false);
        Assignable("Double", "Integer", true);
        Assignable("string", "Char", true);
        Assignable("Char", "string", false);
        Assignable("AnsiChar", "Char", true);
        Assignable("TBase", "TDerived", true);
        Assignable("TDerived", "TBase", false);
        Assignable("TColor", "Integer", false);
        Assignable("TColor", "TPrimary", true);
        Assignable("TDigit", "Integer", true);
        Assignable("TPair", "TPair", true);
        Assignable("TPair", "TPacked", false);
        Assignable("TPair", "TDistinctPair", false);
        Assignable("TDistinct", "Integer", true);
        Assignable("Pointer", "PIntegerValue", true);
        Assignable("PIntegerValue", "Pointer", true);
        Assignable("PIntegerValue", "PByteValue", false);
        Assignable("TMethod", "TProc", false);
        Assignable("TCallback", "TProc", true);
        Assignable("TCallback", "TMethod", true);
        Assignable("TFunc", "TProc", false);
        Assignable("Variant", "Integer", true);
        Assignable("TColorSet", "TSmallSet", false);
        c.Check(TypeRelations.IsAssignable(type("TColorSet"), constant("Primaries").Type!), "TColorSet := [Red, Blue]");
        c.Check(!TypeRelations.IsIdentical(type("TDistinct"), type("Integer")), "type Integer is not Integer");
        c.Check(TypeRelations.IsIdentical(type("LongInt"), type("Integer")), "LongInt is Integer");
        c.Check(TypeRelations.AreCompatible(type("Integer"), type("Double")), "Integer and Double are compatible");
        c.Check(TypeRelations.AreCompatible(type("string"), type("Char")), "string and Char are compatible");
        c.Check(!TypeRelations.AreCompatible(type("TColor"), type("Integer")), "TColor and Integer are not compatible");
        c.Check(!TypeRelations.AreCompatible(type("Boolean"), type("Integer")), "Boolean and Integer are not compatible");
    }
}

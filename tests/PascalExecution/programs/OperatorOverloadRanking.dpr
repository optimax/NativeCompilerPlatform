program OperatorOverloadRanking;
{ Records' class operators Implicit ranked among overloads beside the standard conversions, as dcc64 37.0 ranks them
  (TO-DO-PAS "Native Pascal: Operators Ranked Beside Standard Conversions"). A record with operators to two types given
  to overloads of the two takes the one dcc64 ranks first by the types: the larger integer, an unsigned one before a
  signed one of its size, an integer before a real but a Comp before an 8-byte integer, the larger real, a string before
  a character or a pointer to characters of its kind and after one of the other kind, string before WideString before
  the byte strings, UTF8String before AnsiString before ShortString, a typed pointer before Pointer, an ancestor before
  its descendant. A record's operator that takes the argument as it is, beside another overload: a Variant holding an
  interface goes to IInterface, a class reference to Pointer (on two arguments too), a PChar to the operator before
  TClass, a PAnsiChar to it before ShortString. Ord of a record through the operator dcc64 takes for a ShortInt, its
  low byte or its own byte; a constant beyond an operator's parameter passed cut. A used unit's routine that is not
  declared overload beside a later unit's overloads is not among them. Each line: the call and the overload it took,
  or the value. The output is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  OperatorOverloadRankingA, OperatorOverloadRankingB;

type
  TBase = class end;
  TChild = class(TBase) end;
  TBaseClass = class of TBase;
  IFoo = interface end;
  TPair1 = record class operator Implicit(A: TPair1): ShortInt; class operator Implicit(A: TPair1): SmallInt; end;
  TPair2 = record class operator Implicit(A: TPair2): Byte; class operator Implicit(A: TPair2): ShortInt; end;
  TPair3 = record class operator Implicit(A: TPair3): Integer; class operator Implicit(A: TPair3): Word; end;
  TPair4 = record class operator Implicit(A: TPair4): Integer; class operator Implicit(A: TPair4): UInt64; end;
  TPair5 = record class operator Implicit(A: TPair5): Cardinal; class operator Implicit(A: TPair5): Integer; end;
  TPair6 = record class operator Implicit(A: TPair6): Int64; class operator Implicit(A: TPair6): UInt64; end;
  TPair7 = record class operator Implicit(A: TPair7): Byte; class operator Implicit(A: TPair7): Single; end;
  TPair8 = record class operator Implicit(A: TPair8): Int64; class operator Implicit(A: TPair8): Comp; end;
  TPair9 = record class operator Implicit(A: TPair9): UInt64; class operator Implicit(A: TPair9): Comp; end;
  TPair10 = record class operator Implicit(A: TPair10): Integer; class operator Implicit(A: TPair10): Comp; end;
  TPair11 = record class operator Implicit(A: TPair11): Integer; class operator Implicit(A: TPair11): Currency; end;
  TPair12 = record class operator Implicit(A: TPair12): Double; class operator Implicit(A: TPair12): Single; end;
  TPair13 = record class operator Implicit(A: TPair13): Real48; class operator Implicit(A: TPair13): Single; end;
  TPair14 = record class operator Implicit(A: TPair14): Extended; class operator Implicit(A: TPair14): Real48; end;
  TPair15 = record class operator Implicit(A: TPair15): Char; class operator Implicit(A: TPair15): string; end;
  TPair16 = record class operator Implicit(A: TPair16): Char; class operator Implicit(A: TPair16): AnsiString; end;
  TPair17 = record class operator Implicit(A: TPair17): AnsiChar; class operator Implicit(A: TPair17): string; end;
  TPair18 = record class operator Implicit(A: TPair18): AnsiChar; class operator Implicit(A: TPair18): ShortString; end;
  TPair19 = record class operator Implicit(A: TPair19): string; class operator Implicit(A: TPair19): WideString; end;
  TPair20 = record class operator Implicit(A: TPair20): AnsiString; class operator Implicit(A: TPair20): UTF8String; end;
  TPair21 = record class operator Implicit(A: TPair21): AnsiString; class operator Implicit(A: TPair21): ShortString; end;
  TPair22 = record class operator Implicit(A: TPair22): WideString; class operator Implicit(A: TPair22): AnsiString; end;
  TPair23 = record class operator Implicit(A: TPair23): RawByteString; class operator Implicit(A: TPair23): ShortString; end;
  TPair24 = record class operator Implicit(A: TPair24): PChar; class operator Implicit(A: TPair24): string; end;
  TPair25 = record class operator Implicit(A: TPair25): PChar; class operator Implicit(A: TPair25): AnsiString; end;
  TPair26 = record class operator Implicit(A: TPair26): PAnsiChar; class operator Implicit(A: TPair26): AnsiString; end;
  TPair27 = record class operator Implicit(A: TPair27): PAnsiChar; class operator Implicit(A: TPair27): string; end;
  TPair28 = record class operator Implicit(A: TPair28): PAnsiChar; class operator Implicit(A: TPair28): ShortString; end;
  TPair29 = record class operator Implicit(A: TPair29): Pointer; class operator Implicit(A: TPair29): PInteger; end;
  TPair30 = record class operator Implicit(A: TPair30): TChild; class operator Implicit(A: TPair30): TBase; end;
  TPair31 = record class operator Implicit(A: TPair31): IFoo; class operator Implicit(A: TPair31): IInterface; end;
  TFromVariant = record class operator Implicit(X: Variant): TFromVariant; end;
  TFromClass = record class operator Implicit(X: TBaseClass): TFromClass; end;
  TFromPChar = record class operator Implicit(X: PChar): TFromPChar; end;
  TFromPAnsiChar = record class operator Implicit(X: PAnsiChar): TFromPAnsiChar; end;
  TFromCardinal = record N: Int64; class operator Implicit(X: Cardinal): TFromCardinal; end;
  TFromWord = record N: Int64; class operator Implicit(X: Word): TFromWord; end;
  TToBoth = record class operator Implicit(A: TToBoth): Integer; class operator Implicit(A: TToBoth): Int64; end;
  TToWordShort = record class operator Implicit(A: TToWordShort): Word; class operator Implicit(A: TToWordShort): ShortInt; end;
  TToThree = record class operator Implicit(A: TToThree): Byte; class operator Implicit(A: TToThree): Cardinal;
    class operator Implicit(A: TToThree): SmallInt; end;
  TToCharByte = record class operator Implicit(A: TToCharByte): Char; class operator Implicit(A: TToCharByte): Byte; end;
  TToInteger = record N: Integer; class operator Implicit(A: TToInteger): Integer; end;
  TToByte = record N: Byte; class operator Implicit(A: TToByte): Byte; end;
  TToCardinal = record class operator Implicit(A: TToCardinal): Cardinal; end;

class operator TPair1.Implicit(A: TPair1): ShortInt; begin Result := Default(ShortInt); end;
class operator TPair1.Implicit(A: TPair1): SmallInt; begin Result := Default(SmallInt); end;
class operator TPair2.Implicit(A: TPair2): Byte; begin Result := Default(Byte); end;
class operator TPair2.Implicit(A: TPair2): ShortInt; begin Result := Default(ShortInt); end;
class operator TPair3.Implicit(A: TPair3): Integer; begin Result := Default(Integer); end;
class operator TPair3.Implicit(A: TPair3): Word; begin Result := Default(Word); end;
class operator TPair4.Implicit(A: TPair4): Integer; begin Result := Default(Integer); end;
class operator TPair4.Implicit(A: TPair4): UInt64; begin Result := Default(UInt64); end;
class operator TPair5.Implicit(A: TPair5): Cardinal; begin Result := Default(Cardinal); end;
class operator TPair5.Implicit(A: TPair5): Integer; begin Result := Default(Integer); end;
class operator TPair6.Implicit(A: TPair6): Int64; begin Result := Default(Int64); end;
class operator TPair6.Implicit(A: TPair6): UInt64; begin Result := Default(UInt64); end;
class operator TPair7.Implicit(A: TPair7): Byte; begin Result := Default(Byte); end;
class operator TPair7.Implicit(A: TPair7): Single; begin Result := Default(Single); end;
class operator TPair8.Implicit(A: TPair8): Int64; begin Result := Default(Int64); end;
class operator TPair8.Implicit(A: TPair8): Comp; begin Result := Default(Comp); end;
class operator TPair9.Implicit(A: TPair9): UInt64; begin Result := Default(UInt64); end;
class operator TPair9.Implicit(A: TPair9): Comp; begin Result := Default(Comp); end;
class operator TPair10.Implicit(A: TPair10): Integer; begin Result := Default(Integer); end;
class operator TPair10.Implicit(A: TPair10): Comp; begin Result := Default(Comp); end;
class operator TPair11.Implicit(A: TPair11): Integer; begin Result := Default(Integer); end;
class operator TPair11.Implicit(A: TPair11): Currency; begin Result := Default(Currency); end;
class operator TPair12.Implicit(A: TPair12): Double; begin Result := Default(Double); end;
class operator TPair12.Implicit(A: TPair12): Single; begin Result := Default(Single); end;
class operator TPair13.Implicit(A: TPair13): Real48; begin Result := Default(Real48); end;
class operator TPair13.Implicit(A: TPair13): Single; begin Result := Default(Single); end;
class operator TPair14.Implicit(A: TPair14): Extended; begin Result := Default(Extended); end;
class operator TPair14.Implicit(A: TPair14): Real48; begin Result := Default(Real48); end;
class operator TPair15.Implicit(A: TPair15): Char; begin Result := Default(Char); end;
class operator TPair15.Implicit(A: TPair15): string; begin Result := Default(string); end;
class operator TPair16.Implicit(A: TPair16): Char; begin Result := Default(Char); end;
class operator TPair16.Implicit(A: TPair16): AnsiString; begin Result := Default(AnsiString); end;
class operator TPair17.Implicit(A: TPair17): AnsiChar; begin Result := Default(AnsiChar); end;
class operator TPair17.Implicit(A: TPair17): string; begin Result := Default(string); end;
class operator TPair18.Implicit(A: TPair18): AnsiChar; begin Result := Default(AnsiChar); end;
class operator TPair18.Implicit(A: TPair18): ShortString; begin Result := Default(ShortString); end;
class operator TPair19.Implicit(A: TPair19): string; begin Result := Default(string); end;
class operator TPair19.Implicit(A: TPair19): WideString; begin Result := Default(WideString); end;
class operator TPair20.Implicit(A: TPair20): AnsiString; begin Result := Default(AnsiString); end;
class operator TPair20.Implicit(A: TPair20): UTF8String; begin Result := Default(UTF8String); end;
class operator TPair21.Implicit(A: TPair21): AnsiString; begin Result := Default(AnsiString); end;
class operator TPair21.Implicit(A: TPair21): ShortString; begin Result := Default(ShortString); end;
class operator TPair22.Implicit(A: TPair22): WideString; begin Result := Default(WideString); end;
class operator TPair22.Implicit(A: TPair22): AnsiString; begin Result := Default(AnsiString); end;
class operator TPair23.Implicit(A: TPair23): RawByteString; begin Result := Default(RawByteString); end;
class operator TPair23.Implicit(A: TPair23): ShortString; begin Result := Default(ShortString); end;
class operator TPair24.Implicit(A: TPair24): PChar; begin Result := Default(PChar); end;
class operator TPair24.Implicit(A: TPair24): string; begin Result := Default(string); end;
class operator TPair25.Implicit(A: TPair25): PChar; begin Result := Default(PChar); end;
class operator TPair25.Implicit(A: TPair25): AnsiString; begin Result := Default(AnsiString); end;
class operator TPair26.Implicit(A: TPair26): PAnsiChar; begin Result := Default(PAnsiChar); end;
class operator TPair26.Implicit(A: TPair26): AnsiString; begin Result := Default(AnsiString); end;
class operator TPair27.Implicit(A: TPair27): PAnsiChar; begin Result := Default(PAnsiChar); end;
class operator TPair27.Implicit(A: TPair27): string; begin Result := Default(string); end;
class operator TPair28.Implicit(A: TPair28): PAnsiChar; begin Result := Default(PAnsiChar); end;
class operator TPair28.Implicit(A: TPair28): ShortString; begin Result := Default(ShortString); end;
class operator TPair29.Implicit(A: TPair29): Pointer; begin Result := Default(Pointer); end;
class operator TPair29.Implicit(A: TPair29): PInteger; begin Result := Default(PInteger); end;
class operator TPair30.Implicit(A: TPair30): TChild; begin Result := Default(TChild); end;
class operator TPair30.Implicit(A: TPair30): TBase; begin Result := Default(TBase); end;
class operator TPair31.Implicit(A: TPair31): IFoo; begin Result := Default(IFoo); end;
class operator TPair31.Implicit(A: TPair31): IInterface; begin Result := Default(IInterface); end;
class operator TFromVariant.Implicit(X: Variant): TFromVariant; begin end;
class operator TFromClass.Implicit(X: TBaseClass): TFromClass; begin end;
class operator TFromPChar.Implicit(X: PChar): TFromPChar; begin end;
class operator TFromPAnsiChar.Implicit(X: PAnsiChar): TFromPAnsiChar; begin end;
class operator TFromCardinal.Implicit(X: Cardinal): TFromCardinal; begin Result.N := X; end;
class operator TFromWord.Implicit(X: Word): TFromWord; begin Result.N := X; end;
class operator TToBoth.Implicit(A: TToBoth): Integer; begin Result := 2; end;
class operator TToBoth.Implicit(A: TToBoth): Int64; begin Result := 3; end;
class operator TToWordShort.Implicit(A: TToWordShort): Word; begin Result := 5; end;
class operator TToWordShort.Implicit(A: TToWordShort): ShortInt; begin Result := 6; end;
class operator TToThree.Implicit(A: TToThree): Byte; begin Result := 7; end;
class operator TToThree.Implicit(A: TToThree): Cardinal; begin Result := 8; end;
class operator TToThree.Implicit(A: TToThree): SmallInt; begin Result := 9; end;
class operator TToCharByte.Implicit(A: TToCharByte): Char; begin Result := 'c'; end;
class operator TToCharByte.Implicit(A: TToCharByte): Byte; begin Result := 10; end;
class operator TToInteger.Implicit(A: TToInteger): Integer; begin Result := A.N; end;
class operator TToByte.Implicit(A: TToByte): Byte; begin Result := A.N; end;
class operator TToCardinal.Implicit(A: TToCardinal): Cardinal; begin Result := 4000000200; end;

procedure Pair1(X: ShortInt); overload; begin WriteLn('ShortInt SmallInt: ShortInt'); end;
procedure Pair1(X: SmallInt); overload; begin WriteLn('ShortInt SmallInt: SmallInt'); end;
procedure Pair2(X: Byte); overload; begin WriteLn('Byte ShortInt: Byte'); end;
procedure Pair2(X: ShortInt); overload; begin WriteLn('Byte ShortInt: ShortInt'); end;
procedure Pair3(X: Integer); overload; begin WriteLn('Integer Word: Integer'); end;
procedure Pair3(X: Word); overload; begin WriteLn('Integer Word: Word'); end;
procedure Pair4(X: Integer); overload; begin WriteLn('Integer UInt64: Integer'); end;
procedure Pair4(X: UInt64); overload; begin WriteLn('Integer UInt64: UInt64'); end;
procedure Pair5(X: Cardinal); overload; begin WriteLn('Cardinal Integer: Cardinal'); end;
procedure Pair5(X: Integer); overload; begin WriteLn('Cardinal Integer: Integer'); end;
procedure Pair6(X: Int64); overload; begin WriteLn('Int64 UInt64: Int64'); end;
procedure Pair6(X: UInt64); overload; begin WriteLn('Int64 UInt64: UInt64'); end;
procedure Pair7(X: Byte); overload; begin WriteLn('Byte Single: Byte'); end;
procedure Pair7(X: Single); overload; begin WriteLn('Byte Single: Single'); end;
procedure Pair8(X: Int64); overload; begin WriteLn('Int64 Comp: Int64'); end;
procedure Pair8(X: Comp); overload; begin WriteLn('Int64 Comp: Comp'); end;
procedure Pair9(X: UInt64); overload; begin WriteLn('UInt64 Comp: UInt64'); end;
procedure Pair9(X: Comp); overload; begin WriteLn('UInt64 Comp: Comp'); end;
procedure Pair10(X: Integer); overload; begin WriteLn('Integer Comp: Integer'); end;
procedure Pair10(X: Comp); overload; begin WriteLn('Integer Comp: Comp'); end;
procedure Pair11(X: Integer); overload; begin WriteLn('Integer Currency: Integer'); end;
procedure Pair11(X: Currency); overload; begin WriteLn('Integer Currency: Currency'); end;
procedure Pair12(X: Double); overload; begin WriteLn('Double Single: Double'); end;
procedure Pair12(X: Single); overload; begin WriteLn('Double Single: Single'); end;
procedure Pair13(X: Real48); overload; begin WriteLn('Real48 Single: Real48'); end;
procedure Pair13(X: Single); overload; begin WriteLn('Real48 Single: Single'); end;
procedure Pair14(X: Extended); overload; begin WriteLn('Extended Real48: Extended'); end;
procedure Pair14(X: Real48); overload; begin WriteLn('Extended Real48: Real48'); end;
procedure Pair15(X: Char); overload; begin WriteLn('Char string: Char'); end;
procedure Pair15(X: string); overload; begin WriteLn('Char string: string'); end;
procedure Pair16(X: Char); overload; begin WriteLn('Char AnsiString: Char'); end;
procedure Pair16(X: AnsiString); overload; begin WriteLn('Char AnsiString: AnsiString'); end;
procedure Pair17(X: AnsiChar); overload; begin WriteLn('AnsiChar string: AnsiChar'); end;
procedure Pair17(X: string); overload; begin WriteLn('AnsiChar string: string'); end;
procedure Pair18(X: AnsiChar); overload; begin WriteLn('AnsiChar ShortString: AnsiChar'); end;
procedure Pair18(X: ShortString); overload; begin WriteLn('AnsiChar ShortString: ShortString'); end;
procedure Pair19(X: string); overload; begin WriteLn('string WideString: string'); end;
procedure Pair19(X: WideString); overload; begin WriteLn('string WideString: WideString'); end;
procedure Pair20(X: AnsiString); overload; begin WriteLn('AnsiString UTF8String: AnsiString'); end;
procedure Pair20(X: UTF8String); overload; begin WriteLn('AnsiString UTF8String: UTF8String'); end;
procedure Pair21(X: AnsiString); overload; begin WriteLn('AnsiString ShortString: AnsiString'); end;
procedure Pair21(X: ShortString); overload; begin WriteLn('AnsiString ShortString: ShortString'); end;
procedure Pair22(X: WideString); overload; begin WriteLn('WideString AnsiString: WideString'); end;
procedure Pair22(X: AnsiString); overload; begin WriteLn('WideString AnsiString: AnsiString'); end;
procedure Pair23(X: RawByteString); overload; begin WriteLn('RawByteString ShortString: RawByteString'); end;
procedure Pair23(X: ShortString); overload; begin WriteLn('RawByteString ShortString: ShortString'); end;
procedure Pair24(X: PChar); overload; begin WriteLn('PChar string: PChar'); end;
procedure Pair24(X: string); overload; begin WriteLn('PChar string: string'); end;
procedure Pair25(X: PChar); overload; begin WriteLn('PChar AnsiString: PChar'); end;
procedure Pair25(X: AnsiString); overload; begin WriteLn('PChar AnsiString: AnsiString'); end;
procedure Pair26(X: PAnsiChar); overload; begin WriteLn('PAnsiChar AnsiString: PAnsiChar'); end;
procedure Pair26(X: AnsiString); overload; begin WriteLn('PAnsiChar AnsiString: AnsiString'); end;
procedure Pair27(X: PAnsiChar); overload; begin WriteLn('PAnsiChar string: PAnsiChar'); end;
procedure Pair27(X: string); overload; begin WriteLn('PAnsiChar string: string'); end;
procedure Pair28(X: PAnsiChar); overload; begin WriteLn('PAnsiChar ShortString: PAnsiChar'); end;
procedure Pair28(X: ShortString); overload; begin WriteLn('PAnsiChar ShortString: ShortString'); end;
procedure Pair29(X: Pointer); overload; begin WriteLn('Pointer PInteger: Pointer'); end;
procedure Pair29(X: PInteger); overload; begin WriteLn('Pointer PInteger: PInteger'); end;
procedure Pair30(X: TChild); overload; begin WriteLn('TChild TBase: TChild'); end;
procedure Pair30(X: TBase); overload; begin WriteLn('TChild TBase: TBase'); end;
procedure Pair31(X: IFoo); overload; begin WriteLn('IFoo IInterface: IFoo'); end;
procedure Pair31(X: IInterface); overload; begin WriteLn('IFoo IInterface: IInterface'); end;

procedure FromVariant(X: TFromVariant); overload; begin WriteLn('FromVariant: TFromVariant'); end;
procedure FromVariant(X: IInterface); overload; begin WriteLn('FromVariant: IInterface'); end;
procedure VariantOrInteger(X: IInterface); overload; begin WriteLn('VariantOrInteger: IInterface'); end;
procedure VariantOrInteger(X: Integer); overload; begin WriteLn('VariantOrInteger: Integer'); end;
procedure FromClass(X: TFromClass); overload; begin WriteLn('FromClass: TFromClass'); end;
procedure FromClass(X: Pointer); overload; begin WriteLn('FromClass: Pointer'); end;
procedure ClassTwo(P: Pointer; I: Integer); overload; begin WriteLn('ClassTwo: Pointer, Integer'); end;
procedure ClassTwo(C: TClass; B: Byte); overload; begin WriteLn('ClassTwo: TClass, Byte'); end;
procedure FromPChar(X: TFromPChar); overload; begin WriteLn('FromPChar: TFromPChar'); end;
procedure FromPChar(X: TClass); overload; begin WriteLn('FromPChar: TClass'); end;
procedure FromPAnsiChar(X: TFromPAnsiChar); overload; begin WriteLn('FromPAnsiChar: TFromPAnsiChar'); end;
procedure FromPAnsiChar(X: ShortString); overload; begin WriteLn('FromPAnsiChar: ShortString'); end;
procedure TakeCardinal(R: TFromCardinal); begin WriteLn('TakeCardinal: ', R.N); end;

var
  V: Variant;
  C: TBaseClass;
  I: Integer;
  PC: PChar;
  PA: PAnsiChar;
  RC: TFromCardinal;
  RW: TFromWord;
  ToInteger: TToInteger;
  ToByte: TToByte;
begin
  Pair1(Default(TPair1));
  Pair2(Default(TPair2));
  Pair3(Default(TPair3));
  Pair4(Default(TPair4));
  Pair5(Default(TPair5));
  Pair6(Default(TPair6));
  Pair7(Default(TPair7));
  Pair8(Default(TPair8));
  Pair9(Default(TPair9));
  Pair10(Default(TPair10));
  Pair11(Default(TPair11));
  Pair12(Default(TPair12));
  Pair13(Default(TPair13));
  Pair14(Default(TPair14));
  Pair15(Default(TPair15));
  Pair16(Default(TPair16));
  Pair17(Default(TPair17));
  Pair18(Default(TPair18));
  Pair19(Default(TPair19));
  Pair20(Default(TPair20));
  Pair21(Default(TPair21));
  Pair22(Default(TPair22));
  Pair23(Default(TPair23));
  Pair24(Default(TPair24));
  Pair25(Default(TPair25));
  Pair26(Default(TPair26));
  Pair27(Default(TPair27));
  Pair28(Default(TPair28));
  Pair29(Default(TPair29));
  Pair30(Default(TPair30));
  Pair31(Default(TPair31));
  V := TInterfacedObject.Create as IInterface;
  FromVariant(V);
  VariantOrInteger(V);
  C := TBase;
  I := 1;
  FromClass(C);
  ClassTwo(C, I);
  PC := 'p';
  FromPChar(PC);
  PA := 'a';
  FromPAnsiChar(PA);
  WriteLn('Ord: ', Ord(Default(TToBoth)), ' ', Ord(Default(TToWordShort)), ' ', Ord(Default(TToThree)), ' ',
    Ord(Default(TToCharByte)), ' ', Ord(Default(TToCardinal)));
  ToInteger.N := 1000;
  ToByte.N := 200;
  WriteLn('Ord: ', Ord(ToInteger), ' ', Ord(ToByte), ' ', Ord(ToByte) + Ord(ToByte), ' ', Ord(ToInteger) * 3);
  RC := -1;
  WriteLn('RC: ', RC.N);
  RC := 5000000000;
  WriteLn('RC: ', RC.N);
  TakeCardinal(-2);
  RW := 70000;
  WriteLn('RW: ', RW.N);
  SQ(1, 2);
  SQ(SmallInt(3), SmallInt(4));
  SR(1, 2);
end.

(* Libraries: OperatorOverloadRankingA OperatorOverloadRankingB *)
(* Output:
ShortInt SmallInt: SmallInt
Byte ShortInt: Byte
Integer Word: Integer
Integer UInt64: UInt64
Cardinal Integer: Cardinal
Int64 UInt64: UInt64
Byte Single: Byte
Int64 Comp: Comp
UInt64 Comp: Comp
Integer Comp: Integer
Integer Currency: Integer
Double Single: Double
Real48 Single: Real48
Extended Real48: Extended
Char string: string
Char AnsiString: Char
AnsiChar string: AnsiChar
AnsiChar ShortString: ShortString
string WideString: string
AnsiString UTF8String: UTF8String
AnsiString ShortString: AnsiString
WideString AnsiString: WideString
RawByteString ShortString: RawByteString
PChar string: string
PChar AnsiString: PChar
PAnsiChar AnsiString: AnsiString
PAnsiChar string: PAnsiChar
PAnsiChar ShortString: PAnsiChar
Pointer PInteger: PInteger
TChild TBase: TBase
IFoo IInterface: IInterface
FromVariant: IInterface
VariantOrInteger: IInterface
FromClass: Pointer
ClassTwo: Pointer, Integer
FromPChar: TFromPChar
FromPAnsiChar: TFromPAnsiChar
Ord: 3 6 9 10 -56
Ord: -24 200 400 -72
RC: 4294967295
RC: 705032704
TakeCardinal: 4294967294
RW: 4464
SQ: B Integer
SQ: B Integer
SR: B Integer
*)

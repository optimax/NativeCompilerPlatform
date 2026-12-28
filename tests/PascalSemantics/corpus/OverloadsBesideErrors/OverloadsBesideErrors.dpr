program OverloadsBesideErrors;

{ Overloads beside an argument in error (TO-DO-PAS "Native Pascal: Overloads Decided Beside an Argument in Error"), as
  dcc64 37.0 reports them: no overload is chosen, but E2250 where none takes the arguments with the one in error taken
  as an Integer that is no variable (an integer, a real, a Variant or an untyped parameter takes it; a var parameter, an
  open array, a string, a character, a Boolean, an enumeration, a pointer, an object, a set, a record, a procedural type,
  an interface or a class reference does not), an undeclared name's, a member's, an operator's, after its first use too;
  and E2250 of the call after a routine's name that is its call's own error, taken as its first routine's result (a
  procedure's as no value). A call over two lines gives the call's E2250 on its second; on one line dcc64's flood control
  leaves it out within 10 columns of the argument's error. }

{$APPTYPE CONSOLE}

type
  TEnum = (eA, eB);
  TSet = set of Byte;
  TRec = record X: Integer; end;
  TProc = procedure;
  TClassRef = class of TObject;

function H(N: Integer): Integer; overload; begin Result := N end;
function H(S: string): Integer; overload; begin Result := 0 end;
function HN(S: string): string; overload; begin Result := S end;
function HN(N: Integer): Integer; overload; begin Result := N end;
function H3(N: Integer): Integer; begin Result := N end;
procedure PP(N: Integer); overload; begin end;
procedure PP(S: string); overload; begin end;
procedure O2(A, B: Integer); overload; begin end;
procedure O2(A, B: string); overload; begin end;
procedure PairO(A, B: Integer); overload; begin end;
procedure O1(A: Integer); overload; begin end;
procedure O1(A: string); overload; begin end;
procedure O3(A: Integer; B: string); overload; begin end;
procedure O3(A: string; B: Integer); overload; begin end;
procedure OD(A: Integer; B: Double); overload; begin end;
procedure OD(A: string; B: Double); overload; begin end;
procedure OV(A: Integer; B: Integer); overload; begin end;
procedure OV(A: Integer; B: Integer; C: Integer); overload; begin end;
procedure OX(A: Integer; B: Double); overload; begin end;
procedure OX(A: Double; B: Integer); overload; begin end;
procedure OZ(A: Integer; B: Integer); overload; begin end;
procedure OZ(A: Double; B: Integer); overload; begin end;
procedure OBool(A: Boolean); overload; begin end;
procedure OChar(A: Char); overload; begin end;
procedure OAnsiChar(A: AnsiChar); overload; begin end;
procedure ODouble(A: Double); overload; begin end;
procedure OSingle(A: Single); overload; begin end;
procedure OCurrency(A: Currency); overload; begin end;
procedure OInt64(A: Int64); overload; begin end;
procedure OByte(A: Byte); overload; begin end;
procedure OCardinal(A: Cardinal); overload; begin end;
procedure OUInt64(A: UInt64); overload; begin end;
procedure OVariant(A: Variant); overload; begin end;
procedure OStr(A: string); overload; begin end;
procedure OShort(A: ShortString); overload; begin end;
procedure OSet(A: TSet); overload; begin end;
procedure ORec(A: TRec); overload; begin end;
procedure OOpen(const A: array of Integer); overload; begin end;
procedure ODyn(A: TArray<Integer>); overload; begin end;
procedure OProc(A: TProc); overload; begin end;
procedure OIntf(A: IInterface); overload; begin end;
procedure OClassRef(A: TClassRef); overload; begin end;
procedure OPChar(A: PChar); overload; begin end;
procedure OPointer(A: Pointer); overload; begin end;
procedure OObject(A: TObject); overload; begin end;
procedure OConstInt(const A: Integer); overload; begin end;
procedure OVarInt(var A: Integer); overload; begin end;
procedure OUntyped(const A); overload; begin end;
procedure OEnum(A: TEnum); overload; begin end;

var
  I: Integer;
  S: string;
  D: Double;
  O: TObject;
begin
  O2(Missing, 1);
  O2(Missing, 'a');
  O2(Missing, 'ab');
  O2(1, Missing);
  O2('a', Missing);
  O2(Missing, D);
  O2(Missing, S);
  O2(Missing, I);
  PairO(Missing, 1);
  PairO(Missing, 'a');
  PairO(Missing, S);
  O1(Missing);
  O3(Missing, 'a');
  O3(Missing, 1);
  O3(Missing, D);
  OD(Missing, 1);
  OD(Missing, 'a');
  OV(Missing, 1);
  OV(Missing, 'a');
  OV(Missing, 1, 'a');
  OV(1, Missing, 'a');
  OX(Missing, 1);
  OZ(Missing, I);
  OBool(Missing);
  OChar(Missing);
  OAnsiChar(Missing);
  ODouble(Missing);
  OSingle(Missing);
  OCurrency(Missing);
  OInt64(Missing);
  OByte(Missing);
  OCardinal(Missing);
  OUInt64(Missing);
  OVariant(Missing);
  OStr(Missing);
  OShort(Missing);
  OSet(Missing);
  ORec(Missing);
  OOpen(Missing);
  ODyn(Missing);
  OProc(Missing);
  OIntf(Missing);
  OClassRef(Missing);
  OPChar(Missing);
  OPointer(Missing);
  OObject(Missing);
  OConstInt(Missing);
  OVarInt(Missing);
  OUntyped(Missing);
  OEnum(Missing);
  OStr(S + Missing);
  OStr(-Missing);
  OStr(Missing[1]);
  OStr(O.Absent);
  O1(O.Absent2);
  OStr(Unknown(1));
  O2(H, S
  );
  O2(H, I
  );
  O2(HN, S
  );
  O2(HN, I
  );
  O2(H3, S
  );
  O2(PP, I
  );
  O2(Missing8,
    'a');
  O2(Missing7, 'a');
  O2(M6, S);
  O2(Missing5, 'abcdefghijklmnopq');
end.

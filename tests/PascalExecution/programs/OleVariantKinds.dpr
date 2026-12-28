program OleVariantKinds;

{ The kinds an OleVariant holds, as dcc64 37.0 stores them (TO-DO-PAS "Native Pascal: OleVariant's Kinds as dcc64's"): a
  value stored into one (assigned, an argument, a function's result, a record's field, an array's element) takes OLE's
  kinds, an integer of fewer than 64 bits an Integer (a Cardinal wrapping), an Int64 and a UInt64 theirs, any string or
  character an OleStr; a Variant stored into one is converted (System.Variants' _VarToOle): a Byte, a ShortInt, a Word or
  a Smallint an Integer, a Cardinal or an Int64 an Integer where it fits, else a Cardinal a Double and an Int64 itself,
  a UInt64 its own, a string an OleStr, a variant array as it is. An OleVariant assigned to a Variant keeps its kind. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

procedure Show(const Title: string; const O: OleVariant);
begin
  WriteLn(Title, ': ', VarTypeAsText(VarType(O)), ' ', VarToStr(O));
end;

procedure ShowV(const Title: string; const V: Variant);
begin
  WriteLn(Title, ': ', VarTypeAsText(VarType(V)), ' ', VarToStr(V));
end;

function GetOle: OleVariant;
begin
  Result := 'text';
end;

procedure Show2(const Title: string; const O: OleVariant);
begin
  Write(Title, ': ', VarTypeAsText(VarType(O)));
  if not VarIsArray(O) and (VarType(O) <> varUnknown) then
    Write(' ', VarToStr(O));
  WriteLn;
end;

procedure Put(const Title: string; const V: Variant);
var
  O: OleVariant;
begin
  O := V;
  Show2(Title, O);
end;

type
  TRec = record
    O: OleVariant;
  end;

procedure Stored;
var
  B: Byte;
  S: ShortInt;
  W: Word;
  SI: SmallInt;
  I: Integer;
  C: Cardinal;
  N: Int64;
  U: UInt64;
  F: Single;
  D: Double;
  Cy: Currency;
  T: TDateTime;
  Bo: Boolean;
  Str: string;
  A: AnsiString;
  WS: WideString;
  Ch: Char;
  AC: AnsiChar;
  O, O2: OleVariant;
  V: Variant;
begin
  B := 200; S := -5; W := 60000; SI := -300; I := 7; C := 3000000000; N := 9000000000; U := 12;
  F := 1.5; D := 2.5; Cy := 3.25; T := 1.5; Bo := True; Str := 'abc'; A := 'ansi'; WS := 'wide'; Ch := 'x'; AC := 'y';
  O := B; Show('Byte', O);
  O := S; Show('ShortInt', O);
  O := W; Show('Word', O);
  O := SI; Show('SmallInt', O);
  O := I; Show('Integer', O);
  O := C; Show('Cardinal', O);
  O := N; Show('Int64', O);
  O := U; Show('UInt64', O);
  O := F; Show('Single', O);
  O := D; Show('Double', O);
  O := Cy; Show('Currency', O);
  O := T; Show('TDateTime', O);
  O := Bo; Show('Boolean', O);
  O := Str; Show('string', O);
  O := A; Show('AnsiString', O);
  O := WS; Show('WideString', O);
  O := Ch; Show('Char', O);
  O := AC; Show('AnsiChar', O);
  O := 42; Show('42', O);
  O := -1; Show('-1', O);
  O := 300; Show('300', O);
  O := 70000; Show('70000', O);
  O := 3000000000; Show('3000000000', O);
  O := 10000000000; Show('10000000000', O);
  O := 2.5; Show('2.5', O);
  O := SizeOf(Integer); Show('SizeOf', O);
  O := W + 1; Show('W + 1', O);
  O := 'lit'; Show('''lit''', O);
  V := 'vtext'; O := V; Show('Variant string', O);
  V := B; O := V; Show('Variant Byte', O);
  V := C; O := V; Show('Variant Cardinal', O);
  V := N; O := V; Show('Variant Int64', O);
  V := A; O := V; Show('Variant AnsiString', O);
  V := Null; O := V; Show('Variant Null', O);
  O := B; V := O; ShowV('OleVariant Byte to Variant', V);
  O := Str; V := O; ShowV('OleVariant string to Variant', V);
  O := 5; O2 := O + 1; Show('O + 1', O2);
  O := B; O2 := O + B; Show('O(Byte) + B', O2);
  O := 'a'; O2 := O + 'b'; Show('O + ''b''', O2);
  O := GetOle; Show('GetOle', O);
  Show('param Byte', B);
  Show('param Cardinal', C);
  Show('param string', Str);
  ShowV('Variant param of Byte', B);
  V := B; Show('Variant to OleVariant param', V);
  V := Str; Show('Variant string to OleVariant param', V);
  O := VarAsType(Str, varString); Show('VarAsType varString', O);
  O := VarAsType(B, varByte); Show('VarAsType varByte', O);
  O := Unassigned; Show('Unassigned', O);
end;

procedure FromVariants;
var
  C: Cardinal;
  W: Word;
  U: UInt64;
  N: Int64;
  V, E: Variant;
  O: OleVariant;
  R: TRec;
  A: array[0..1] of OleVariant;
  Intf: IInterface;
begin
  C := 5; Put('Cardinal 5', C);
  C := 2147483647; Put('Cardinal MaxInt', C);
  C := 2147483648; Put('Cardinal MaxInt+1', C);
  C := 4294967295; Put('Cardinal max', C);
  W := 7; Put('Word', W);
  U := 5; Put('UInt64 5', U);
  U := 10000000000000000000; Put('UInt64 big', U);
  N := -3; Put('Int64 -3', N);
  Put('Single', Single(1.25));
  Put('Currency', Currency(1.5));
  Put('Boolean', False);
  Put('Empty', Unassigned);
  Intf := TInterfacedObject.Create;
  Put('Interface', Intf);
  V := VarArrayOf(['a', 1, Byte(2)]);
  Put('array', V);
  O := V;
  Show2('array elem 0', O[0]);
  WriteLn('array elem 0 kind ', VarTypeAsText(VarType(O[0])), ' array type ', VarType(O) and varTypeMask);
  V := VarArrayCreate([0, 1], varByte);
  V[0] := 3;
  O := V;
  WriteLn('byte array type ', VarType(O) and varTypeMask, ' ', VarTypeAsText(VarType(O[0])));
  R.O := Byte(9); Show2('record field', R.O);
  A[0] := 'elem'; Show2('array element', A[0]);
  E := 'x';
  O := E + 'y'; Show2('Variant op to Ole', O);
  O := 'p';
  V := O + 'q'; Put('Ole op via Variant', V);
  WriteLn('Ole op kept in Variant: ', VarTypeAsText(VarType(V)));
  V := O; WriteLn('Ole to Variant: ', VarTypeAsText(VarType(V)));
end;

begin
  Stored;
  FromVariants;
end.

(* Output:
Byte: Integer 200
ShortInt: Integer -5
Word: Integer 60000
SmallInt: Integer -300
Integer: Integer 7
Cardinal: Integer -1294967296
Int64: Int64 9000000000
UInt64: UInt64 12
Single: Double 1.5
Double: Double 2.5
Currency: Currency 3.25
TDateTime: Date 12/31/1899 12:00:00 PM
Boolean: Boolean True
string: OleStr abc
AnsiString: OleStr ansi
WideString: OleStr wide
Char: OleStr x
AnsiChar: OleStr y
42: Integer 42
-1: Integer -1
300: Integer 300
70000: Integer 70000
3000000000: Integer -1294967296
10000000000: Int64 10000000000
2.5: Currency 2.5
SizeOf: Integer 4
W + 1: Integer 60001
'lit': OleStr lit
Variant string: OleStr vtext
Variant Byte: Integer 200
Variant Cardinal: Double 3000000000
Variant Int64: Int64 9000000000
Variant AnsiString: OleStr ansi
Variant Null: Null 
OleVariant Byte to Variant: Integer 200
OleVariant string to Variant: OleStr abc
O + 1: Integer 6
O(Byte) + B: Integer 400
O + 'b': OleStr ab
GetOle: OleStr text
param Byte: Integer 200
param Cardinal: Integer -1294967296
param string: OleStr abc
Variant param of Byte: Byte 200
Variant to OleVariant param: Integer 200
Variant string to OleVariant param: OleStr abc
VarAsType varString: OleStr abc
VarAsType varByte: Integer 200
Unassigned: Empty 
Cardinal 5: Integer 5
Cardinal MaxInt: Integer 2147483647
Cardinal MaxInt+1: Double 2147483648
Cardinal max: Double 4294967295
Word: Integer 7
UInt64 5: UInt64 5
UInt64 big: UInt64 10000000000000000000
Int64 -3: Integer -3
Single: Double 1.25
Currency: Currency 1.5
Boolean: Boolean False
Empty: Empty 
Interface: Unknown
array: Array Variant
array elem 0: OleStr a
array elem 0 kind OleStr array type 12
byte array type 17 Byte
record field: Integer 9
array element: OleStr elem
Variant op to Ole: OleStr xy
Ole op via Variant: OleStr pq
Ole op kept in Variant: OleStr
Ole to Variant: OleStr
*)

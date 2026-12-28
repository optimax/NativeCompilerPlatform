program UntypedTypecasts;
{ T(Ptr^) of an untyped pointer to a type that is no procedural type, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A
  Typecast of an Untyped Pointer's Dereference to Other Types"): the variable where the pointer points, read and written,
  as an assignment's target, a var argument, Inc's place, @'s operand and a with statement's object: integers of each
  size (a Byte read and written over an Integer's first byte), Int64, Double, Char, Boolean, an enumeration, Currency, a
  record and its fields, a record of a string, a static array and its elements, a set, string, AnsiString, ShortString,
  Variant, PChar, an object, a class reference, an interface and TMethod over a TMethod; through a local, a global, an
  object's field, a record's field, a const and a var parameter, a function's result and a Pointer's target (Pointer(P^)^,
  PPointer(P)^^). A record read so is copied, and a counted value written so is counted, as Delphi's. }
uses
  System.SysUtils;

type
  TRec = record
    A: Integer;
    B: Byte;
    S: string;
  end;
  TSmall = record
    Lo, Hi: Word;
  end;
  TFoo = class
    Name: string;
    constructor Create(const N: string);
  end;
  TFooClass = class of TFoo;
  TBar = class(TFoo)
  end;
  IName = interface
    ['{4D2E1F07-5B6A-4C3D-9E8F-0A1B2C3D4E5F}']
    function Name: string;
  end;
  TNamed = class(TInterfacedObject, IName)
    function Name: string;
  end;
  TArr = array[0..2] of Integer;
  TSet = set of 0..15;
  TColor = (Red, Green, Blue);
  THolder = record
    Count: Integer;
    Slot: Pointer;
  end;
  THolderObj = class
    Slot: Pointer;
  end;

constructor TFoo.Create(const N: string);
begin
  Name := N;
end;

function TNamed.Name: string;
begin
  Result := 'named';
end;

var
  I, J: Integer;
  I64: Int64;
  D: Double;
  C: Char;
  Bo: Boolean;
  Co: TColor;
  Cu: Currency;
  Rec, Rec2: TRec;
  Sm: TSmall;
  S, S2: string;
  AS1: AnsiString;
  SS: ShortString;
  V: Variant;
  PC: PChar;
  O, O2: TFoo;
  FC: TFooClass;
  N, N2: IName;
  Arr: TArr;
  St: TSet;
  M: TMethod;
  W: Word;
  Ptr, Ptr2: Pointer;
  H: THolder;
  HO: THolderObj;

function GetPtr: Pointer;
begin
  Result := @I;
end;

procedure ShowAt(At: Pointer);
begin
  WriteLn('ShowAt ', Integer(At^));
end;

procedure SetAt(At: Pointer; V: Integer);
begin
  Integer(At^) := V;
end;

procedure IncVar(var V: Integer);
begin
  Inc(V, 100);
end;

procedure Swap(var A, B: Integer);
var
  T: Integer;
begin
  T := A;
  A := B;
  B := T;
end;

procedure ConstPtr(const At: Pointer);
begin
  WriteLn('ConstPtr ', Integer(At^));
end;

procedure VarPtr(var At: Pointer);
begin
  WriteLn('VarPtr ', Integer(At^));
end;

procedure ReadRec(const At: Pointer);
begin
  WriteLn('ReadRec ', TRec(At^).A, ' ', TRec(At^).S);
end;

procedure DoubleRec(var At: Pointer);
begin
  TRec(At^).A := TRec(At^).A * 2;
end;

function RecText(const R: TRec): string;
begin
  Result := IntToStr(R.A) + R.S;
end;

begin
  I := 42;
  Ptr := @I;
  WriteLn(Integer(Ptr^));
  J := Integer(Ptr^) + 1;
  WriteLn(J);
  Integer(Ptr^) := 7;
  WriteLn(I);
  Inc(Integer(Ptr^));
  WriteLn(I);
  IncVar(Integer(Ptr^));
  WriteLn(I);
  WriteLn(Byte(Ptr^), ' ', Word(Ptr^));
  Byte(Ptr^) := 255;
  WriteLn(I);
  ShowAt(@I);
  SetAt(@I, 99);
  WriteLn(I);
  WriteLn(Integer(GetPtr^));
  Integer(GetPtr^) := 11;
  WriteLn(I);
  ConstPtr(@I);
  Ptr := @I;
  VarPtr(Ptr);
  I := 1;
  J := 2;
  Swap(Integer(Ptr^), J);
  WriteLn(I, ' ', J);
  Integer(Ptr^) := Integer(Ptr^) + Integer(Ptr^);
  WriteLn(I);
  Ptr2 := @Integer(Ptr^);
  WriteLn(Ptr2 = Ptr);

  I64 := 1234567890123;
  Ptr := @I64;
  WriteLn(Int64(Ptr^));
  D := 2.5;
  Ptr := @D;
  WriteLn(Double(Ptr^):0:2);
  Double(Ptr^) := 3.75;
  WriteLn(D:0:2);
  C := 'Q';
  Ptr := @C;
  WriteLn(Char(Ptr^));
  Char(Ptr^) := 'Z';
  WriteLn(C);
  Bo := True;
  Ptr := @Bo;
  WriteLn(Boolean(Ptr^));
  Boolean(Ptr^) := False;
  WriteLn(Bo);
  Co := Blue;
  Ptr := @Co;
  WriteLn(Ord(TColor(Ptr^)));
  TColor(Ptr^) := Green;
  WriteLn(Ord(Co));
  Cu := 1.25;
  Ptr := @Cu;
  WriteLn(Currency(Ptr^):0:2);
  Currency(Ptr^) := 2.5;
  WriteLn(Cu:0:2);
  W := 513;
  Ptr := @W;
  WriteLn(Word(Ptr^), ' ', Byte(Ptr^));

  Rec.A := 5;
  Rec.B := 6;
  Rec.S := 'rec';
  Ptr := @Rec;
  WriteLn(TRec(Ptr^).A, ' ', TRec(Ptr^).B, ' ', TRec(Ptr^).S);
  TRec(Ptr^).B := 60;
  TRec(Ptr^).S := 'changed';
  WriteLn(Rec.B, ' ', Rec.S);
  with TRec(Ptr^) do
  begin
    A := 50;
    WriteLn(A, ' ', S);
  end;
  WriteLn(Rec.A);
  ReadRec(Ptr);
  DoubleRec(Ptr);
  WriteLn(Rec.A);
  WriteLn(RecText(TRec(Ptr^)));
  Rec2 := TRec(Ptr^);
  Rec2.S := 'copy';
  WriteLn(Rec.S, ' ', Rec2.S);
  TRec(Ptr^) := Rec2;
  WriteLn(Rec.A, ' ', Rec.S);
  with TRec(Pointer(@Rec)^) do
    WriteLn(A, ' ', S);

  I := $00030002;
  Ptr := @I;
  WriteLn(TSmall(Ptr^).Lo, ' ', TSmall(Ptr^).Hi);
  TSmall(Ptr^).Hi := 9;
  WriteLn(I);
  Sm := TSmall(Ptr^);
  WriteLn(Sm.Lo, ' ', Sm.Hi);

  S := 'hello';
  Ptr := @S;
  WriteLn(string(Ptr^));
  S2 := string(Ptr^);
  WriteLn(S2, ' ', Length(string(Ptr^)));
  string(Ptr^) := 'world';
  WriteLn(S, ' ', S2);
  string(Ptr^) := string(Ptr^) + '!';
  WriteLn(S);
  AS1 := 'ansi';
  Ptr := @AS1;
  WriteLn(AnsiString(Ptr^));
  AnsiString(Ptr^) := 'bytes';
  WriteLn(AS1);
  SS := 'short';
  Ptr := @SS;
  WriteLn(ShortString(Ptr^));
  ShortString(Ptr^) := 'shorter';
  WriteLn(SS, ' ', Length(ShortString(Ptr^)));
  V := 42;
  Ptr := @V;
  WriteLn(Variant(Ptr^));
  Variant(Ptr^) := 'text';
  WriteLn(V);
  S := 'chars';
  PC := PChar(S);
  Ptr := @PC;
  WriteLn(PChar(Ptr^));
  WriteLn(PChar(Ptr^)[1]);

  O := TFoo.Create('first');
  Ptr := @O;
  WriteLn(TFoo(Ptr^).Name);
  WriteLn(TObject(Ptr^).ClassName);
  O2 := TFoo.Create('second');
  TFoo(Ptr^) := O2;
  WriteLn(O.Name);
  TObject(Ptr^) := nil;
  WriteLn(O = nil);
  FC := TBar;
  Ptr := @FC;
  WriteLn(TFooClass(Ptr^).ClassName);
  TFooClass(Ptr^) := TFoo;
  WriteLn(FC.ClassName);
  N := TNamed.Create;
  Ptr := @N;
  WriteLn(IName(Ptr^).Name);
  N2 := IName(Ptr^);
  IName(Ptr^) := nil;
  WriteLn(N = nil, ' ', N2 <> nil);
  IName(Ptr^) := N2;
  WriteLn(N.Name);

  Arr[0] := 1;
  Arr[1] := 2;
  Arr[2] := 3;
  Ptr := @Arr;
  WriteLn(TArr(Ptr^)[1]);
  TArr(Ptr^)[2] := 30;
  WriteLn(Arr[2]);
  Ptr := @Arr[1];
  WriteLn(Integer(Ptr^));
  Ptr := Pointer(NativeInt(Ptr) + SizeOf(Integer));
  WriteLn(Integer(Ptr^));
  St := [1, 3];
  Ptr := @St;
  WriteLn(5 in TSet(Ptr^), ' ', 3 in TSet(Ptr^));
  TSet(Ptr^) := [5];
  WriteLn(5 in St);
  M.Code := Pointer(1);
  M.Data := Pointer(2);
  Ptr := @M;
  WriteLn(NativeInt(TMethod(Ptr^).Code), ' ', NativeInt(TMethod(Ptr^).Data));
  TMethod(Ptr^).Data := Pointer(5);
  WriteLn(NativeInt(M.Data));

  I := 77;
  Ptr2 := @I;
  Ptr := @Ptr2;
  WriteLn(Integer(Pointer(Ptr^)^));
  WriteLn(Integer(PPointer(Ptr)^^));
  H.Slot := @I;
  WriteLn(Integer(H.Slot^));
  Integer(H.Slot^) := 78;
  WriteLn(I);
  HO := THolderObj.Create;
  HO.Slot := @I;
  Integer(HO.Slot^) := 21;
  WriteLn(I, ' ', Integer(HO.Slot^));
  HO.Free;
  O2.Free;
end.

(* Output:
42
43
7
8
108
108 108
255
ShowAt 255
99
99
11
ConstPtr 11
VarPtr 11
2 1
4
TRUE
1234567890123
2.50
3.75
Q
Z
TRUE
FALSE
2
1
1.25
2.50
513 1
5 6 rec
60 changed
50 changed
50
ReadRec 50 changed
100
100changed
changed copy
100 copy
100 copy
2 3
589826
2 9
hello
hello 5
world hello
world!
ansi
bytes
short
shorter 7
42
text
chars
h
first
TFoo
second
TRUE
TBar
TFoo
named
TRUE TRUE
named
2
30
2
30
FALSE TRUE
TRUE
1 2
5
77
77
77
78
21 21
*)

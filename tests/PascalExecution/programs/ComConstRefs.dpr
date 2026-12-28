program ComConstRefs;
{ A COM method's const [Ref] records (TO-DO-PAS "Native Pascal: COM Methods' const [Ref] Records"), as dcc64 37.0 passes
  them: a record of 1, 2, 4, 8 or 12 bytes declared const [Ref] goes by its address, the caller's variable's own (a
  temporary's for a function's result), where a value or a const one of 8 bytes goes as the integer of its bytes. A
  class implementing the COM interface is called through the interface and through its table's code, given the
  records' addresses; a COM object of the program's own, its table of routines' addresses, is called through the
  interface and is given the addresses. }

type
  TR1 = record A: Byte; end;
  TR2 = record A, B: Byte; end;
  TR4 = record A, B: Word; end;
  TR8 = record X, Y: Integer; end;
  TR12 = record X, Y, Z: Integer; end;
  PR1 = ^TR1;
  PR2 = ^TR2;
  PR4 = ^TR4;
  PR8 = ^TR8;
  PR12 = ^TR12;

  IRefs = interface(IUnknown)
    ['{5D0C3A61-7B2E-4F18-9C4D-2E6A1B3C5D7F}']
    function Take1(const [Ref] R: TR1): Integer; stdcall;
    function Take2(const [Ref] R: TR2): Integer; stdcall;
    function Take4(const [Ref] R: TR4): Integer; stdcall;
    function Take8(const [Ref] R: TR8; N: Integer): Integer; stdcall;
    function Take12(const [Ref] R: TR12): Integer; stdcall;
    function Where8(const [Ref] R: TR8): Pointer; stdcall;
    function Where12(const [Ref] R: TR12): Pointer; stdcall;
    function Value8(R: TR8): Integer; stdcall;
    function Const8(const R: TR8): Integer; stdcall;
  end;

  TRefs = class(TInterfacedObject, IRefs)
    function Take1(const [Ref] R: TR1): Integer; stdcall;
    function Take2(const [Ref] R: TR2): Integer; stdcall;
    function Take4(const [Ref] R: TR4): Integer; stdcall;
    function Take8(const [Ref] R: TR8; N: Integer): Integer; stdcall;
    function Take12(const [Ref] R: TR12): Integer; stdcall;
    function Where8(const [Ref] R: TR8): Pointer; stdcall;
    function Where12(const [Ref] R: TR12): Pointer; stdcall;
    function Value8(R: TR8): Integer; stdcall;
    function Const8(const R: TR8): Integer; stdcall;
  end;

  { The table of a COM object of the program's own. }
  TTable = record
    QueryInterface, AddRef, Release: Pointer;
    Take1, Take2, Take4, Take8, Take12, Where8, Where12, Value8, Const8: Pointer;
  end;
  PTable = ^TTable;
  TRaw = record
    Table: PTable;
    Count: Integer;
  end;
  PRaw = ^TRaw;

  { The class's methods as its table holds them, called through their code. }
  TTake1Code = function(Self: Pointer; R: PR1): Integer; stdcall;
  TTake8Code = function(Self: Pointer; R: PR8; N: Integer): Integer; stdcall;
  TTake12Code = function(Self: Pointer; R: PR12): Integer; stdcall;
  TValue8Code = function(Self: Pointer; Bits: UInt64): Integer; stdcall;

const
  E_NOINTERFACE = HResult($80004002);

var
  Table: TTable;
  Raw: TRaw;
  Refs, Own: IRefs;
  V1: TR1;
  V2: TR2;
  V4: TR4;
  V8: TR8;
  V12: TR12;
  Obj, Code: Pointer;

function TRefs.Take1(const [Ref] R: TR1): Integer;
begin
  Result := R.A * 2;
end;

function TRefs.Take2(const [Ref] R: TR2): Integer;
begin
  Result := R.A * 100 + R.B;
end;

function TRefs.Take4(const [Ref] R: TR4): Integer;
begin
  Result := R.A * 1000 + R.B;
end;

function TRefs.Take8(const [Ref] R: TR8; N: Integer): Integer;
begin
  Result := R.X * 100 + R.Y * 10 + N;
end;

function TRefs.Take12(const [Ref] R: TR12): Integer;
begin
  Result := R.X + R.Y + R.Z;
end;

function TRefs.Where8(const [Ref] R: TR8): Pointer;
begin
  Result := nil;
end;

function TRefs.Where12(const [Ref] R: TR12): Pointer;
begin
  Result := nil;
end;

function TRefs.Value8(R: TR8): Integer;
begin
  Result := R.X - R.Y;
end;

function TRefs.Const8(const R: TR8): Integer;
begin
  Result := R.X * R.Y;
end;

function RawQueryInterface(Self: Pointer; const IID: TGUID; out Obj): HResult; stdcall;
begin
  Pointer(Obj) := nil;
  Result := E_NOINTERFACE;
end;

function RawAddRef(Self: Pointer): Integer; stdcall;
begin
  Inc(PRaw(Self).Count);
  Result := PRaw(Self).Count;
end;

function RawRelease(Self: Pointer): Integer; stdcall;
begin
  Dec(PRaw(Self).Count);
  Result := PRaw(Self).Count;
end;

function RawTake1(Self: Pointer; R: PR1): Integer; stdcall;
begin
  Result := R^.A + 1;
end;

function RawTake2(Self: Pointer; R: PR2): Integer; stdcall;
begin
  Result := R^.A + R^.B * 10;
end;

function RawTake4(Self: Pointer; R: PR4): Integer; stdcall;
begin
  Result := R^.A + R^.B * 10;
end;

function RawTake8(Self: Pointer; R: PR8; N: Integer): Integer; stdcall;
begin
  Result := R^.X + R^.Y * 10 + N * 100;
end;

function RawTake12(Self: Pointer; R: PR12): Integer; stdcall;
begin
  Result := R^.X * R^.Y * R^.Z;
end;

function RawWhere8(Self: Pointer; R: PR8): Pointer; stdcall;
begin
  Result := R;
end;

function RawWhere12(Self: Pointer; R: PR12): Pointer; stdcall;
begin
  Result := R;
end;

function RawValue8(Self: Pointer; Bits: UInt64): Integer; stdcall;
begin
  Result := Integer(Bits and $FFFFFFFF) + Integer(Bits shr 32) * 1000;
end;

function RawConst8(Self: Pointer; Bits: UInt64): Integer; stdcall;
begin
  Result := Integer(Bits shr 32) - Integer(Bits and $FFFFFFFF);
end;

{ An interface variable given the bits of a pointer, and a reference's bits. }
procedure Attach(out Intf; P: Pointer);
begin
  Pointer(Intf) := P;
end;

function BitsOf(const Intf): Pointer;
begin
  Result := Pointer(Intf);
end;

{ The code in the slot of an object's table. }
function Slot(Obj: Pointer; Index: Integer): Pointer;
begin
  Result := PPointer(PByte(PPointer(Obj)^) + Index * SizeOf(Pointer))^;
end;

function MakeR8(X, Y: Integer): TR8;
begin
  Result.X := X;
  Result.Y := Y;
end;

function MakeR12(X: Integer): TR12;
begin
  Result.X := X;
  Result.Y := X + 1;
  Result.Z := X + 2;
end;

begin
  V1.A := 7;
  V2.A := 3; V2.B := 4;
  V4.A := 5; V4.B := 6;
  V8.X := 8; V8.Y := 9;
  V12.X := 2; V12.Y := 3; V12.Z := 4;

  Refs := TRefs.Create;
  Writeln('Class ', Refs.Take1(V1), ' ', Refs.Take2(V2), ' ', Refs.Take4(V4), ' ', Refs.Take8(V8, 1), ' ', Refs.Take12(V12));
  Writeln('Class values ', Refs.Value8(V8), ' ', Refs.Const8(V8), ' ', Refs.Take8(MakeR8(1, 2), 3), ' ', Refs.Take12(MakeR12(10)));
  Obj := BitsOf(Refs);
  Code := Slot(Obj, 3);
  Writeln('Class code Take1 ', TTake1Code(Code)(Obj, @V1));
  Code := Slot(Obj, 6);
  Writeln('Class code Take8 ', TTake8Code(Code)(Obj, @V8, 4));
  Code := Slot(Obj, 7);
  Writeln('Class code Take12 ', TTake12Code(Code)(Obj, @V12));
  Code := Slot(Obj, 10);
  Writeln('Class code Value8 ', TValue8Code(Code)(Obj, PUInt64(@V8)^));
  Refs := nil;

  Table.QueryInterface := @RawQueryInterface;
  Table.AddRef := @RawAddRef;
  Table.Release := @RawRelease;
  Table.Take1 := @RawTake1;
  Table.Take2 := @RawTake2;
  Table.Take4 := @RawTake4;
  Table.Take8 := @RawTake8;
  Table.Take12 := @RawTake12;
  Table.Where8 := @RawWhere8;
  Table.Where12 := @RawWhere12;
  Table.Value8 := @RawValue8;
  Table.Const8 := @RawConst8;
  Raw.Table := @Table;
  Raw.Count := 1;
  Attach(Own, @Raw);
  Writeln('Own ', Own.Take1(V1), ' ', Own.Take2(V2), ' ', Own.Take4(V4), ' ', Own.Take8(V8, 2), ' ', Own.Take12(V12));
  Writeln('Own addresses ', Own.Where8(V8) = @V8, ' ', Own.Where12(V12) = @V12);
  Writeln('Own values ', Own.Value8(V8), ' ', Own.Const8(V8), ' ', Own.Take8(MakeR8(4, 5), 6), ' ', Own.Take12(MakeR12(1)));
  Writeln('Own count ', Raw.Count);
  Own := nil;
  Writeln('Own released ', Raw.Count);
end.

(* Output:
Class 14 304 5006 891 9
Class values -1 72 123 33
Class code Take1 14
Class code Take8 894
Class code Take12 9
Class code Value8 -1
Own 8 43 65 298 24
Own addresses TRUE TRUE
Own values 9008 1 654 6
Own count 1
Own released 0
*)

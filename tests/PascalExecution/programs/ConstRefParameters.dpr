{ Parameters that are the caller's variable though neither var nor out, as dcc64 37.0 passes them (TO-DO-PAS "Native
  Pascal: const [Ref] Parameters as the Caller's Variable"): one declared [Ref] (const [Ref], [Ref] const, and [Ref] alone on
  a value parameter, which the routine writes as a var one); a const Variant, method pointer or short string; a const
  record, static array or set of another size than 1, 2 or 4 bytes in Delphi's own convention, of more than 8 bytes in
  stdcall and cdecl. @X in the routine is the variable's address, a change of the variable through another name is seen
  through the parameter, an argument that is no variable of the parameter's type is given a temporary, and native code
  given the address (an external routine, a call through a code pointer) writes the variable. Methods, virtual ones,
  overrides and inherited calls, interfaces' methods, a property's writer, a class operator, a procedural variable, a
  method pointer, a reference to a procedure and a generic class's method pass it so; a nested routine reaches the
  caller's variable, and an anonymous method holds a copy made when the routine starts. }
program ConstRefParameters;

{$APPTYPE CONSOLE}

type
  TR3 = packed record A, B, C: Byte; end;
  TR4 = record A: Integer; end;
  TR8 = record A, B: Integer; end;
  TR16 = record A, B, C, D: Integer; end;
  TR24 = record A, B, C: Int64; end;
  TOther24 = record X, Y, Z: Int64; end;
  TRS = record S: string; N: Integer; end;
  THolder = record Inner: TR24; Tag: Integer; end;
  TArr2 = array[0..1] of Integer;
  TArr3 = array[0..2] of Integer;
  TBytes4 = array[0..3] of Byte;
  TSet = set of 0..100;
  TSmallSet = set of 0..31;
  TEvent = procedure of object;
  TProc24 = procedure(const R: TR24);
  TMethod24 = procedure(const R: TR24) of object;
  TRef24 = reference to procedure(const R: TR24);
  TShowCode = procedure(const R: TR24);
  TShowCode8 = procedure(const R: TR8);
  TShowCode8s = procedure(const R: TR8); stdcall;
  TFill = procedure(const [Ref] R: TR24; Count: NativeUInt; Value: Byte); stdcall;
  TCapture = reference to procedure;
  TOps = record
    V: Int64;
    class operator Add(const A, B: TOps): TOps;
  end;
  IShow = interface
    procedure Show(const R: TR24);
  end;
  TBase = class(TInterfacedObject, IShow)
  private
    FP: TR24;
    procedure SetP(const Value: TR24);
  public
    procedure Show(const R: TR24); virtual;
    procedure Shown(const R: TR24);
    procedure Hello;
    procedure Bye;
    property P: TR24 read FP write SetP;
  end;
  TDerived = class(TBase)
    procedure Show(const R: TR24); override;
  end;
  TBox<T> = class
    procedure Show(const X: T; Expected: Pointer; const What: string);
  end;

var
  GI: Integer;
  G3: TR3;
  G4: TR4;
  G8: TR8;
  G16: TR16;
  G24: TR24;
  GO24: TOther24;
  GRS: TRS;
  GH: THolder;
  GA: array[0..3] of TR24;
  GA2: TArr2;
  GA3: TArr3;
  GB4: TBytes4;
  GS: string;
  GSet: TSet;
  GSmallSet: TSmallSet;
  GShort: ShortString;
  GV: Variant;
  GE: TEvent;
  GD: Double;
  GOps: TOps;
  GP: ^TR24;

procedure ZeroMemory(const R: TR16; Count: NativeUInt); stdcall; external 'kernel32.dll' name 'RtlZeroMemory';
procedure FillInteger(const [Ref] X: Integer; Count: NativeUInt; Value: Byte); stdcall; external 'kernel32.dll' name 'RtlFillMemory';
function GetModuleHandle(Name: PChar): NativeUInt; stdcall; external 'kernel32.dll' name 'GetModuleHandleW';
function GetProcAddress(Module: NativeUInt; Name: PAnsiChar): Pointer; stdcall; external 'kernel32.dll' name 'GetProcAddress';

function Same(P, Q: Pointer): string;
begin
  if P = Q then Result := 'same' else Result := 'copy';
end;

function Make24(N: Int64): TR24;
begin
  Result.A := N;
  Result.B := N + 1;
  Result.C := N + 2;
end;

class operator TOps.Add(const A, B: TOps): TOps;
begin
  WriteLn('class operator: ', Same(@A, @GOps), ' ', Same(@B, @GOps));
  Result.V := A.V + B.V;
end;

procedure TBase.SetP(const Value: TR24);
begin
  WriteLn('property writer: ', Same(@Value, @G24));
  FP := Value;
end;

procedure TBase.Show(const R: TR24);
begin
  WriteLn('virtual method: ', Same(@R, @G24));
end;

procedure TDerived.Show(const R: TR24);
begin
  Write('override, then inherited: ');
  inherited Show(R);
end;

procedure TBase.Shown(const R: TR24);
begin
  WriteLn('method pointer: ', Same(@R, @G24));
end;

procedure TBase.Hello;
begin
  WriteLn('Hello');
end;

procedure TBase.Bye;
begin
  WriteLn('Bye');
end;

procedure TBox<T>.Show(const X: T; Expected: Pointer; const What: string);
begin
  WriteLn('generic class''s method of ', What, ': ', Same(@X, Expected));
end;

procedure RefInt(const [Ref] X: Integer); begin WriteLn('const [Ref] Integer: ', Same(@X, @GI)); end;
procedure RefR4(const [Ref] X: TR4); begin WriteLn('const [Ref] record of 4 bytes: ', Same(@X, @G4)); end;
procedure RefR24(const [Ref] X: TR24); begin WriteLn('const [Ref] record of 24 bytes: ', Same(@X, @G24)); end;
procedure RefArr(const [Ref] X: TArr3); begin WriteLn('const [Ref] static array: ', Same(@X, @GA3)); end;
procedure RefStr(const [Ref] X: string); begin WriteLn('const [Ref] string: ', Same(@X, @GS)); end;
procedure RefDouble(const [Ref] X: Double); begin WriteLn('const [Ref] Double: ', Same(@X, @GD)); end;
procedure RefFirst([Ref] const X: TR4); begin WriteLn('[Ref] const record of 4 bytes: ', Same(@X, @G4)); end;
procedure RefValue([Ref] X: TR4); begin WriteLn('[Ref] value record of 4 bytes: ', Same(@X, @G4)); end;
procedure ConstInt(const X: Integer); begin WriteLn('const Integer: ', Same(@X, @GI)); end;
procedure ConstR3(const X: TR3); begin WriteLn('const record of 3 bytes: ', Same(@X, @G3)); end;
procedure ConstR4(const X: TR4); begin WriteLn('const record of 4 bytes: ', Same(@X, @G4)); end;
procedure ConstR8(const X: TR8); begin WriteLn('const record of 8 bytes: ', Same(@X, @G8)); end;
procedure ConstR16(const X: TR16); begin WriteLn('const record of 16 bytes: ', Same(@X, @G16)); end;
procedure ConstR24(const X: TR24); begin WriteLn('const record of 24 bytes: ', Same(@X, @G24)); end;
procedure ConstRS(const X: TRS); begin WriteLn('const record holding a string: ', Same(@X, @GRS)); end;
procedure ConstA2(const X: TArr2); begin WriteLn('const static array of 8 bytes: ', Same(@X, @GA2)); end;
procedure ConstB4(const X: TBytes4); begin WriteLn('const static array of 4 bytes: ', Same(@X, @GB4)); end;
procedure ConstSet(const X: TSet); begin WriteLn('const set of 13 bytes: ', Same(@X, @GSet)); end;
procedure ConstSmallSet(const X: TSmallSet); begin WriteLn('const set of 4 bytes: ', Same(@X, @GSmallSet)); end;
procedure ConstShort(const X: ShortString); begin WriteLn('const ShortString: ', Same(@X, @GShort)); end;
procedure ConstStr(const X: string); begin WriteLn('const string: ', Same(@X, @GS)); end;
procedure ConstVariant(const X: Variant); begin WriteLn('const Variant: ', Same(@X, @GV)); end;
procedure ValueR24(X: TR24); begin WriteLn('value record of 24 bytes: ', Same(@X, @G24)); end;
procedure StdR8(const X: TR8); stdcall; begin WriteLn('stdcall const record of 8 bytes: ', Same(@X, @G8)); end;
procedure StdR16(const X: TR16); stdcall; begin WriteLn('stdcall const record of 16 bytes: ', Same(@X, @G16)); end;
procedure CdeclR16(const X: TR16); cdecl; begin WriteLn('cdecl const record of 16 bytes: ', Same(@X, @G16)); end;
procedure PascalR8(const X: TR8); pascal; begin WriteLn('pascal const record of 8 bytes: ', Same(@X, @G8)); end;

procedure AliasInt(const [Ref] X: Integer);
begin
  GI := 7;
  WriteLn('const [Ref] Integer after its variable changed: ', X);
end;

procedure AliasR24(const R: TR24);
begin
  G24.A := 99;
  WriteLn('const record after its variable changed: ', R.A);
end;

procedure AliasR8(const R: TR8);
begin
  G8.A := 88;
  WriteLn('const record of 8 bytes after its variable changed: ', R.A);
end;

procedure AliasStr(const [Ref] S: string);
begin
  GS := 'changed';
  WriteLn('const [Ref] string after its variable changed: ', S);
end;

procedure AliasRS(const R: TRS);
begin
  GRS.S := 'new';
  GRS.N := 5;
  WriteLn('const record holding a string after its variable changed: ', R.S, ' ', R.N);
end;

procedure AliasVariant(const V: Variant);
begin
  GV := 5;
  WriteLn('const Variant after its variable changed: ', Integer(V));
end;

procedure AliasEvent(const E: TEvent);
var
  O: TBase;
begin
  O := TBase.Create;
  GE := O.Bye;
  Write('const method pointer after its variable changed: ');
  E;
  O.Free;
end;

procedure AliasShort(const S: ShortString);
begin
  GShort := 'short changed';
  WriteLn('const ShortString after its variable changed: ', S);
end;

procedure AliasSet(const S: TSet);
begin
  GSet := [42];
  WriteLn('const set after its variable changed: ', 42 in S, ' ', 1 in S);
end;

procedure WriteR4([Ref] X: TR4);
begin
  X.A := 5;
  WriteLn('[Ref] value record written: ', X.A, ' ', G4.A);
end;

procedure WriteStr([Ref] X: string);
begin
  X := 'written';
  WriteLn('[Ref] value string written: ', X, ' ', GS);
end;

procedure WriteValue(X: TR24);
begin
  X.A := 8;
  WriteLn('value record written: ', X.A, ' ', G24.A);
end;

procedure Where(const R: TR24; Expected: Pointer; const What: string);
begin
  WriteLn(What, ': ', Same(@R, Expected), ' ', R.A);
end;

procedure WhereInt(const [Ref] X: Integer; Expected: Pointer; const What: string);
begin
  WriteLn(What, ': ', Same(@X, Expected), ' ', X);
end;

procedure FromVar(var R: TR24);
begin
  Where(R, @G24, 'a var parameter given on');
end;

procedure PassOn(const [Ref] X: TR4; const Y: TR24);
begin
  Write('given on: ');
  RefR4(X);
  Write('given on: ');
  ConstR24(Y);
end;

procedure OuterRead(const [Ref] X: Integer; const R: TR24);
  procedure Nested;
  begin
    GI := 11;
    G24.A := 12;
    WriteLn('nested routine: ', X, ' ', R.A, ' ', Same(@X, @GI), ' ', Same(@R, @G24));
  end;
begin
  Nested;
end;

function Capture(const R: TR24): TCapture;
begin
  Result := procedure
    begin
      WriteLn('anonymous method: ', R.A, ' ', Same(@R, @G24));
    end;
  G24.A := 5;
  Result();
end;

procedure ThroughProc(const R: TR24);
begin
  WriteLn('procedural variable: ', Same(@R, @G24));
end;

procedure ShowCode(const R: TR24);
begin
  WriteLn('code pointer, 24 bytes: ', Same(@R, @G24));
end;

procedure ShowCode8(const R: TR8);
begin
  WriteLn('code pointer, 8 bytes: ', Same(@R, @G8), ' ', R.A);
end;

procedure ShowCode8s(const R: TR8); stdcall;
begin
  WriteLn('stdcall code pointer, 8 bytes: ', Same(@R, @G8), ' ', R.A);
end;

var
  B: TBase;
  D: TBase;
  I: IShow;
  F: TProc24;
  M: TMethod24;
  Ref: TRef24;
  Sum: TOps;
  Code: Pointer;
  Fill: TFill;
  Later: TCapture;
  BoxR: TBox<TR24>;
  BoxI: TBox<Integer>;
begin
  RefInt(GI);
  RefR4(G4);
  RefR24(G24);
  RefArr(GA3);
  RefStr(GS);
  RefDouble(GD);
  RefFirst(G4);
  RefValue(G4);
  ConstInt(GI);
  ConstR3(G3);
  ConstR4(G4);
  ConstR8(G8);
  ConstR16(G16);
  ConstR24(G24);
  ConstRS(GRS);
  ConstA2(GA2);
  ConstB4(GB4);
  ConstSet(GSet);
  ConstSmallSet(GSmallSet);
  ConstShort(GShort);
  ConstStr(GS);
  ConstVariant(GV);
  ValueR24(G24);
  StdR8(G8);
  StdR16(G16);
  CdeclR16(G16);
  PascalR8(G8);

  GI := 1;
  AliasInt(GI);
  G24 := Make24(1);
  AliasR24(G24);
  G8.A := 1;
  AliasR8(G8);
  GS := 'original';
  AliasStr(GS);
  GRS.S := 'old';
  GRS.N := 1;
  AliasRS(GRS);
  GV := 1;
  AliasVariant(GV);
  B := TBase.Create;
  GE := B.Hello;
  AliasEvent(GE);
  B.Free;
  GShort := 'short';
  AliasShort(GShort);
  GSet := [1];
  AliasSet(GSet);
  G4.A := 1;
  WriteR4(G4);
  WriteLn(G4.A);
  GS := 'original';
  WriteStr(GS);
  WriteLn(GS);
  G24.A := 1;
  WriteValue(G24);
  WriteLn(G24.A);

  G24 := Make24(10);
  GH.Inner := Make24(20);
  GA[2] := Make24(30);
  New(GP);
  GP^ := Make24(40);
  Where(G24, @G24, 'a global');
  Where(GH.Inner, @GH.Inner, 'a record''s field');
  Where(GA[2], @GA[2], 'an array''s element');
  Where(GP^, GP, 'a pointer''s target');
  Where(TR24(GO24), @GO24, 'a typecast of another record of its size');
  Where(Make24(50), @G24, 'a function''s result');
  WhereInt(GI, @GI, 'a variable');
  WhereInt(42, @GI, 'a constant');
  WhereInt(GI + 1, @GI, 'an expression');
  FromVar(G24);
  PassOn(G4, G24);
  Dispose(GP);
  OuterRead(GI, G24);
  G24.A := 1;
  Later := Capture(G24);
  G24.A := 7;
  Later();

  B := TBase.Create;
  B.Show(G24);
  B.P := G24;
  B.Free;
  D := TDerived.Create;
  D.Show(G24);
  M := D.Shown;
  M(G24);
  D.Free;
  I := TBase.Create;
  Write('interface''s method, ');
  I.Show(G24);
  I := nil;
  F := ThroughProc;
  F(G24);
  Ref := procedure(const R: TR24)
    begin
      WriteLn('reference to a procedure: ', Same(@R, @G24));
    end;
  Ref(G24);
  GOps.V := 2;
  Sum := GOps + GOps;
  WriteLn(Sum.V);
  BoxR := TBox<TR24>.Create;
  BoxR.Show(G24, @G24, 'a record');
  BoxR.Free;
  BoxI := TBox<Integer>.Create;
  BoxI.Show(GI, @GI, 'an Integer');
  BoxI.Free;

  Code := @ShowCode;
  TShowCode(Code)(G24);
  G8.A := 3;
  Code := @ShowCode8;
  TShowCode8(Code)(G8);
  Code := @ShowCode8s;
  TShowCode8s(Code)(G8);
  G16.A := 1;
  G16.D := 4;
  ZeroMemory(G16, SizeOf(G16));
  WriteLn('an external routine wrote the record: ', G16.A, ' ', G16.D);
  GI := 1;
  FillInteger(GI, SizeOf(GI), 1);
  WriteLn('an external routine wrote the Integer: ', GI);
  G24 := Make24(1);
  Fill := TFill(GetProcAddress(GetModuleHandle('kernel32.dll'), 'RtlFillMemory'));
  Fill(G24, SizeOf(G24), 2);
  WriteLn('a code pointer wrote the record: ', G24.A, ' ', G24.C);
end.

(* Output:
const [Ref] Integer: same
const [Ref] record of 4 bytes: same
const [Ref] record of 24 bytes: same
const [Ref] static array: same
const [Ref] string: same
const [Ref] Double: same
[Ref] const record of 4 bytes: same
[Ref] value record of 4 bytes: same
const Integer: copy
const record of 3 bytes: same
const record of 4 bytes: copy
const record of 8 bytes: same
const record of 16 bytes: same
const record of 24 bytes: same
const record holding a string: same
const static array of 8 bytes: same
const static array of 4 bytes: copy
const set of 13 bytes: same
const set of 4 bytes: copy
const ShortString: same
const string: copy
const Variant: same
value record of 24 bytes: copy
stdcall const record of 8 bytes: copy
stdcall const record of 16 bytes: same
cdecl const record of 16 bytes: same
pascal const record of 8 bytes: same
const [Ref] Integer after its variable changed: 7
const record after its variable changed: 99
const record of 8 bytes after its variable changed: 88
const [Ref] string after its variable changed: changed
const record holding a string after its variable changed: new 5
const Variant after its variable changed: 5
const method pointer after its variable changed: Bye
const ShortString after its variable changed: short changed
const set after its variable changed: TRUE FALSE
[Ref] value record written: 5 5
5
[Ref] value string written: written written
written
value record written: 8 1
1
a global: same 10
a record's field: same 20
an array's element: same 30
a pointer's target: same 40
a typecast of another record of its size: same 0
a function's result: copy 50
a variable: same 7
a constant: copy 42
an expression: copy 8
a var parameter given on: same 10
given on: const [Ref] record of 4 bytes: same
given on: const record of 24 bytes: same
nested routine: 11 12 same same
anonymous method: 1 copy
anonymous method: 1 copy
virtual method: same
property writer: same
override, then inherited: virtual method: same
method pointer: same
interface's method, virtual method: same
procedural variable: same
reference to a procedure: same
class operator: same same
4
generic class's method of a record: same
generic class's method of an Integer: copy
code pointer, 24 bytes: same
code pointer, 8 bytes: same 3
stdcall code pointer, 8 bytes: copy 3
an external routine wrote the record: 0 0
an external routine wrote the Integer: 16843009
a code pointer wrote the record: 144680345676153346 144680345676153346
*)

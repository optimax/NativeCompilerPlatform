program OperandOrder;
{ The order Delphi evaluates operands in (TO-DO-PAS "Native Pascal: The Order Delphi Evaluates Operands In"), dcc64's:
  an expression's calls first, from left to right, what it reads after them; a set operator's and a variant operator's
  left operand taken first; and and or their left operand first; an assignment's value before its place where it is
  held in a general register, its place first otherwise. Each case's variables are set by Reset, a call, so that no
  value stored just before is reused: dcc64's optimizer may keep a value it stored in a field across a call that changes
  the field. }
{$APPTYPE CONSOLE}

uses
  System.Variants;

type
  TColor = (Red, Green, Blue);
  TSmall = set of 0..31;
  TSet2 = set of 0..15;
  TSet8 = set of 0..63;
  TLarge = set of Byte;
  TIntFunc = reference to function: Integer;
  TProc = procedure;
  TInts = array of Integer;
  TR1 = record A: Byte; end;
  TR3 = record A, B, C: Byte; end;
  TR4 = record A: Integer; end;
  TR8 = record A, B: Integer; end;
  TR16 = record A, B: Int64; end;
  TR32 = record A, B, C, D: Int64; end;
  TRS = record S: string; N: Integer; end;
  TA2 = array[0..1] of Integer;
  IThing = interface
    function Tag: Integer;
  end;
  TThing = class(TInterfacedObject, IThing)
    function Tag: Integer;
  end;
  TBox = class
    N: Integer;
    B8: Byte;
    I64: Int64;
    F: Double;
    T: string;
    function SetN(A: Integer): Integer;
    function GetN: Integer;
    function NPlus(A: Integer): Integer;
    function SetB8(A: Byte): Byte;
    function SetI64(A: Int64): Int64;
    function SetF(A: Double): Double;
    function SetT(const A: string): string;
    procedure M;
    procedure Inside;
    function GetCell(X, Y: Integer): Integer;
    property PN: Integer read GetN;
    property FN: Integer read N;
    property Cells[X, Y: Integer]: Integer read GetCell;
  end;
  TBoxClass = class of TBox;
  TMethod1 = procedure of object;
  THolder = class
    Box: TBox;
  end;
  TRec = record N: Integer; end;
  PRec = ^TRec;

var
  Log: string;
  G, X: Integer;
  GB: Byte;
  GW: Word;
  GCard: Cardinal;
  G64, X64: Int64;
  GC: Char;
  GE: TColor;
  GBool, B: Boolean;
  GF, XF: Double;
  GCur, XCur: Currency;
  GS, XS: string;
  GA, XA: AnsiString;
  GV, XV: Variant;
  GSet, XSet: TSmall;
  GLarge, XLarge: TLarge;
  GP: Pointer;
  PG: ^Integer;
  Arr: array[0..3] of Integer;
  ArrS: array[0..3] of string;
  Dyn: TInts;
  R: TRec;
  PR: PRec;
  Box, Box1, Box2: TBox;
  Holder: THolder;
  ArrB: array[0..3] of Byte;
  ArrW: array[0..3] of Word;
  ArrCh: array[0..3] of Char;
  ArrBo: array[0..3] of Boolean;
  ArrE: array[0..3] of TColor;
  ArrCa: array[0..3] of Cardinal;
  Arr64: array[0..3] of Int64;
  ArrU64: array[0..3] of UInt64;
  ArrNI: array[0..3] of NativeInt;
  ArrP: array[0..3] of Pointer;
  ArrPC: array[0..3] of PChar;
  ArrSi: array[0..3] of Single;
  ArrF: array[0..3] of Double;
  ArrCur: array[0..3] of Currency;
  ArrPr: array[0..3] of TProc;
  ArrMe: array[0..3] of TMethod1;
  ArrCl: array[0..3] of TBoxClass;
  ArrO: array[0..3] of TBox;
  ArrR1: array[0..3] of TR1;
  ArrR3: array[0..3] of TR3;
  ArrR4: array[0..3] of TR4;
  ArrR8: array[0..3] of TR8;
  ArrR16: array[0..3] of TR16;
  ArrR32: array[0..3] of TR32;
  ArrRS: array[0..3] of TRS;
  ArrA2: array[0..3] of TA2;
  ArrS2: array[0..3] of TSet2;
  ArrS4: array[0..3] of TSmall;
  ArrS8: array[0..3] of TSet8;
  ArrL: array[0..3] of TLarge;
  ArrSS: array[0..3] of ShortString;
  ArrA: array[0..3] of AnsiString;
  ArrV: array[0..3] of Variant;
  ArrI: array[0..3] of IThing;
  ArrD: array[0..3] of TInts;

function TThing.Tag: Integer; begin Result := 7; end;
function TBox.SetN(A: Integer): Integer; begin N := A; Result := A; end;
function TBox.GetN: Integer; begin Result := N; end;
function TBox.NPlus(A: Integer): Integer; begin Result := N + A; end;
function TBox.SetB8(A: Byte): Byte; begin B8 := A; Result := A; end;
function TBox.SetI64(A: Int64): Int64; begin I64 := A; Result := A; end;
function TBox.SetF(A: Double): Double; begin F := A; Result := A; end;
function TBox.SetT(const A: string): string; begin T := A; Result := A; end;
procedure TBox.M; begin end;
function TBox.GetCell(X, Y: Integer): Integer; begin Result := N * 100 + X * 10 + Y; end;
procedure Proc; begin end;

procedure Reset;
begin
  G := 1; GB := 1; GW := 1; GCard := 1; G64 := 1; GC := 'a'; GE := Red; GBool := False; GF := 1; GCur := 1;
  GS := 'p'; GA := 'p'; GV := 1; GSet := [1]; GLarge := [1]; GP := nil; PG := @G;
  Arr[0] := 1; Arr[1] := 1; Arr[2] := 1; SetLength(Dyn, 1); Dyn[0] := 1; R.N := 1; PR := @R;
  Box := Box1; Box1.N := 1; Box1.B8 := 1; Box1.I64 := 1; Box1.F := 1; Box1.T := 'p'; Box2.N := 0; Box2.T := '';
  Holder.Box := Box1; ArrS[0] := ''; ArrS[1] := '';
end;

procedure Note(const Tag: string); begin Log := Log + Tag; end;
function I(const Tag: string; V: Integer): Integer; begin Note(Tag); Result := V; end;
function S(const Tag, V: string): string; begin Note(Tag); Result := V; end;
function SetG(V: Integer): Integer; begin G := V; Result := V; end;
function SetGB(V: Byte): Byte; begin GB := V; Result := V; end;
function SetGW(V: Word): Word; begin GW := V; Result := V; end;
function SetGCard(V: Cardinal): Cardinal; begin GCard := V; Result := V; end;
function SetG64(V: Int64): Int64; begin G64 := V; Result := V; end;
function SetGC(V: Char): Char; begin GC := V; Result := V; end;
function SetGE(V: TColor): TColor; begin GE := V; Result := V; end;
function SetGBool(V: Boolean): Boolean; begin GBool := V; Result := V; end;
function SetGF(V: Double): Double; begin GF := V; Result := V; end;
function SetGCur(V: Currency): Currency; begin GCur := V; Result := V; end;
function SetGS(const V: string): string; begin GS := V; Result := V; end;
function SetGA(const V: AnsiString): AnsiString; begin GA := V; Result := V; end;
function SetGV(const V: Variant): Variant; begin GV := V; Result := V; end;
function SetGSet(V: TSmall): TSmall; begin GSet := V; Result := V; end;
function SetGLarge(V: TLarge): TLarge; begin GLarge := V; Result := V; end;
function SetGAndSet(V: Integer): TSmall; begin G := V; Result := [V]; end;
function SetGP(V: Pointer): Pointer; begin GP := V; Result := V; end;
function SetR(V: Integer): Integer; begin R.N := V; Result := V; end;
function SetArr(V: Integer): Integer; begin Arr[0] := V; Result := V; end;
function SetDyn(V: Integer): Integer; begin Dyn[0] := V; Result := V; end;
function SetDynLength(N: Integer): TInts; begin SetLength(Dyn, N); Result := Dyn; end;
function SetBox(V: Integer): Integer; begin Box := Box2; Result := V; end;
function SetBoxT(const V: string): string; begin Box := Box2; Result := V; end;
function SetPG(V: Integer): Integer; begin PG := @Arr[V]; Result := V; end;
function SetGToS(V: Integer): string; begin G := V; Result := 'v'; end;
function SetVar(var V: Integer; N: Integer): Integer; begin V := N; Result := N; end;
function Add(A, B: Integer): Integer; begin Result := A + B; end;
function Bx(const Tag: string): TBox; begin Note(Tag); Result := Box1; end;
procedure P3(A, B, C: Integer); begin Writeln('  ', A, ' ', B, ' ', C); end;
procedure PS3(const A, B, C: string); begin Writeln('  ', A, ' ', B, ' ', C); end;
procedure PSV3(A, B, C: string); begin Writeln('  ', A, ' ', B, ' ', C); end;
procedure PF3(A, B, C: Double); begin Writeln('  ', A:0:0, ' ', B:0:0, ' ', C:0:0); end;
procedure PV(var A: Integer; B: Integer); begin A := 9; end;
procedure PA(const A: array of Integer); var K: Integer; begin Write(' '); for K := 0 to High(A) do Write(' ', A[K]); Writeln; end;
procedure Show(const What: string); begin Writeln(What, ': ', Log); Log := ''; end;

function FB(const T: string): Byte; begin Note(T); Result := 1; end;
function FW(const T: string): Word; begin Note(T); Result := 1; end;
function FCh(const T: string): Char; begin Note(T); Result := 'c'; end;
function FBo(const T: string): Boolean; begin Note(T); Result := True; end;
function FE(const T: string): TColor; begin Note(T); Result := Blue; end;
function FCa(const T: string): Cardinal; begin Note(T); Result := 1; end;
function F64(const T: string): Int64; begin Note(T); Result := 1; end;
function FU64(const T: string): UInt64; begin Note(T); Result := 1; end;
function FNI(const T: string): NativeInt; begin Note(T); Result := 1; end;
function FP(const T: string): Pointer; begin Note(T); Result := nil; end;
function FPC(const T: string): PChar; begin Note(T); Result := nil; end;
function FSi(const T: string): Single; begin Note(T); Result := 1; end;
function FF(const T: string): Double; begin Note(T); Result := 1; end;
function FCur(const T: string): Currency; begin Note(T); Result := 1; end;
function FPr(const T: string): TProc; begin Note(T); Result := Proc; end;
function FMe(const T: string): TMethod1; begin Note(T); Result := Box1.M; end;
function FCl(const T: string): TBoxClass; begin Note(T); Result := TBox; end;
function FO(const T: string): TBox; begin Note(T); Result := Box1; end;
function FR1(const T: string): TR1; begin Note(T); Result.A := 1; end;
function FR3(const T: string): TR3; begin Note(T); Result.A := 1; Result.B := 0; Result.C := 0; end;
function FR4(const T: string): TR4; begin Note(T); Result.A := 1; end;
function FR8(const T: string): TR8; begin Note(T); Result.A := 1; Result.B := 2; end;
function FR16(const T: string): TR16; begin Note(T); Result.A := 1; Result.B := 2; end;
function FR32(const T: string): TR32; begin Note(T); Result.A := 1; Result.B := 2; Result.C := 3; Result.D := 4; end;
function FRS(const T: string): TRS; begin Note(T); Result.S := 'm'; Result.N := 1; end;
function FA2(const T: string): TA2; begin Note(T); Result[0] := 1; Result[1] := 2; end;
function FS2(const T: string): TSet2; begin Note(T); Result := [1]; end;
function FS4(const T: string): TSmall; begin Note(T); Result := [1]; end;
function FS8(const T: string): TSet8; begin Note(T); Result := [1]; end;
function FL(const T: string): TLarge; begin Note(T); Result := [1]; end;
function FSS(const T: string): ShortString; begin Note(T); Result := 'x'; end;
function FA(const T: string): AnsiString; begin Note(T); Result := 'x'; end;
function FV(const T: string): Variant; begin Note(T); Result := 1; end;
function FI(const T: string): IThing; begin Note(T); Result := TThing.Create; end;
function FD(const T: string): TInts; begin Note(T); SetLength(Result, 1); end;

procedure TBox.Inside;
begin
  Reset; X := N + SetN(5); Writeln('Self: N + SetN(5) = ', X);
  Reset; B := N = SetN(5); Writeln('Self: N = SetN(5): ', B);
end;

procedure ByVar(var V: Integer);
begin
  Reset; X := V + SetG(5); Writeln('var: V + SetG(5) = ', X);
  Reset; B := V = SetG(5); Writeln('var: V = SetG(5): ', B);
end;

function TestResult: Integer;
begin
  SetVar(Result, 1);
  Result := Result + SetVar(Result, 5);
end;

procedure TestLocals;
var
  L, Plain: Integer;
  LR: TRec;
  Fn: TIntFunc;
begin
  SetVar(L, 1); X := L + SetVar(L, 5); Writeln('local: L + SetVar(L, 5) = ', X);
  SetVar(L, 1); B := L = SetVar(L, 5); Writeln('local: L = SetVar(L, 5): ', B);
  SetVar(LR.N, 1); X := LR.N + SetVar(LR.N, 5); Writeln('local: LR.N + SetVar(LR.N, 5) = ', X);
  Reset; Plain := 1; X := Plain + SetG(5); Writeln('local: Plain + SetG(5) = ', X);
  Writeln('Result + SetVar(Result, 5) = ', TestResult);
  Fn := function: Integer begin L := 5; Result := 5; end;
  SetVar(L, 1); X := L + Fn(); Writeln('captured: L + Fn() = ', X);
  SetVar(L, 1); B := L = Fn(); Writeln('captured: L = Fn(): ', B);
end;

begin
  Box1 := TBox.Create; Box2 := TBox.Create; Holder := THolder.Create;

  Writeln('Operators');
  Reset; X := G + SetG(5); Writeln('G + SetG(5) = ', X);
  Reset; X := G - SetG(5); Writeln('G - SetG(5) = ', X);
  Reset; X := SetG(5) - G; Writeln('SetG(5) - G = ', X);
  Reset; X := G * 10 + SetG(5); Writeln('G * 10 + SetG(5) = ', X);
  Reset; X := G + G + SetG(5); Writeln('G + G + SetG(5) = ', X);
  Reset; X := G + SetG(5) + G; Writeln('G + SetG(5) + G = ', X);
  Reset; X := G + (1 + SetG(5)); Writeln('G + (1 + SetG(5)) = ', X);
  Reset; X := -G + SetG(5); Writeln('-G + SetG(5) = ', X);
  Reset; X := G div SetG(2); Writeln('G div SetG(2) = ', X);
  Reset; X := G and SetG(5); Writeln('G and SetG(5) = ', X);
  Reset; X := G shl SetG(2); Writeln('G shl SetG(2) = ', X);
  Reset; X := I('a', 1) + G + SetG(5); Writeln('I(a, 1) + G + SetG(5) = ', X); Log := '';
  Reset; X := (I('a', 1) + G) * 10 + SetG(5); Writeln('(I(a, 1) + G) * 10 + SetG(5) = ', X); Log := '';
  Reset; X := I('a', 1) + I('b', 2) * I('c', 3); Show('I(a) + I(b) * I(c)');
  Reset; B := G = SetG(5); Writeln('G = SetG(5): ', B);
  Reset; B := G <> SetG(5); Writeln('G <> SetG(5): ', B);
  Reset; B := G < SetG(5); Writeln('G < SetG(5): ', B);
  Reset; B := G >= SetG(5); Writeln('G >= SetG(5): ', B);
  Reset; B := G + 4 = SetG(5); Writeln('G + 4 = SetG(5): ', B);
  Reset; B := G = SetG(5) + 0; Writeln('G = SetG(5) + 0: ', B);
  Reset; X := GB + SetGB(5); Writeln('GB + SetGB(5) = ', X);
  Reset; X := GW + SetGW(5); Writeln('GW + SetGW(5) = ', X);
  Reset; X64 := GCard + SetGCard(5); Writeln('GCard + SetGCard(5) = ', X64);
  Reset; X64 := G64 + SetG64(5); Writeln('G64 + SetG64(5) = ', X64);
  Reset; B := G64 = SetG64(5); Writeln('G64 = SetG64(5): ', B);
  Reset; B := GC = SetGC('b'); Writeln('GC = SetGC(b): ', B);
  Reset; B := GE = SetGE(Blue); Writeln('GE = SetGE(Blue): ', B);
  Reset; B := GE < SetGE(Blue); Writeln('GE < SetGE(Blue): ', B);
  Reset; B := GBool = SetGBool(True); Writeln('GBool = SetGBool(True): ', B);
  Reset; B := GBool xor SetGBool(True); Writeln('GBool xor SetGBool(True): ', B);
  Reset; B := GBool and SetGBool(True); Writeln('GBool and SetGBool(True): ', B, ' ', GBool);
  Reset; B := SetGBool(True) and GBool; Writeln('SetGBool(True) and GBool: ', B, ' ', GBool);
  Reset; GBool := True; B := GBool or SetGBool(False); Writeln('GBool or SetGBool(False): ', B, ' ', GBool);
  Reset; XF := GF + SetGF(5); Writeln('GF + SetGF(5) = ', XF:0:1);
  Reset; XF := GF / SetGF(5); Writeln('GF / SetGF(5) = ', XF:0:1);
  Reset; B := GF = SetGF(5); Writeln('GF = SetGF(5): ', B);
  Reset; B := GF < SetGF(5); Writeln('GF < SetGF(5): ', B);
  Reset; XCur := GCur + SetGCur(5); Writeln('GCur + SetGCur(5) = ', XCur:0:0);
  Reset; B := GCur = SetGCur(5); Writeln('GCur = SetGCur(5): ', B);
  Reset; XS := GS + SetGS('q'); Writeln('GS + SetGS(q) = ', XS);
  Reset; XS := SetGS('q') + GS; Writeln('SetGS(q) + GS = ', XS);
  Reset; XS := GS + GS + SetGS('q'); Writeln('GS + GS + SetGS(q) = ', XS);
  Reset; XS := S('a', 'x') + GS + SetGS('q'); Show('S(a, x) + GS + SetGS(q) = ' + XS);
  Reset; XS := (GS + 'x') + SetGS('q'); Writeln('(GS + x) + SetGS(q) = ', XS);
  Reset; GS := GS + SetGS('q'); Writeln('GS := GS + SetGS(q): ', GS);
  Reset; B := GS = SetGS('q'); Writeln('GS = SetGS(q): ', B);
  Reset; B := GS < SetGS('q'); Writeln('GS < SetGS(q): ', B);
  Reset; X := Ord(GS = 'p') + Ord(SetGS('q') = 'q'); Writeln('Ord(GS = p) + Ord(SetGS(q) = q) = ', X);
  Reset; XA := GA + SetGA('q'); Writeln('GA + SetGA(q) = ', XA);
  Reset; B := GA = SetGA('q'); Writeln('GA = SetGA(q): ', B);
  Reset; XV := GV + SetGV(5); Writeln('GV + SetGV(5) = ', Integer(XV));
  Reset; XV := GV * SetGV(5); Writeln('GV * SetGV(5) = ', Integer(XV));
  Reset; B := GV = SetGV(5); Writeln('GV = SetGV(5): ', B);
  Reset; XV := G + SetGV(5); Writeln('G + SetGV(5) = ', Integer(XV));
  Reset; XV := -GV + SetGV(5); Writeln('-GV + SetGV(5) = ', Integer(XV));
  Reset; XSet := GSet + SetGSet([2]); Writeln('GSet + SetGSet([2]) has 1: ', 1 in XSet);
  Reset; XSet := GSet * SetGSet([1, 2]); Writeln('GSet * SetGSet([1, 2]) has 2: ', 2 in XSet);
  Reset; XSet := GSet - SetGSet([2]); Writeln('GSet - SetGSet([2]) has 1: ', 1 in XSet);
  Reset; B := GSet = SetGSet([2]); Writeln('GSet = SetGSet([2]): ', B);
  Reset; B := GSet <= SetGSet([2]); Writeln('GSet <= SetGSet([2]): ', B);
  Reset; XLarge := GLarge + SetGLarge([2]); Writeln('GLarge + SetGLarge([2]) has 1: ', 1 in XLarge);
  Reset; B := GLarge = SetGLarge([2]); Writeln('GLarge = SetGLarge([2]): ', B);
  Reset; B := G in SetGAndSet(5); Writeln('G in SetGAndSet(5): ', B);
  Reset; B := G in [SetG(5)]; Writeln('G in [SetG(5)]: ', B);

  Writeln('Fields, elements, dereferences, parameters and locals');
  Reset; X := Box.N + Box.SetN(5); Writeln('Box.N + Box.SetN(5) = ', X);
  Reset; X := Box.N - Box.SetN(5); Writeln('Box.N - Box.SetN(5) = ', X);
  Reset; B := Box.N = Box.SetN(5); Writeln('Box.N = Box.SetN(5): ', B);
  Reset; B := Box.N + 4 = Box.SetN(5); Writeln('Box.N + 4 = Box.SetN(5): ', B);
  Reset; X := Box.B8 + Box.SetB8(5); Writeln('Box.B8 + Box.SetB8(5) = ', X);
  Reset; B := Box.B8 = Box.SetB8(5); Writeln('Box.B8 = Box.SetB8(5): ', B);
  Reset; X64 := Box.I64 + Box.SetI64(5); Writeln('Box.I64 + Box.SetI64(5) = ', X64);
  Reset; XF := Box.F + Box.SetF(5); Writeln('Box.F + Box.SetF(5) = ', XF:0:1);
  Reset; B := Box.F = Box.SetF(5); Writeln('Box.F = Box.SetF(5): ', B);
  Reset; XS := Box.T + Box.SetT('q'); Writeln('Box.T + Box.SetT(q) = ', XS);
  Reset; B := Box.T = Box.SetT('q'); Writeln('Box.T = Box.SetT(q): ', B);
  Reset; X := Box.FN + Box.SetN(5); Writeln('Box.FN + Box.SetN(5) = ', X);
  Reset; X := Box.PN + Box.SetN(5); Writeln('Box.PN + Box.SetN(5) = ', X);
  Reset; X := Holder.Box.N + Holder.Box.SetN(5); Writeln('Holder.Box.N + Holder.Box.SetN(5) = ', X);
  Box1.Inside;
  Reset; X := R.N + SetR(5); Writeln('R.N + SetR(5) = ', X);
  Reset; B := R.N = SetR(5); Writeln('R.N = SetR(5): ', B);
  Reset; X := PR^.N + SetR(5); Writeln('PR^.N + SetR(5) = ', X);
  Reset; X := Arr[0] + SetArr(5); Writeln('Arr[0] + SetArr(5) = ', X);
  Reset; B := Arr[0] = SetArr(5); Writeln('Arr[0] = SetArr(5): ', B);
  Reset; Arr[0] := 0; X := Arr[G] + SetG(0); Writeln('Arr[G] + SetG(0) = ', X);
  Reset; X := Dyn[0] + SetDyn(5); Writeln('Dyn[0] + SetDyn(5) = ', X);
  Reset; X := PG^ + SetG(5); Writeln('PG^ + SetG(5) = ', X);
  ByVar(G);
  TestLocals;

  Writeln('System routines');
  Reset; G := -1; X := Abs(G) + SetG(5); Writeln('Abs(G) + SetG(5) = ', X);
  Reset; G := -1; X := Abs(Int64(G)) + SetG(5); Writeln('Abs(Int64(G)) + SetG(5) = ', X);
  Reset; X := Sqr(G) + SetG(5); Writeln('Sqr(G) + SetG(5) = ', X);
  Reset; X := Ord(Odd(G)) + SetG(4); Writeln('Ord(Odd(G)) + SetG(4) = ', X);
  Reset; X := Succ(G) + SetG(5); Writeln('Succ(G) + SetG(5) = ', X);
  Reset; X := Pred(G) + SetG(5); Writeln('Pred(G) + SetG(5) = ', X);
  Reset; X := Ord(GC) + Ord(SetGC('b')); Writeln('Ord(GC) + Ord(SetGC(b)) = ', X);
  Reset; X := Integer(GC) + Integer(SetGC('b')); Writeln('Integer(GC) + Integer(SetGC(b)) = ', X);
  Reset; B := Chr(G + 64) = Chr(SetG(5) + 64); Writeln('Chr(G + 64) = Chr(SetG(5) + 64): ', B);
  Reset; B := UpCase(GC) = UpCase(SetGC('b')); Writeln('UpCase(GC) = UpCase(SetGC(b)): ', B);
  Reset; X := Length(GS) + Length(SetGS('qq')); Writeln('Length(GS) + Length(SetGS(qq)) = ', X);
  Reset; X := High(GS) + Length(SetGS('qq')); Writeln('High(GS) + Length(SetGS(qq)) = ', X);
  Reset; X := Length(Dyn) + Length(SetDynLength(3)); Writeln('Length(Dyn) + Length(SetDynLength(3)) = ', X);
  Reset; X := High(Dyn) + Length(SetDynLength(3)); Writeln('High(Dyn) + Length(SetDynLength(3)) = ', X);
  Reset; X := Trunc(GF) + Trunc(SetGF(5)); Writeln('Trunc(GF) + Trunc(SetGF(5)) = ', X);
  Reset; X := Round(GF) + Round(SetGF(5)); Writeln('Round(GF) + Round(SetGF(5)) = ', X);
  Reset; XF := Frac(GF) + SetGF(5.5); Writeln('Frac(GF) + SetGF(5.5) = ', XF:0:1);
  Reset; XF := Int(GF) + SetGF(5); Writeln('Int(GF) + SetGF(5) = ', XF:0:1);
  Reset; XF := Sqrt(GF) + SetGF(4); Writeln('Sqrt(GF) + SetGF(4) = ', XF:0:1);
  Reset; XF := Abs(GF) + SetGF(5); Writeln('Abs(GF) + SetGF(5) = ', XF:0:1);
  Reset; B := Assigned(GP) = Assigned(SetGP(@G)); Writeln('Assigned(GP) = Assigned(SetGP(@G)): ', B);
  Reset; X := Pos('p', GS) + Length(SetGS('qq')); Writeln('Pos(p, GS) + Length(SetGS(qq)) = ', X);
  Reset; XS := Copy(GS, 1, 1) + SetGS('q'); Writeln('Copy(GS, 1, 1) + SetGS(q) = ', XS);
  Reset; XS := Copy(GS, 1, Length(SetGS('xyz'))); Writeln('Copy(GS, 1, Length(SetGS(xyz))) = ', XS);
  Reset; X := Pos(GS, 'zz' + SetGS('xyz')); Writeln('Pos(GS, zz + SetGS(xyz)) = ', X);
  Reset; GS := 'abcdef'; XS := Copy(GS, G, SetG(3)); Writeln('Copy(GS, G, SetG(3)) = ', XS);
  Reset; Writeln('Writeln(G, SetG(5)): ', G, ' ', SetG(5));
  Reset; GS := 'abcdef'; Delete(GS, G, SetG(3)); Writeln('Delete(GS, G, SetG(3)): ', GS);
  Reset; GS := 'abcdef'; Insert('X', GS, G + SetG(3)); Writeln('Insert(X, GS, G + SetG(3)): ', GS);
  Reset; X := Box.Cells[G, SetG(5)]; Writeln('Box.Cells[G, SetG(5)] = ', X);
  Reset; X := Box.Cells[SetBox(5), G]; Writeln('Box.Cells[SetBox(5), G] = ', X);

  Writeln('Arguments');
  Reset; P3(G, SetG(5), G);
  Reset; P3(SetG(5), G, SetG(7));
  Reset; P3(G + 0, SetG(5), G * 1);
  Reset; P3(G, Add(G, SetG(5)), G);
  Reset; P3(Add(G, 0), SetG(5), G);
  Reset; P3(I('a', 1) + G, SetG(5), 0); Show('  with I(a, 1)');
  Reset; P3(I('a', 1), I('b', 2), I('c', 3)); Show('  I(a), I(b), I(c)');
  Reset; PS3(GS, SetGS('q'), GS);
  Reset; PSV3(GS, SetGS('q'), GS);
  Reset; PF3(GF, SetGF(5), GF);
  Reset; Arr[0] := 0; Arr[1] := 0; PV(Arr[G], SetG(0)); Writeln('PV(Arr[G], SetG(0)): ', Arr[0], ' ', Arr[1]);
  Reset; PV(Arr[I('a', 0)], I('b', 1)); Show('PV(Arr[I(a)], I(b))');
  Reset; PA([G, SetG(5), G]);
  Reset; Box2.N := 2; X := Box.NPlus(SetBox(0)); Writeln('Box.NPlus(SetBox(0)) = ', X);
  Reset; X := Bx('a').SetN(I('b', 1)); Show('Bx(a).SetN(I(b))');

  Writeln('Assignments');
  Reset; Arr[0] := 0; Arr[1] := 0; Arr[G] := SetG(0) + 7; Writeln('Arr[G] := SetG(0) + 7: ', Arr[0], ' ', Arr[1]);
  Reset; G := 2; Arr[1] := 0; Arr[SetG(1)] := G; Writeln('Arr[SetG(1)] := G: ', Arr[1]);
  Reset; Arr[0] := 0; Arr[2] := 0; PG := @Arr[0]; PG^ := SetPG(2); Writeln('PG^ := SetPG(2): ', Arr[0], ' ', Arr[2]);
  Reset; Box.N := SetBox(7); Writeln('Box.N := SetBox(7): ', Box1.N, ' ', Box2.N);
  Reset; Box.T := SetBoxT('v'); Writeln('Box.T := SetBoxT(v): ', Box1.T, '|', Box2.T);
  Reset; ArrS[G] := SetGToS(0); Writeln('ArrS[G] := SetGToS(0): ', ArrS[0], '|', ArrS[1]);
  Reset; G := G + SetG(5); Writeln('G := G + SetG(5): ', G);
  Reset; Inc(G, SetG(5)); Writeln('Inc(G, SetG(5)): ', G);
  Reset; Arr[0] := 0; Arr[1] := 0; Inc(Arr[G], SetG(0) + 7); Writeln('Inc(Arr[G], SetG(0) + 7): ', Arr[0], ' ', Arr[1]);
  Reset; Inc(Arr[I('a', 0)], I('b', 1)); Show('Inc(Arr[I(a)], I(b))');
  Reset; Arr[I('a', 0)] := I('b', 1); Show('Arr[I(a)] := I(b)');
  Reset; Arr[I('a', 0)] := I('b', 1) + I('c', 2); Show('Arr[I(a)] := I(b) + I(c)');
  Reset; Arr[I('a', 0)] := Arr[I('b', 1)]; Show('Arr[I(a)] := Arr[I(b)]');
  Reset; Dyn[I('a', 0)] := I('b', 1); Show('Dyn[I(a)] := I(b)');
  Reset; Bx('a').N := I('b', 1); Show('Bx(a).N := I(b)');
  Reset; Bx('a').T := S('b', 'x'); Show('Bx(a).T := S(b)');
  Reset; ArrS[I('a', 0)] := S('b', 'x'); Show('ArrS[I(a)] := S(b)');
  Reset; ArrS[I('a', 0)] := ArrS[I('b', 1)]; Show('ArrS[I(a)] := ArrS[I(b)]');
  ArrB[I('a', 0)] := FB('b'); Show('Byte');
  ArrW[I('a', 0)] := FW('b'); Show('Word');
  ArrCh[I('a', 0)] := FCh('b'); Show('Char');
  ArrBo[I('a', 0)] := FBo('b'); Show('Boolean');
  ArrE[I('a', 0)] := FE('b'); Show('enumeration');
  ArrCa[I('a', 0)] := FCa('b'); Show('Cardinal');
  Arr64[I('a', 0)] := F64('b'); Show('Int64');
  ArrU64[I('a', 0)] := FU64('b'); Show('UInt64');
  ArrNI[I('a', 0)] := FNI('b'); Show('NativeInt');
  ArrP[I('a', 0)] := FP('b'); Show('Pointer');
  ArrPC[I('a', 0)] := FPC('b'); Show('PChar');
  ArrSi[I('a', 0)] := FSi('b'); Show('Single');
  ArrF[I('a', 0)] := FF('b'); Show('Double');
  ArrCur[I('a', 0)] := FCur('b'); Show('Currency');
  ArrPr[I('a', 0)] := FPr('b'); Show('procedure');
  ArrMe[I('a', 0)] := FMe('b'); Show('method pointer');
  ArrCl[I('a', 0)] := FCl('b'); Show('class reference');
  ArrO[I('a', 0)] := FO('b'); Show('object');
  ArrR1[I('a', 0)] := FR1('b'); Show('record of 1 byte');
  ArrR3[I('a', 0)] := FR3('b'); Show('record of 3 bytes');
  ArrR4[I('a', 0)] := FR4('b'); Show('record of 4 bytes');
  ArrR8[I('a', 0)] := FR8('b'); Show('record of 8 bytes');
  ArrR16[I('a', 0)] := FR16('b'); Show('record of 16 bytes');
  ArrR32[I('a', 0)] := FR32('b'); Show('record of 32 bytes');
  ArrRS[I('a', 0)] := FRS('b'); Show('record with a string');
  ArrA2[I('a', 0)] := FA2('b'); Show('static array of 8 bytes');
  ArrS2[I('a', 0)] := FS2('b'); Show('set of 2 bytes');
  ArrS4[I('a', 0)] := FS4('b'); Show('set of 4 bytes');
  ArrS8[I('a', 0)] := FS8('b'); Show('set of 8 bytes');
  ArrL[I('a', 0)] := FL('b'); Show('set of 32 bytes');
  ArrSS[I('a', 0)] := FSS('b'); Show('ShortString');
  ArrA[I('a', 0)] := FA('b'); Show('AnsiString');
  ArrV[I('a', 0)] := FV('b'); Show('Variant');
  ArrI[I('a', 0)] := FI('b'); Show('interface');
  ArrD[I('a', 0)] := FD('b'); Show('dynamic array');
end.

(* Output:
Operators
G + SetG(5) = 10
G - SetG(5) = 0
SetG(5) - G = 0
G * 10 + SetG(5) = 55
G + G + SetG(5) = 15
G + SetG(5) + G = 15
G + (1 + SetG(5)) = 11
-G + SetG(5) = 0
G div SetG(2) = 1
G and SetG(5) = 5
G shl SetG(2) = 8
I(a, 1) + G + SetG(5) = 11
(I(a, 1) + G) * 10 + SetG(5) = 65
I(a) + I(b) * I(c): abc
G = SetG(5): TRUE
G <> SetG(5): FALSE
G < SetG(5): FALSE
G >= SetG(5): TRUE
G + 4 = SetG(5): FALSE
G = SetG(5) + 0: TRUE
GB + SetGB(5) = 10
GW + SetGW(5) = 10
GCard + SetGCard(5) = 10
G64 + SetG64(5) = 10
G64 = SetG64(5): TRUE
GC = SetGC(b): TRUE
GE = SetGE(Blue): TRUE
GE < SetGE(Blue): FALSE
GBool = SetGBool(True): TRUE
GBool xor SetGBool(True): FALSE
GBool and SetGBool(True): FALSE FALSE
SetGBool(True) and GBool: TRUE TRUE
GBool or SetGBool(False): TRUE TRUE
GF + SetGF(5) = 10.0
GF / SetGF(5) = 1.0
GF = SetGF(5): TRUE
GF < SetGF(5): FALSE
GCur + SetGCur(5) = 10
GCur = SetGCur(5): TRUE
GS + SetGS(q) = qq
SetGS(q) + GS = qq
GS + GS + SetGS(q) = qqq
S(a, x) + GS + SetGS(q) = xqq: a
(GS + x) + SetGS(q) = qxq
GS := GS + SetGS(q): qq
GS = SetGS(q): TRUE
GS < SetGS(q): FALSE
Ord(GS = p) + Ord(SetGS(q) = q) = 2
GA + SetGA(q) = qq
GA = SetGA(q): TRUE
GV + SetGV(5) = 6
GV * SetGV(5) = 5
GV = SetGV(5): TRUE
G + SetGV(5) = 6
-GV + SetGV(5) = 4
GSet + SetGSet([2]) has 1: TRUE
GSet * SetGSet([1, 2]) has 2: FALSE
GSet - SetGSet([2]) has 1: TRUE
GSet = SetGSet([2]): TRUE
GSet <= SetGSet([2]): TRUE
GLarge + SetGLarge([2]) has 1: TRUE
GLarge = SetGLarge([2]): TRUE
G in SetGAndSet(5): TRUE
G in [SetG(5)]: TRUE
Fields, elements, dereferences, parameters and locals
Box.N + Box.SetN(5) = 10
Box.N - Box.SetN(5) = 0
Box.N = Box.SetN(5): TRUE
Box.N + 4 = Box.SetN(5): FALSE
Box.B8 + Box.SetB8(5) = 10
Box.B8 = Box.SetB8(5): TRUE
Box.I64 + Box.SetI64(5) = 10
Box.F + Box.SetF(5) = 10.0
Box.F = Box.SetF(5): TRUE
Box.T + Box.SetT(q) = qq
Box.T = Box.SetT(q): TRUE
Box.FN + Box.SetN(5) = 10
Box.PN + Box.SetN(5) = 6
Holder.Box.N + Holder.Box.SetN(5) = 10
Self: N + SetN(5) = 10
Self: N = SetN(5): TRUE
R.N + SetR(5) = 10
R.N = SetR(5): TRUE
PR^.N + SetR(5) = 10
Arr[0] + SetArr(5) = 10
Arr[0] = SetArr(5): TRUE
Arr[G] + SetG(0) = 0
Dyn[0] + SetDyn(5) = 10
PG^ + SetG(5) = 10
var: V + SetG(5) = 10
var: V = SetG(5): TRUE
local: L + SetVar(L, 5) = 10
local: L = SetVar(L, 5): TRUE
local: LR.N + SetVar(LR.N, 5) = 10
local: Plain + SetG(5) = 6
Result + SetVar(Result, 5) = 10
captured: L + Fn() = 10
captured: L = Fn(): TRUE
System routines
Abs(G) + SetG(5) = 6
Abs(Int64(G)) + SetG(5) = 6
Sqr(G) + SetG(5) = 6
Ord(Odd(G)) + SetG(4) = 4
Succ(G) + SetG(5) = 11
Pred(G) + SetG(5) = 9
Ord(GC) + Ord(SetGC(b)) = 196
Integer(GC) + Integer(SetGC(b)) = 196
Chr(G + 64) = Chr(SetG(5) + 64): TRUE
UpCase(GC) = UpCase(SetGC(b)): FALSE
Length(GS) + Length(SetGS(qq)) = 3
High(GS) + Length(SetGS(qq)) = 3
Length(Dyn) + Length(SetDynLength(3)) = 4
High(Dyn) + Length(SetDynLength(3)) = 3
Trunc(GF) + Trunc(SetGF(5)) = 6
Round(GF) + Round(SetGF(5)) = 6
Frac(GF) + SetGF(5.5) = 5.5
Int(GF) + SetGF(5) = 6.0
Sqrt(GF) + SetGF(4) = 5.0
Abs(GF) + SetGF(5) = 10.0
Assigned(GP) = Assigned(SetGP(@G)): TRUE
Pos(p, GS) + Length(SetGS(qq)) = 3
Copy(GS, 1, 1) + SetGS(q) = pq
Copy(GS, 1, Length(SetGS(xyz))) = xyz
Pos(GS, zz + SetGS(xyz)) = 3
Copy(GS, G, SetG(3)) = cde
Writeln(G, SetG(5)): 1 5
Delete(GS, G, SetG(3)): abf
Insert(X, GS, G + SetG(3)): abcdeXf
Box.Cells[G, SetG(5)] = 155
Box.Cells[SetBox(5), G] = 51
Arguments
  5 5 5
  5 7 7
  5 5 5
  5 10 5
  1 5 5
  6 5 0
  with I(a, 1): a
  1 2 3
  I(a), I(b), I(c): abc
  q q q
  q q q
  5 5 5
PV(Arr[G], SetG(0)): 9 0
PV(Arr[I(a)], I(b)): ab
  1 5 5
Box.NPlus(SetBox(0)) = 2
Bx(a).SetN(I(b)): ab
Assignments
Arr[G] := SetG(0) + 7: 7 0
Arr[SetG(1)] := G: 1
PG^ := SetPG(2): 0 2
Box.N := SetBox(7): 1 7
Box.T := SetBoxT(v): p|v
ArrS[G] := SetGToS(0): v|
G := G + SetG(5): 10
Inc(G, SetG(5)): 10
Inc(Arr[G], SetG(0) + 7): 7 0
Inc(Arr[I(a)], I(b)): ab
Arr[I(a)] := I(b): ba
Arr[I(a)] := I(b) + I(c): bca
Arr[I(a)] := Arr[I(b)]: ba
Dyn[I(a)] := I(b): ba
Bx(a).N := I(b): ba
Bx(a).T := S(b): ab
ArrS[I(a)] := S(b): ab
ArrS[I(a)] := ArrS[I(b)]: ab
Byte: ba
Word: ba
Char: ba
Boolean: ba
enumeration: ba
Cardinal: ba
Int64: ab
UInt64: ab
NativeInt: ab
Pointer: ba
PChar: ba
Single: ab
Double: ab
Currency: ab
procedure: ba
method pointer: ab
class reference: ba
object: ba
record of 1 byte: ba
record of 3 bytes: ab
record of 4 bytes: ba
record of 8 bytes: ba
record of 16 bytes: ab
record of 32 bytes: ab
record with a string: ab
static array of 8 bytes: ba
set of 2 bytes: ba
set of 4 bytes: ba
set of 8 bytes: ba
set of 32 bytes: ab
ShortString: ab
AnsiString: ab
Variant: ab
interface: ab
dynamic array: ab
*)

program ManagedDeclarationsCompiled;

{$APPTYPE CONSOLE}

{ What dcc64 37.0 compiles of a custom managed record's declarations that it refuses for a record's own (TO-DO-PAS "Native
  Pascal: What dcc64 Compiles of a Custom Managed Record's Declarations, Compiled"): an old-style object type holding one,
  its typed constant (a routine's too) and thread variable neither initialized nor finalized, its variable given a value
  initialized over it (its strings made empty, the record's Initialize given what the value set) and finalized, in
  declaration order, an object holding such an object and one derived from it too, the program's and a unit's; a thread
  variable of a record whose only management operator is Assign, assigned through it on each thread; an inline constant of a
  managed record whose value is no constant expression, as an inline variable of its type: initialized where it is
  declared, given its value, finalized when its block ends, in a loop, a nested block and the program's block, one an
  anonymous method captures, one of a generic method; and inline constants of other types whose values are no constants.
  The output is dcc64's. }

uses
  System.SysUtils, System.Classes, ManagedDeclarationsCompiledUnit;

type
  TOb = object
    S: string;
    R: TTraced;
    N: Integer;
    T: string;
  end;

  TDerived = object(TOb)
    R2: TTraced;
  end;

  TOuter = object
    O: TOb;
    K: Integer;
  end;

  TPair = record
    A, B: Integer;
  end;

  TLocal = record
    V: Integer;
    class operator Initialize(out Dest: TLocal);
    class operator Finalize(var Dest: TLocal);
    class operator Assign(var Dest: TLocal; const [ref] Src: TLocal);
  end;

  TUtil = class
    class procedure Show<T>(const Value: T);
  end;

const
  CO: TOb = (S: 'c'; R: (V: 2); N: 3; T: 'd');

var
  VO: TOb = (S: 'a'; R: (V: 4); N: 5; T: 'b');
  PO: TOb;
  V2: TDerived = (S: 'e'; R: (V: 6); N: 7; T: 'f'; R2: (V: 8));
  VN: TOuter = (O: (S: 'g'; R: (V: 9); N: 10; T: 'h'); K: 11);

threadvar
  TO1: TOb;
  TC: TCopied;

class operator TLocal.Initialize(out Dest: TLocal);
begin
  WriteLn('  Initialize');
  Dest.V := 7;
end;

class operator TLocal.Finalize(var Dest: TLocal);
begin
  WriteLn('  Finalize ', Dest.V);
end;

class operator TLocal.Assign(var Dest: TLocal; const [ref] Src: TLocal);
begin
  WriteLn('  Assign ', Dest.V, ' <- ', Src.V);
  Dest.V := Src.V;
end;

class procedure TUtil.Show<T>(const Value: T);
begin
  const G: TLocal = Default(TLocal);
  WriteLn('generic G ', G.V, ' ', SizeOf(Value));
end;

procedure Show(const Title: string);
begin
  WriteLn(Title, ': CO [', CO.S, '] ', CO.R.V, ' ', CO.N, ' [', CO.T, '], VO [', VO.S, '] ', VO.R.V, ' ', VO.N, ' [', VO.T,
    '], PO ', PO.R.V, ' ', PO.N, ', TO1 ', TO1.R.V, ' ', TO1.N);
end;

procedure Constants;
const
  LC: TOb = (S: 'local'; R: (V: 12); N: 13; T: 'constant');
begin
  WriteLn('LC [', LC.S, '] ', LC.R.V, ' ', LC.N, ' [', LC.T, ']');
end;

function Make(N: Integer): TLocal;
begin
  WriteLn('  Make ', N);
  Result.V := N;
end;

procedure Inlines;
var
  X: TLocal;
  I: Integer;
  Q: TPair;
begin
  X.V := 5;
  Q.A := 1;
  Q.B := 2;
  WriteLn('inline constants');
  const A: TLocal = X;
  WriteLn('A ', A.V);
  const B = X;
  WriteLn('B ', B.V);
  const C: TLocal = Default(TLocal);
  WriteLn('C ', C.V);
  const D: TLocal = Make(3);
  WriteLn('D ', D.V);
  const E = Make(4);
  WriteLn('E ', E.V);
  for I := 1 to 2 do
  begin
    const F: TLocal = Default(TLocal);
    WriteLn('F ', F.V, ' ', I);
  end;
  begin
    const G = Default(TLocal);
    WriteLn('G ', G.V);
  end;
  const S = IntToStr(X.V) + 'x';
  const P: TPair = Q;
  const K = Q.A * 10 + Q.B;
  WriteLn('S ', S, ' P ', P.A, ' ', P.B, ' K ', K);
  WriteLn('inline constants end');
end;

procedure Captured;
var
  P: TProc;
begin
  WriteLn('captured');
  const H: TLocal = Make(6);
  const W = 'w' + IntToStr(H.V);
  P := procedure
    begin
      WriteLn('H ', H.V, ' ', W);
    end;
  P;
  WriteLn('captured end');
end;

procedure Threads;
var
  Thread: TThread;
begin
  WriteLn('TC ', TC.V, ' [', TC.S, ']');
  TC := UnitCopied;
  WriteLn('TC ', TC.V, ' [', TC.S, ']');
  UnitCopied.V := 7;
  UnitCopied.S := 'seven';
  TC := UnitCopied;
  WriteLn('TC ', TC.V, ' [', TC.S, ']');
  Thread := TThread.CreateAnonymousThread(
    procedure
    begin
      WriteLn('thread TC ', TC.V, ' [', TC.S, '] UnitCopied ', UnitCopied.V, ' [', UnitCopied.S, ']');
      UnitCopied.V := 8;
      TC := UnitCopied;
      WriteLn('thread TC ', TC.V, ' [', TC.S, ']');
    end);
  Thread.FreeOnTerminate := False;
  Thread.Start;
  Thread.WaitFor;
  Thread.Free;
  WriteLn('TC ', TC.V, ' [', TC.S, ']');
end;

begin
  try
    Show('start');
    WriteLn('V2 [', V2.S, '] ', V2.R.V, ' ', V2.N, ' [', V2.T, '] ', V2.R2.V);
    WriteLn('VN [', VN.O.S, '] ', VN.O.R.V, ' ', VN.O.N, ' [', VN.O.T, '] ', VN.K);
    ShowUnit('unit');
    TO1.R.V := 20;
    VO := CO;
    TO1 := VO;
    Show('assigned');
    TO1.R.V := 21;
    VO.R.V := 22;
    PO.R.V := 23;
    V2.R.V := 24;
    V2.R2.V := 25;
    VN.O.R.V := 26;
    UnitObject.R.V := 27;
    Constants;
    Inlines;
    Captured;
    Threads;
    UnitInline;
    TUtil.Show<Int64>(5);
    const M: TLocal = Make(30);
    WriteLn('M ', M.V);
  except
    on E: Exception do
      WriteLn('Exception ', E.Message);
  end;
  WriteLn('end');
end.

(* Output:
  Initialize 40
  Initialize 50
unit initialization
  Initialize 4
  Initialize 0
  Initialize 6
  Initialize 8
  Initialize 9
start: CO [c] 2 3 [d], VO [] 104 5 [], PO 100 0, TO1 0 0
V2 [] 106 7 [] 108
VN [] 109 10 [] 11
unit: UnitObject [] 140 41, UnitConstant [constant] 42 43, HiddenObject [] 150 51, UnitCopied 0 []
  Assign 104 <- 2
  Assign 20 <- 2
assigned: CO [c] 2 3 [d], VO [c] 2 3 [d], PO 100 0, TO1 2 3
LC [local] 12 13 [constant]
  Initialize
inline constants
  Initialize
  Assign 7 <- 5
A 5
  Initialize
  Assign 7 <- 5
B 5
  Initialize
C 7
  Initialize
  Make 3
D 3
  Initialize
  Make 4
E 4
  Initialize
F 7 1
  Finalize 7
  Initialize
F 7 2
  Finalize 7
  Initialize
G 7
  Finalize 7
S 5x P 1 2 K 12
inline constants end
  Finalize 4
  Finalize 3
  Finalize 7
  Finalize 5
  Finalize 5
  Finalize 5
  Initialize
captured
  Initialize
  Make 6
  Assign 7 <- 6
  Finalize 6
H 6 w6
captured end
  Finalize 6
TC 0 []
  Copied 0
TC 1000 []
  Copied 7
TC 1007 [seven]
thread TC 0 [] UnitCopied 0 []
  Copied 8
thread TC 1008 []
TC 1007 [seven]
unit inline
  Copied 7
L 1007 [seven]
  Initialize
generic G 7 8
  Finalize 7
  Initialize
  Make 30
M 30
  Finalize 30
end
  Finalize 22
  Finalize 23
  Finalize 25
  Finalize 24
  Finalize 26
unit finalization
  Finalize 27
  Finalize 150
*)

(* Libraries: ManagedDeclarationsCompiledUnit *)

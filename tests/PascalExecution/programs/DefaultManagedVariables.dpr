program DefaultManagedVariables;
{ Default(T) of a custom managed record, or of a record or a static array holding one, given to a variable, as dcc64 37.0
  gives it (TO-DO-PAS "Native Pascal: Default(T) of a Managed Record Given to a Variable, as dcc64"): an inline variable
  given Default(T) of its type is initialized where it is declared, by its own Initialize alone, in no temporary and with no
  Assign, whatever its record declares; a place assigned Default(T) of a record whose assignment is a copy (no Assign
  reached) is finalized, made zero (its other fields too, a string emptied) and initialized in place, in no temporary,
  whatever the place (a local, a global, a class's field, a property's field, a dynamic or a static array's element, a
  record's field, a var or an out parameter, a bracketed list's element), a record that declares Finalize alone finalized
  and made zero, one that declares Initialize alone initialized; Exit(Default(T)) finalizes the function's result, makes
  it zero and initializes it, whatever its record declares (the result discarded or read, where npas's result and
  dcc64's are begun alike). Init and Fin are the operators, with the record's serial number. Written for these checks;
  dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  TNA = record
    N: Integer;
    class operator Initialize(out D: TNA);
    class operator Finalize(var D: TNA);
  end;

  TBox = record
    N: Integer;
    class operator Initialize(out D: TBox);
    class operator Finalize(var D: TBox);
    class operator Assign(var D: TBox; const [ref] S: TBox);
  end;

  TOuter = record
    K: Integer;
    B: TBox;
  end;

  TOuterNA = record
    S: string;
    Q: TNA;
  end;

  TWrap = record
    K: Integer;
    Inner: TNA;
  end;

  TInitOnly = record
    N: Integer;
    class operator Initialize(out D: TInitOnly);
  end;

  TFinOnly = record
    N: Integer;
    class operator Finalize(var D: TFinOnly);
  end;

  TPairNA = array[0..1] of TNA;

  THolder = class
  private
    FP: TNA;
  public
    F: TNA;
    property P: TNA read FP write FP;
  end;

var
  Serial: Integer;
  G: TNA;

class operator TNA.Initialize(out D: TNA);
begin
  Inc(Serial);
  D.N := Serial * 100;
  WriteLn('Init ', D.N);
end;

class operator TNA.Finalize(var D: TNA);
begin
  WriteLn('Fin ', D.N);
end;

class operator TBox.Initialize(out D: TBox);
begin
  Inc(Serial);
  D.N := Serial * 100;
  WriteLn('InitB ', D.N);
end;

class operator TBox.Finalize(var D: TBox);
begin
  WriteLn('FinB ', D.N);
end;

class operator TBox.Assign(var D: TBox; const [ref] S: TBox);
begin
  WriteLn('AssignB ', S.N, ' over ', D.N);
  D.N := S.N;
end;

class operator TInitOnly.Initialize(out D: TInitOnly);
begin
  Inc(Serial);
  D.N := Serial * 100;
  WriteLn('InitOnly ', D.N);
end;

class operator TFinOnly.Finalize(var D: TFinOnly);
begin
  WriteLn('FinOnly ', D.N);
end;

procedure SetVar(var V: TNA);
begin
  WriteLn('SetVar');
  V := Default(TNA);
  WriteLn('SetVar end ', V.N);
end;

procedure SetOut(out V: TNA);
begin
  WriteLn('SetOut');
  V := Default(TNA);
  WriteLn('SetOut end ', V.N);
end;

function MakeBoxExit: TBox;
begin
  WriteLn('MakeBoxExit');
  Exit(Default(TBox));
end;

function MakeNAExit: TNA;
begin
  WriteLn('MakeNAExit');
  Exit(Default(TNA));
end;

procedure Inlines;
begin
  WriteLn('-- inline variables');
  var R := Default(TBox);
  WriteLn('R ', R.N);
  var Q: TBox := Default(TBox);
  WriteLn('Q ', Q.N);
  var P := Default(TOuter);
  WriteLn('P ', P.K, ' ', P.B.N);
  var A := Default(TNA);
  WriteLn('A ', A.N);
  var O := Default(TOuterNA);
  WriteLn('O ', O.S, '|', O.Q.N);
  var I := Default(TInitOnly);
  WriteLn('I ', I.N);
  var F := Default(TFinOnly);
  WriteLn('F ', F.N);
  var Pair := Default(TPairNA);
  WriteLn('Pair ', Pair[0].N, ' ', Pair[1].N);
  WriteLn('end of Inlines');
end;

procedure Targets;
var
  R: TNA;
  H: THolder;
  A: array of TNA;
  W: TWrap;
  P: TPairNA;
begin
  WriteLn('-- targets');
  R := Default(TNA);
  WriteLn('R ', R.N);
  G := Default(TNA);
  WriteLn('G ', G.N);
  H := THolder.Create;
  H.F := Default(TNA);
  WriteLn('H.F ', H.F.N);
  H.P := Default(TNA);
  WriteLn('H.P ', H.P.N);
  SetLength(A, 2);
  A[1] := Default(TNA);
  WriteLn('A[1] ', A[1].N);
  W.K := 5;
  W.Inner := Default(TNA);
  WriteLn('W.Inner ', W.K, ' ', W.Inner.N);
  W := Default(TWrap);
  WriteLn('W ', W.K, ' ', W.Inner.N);
  P := Default(TPairNA);
  WriteLn('P ', P[0].N, ' ', P[1].N);
  P[1] := Default(TNA);
  WriteLn('P[1] ', P[1].N);
  SetVar(R);
  SetOut(R);
  WriteLn('R ', R.N);
  H.Free;
  WriteLn('end of Targets');
end;

procedure Others;
var
  O: TOuterNA;
  I: TInitOnly;
  F: TFinOnly;
  K: Integer;
  R: TNA;
begin
  WriteLn('-- a string emptied, Initialize or Finalize alone, a loop');
  O.S := 'kept';
  O := Default(TOuterNA);
  WriteLn('O ', O.S, '|', O.Q.N);
  I := Default(TInitOnly);
  WriteLn('I ', I.N);
  F.N := 7;
  F := Default(TFinOnly);
  WriteLn('F ', F.N);
  for K := 1 to 2 do
  begin
    R := Default(TNA);
    WriteLn('R ', R.N);
  end;
  WriteLn('end of Others');
end;

procedure Lists;
var
  D: TArray<TNA>;
  X: TNA;
begin
  WriteLn('-- a bracketed list');
  X.N := 7;
  D := [X, Default(TNA)];
  WriteLn('D ', D[0].N, ' ', D[1].N);
  D := nil;
  WriteLn('end of Lists');
end;

procedure Exits;
begin
  WriteLn('-- Exit(Default(T)), its result discarded or read');
  MakeBoxExit;
  WriteLn('between');
  MakeNAExit;
  WriteLn(MakeBoxExit.N);
  WriteLn(MakeNAExit.N);
  WriteLn('end of Exits');
end;

begin
  Inlines;
  Targets;
  Others;
  Lists;
  Exits;
  WriteLn('-- end');
end.

(* Output:
Init 100
-- inline variables
InitB 200
R 200
InitB 300
Q 300
InitB 400
P 0 400
Init 500
A 500
Init 600
O |600
InitOnly 700
I 700
F 0
Init 800
Init 900
Pair 800 900
end of Inlines
Fin 800
Fin 900
FinOnly 0
Fin 600
Fin 500
FinB 400
FinB 300
FinB 200
Init 1000
Init 1100
Init 1200
Init 1300
-- targets
Fin 1000
Init 1400
R 1400
Fin 100
Init 1500
G 1500
Init 1600
Init 1700
Fin 1700
Init 1800
H.F 1800
Fin 1600
Init 1900
H.P 1900
Init 2000
Init 2100
Fin 2100
Init 2200
A[1] 2200
Fin 1100
Init 2300
W.Inner 5 2300
Fin 2300
Init 2400
W 0 2400
Fin 1200
Fin 1300
Init 2500
Init 2600
P 2500 2600
Fin 2600
Init 2700
P[1] 2700
SetVar
Fin 1400
Init 2800
SetVar end 2800
Fin 2800
Init 2900
SetOut
Fin 2900
Init 3000
SetOut end 3000
R 3000
Fin 1800
Fin 1900
end of Targets
Fin 2500
Fin 2700
Fin 2400
Fin 3000
Fin 2000
Fin 2200
Init 3100
InitOnly 3200
Init 3300
-- a string emptied, Initialize or Finalize alone, a loop
Fin 3100
Init 3400
O |3400
InitOnly 3500
I 3500
FinOnly 7
F 0
Fin 3300
Init 3600
R 3600
Fin 3600
Init 3700
R 3700
end of Others
Fin 3700
FinOnly 0
Fin 3400
Init 3800
-- a bracketed list
Init 3900
Init 4000
Fin 4000
Init 4100
D 7 4100
Fin 7
Fin 4100
end of Lists
Fin 7
-- Exit(Default(T)), its result discarded or read
InitB 4200
MakeBoxExit
FinB 4200
InitB 4300
FinB 4300
between
Init 4400
MakeNAExit
Fin 4400
Init 4500
Fin 4500
InitB 4600
MakeBoxExit
FinB 4600
InitB 4700
4700
FinB 4700
Init 4800
MakeNAExit
Fin 4800
Init 4900
4900
Fin 4900
end of Exits
-- end
Fin 1500
*)

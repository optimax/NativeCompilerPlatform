program LoopValuesNeverUsed;

{$APPTYPE CONSOLE}

(* A value an assignment gives a for loop's variable that nothing reads is H2077 at the routine's end, as dcc64 37.0 hints
  it (TO-DO-PAS "Native Pascal: H2077 for a for Loop's Variable Assigned and Never Used", its probes): after the loop,
  before it (the loop gives the variable another), in an if, a try or a repeat statement after it, before Exit, a value
  parameter's, a method's, one read only by such an assignment of its own (both hinted, the last first), under the
  HINTS switch in force at the routine's end, and a global's in the main block; none where a statement reads it, a loop
  around it reads the variable, a routine inside names it, its address is taken, or for Result. *)

procedure AfterLoop;
var
  I: Integer;
begin
  for I := 1 to 2 do
    Write(I);
  I := 5;
end;

procedure BeforeLoop;
var
  I: Integer;
begin
  I := 1;
  for I := 1 to 2 do
    Write(I);
end;

procedure TwoAfter;
var
  I: Integer;
begin
  for I := 1 to 2 do
    Write(I);
  I := 5;
  I := 6;
end;

procedure InIf(B: Boolean);
var
  I: Integer;
begin
  for I := 1 to 2 do
    Write(I);
  if B then
    I := 5;
end;

procedure OverLines;
var
  I: Integer;
begin
  for I := 1 to 2 do
    Write(I);
  I
    :=
    5;
end;

procedure HintsOffAtAssignment;
var
  I: Integer;
begin
  for I := 1 to 2 do
    Write(I);
  {$HINTS OFF}
  I := 5;
  {$HINTS ON}
end;

procedure HintsOffAtEnd;
var
  I: Integer;
begin
  for I := 1 to 2 do
    Write(I);
  I := 5;
  {$HINTS OFF}
end;
{$HINTS ON}

procedure ValueParameter(N: Integer);
begin
  for N := 1 to 2 do
    Write(N);
  N := 5;
end;

function OwnResult: Integer;
begin
  for Result := 1 to 2 do
    Write(Result);
  Result := 5;
end;

procedure AfterForIn;
var
  I: Integer;
  A: array[0..1] of Integer;
begin
  A[0] := 0;
  A[1] := 0;
  for I in A do
    Write(I);
  for I := 1 to 2 do
    Write(I);
  I := 5;
end;

procedure ReadByUnused;
var
  I: Integer;
begin
  for I := 1 to 2 do
    Write(I);
  I := 5;
  I := I + 1;
end;

procedure BeforeExit(B: Boolean);
var
  I: Integer;
begin
  for I := 1 to 2 do
    Write(I);
  I := 5;
  if B then
    Exit;
  WriteLn;
end;

procedure NamedInside;
var
  I: Integer;

  procedure Inner;
  begin
    Write(I);
  end;

begin
  for I := 1 to 2 do
    Inner;
  I := 5;
end;

procedure AddressTaken;
var
  I: Integer;
  P: ^Integer;
begin
  P := @I;
  for I := 1 to 2 do
    Write(P^);
  I := 5;
end;

procedure InTry;
var
  I: Integer;
begin
  for I := 1 to 2 do
    Write(I);
  try
    I := 5;
  finally
    WriteLn;
  end;
end;

procedure InRepeat;
var
  I: Integer;
begin
  for I := 1 to 2 do
    Write(I);
  repeat
    I := 5;
  until True;
end;

procedure InWhile;
var
  I, N: Integer;
begin
  N := 0;
  while N < 2 do
  begin
    for I := 1 to 2 do
      Write(I);
    I := 5;
    Inc(N);
  end;
end;

procedure ReadAfter;
var
  I: Integer;
begin
  for I := 1 to 2 do
    Write(I);
  I := 5;
  WriteLn(I);
end;

type
  TC = class
    procedure M;
  end;

procedure TC.M;
var
  I: Integer;
begin
  for I := 1 to 2 do
    Write(I);
  I := 5;
end;

var
  G, L, M: Integer;
  C: TC;

begin
  for G := 1 to 2 do
    Write(G);
  L := 1;
  for L := 1 to 2 do
    Write(L);
  for M := 1 to 2 do
    Write(M);
  M := 5;
  WriteLn(M);
  AfterLoop;
  BeforeLoop;
  TwoAfter;
  InIf(True);
  OverLines;
  HintsOffAtAssignment;
  HintsOffAtEnd;
  ValueParameter(0);
  OwnResult;
  AfterForIn;
  ReadByUnused;
  BeforeExit(True);
  NamedInside;
  AddressTaken;
  InTry;
  InRepeat;
  InWhile;
  ReadAfter;
  C := TC.Create;
  C.M;
  C.Free;
  G := 5;
end.

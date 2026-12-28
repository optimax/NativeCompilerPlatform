program QualifiedLoopVariables;
{ A for and a for-in loop's variable written after the program's name, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal:
  E1019 for a Qualified For-Loop Variable", its probes): the program's global itself, a loop's variable in the main
  block, and in a routine (W1019 there) the global, not the routine's local of its name. }

{$APPTYPE CONSOLE}

var
  I: Integer; A: array[0..2] of Integer; C: Char;

procedure P;
var
  I: Integer;
begin
  I := 0;
  for QualifiedLoopVariables.I := 1 to 2 do
    Write(QualifiedLoopVariables.I);
  for QualifiedLoopVariables.I in A do
    Write(QualifiedLoopVariables.I);
  WriteLn(' ', I, ' ', QualifiedLoopVariables.I);
end;

begin
  A[0] := 7; A[1] := 8; A[2] := 9;
  for QualifiedLoopVariables.I := 1 to 3 do
    Write(I);
  WriteLn;
  for QualifiedLoopVariables.I in A do
    Write(I);
  WriteLn;
  for QualifiedLoopVariables.I := 3 downto 1 do
    Write(QualifiedLoopVariables.I);
  WriteLn;
  for QualifiedLoopVariables.C := 'a' to 'e' do
    Write(C);
  WriteLn;
  P;
end.

(* Output:
123
789
321
abcde
12789 0 9
*)

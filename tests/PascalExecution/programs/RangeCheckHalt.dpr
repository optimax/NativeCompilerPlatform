program RangeCheckHalt;
{ $R+ in a program without SysUtils (TO-DO-PAS "Native Pascal: Range and Overflow Checks"): a static array's index
  outside its bounds is runtime error 201, which halts the program, as Delphi's System does. }
{$R+}
var
  A: array[0..9] of Integer;
  I: Integer;
begin
  for I := 0 to 9 do
    A[I] := I;
  WriteLn('A[9] = ', A[9]);
  I := 10;
  WriteLn(A[I]);
  WriteLn('not reached');
end.
(* Output:
A[9] = 9
Runtime error 201 at 00007FF65028F615
*)
(* ExitCode: 201 *)

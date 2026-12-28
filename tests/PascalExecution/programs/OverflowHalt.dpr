program OverflowHalt;
{ $Q+ in a program without SysUtils (TO-DO-PAS "Native Pascal: Range and Overflow Checks"): an Integer's overflow is
  runtime error 215, which halts the program, as Delphi's System does. The sum is written after it, as dcc64 37.0 leaves
  out an assignment whose value nothing reads, its check with it (TO-DO-PAS "Native Pascal: Runtime Errors Without
  SysUtils as dcc64's"). }
{$Q+}
var
  I: Integer;
begin
  I := MaxInt - 1;
  Inc(I);
  WriteLn('MaxInt = ', I);
  I := I + 1;
  WriteLn('not reached ', I);
end.
(* Output:
MaxInt = 2147483647
Runtime error 215 at 00007FF6023BF5D3
*)
(* ExitCode: 215 *)

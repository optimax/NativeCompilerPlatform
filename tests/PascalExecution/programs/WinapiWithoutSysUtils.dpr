program WinapiWithoutSysUtils;
(* A program that uses Winapi.Windows and not System.SysUtils ends with Delphi's runtime error, as dcc64 37.0's does
  (TO-DO-PAS "Native Pascal: Winapi.Windows Without System.SysUtils, as dcc64's"): Winapi.Windows and System.Types do
  without SysUtils, so that an index out of range under {$R+} is runtime error 201, the program halted at once, its
  finally part not run, where it raised ERangeError before. Written for these checks. *)
{$APPTYPE CONSOLE}
{$R+}
uses
  Winapi.Windows;
var
  A: array[1..3] of Integer;
  I: Integer;
  R: TRect;
begin
  R.Left := 1;
  R.Top := 2;
  R.Right := 5;
  R.Bottom := 9;
  Writeln('max path ', MAX_PATH, ', rectangle ', R.Width, ' by ', R.Height);
  I := 4;
  try
    A[I] := 5;
  finally
    Writeln('finally');
  end;
  Writeln('not reached');
end.

(* Output:
max path 260, rectangle 4 by 7
Runtime error 201 at 00007FF71422F769
*)
(* ExitCode: 201 *)

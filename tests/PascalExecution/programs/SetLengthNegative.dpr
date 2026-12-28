program SetLengthNegative;
{ A negative SetLength of a dynamic array in a program without SysUtils (TO-DO-PAS "Native Pascal: A Negative SetLength of a
  Dynamic Array, Runtime Error 201 as dcc64"): runtime error 201, as dcc64 37.0's, which halts the program; of a string and
  an AnsiString the length 0, no error. dcc64 37.0 prints the same. }
{$APPTYPE CONSOLE}
var
  D: array of Integer;
  N: Integer;
  S: string;
  A: AnsiString;
begin
  SetLength(D, 3);
  WriteLn(Length(D));
  SetLength(S, 2);
  N := -1;
  SetLength(S, N);
  WriteLn('string ', Length(S));
  SetLength(A, N);
  WriteLn('ansi ', Length(A));
  SetLength(D, 0);
  WriteLn(Length(D));
  SetLength(D, N);
  WriteLn('after ', Length(D));
end.
(* Output:
3
string 0
ansi 0
0
Runtime error 201 at 00007FF65FD8C53D
*)
(* ExitCode: 201 *)

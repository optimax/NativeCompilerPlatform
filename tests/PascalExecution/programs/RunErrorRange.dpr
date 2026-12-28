program RunErrorRange;
{ An index outside a dynamic array under $R+ in a program without SysUtils (TO-DO-PAS "Native Pascal: Runtime Errors
  Without SysUtils as dcc64's"): runtime error 201, as Delphi's System's range check error, which halts the program.
  dcc64 37.0 checks the index only under $R+, and so does npas (TO-DO-PAS "Native Pascal: String and Dynamic Array Indexes
  Checked Only Under $R+, as dcc64"). }
{$R+}
var
  A: array of Integer;
  I: Integer;
begin
  SetLength(A, 3);
  for I := 0 to High(A) do
    A[I] := I * 10;
  WriteLn('last ', A[High(A)]);
  I := Length(A) + ParamCount;
  WriteLn(A[I]);
  WriteLn('not reached');
end.
(* Output:
last 20
Runtime error 201 at 00007FF718C50DBB
*)
(* ExitCode: 201 *)

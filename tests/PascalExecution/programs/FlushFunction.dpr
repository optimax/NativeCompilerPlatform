program FlushFunction;
{ Flush as a function (TO-DO-PAS "Native Pascal: System Routines npas Lacks"), as dcc64 37.0's program runs it: it gives
  the I/O error it leaves, in IOResult too, 103 for a file not assigned or closed, 0 for one open for output, whose
  buffer it writes out, and for one open for input; while an error is set, 0 and the error kept; under $I+ its error a
  runtime error that ends the program. }

{$APPTYPE CONSOLE}

var
  Name: string;
  T, Never: Text;
  N, Code: Integer;

procedure Show(const What: string; Given: Integer);
begin
  Code := IOResult;
  WriteLn(What, ' ', Given, ' ', Code);
end;

begin
  Name := ParamStr(0) + '.txt';
  {$I-}
  N := Flush(Never); Show('not assigned', N);
  AssignFile(T, Name);
  N := Flush(T); Show('closed', N);
  Rewrite(T);
  Write(T, 'abc');
  N := Flush(T); Show('output', N);
  CloseFile(T);
  Reset(T);
  N := Flush(T); Show('input', N);
  CloseFile(T);
  N := Flush(Output); Show('Output', N);
  Erase(T);
  Reset(T);
  N := Flush(Output);
  Show('while an error is set', N);
  {$I+}
  Flush(Output);
  WriteLn('checked');
  Flush(T);
  WriteLn('not reached');
end.

(* Output:
not assigned 103 103
closed 103 103
output 0 0
input 0 0
Output 0 0
while an error is set 0 2
checked
Runtime error 103 at 00007FF6CC5AFEAD
*)
(* ExitCode: 103 *)

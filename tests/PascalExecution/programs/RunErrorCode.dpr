program RunErrorCode;
{ RunError of a code in a program that uses SysUtils (TO-DO-PAS "Native Pascal: RunError Without an Argument"), as
  dcc64 37.0's program runs it: no exception, the runtime error written and the program halted with its code, which
  RunError takes as a Byte (300 is 44), neither the handler nor the finally part around it running. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

var
  Code: Integer;

begin
  Code := 300;
  try
    try
      WriteLn('before');
      RunError(Code);
    finally
      WriteLn('not reached: finally');
    end;
  except
    on E: Exception do
      WriteLn('not reached: ', E.ClassName);
  end;
  WriteLn('not reached');
end.

(* Output:
before
Runtime error  44 at 00007FF7D444B814
*)
(* ExitCode: 44 *)

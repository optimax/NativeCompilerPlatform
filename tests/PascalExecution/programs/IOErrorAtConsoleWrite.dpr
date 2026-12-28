program IOErrorAtConsoleWrite;
{ An I/O error left pending under $I- and a console Write or WriteLn under $I+ (TO-DO-PAS "Native Pascal: I/O Routines
  While InOutRes Is Set, and a Pending I/O Error at a Console Write, as dcc64's"), as dcc64 37.0's program runs them:
  the console's Write and WriteLn under $I- leave the error pending; under $I+ the text is written, then the error is
  the runtime error of its code, which ends the program. }

{$APPTYPE CONSOLE}

var
  Missing: Text;

begin
  AssignFile(Missing, ParamStr(0) + '\no\such.txt');
  {$I-}
  Reset(Missing);
  Write('a');
  Write('b', 'c');
  WriteLn;
  {$I+}
  Write('d');
  WriteLn('not reached');
end.

(* Output:
abc
dRuntime error   3 at 00007FF60081F7CC
*)
(* ExitCode: 3 *)

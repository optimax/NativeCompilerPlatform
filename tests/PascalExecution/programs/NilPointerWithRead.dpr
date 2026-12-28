program NilPointerWithRead;

{ A field read through a nil pointer to a record in a with statement (with P^ do N := B), the pointer known nil at -O2 where
  Show is inlined, in a program without System.SysUtils, runs its finally block and then ends the program with Windows'
  access violation (exit code $C0000005), as dcc64 37.0's program does (TO-DO-PAS "Native Pascal: with P^ of a nil Pointer
  as dcc64", "Native Pascal: A Store Through a Constant nil Pointer at -O2 as dcc64" and "Native Pascal: EAccessViolation
  Through a Nil Typed Pointer"): before npas's functions were marked NullPointersFault, the program read 0 and ran on at -O2.
  'before' and 'finally', which Output holds while redirected, are lost when the process terminates, as dcc64 37.0 loses them. }

{$APPTYPE CONSOLE}

type
  PRec = ^TRec;
  TRec = record
    A, B: Integer;
  end;

procedure Show(P: PRec);
var
  N: Integer;
begin
  with P^ do N := B;
  WriteLn('read ', N);
end;

var
  P: PRec;
begin
  WriteLn('before');
  P := nil;
  try
    Show(P);
  finally
    WriteLn('finally');
  end;
  WriteLn('after');
end.
(* Output:
*)
(* ExitCode: -1073741819 *)

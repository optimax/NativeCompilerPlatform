program BlockWithoutBeginUnbound;

{ A block whose begin is missing, as dcc64 37.0 skips it up to its end, binding none of it (TO-DO-PAS "Native Pascal:
  Binding Errors After a Syntax Error in the Same Routine"): the tokens after until skipped up to if, where the
  routine's block ends, its end missing; the program's declarations end at if, its block's begin missing, so that
  Missing2 to Missing4 are not bound, and the routine's end is the program's, "'.' expected"; the program's block after
  it is read, its text left. }

{$APPTYPE CONSOLE}

var
  I: Integer;

procedure Q;
begin
  WriteLn(1);
  until;
  I := Missing1;
  if Missing2 then I := Missing3;
  I := Missing4;
end;

begin
  Q;
end.

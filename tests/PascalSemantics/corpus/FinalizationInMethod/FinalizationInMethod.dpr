program FinalizationInMethod;
{ finalization; among a method's statements and a nested routine's, as dcc64 37.0's parser reads on after them (TO-DO-PAS
  "Native Pascal: The Parser's Recovery After finalization; Inside a Routine"): the method's "'END' expected" and "';'
  expected", the program's block from the statements after the keyword, "'.' expected" at the method's end;; then the nested
  routine's two, the routine around it starting its block at the keyword, its end; its own, and its first block the program's,
  whose dot is missing, W1011. }
{$APPTYPE CONSOLE}

type
  TFoo = class
    procedure Go;
  end;

procedure TFoo.Go;
begin
  WriteLn(1);
  finalization;
  WriteLn(2);
end;

procedure Outer;

  procedure Inner;
  begin
    WriteLn(3);
    finalization;
    WriteLn(4);
  end;

begin
  WriteLn(5);
end;

begin
  TFoo.Create.Go;
  Outer;
end.

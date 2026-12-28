program FinalizationInProgramBlock;
{ finalization; among a program's block's statements, as dcc64 37.0's parser reads on after it (TO-DO-PAS "Native Pascal:
  The Parser's Recovery After finalization; Inside a Routine"): "'END' expected" alone, the statements after it read as a
  block, up to the program's end. }
{$APPTYPE CONSOLE}

procedure Q2;
begin
  WriteLn(3);
end;

begin
  WriteLn(1);
  finalization;
  WriteLn(2);
  Q2;
end.

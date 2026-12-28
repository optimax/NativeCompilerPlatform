program AsmStatementUnitBegin;
{ An asm statement in a used unit's begin section (TO-DO-PAS "Native Pascal: E1025 for an asm Statement, as dcc64"):
  E1025 at it, as dcc64 37.0 for Win64 reports it, without the "'END' expected" of an initialization section, the asm
  block's end the unit's, W1011 after it, the rest unread; then F2063. Written for these checks; the lines are dcc64
  37.0's. }
{$APPTYPE CONSOLE}

uses
  AsmBeginUnit;

begin
end.

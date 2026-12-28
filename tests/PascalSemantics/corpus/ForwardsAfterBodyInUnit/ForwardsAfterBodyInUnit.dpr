program ForwardsAfterBodyInUnit;

{ The unit AfterBodyUnit's routines of no name, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2065 for a
  Forward Declaration Written After Its Routine's Body"), then F2063 at the unit's name, as dcc64 stops there. Written
  for these checks. }

{$APPTYPE CONSOLE}

uses
  AfterBodyUnit;

begin
end.

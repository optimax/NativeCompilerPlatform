program UnitRoutineAtFinalDot;
{ A unit's routine whose semicolon is missing at the unit's final dot, as dcc64 37.0 reports it (TO-DO-PAS "Native
  Pascal: The Parser's Recovery as dcc64's"): "';' expected but '.' found", then "Declaration expected but end of file
  found" on the line after the unit's last (TO-DO-PAS "Native Pascal: The End of File's Line and Lone CR Line Ends"),
  among the unit's declarations after the dot, skipped; the program that uses it F2063 at its name, after them. }
{$APPTYPE CONSOLE}

uses
  RoutineAtFinalDot;

begin
  Q;
end.

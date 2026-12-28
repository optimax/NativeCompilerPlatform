program AnonymousAsmBodyUnit;
{ A used unit's anonymous function whose body is an asm block, as dcc64 37.0 for Win64 reads it: "Declaration
  expected" at asm, then E2226, which ends the compilation there, without F2063 (TO-DO-PAS "Native Pascal: An
  Anonymous Method's asm Body Read as dcc64"). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  AsmBodyUnit;

begin
  W := 1;
end.

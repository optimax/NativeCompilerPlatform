program ProgramHeadingUsesSkipped

// A program's heading whose semicolon is missing before its uses clause, as dcc64 37.0 reads it (TO-DO-PAS "Native
// Pascal: What Section 16, Items 38 and 50 List After an Error, Further, as dcc64", its probes): "';' expected" at uses,
// the clause skipped, none of its units compiled (no F2613 for a unit it does not find, a unit's routine E2003), the
// program's declarations and routines bound. dcc64's lines. Written for these checks.

{$APPTYPE CONSOLE}

uses
  SysUtils, NoSuchUnitHere;

var
  M: Integer;

procedure Q101; begin
  M := 'b';
  M := StrToInt('1');
end;

begin
end.

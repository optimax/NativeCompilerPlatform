program AnonymousAsmBody;
{ An anonymous method whose body is an asm block after its local variable, in a routine, as dcc64 37.0 for Win64 reads
  it: "Declaration expected" at asm, then E2226, which ends the compilation there; nothing after it reported
  (TO-DO-PAS "Native Pascal: An Anonymous Method's asm Body Read as dcc64"). Written for these checks; the lines are
  dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils;

procedure P;
var
  R: TProc;
begin
  R := procedure
    var
      I: Integer;
    asm
      nop
    end;
  R;
  X := 1;
end;

begin
  Y := 2;
end.

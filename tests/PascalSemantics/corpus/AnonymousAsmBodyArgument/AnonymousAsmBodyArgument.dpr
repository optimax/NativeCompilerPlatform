program AnonymousAsmBodyArgument;
{ An anonymous method whose body is an asm block, an argument on a line after an error, as dcc64 37.0 for Win64 reads
  it: the error before it, "Declaration expected" at asm, then E2226, which ends the compilation there (TO-DO-PAS
  "Native Pascal: An Anonymous Method's asm Body Read as dcc64"). Written for these checks; the lines are dcc64
  37.0's. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils;

procedure Call(R: TProc);
begin
  R;
end;

begin
  Z := 0;
  Call(procedure asm nop end);
  Y := 2;
end.

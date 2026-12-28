program AsmStatementAnonymous;
{ An asm statement in a compound statement of an anonymous method in a routine (TO-DO-PAS "Native Pascal: E1025 for an
  asm Statement, as dcc64"): E1025 at it, the anonymous method's "'END' expected" there, which dcc64 37.0 for Win64
  reports for its block (not for the compound statement in it), and the routine's "';' expected"; the asm block the
  program's, "'.' expected" after it, W1011 after the anonymous method's end. Written for these checks; the lines are
  dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils;

procedure P;
var
  R: TProc;
begin
  R := procedure
    begin
      if True then
      begin
        asm
          nop
        end;
      end;
    end;
  WriteLn(1);
end;

procedure Q;
begin
  X := 1;
end;

begin
  Y := 2;
end.

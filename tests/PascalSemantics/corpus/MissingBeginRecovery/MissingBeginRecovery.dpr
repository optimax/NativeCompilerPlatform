program MissingBeginRecovery;
{ As dcc64 37.0's parser reads on after a routine's heading and among declarations (TO-DO-PAS "Native Pascal: The Parser
  Reading On as dcc64 After a Missing begin, in case Labels and After a Routine's Heading"): an identifier after a
  routine's heading E2070, the tokens from it skipped up to the block's begin; statements among declarations "Declaration
  expected", skipped up to a declaration section's word; a variable's declaration after an error skipped up to its
  semicolon; and a routine whose begin is missing before a case statement, which dcc64 skips up to the case's end, taken
  as the routine's, the statements after it skipped up to the next end, taken as the program's, its dot missing. }
{$APPTYPE CONSOLE}

var
  I: Integer;

procedure Directive; Foo; Bar;
begin
  WriteLn(1);
end;

  WriteLn(2);
  I := 3;
var
  K: Integer := 4;
  L: Integer;

procedure CaseFirst;
var
  J: Integer;
  case J of
    1: WriteLn(5);
  end;
  WriteLn(J);
end;

begin
  I := 6;
  L := I;
  WriteLn(L);
end.

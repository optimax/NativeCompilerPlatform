program ClassOfToProgramEnd;

{$APPTYPE CONSOLE}

{ A variable's class of whose class of no name runs to the program's block, as dcc64 37.0 reads and binds it (TO-DO-PAS
  "Native Pascal: class of as a Typed Constant's Type, ^class of, and an Anonymous Class Body to the Program's End, as
  dcc64", its probes), each error on dcc64's line: the variable after it and the routine's heading are the class's
  members, its end missing at the routine's begin ("'END' expected but 'BEGIN' found"), that block the program's, its end
  the program's end, "'.' expected but ';' found" on the line after; the declarations and the block after it bound as
  the program's (E2003 for the field, the name undeclared), the class's method E2065 at the end. }

var
  CK: class of TObject;
  I: Integer;

procedure P;
begin
end;

var
  K: Integer;

procedure Q;
begin
  K := 1;
end;

begin
  Q;
  K := K + 2;
  WriteLn(K);
  I := K;
  WriteLn(L);
end.

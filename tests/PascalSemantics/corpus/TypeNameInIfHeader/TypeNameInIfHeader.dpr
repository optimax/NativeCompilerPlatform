program TypeNameInIfHeader;

{$APPTYPE CONSOLE}

// A type's name that is no class's as an if's condition's left operand, as dcc64 37.0 reads it: "'(' expected" at the
// operator, the header then skipped as after a cut, past end and the next routine's heading up to its begin, whose block
// is the if's statement, bound; the routines after it read as statements, E2070 at their names, the program's block a
// compound statement among them, E2671 at its dot, and the end of file "'END' expected" and "';' expected".

type
  TRec = record
    F: Integer;
  end;

var
  I: Integer;
  R: TRec;

procedure P1;
begin
  if TRec = R then
    I := 'a';
  I := 'b';
end;

procedure P2;
begin
  I := 'c';
  I := 'd';
end;

procedure P3;
begin
  I := 'e';
end;

begin
  I := 'z';
end.

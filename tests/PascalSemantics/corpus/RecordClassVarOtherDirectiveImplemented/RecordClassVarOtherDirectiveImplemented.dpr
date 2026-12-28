program RecordClassVarOtherDirectiveImplemented;

{$APPTYPE CONSOLE}

// The methods implemented after a record whose class var section follows a method with message and another directive,
// as dcc64 37.0 reads them: the record's name E2003, "'END' expected but 'BEGIN' found", "'.' expected", the second
// method's name E2003, then E2065 for both declarations.

type
  TR = record procedure A; message 1; cdecl; class var V: Integer; procedure B; end;

procedure TR.A;
begin
end;

procedure TR.B;
begin
end;

begin
end.

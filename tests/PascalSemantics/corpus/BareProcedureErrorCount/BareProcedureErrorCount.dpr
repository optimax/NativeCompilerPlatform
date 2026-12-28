program BareProcedureErrorCount;

{ System procedures named without their parentheses, as dcc64 37.0 counts their errors toward its limit (TO-DO-PAS
  "Native Pascal: What Is Left of a Constant's Missing = and a Bare New, as dcc64", its probes): the "'(' expected" at
  the semicolon three for Inc as a statement, four as a value, four for Dispose and for those that want something at an
  end; the error at the end after it two, three for Str, five for Delete and BlockWrite; the "')' expected" of the
  statement read as the arguments three. 55 counted before Tail, E2226 at its 46th line. Written for these checks; the
  lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer;

procedure Incs;
begin
  Inc;
end;
procedure Disposes;
begin
  Dispose;
end;
procedure SetLengths;
begin
  SetLength;
end;
procedure Deletes;
begin
  Delete;
end;
procedure Strs;
begin
  Str;
end;
procedure BlockWrites;
begin
  BlockWrite;
end;
procedure Assigns;
begin
  Assign;
end;
procedure IncValue;
begin
  I := Inc;
end;
procedure SetLengthStatement;
begin
  SetLength;
  I := 1;
end;
procedure Tail;
begin
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
end;

begin
end.

program AssignmentInArgumentsMore;

{$APPTYPE CONSOLE}

// More calls whose arguments end at an assignment's :=, their parenthesis missing, as dcc64 37.0 reads them (TO-DO-PAS
// "Native Pascal: What Section 16, Items 38 and 50 List After an Error, Further, as dcc64", its probes;
// AssignmentInArguments): an ordinary function's in an assignment's value, a name no scope declares after the := not
// bound, Insert's E2066, the statements after it on its line skipped, an if statement's call, an argument's E2010 at the
// :=, the value on the next line, WriteLn's "',' or ')' expected". dcc64's lines. Written for these checks.

var
  J: Integer;
  S: string;

procedure Take1(A: Integer); begin end;
procedure Take2(A, B: Integer); begin end;
procedure Take3(A, B, C: Integer); begin end;
function Two(A, B: Integer): Integer; begin Result := 0; end;

procedure R201; begin
  J := Two(J :=          'x', 2);
  J := 'a';
end;
procedure R202; begin
  J := 'b';
end;
procedure R301; begin
  Take2(1, J :=          Missing);
  J := 'a';
end;
procedure R302; begin
  J := 'b';
end;
procedure R401; begin
  Insert('a', S, J :=          1);
  J := 'a';
end;
procedure R402; begin
  J := 'b';
end;
procedure R501; begin
  Take2(1, J :=          'x'); J := 'a';
end;
procedure R502; begin
  J := 'b';
end;
procedure R601; begin
  if J = 1 then Take2(1, J :=          'x');
  J := 'a';
end;
procedure R602; begin
  J := 'b';
end;
procedure R701; begin
  Take2(1, 'x' :=          'x');
  J := 'a';
end;
procedure R702; begin
  J := 'b';
end;
procedure R801; begin
  Take2(1, J :=
    'x');
  J := 'a';
end;
procedure R802; begin
  J := 'b';
end;
procedure R901; begin
  WriteLn(1, J := 'x');
  J := 'a';
end;
procedure R902; begin
  J := 'b';
end;

begin
end.

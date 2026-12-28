program AssignmentAfterAssignment;

{$APPTYPE CONSOLE}

// A := right after an assignment's value, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and
// 50 Still List After an Error, as dcc64", its probes): E2064 at that :=, then E2015 at the token after it where an
// assignment does not follow, which is read as the next statement where one does (J := J := J := 'x': E2064, then
// E2010 of the last); the value of a conditional expression whose else is missing, read after the next begin, before
// a := alike (J := if J = 1 then 2; then the next routine's J := 'b'), after if or while the value their condition
// (E2010 'Integer' and 'Boolean'). dcc64's lines. Written for these checks.

var
  J: Integer;
  B: Boolean;
  S: string;

procedure Q101; begin
  J := J :=                'x';
  J := 'a';
end;
procedure Q102; begin
  J := 'b';
end;
procedure Q201; begin
  J := 1 :=                2;
  J := 'a';
end;
procedure Q202; begin
  J := 'b';
end;
procedure Q301; begin
  J := J := J :=                'x';
end;
procedure Q302; begin
  J := 'b';
end;
procedure Q401; begin
  S := J :=                'x';
end;
procedure Q402; begin
  J := 'b';
end;
procedure Q501; begin
  J := J + 1 :=                Missing;
end;
procedure Q502; begin
  J := 'b';
end;
procedure Q601; begin
  J := 'x' := 1;
end;
procedure Q602; begin
  J := 'b';
end;
procedure R101; begin
  J := if J = 1 then 2;
  J := 'a';
end;
procedure R102; begin
  J := 'b';
end;
procedure R201; begin
  J := if J = 1 then 2;
  if B then J := 3;
  J := 'a';
end;
procedure R202; begin
  J := 'b';
end;
procedure R301; begin
  J := J := 2;
end;
procedure R302; begin
  J := 'b';
end;
procedure R401; begin
  J := if J = 1 then 2;
  while B do J := 3;
  J := 'a';
end;
procedure R402; begin
  J := 'b';
end;
procedure R501; begin
  J := if J = 1 then 2;
  WriteLn(1);
  J := 'a';
end;
procedure R502; begin
  J := 'b';
end;

begin
end.

program SetLengthBeforeIf;

{$APPTYPE CONSOLE}

// SetLength(S; before an if statement, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Statement After a Call
// Ended at a Semicolon, and Item 38's Older Cases, as dcc64", its probes): the semicolon a comma, the statement the
// call's second argument, a conditional expression whose else is missing: "'ELSE' expected" at the token after its
// value, the tokens skipped up to a statement's word, which is taken, the else's value read after it, the call's
// closing parenthesis missing after that; E2035 for the call where its arguments are still too few. dcc64's lines.
// Written for these checks.

var
  J: Integer;
  S: string;

procedure Q101; begin
  SetLength(S;
  if J = 1 then J := 2;
  J := 'a';
end;
procedure Q102; begin
  J := 'b';
end;
procedure Q201; begin
  SetLength(S;
  if J = 1 then J := 2 else J := 3;
  J := 'a';
end;
procedure Q202; begin
  J := 'b';
end;
procedure Q301; begin
  SetLength(S;
  if J = 1 then WriteLn(1);
  J := 'a';
end;
procedure Q302; begin
  J := 'b';
end;
procedure Q401; begin
  SetLength(S;
  if J = 1 then J := 2;
  WriteLn('x');
  J := 'a';
  J := 'c';
end;
procedure Q402; begin
  J := 'b';
end;
procedure Q501; begin
  SetLength(S;
  if J = 1 then WriteLn(1);
  WriteLn(2);
end;
procedure Q502; begin
  J := 'b';
end;
procedure Q601; begin
  SetLength(S;
  if J = 'x' then J := 2;
  J := 'a';
end;
procedure Q602; begin
  J := 'b';
end;

begin
end.

program CallEndedAtWord;

{$APPTYPE CONSOLE}

// A call's arguments that end at a word that ends no statement (then, do, of, to, until) or at a ], their parenthesis
// missing, as dcc64 37.0 reads on after them (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 Still List After
// an Error, as dcc64", its probes): "',' or ')' expected" there, the word skipped with each such token after it, the
// next statement read after them, E2066 at its start by the rule for errors close together (reported on the next line
// or more than 10 columns along), its errors after it; a call's conditional expression whose else is missing
// (WriteLn(if J = 1 then 2);) its value read after the next if, E2010 where it does not mix with the true one before
// the "',' or ')' expected" at the then after it, which the rule then leaves out, the statement after that then read;
// after an assignment's value such a word "'END' expected", the routine's statements after it skipped. dcc64's lines.
// Written for these checks.

var
  J: Integer;
  B: Boolean;

procedure Q101; begin
  WriteLn(if J = 1 then 2);
  J := 'a';
end;
procedure Q102; begin
  J := 'b';
end;
procedure Q201; begin
  WriteLn(if J = 1 then 2);
  if B then J := 3;
  J := 'a';
end;
procedure Q202; begin
  J := 'b';
end;
procedure Q301; begin
  WriteLn(if J = 1 then 2);
  if B then J := 'x';
  J := 'a';
end;
procedure Q302; begin
  J := 'b';
end;
procedure Q401; begin
  WriteLn(1 then J := 'x';
  J := 'a';
end;
procedure Q402; begin
  J := 'b';
end;
procedure Q501; begin
  WriteLn(if B then 1 else B then J := 'x';
  J := 'a';
end;
procedure Q502; begin
  J := 'b';
end;
procedure Q601; begin
  WriteLn(if B then 1 else 2 then J := 'x';
  J := 'a';
end;
procedure Q602; begin
  J := 'b';
end;
procedure Q701; begin
  J := if B then 1 else B then J := 'x';
  J := 'a';
end;
procedure Q702; begin
  J := 'b';
end;
procedure R101; begin
  WriteLn(1 do J := 'x';
  J := 'a';
end;
procedure R102; begin
  J := 'b';
end;
procedure R201; begin
  WriteLn(1 of J := 'x';
  J := 'a';
end;
procedure R202; begin
  J := 'b';
end;
procedure R301; begin
  WriteLn(1 ] J := 'x';
  J := 'a';
end;
procedure R302; begin
  J := 'b';
end;
procedure R401; begin
  WriteLn(1 to J := 'x';
  J := 'a';
end;
procedure R402; begin
  J := 'b';
end;
procedure R501; begin
  WriteLn(1 then then J := 'x';
  J := 'a';
end;
procedure R502; begin
  J := 'b';
end;
procedure R601; begin
  if B then WriteLn(1 then J := 'x';
  J := 'a';
end;
procedure R602; begin
  J := 'b';
end;
procedure R701; begin
  WriteLn(1 then
    J := 'x';
  J := 'a';
end;
procedure R702; begin
  J := 'b';
end;
procedure R801; begin
  WriteLn(1 until J := 'x';
  J := 'a';
end;
procedure R802; begin
  J := 'b';
end;
procedure R901; begin
  WriteLn(1 then           J := 'x';
  J := 'a';
end;
procedure R902; begin
  J := 'b';
end;

begin
end.

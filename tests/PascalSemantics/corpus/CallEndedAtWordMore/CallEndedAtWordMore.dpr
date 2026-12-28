program CallEndedAtWordMore;

{$APPTYPE CONSOLE}

// More calls whose arguments end at a word that ends no statement or at a ], their parenthesis missing, as dcc64 37.0
// reads on after them (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64",
// its probes; CallEndedAtWord): after two arguments, as a while loop's statement, in a repeat whose until is skipped and
// whose next until ends it, before an assignment that a then follows ("'END' expected", the routine's statements after
// it skipped), two ] skipped. dcc64's lines. Written for these checks.

var
  J: Integer;
  B: Boolean;

procedure T101; begin
  WriteLn(1, 2 do J := 'x';
  J := 'a';
end;
procedure T102; begin
  J := 'b';
end;
procedure T201; begin
  while B do WriteLn(1 do J := 'x';
  J := 'a';
end;
procedure T202; begin
  J := 'b';
end;
procedure T301; begin
  repeat WriteLn(1 until B until B; J := 'x';
  J := 'a';
end;
procedure T302; begin
  J := 'b';
end;
procedure T401; begin
  WriteLn(1 then J := 'x' then J := 'y';
  J := 'a';
end;
procedure T402; begin
  J := 'b';
end;
procedure T501; begin
  WriteLn(1 ] ] J := 'x';
  J := 'a';
end;
procedure T502; begin
  J := 'b';
end;

begin
end.

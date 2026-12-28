program CallEndedAtBracketArgumentsReadOn;
{ A System routine's arguments ended at a bracket while they are too few (TO-DO-PAS "Native Pascal: What Follows a System
  Routine's Extra Argument Ended at a Bracket, Read as dcc64"): dcc64 37.0 reports E2035 at the bracket, then reads the
  tokens after it as the call's next arguments, a comma right after the bracket taken with it, and checks them (E2003,
  E2066, E2008), "')' expected" where they end at no closing parenthesis, the statements after them read; a comma
  before an argument beyond the routine's last is "')' expected", the rest of the block unread, after a semicolon taken
  as the comma too. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

var
  S: string;
  I, J: Integer;

procedure A01;
begin
  SetLength(S ] , 2);
  J := 'a';
end;

procedure A02;
begin
  SetLength(S ] 2);
  J := 'b';
end;

procedure A03;
begin
  Delete(S ] , 1, 2);
  J := 'c';
end;

procedure A04;
begin
  Insert(S ] , S, 1);
  J := 'd';
end;

procedure A05;
begin
  S := Copy(S ] , 1, 2);
  J := 'e';
end;

procedure A06;
begin
  SetLength(S ] , 'a');
  J := 'f';
end;

procedure A07;
begin
  SetLength(S ], 2);
  J := 'g';
end;

procedure A08;
begin
  SetLength(S ] );
  J := 'h';
end;

procedure A09;
begin
  SetLength(S ]          , Foo);
  J := 'i';
end;

procedure A10;
begin
  SetLength(S ]          , 2          3);
  J := 'j';
end;

procedure A11;
begin
  SetLength(S ]          Foo);
  J := 'k';
end;

procedure A12;
begin
  SetLength(S ]          , 2          ]);
  J := 'l';
end;

procedure A13;
begin
  SetLength(S ]          , 'a');
  J := 'm';
end;

procedure A14;
begin
  S := Copy(S ]          , Foo, 2);
  J := 'n';
end;

procedure A15;
begin
  SetLength(S ]          , 2          ;
  J := 'o';
end;

procedure A16;
begin
  SetLength(S ] , 2
  J := 'p';
  J := 'q';
end;

procedure A17;
begin
  SetLength(S ]          , 2, 3);
  J := 'r';
end;

procedure A18;
begin
  SetLength(S ] , 2, 3);
  J := 's';
end;

procedure A19;
begin
  SetLength(S;
  2, 3);
  J := 't';
end;

procedure A20;
begin
  SetLength(S ]          , Foo          , 2);
  J := 'u';
end;

procedure A21;
begin
  Delete(S;
  1, 2, 3);
  J := 'v';
end;

begin
  I := 'w';
end.

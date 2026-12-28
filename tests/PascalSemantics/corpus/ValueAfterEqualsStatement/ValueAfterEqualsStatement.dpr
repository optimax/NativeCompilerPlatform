program ValueAfterEqualsStatement;

{ A procedure's call before = as a statement, and a System routine's argument beyond its last inside another's in a
  loop's bound, as dcc64 37.0 reports them: WriteLn(1) = 2; "':=' expected" at the =, then the value after it read as a
  statement of its own, E2015 at it and E2014 naming its type at the token after it, each left out within 10 columns
  of the error before it; for I := 1 to Length(Copy(Length(S, I), 2)) do "')' expected" at Length's comma alone, the
  rest of the routine read on as dcc64 reads it (TO-DO-PAS "Native Pascal: A Statement Word After a Bracket in Its
  Last Places, as dcc64"). Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer;
  S: string;

procedure Q1;
begin
  WriteLn(1) = 2               ;
  I := 'x1';
end;

procedure Q2;
begin
  WriteLn(1) =               2;
  I := 'x2';
end;

procedure Q3;
begin
  WriteLn(1) =               I               ;
  I := 'x3';
end;

procedure L1;
var
  K, J: Integer;
begin
  for K := 1 to Length(Copy(Length(S, K), 2)) do J := 1;
  I := 'l1';
end;

procedure L2;
var
  K, J: Integer;
begin
  for K := 1 to Length(Copy(Length(S, J), 2)) do
  begin
    J := 1;
  end;
  I := 'l2';
end;

procedure L3;
var
  K, J: Integer;
begin
  while Length(Copy(Length(S, K), 2)) > 0 do J := 1;
  I := 'l3';
end;

begin
  WriteLn(1) = 2;
  I := 'm1';
end.

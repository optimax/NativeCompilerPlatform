program NewBareParenthesizedMember;

{ A member of a parenthesized value assigned after New named without its parentheses, no E2064 of dcc64 37.0's, a
  parenthesized variable's E2064 there and elsewhere (TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing =
  and a Bare New, as dcc64", its probes). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

type
  TR = record
    X: Integer;
  end;

var
  I: Integer;
  R: TR;
  P: ^Integer;

procedure P1;
begin
  New;
  (R).X                         := 1;
  I := 'a';
end;

procedure P2;
begin
  New;
  (I)                           := 1;
  I := 'b';
end;

procedure P3;
begin
  (R).X                         := 1;
  I := 'c';
end;

begin
end.

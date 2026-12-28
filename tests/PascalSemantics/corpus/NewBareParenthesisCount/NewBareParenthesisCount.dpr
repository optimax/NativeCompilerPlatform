program NewBareParenthesisCount;

{ New named without its parentheses before a statement that starts with a parenthesis, as dcc64 37.0 counts its errors
  toward its limit (TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing = and a Bare New, as dcc64", its
  probes): the "Identifier expected" three, three more for a member after the parenthesis, assigned or not, with no
  E2064; E2064 four for the parenthesized value assigned; no E2014 for the value alone. 66 counted before Tail, E2226 at
  its 35th line. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TR = record
    X: Integer;
  end;

var
  I: Integer; R: TR; P: ^TR;

procedure Assigned;
begin
  New;
  (I)                        := 1;
end;
procedure Member;
begin
  New;
  (R).X                      := 1;
end;
procedure PointerMember;
begin
  New;
  (P^).X := 1;
end;
procedure Value;
begin
  New;
  (I);
end;
procedure MemberValue;
begin
  New;
  (R).X;
end;
procedure Undeclared;
begin
  New;
  (Lost)                     := 1;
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
end;

begin
end.

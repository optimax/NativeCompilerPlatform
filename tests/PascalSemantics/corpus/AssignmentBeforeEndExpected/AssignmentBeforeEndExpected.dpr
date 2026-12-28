program AssignmentBeforeEndExpected;

{$APPTYPE CONSOLE}

// An assignment that a token ending no statement follows (a closing parenthesis or bracket, then, do, a comma), as
// dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A Statement After a Call Ended at a Semicolon, and Item 38's Older
// Cases, as dcc64", its probes): the assignment's errors first, then "'END' expected" at that token, which its rule for
// errors close together leaves out after them. dcc64's lines. Written for these checks.

var
  J: Integer;

procedure Q1; begin
  J := 'a' );
end;
procedure Q2; begin
  J := 'a' then J := 2;
end;
procedure Q3; begin
  J := if J = 1 then 2 else True do;
end;
procedure Q4; begin
  J := 'a' ]
end;
procedure Q5; begin
  J := 'a', 2;
end;
procedure Q6; begin
  J := J + 'a' do;
end;

begin
end.

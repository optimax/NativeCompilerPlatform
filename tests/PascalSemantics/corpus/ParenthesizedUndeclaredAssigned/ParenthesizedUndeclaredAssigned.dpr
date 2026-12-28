program ParenthesizedUndeclaredAssigned;

{ A name no scope declares in parentheses assigned to, E2064 after its E2003 as dcc64 37.0 reports it, and inline
  variables given such names (TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing = and a Bare New, as
  dcc64", its probes). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

var
  I: Integer;

procedure P1;
begin
  (Lost1) := 1;
  I := 'a';
end;

procedure P2;
begin
  (Lost2)                      :=                  1;
  I := 'b';
end;

procedure P3;
begin
  ((Lost3))                    :=                  1;
end;

procedure P4;
begin
  var V4 := 'x' + Lost4;
  V4 := 'a';
end;

procedure P5;
begin
  var V5 := Lost5;
  V5 := 1.5;
end;

procedure P6;
begin
  var V6 := Lost6.X6;
  V6 := 'a';
end;

procedure P7;
begin
  var V7 := Lost7 = 1;
  V7 := 'a';
end;

begin
end.

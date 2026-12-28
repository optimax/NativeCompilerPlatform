program InlineVariableEqualsTyped;

{ An inline variable among statements given its value after =, the =, the value and the semicolon on lines of their
  own, two names, a Boolean value (TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing = and a Bare New, as
  dcc64", its probes). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

procedure P1;
begin
  var V1: Integer =
    5
    ;
  V1 := 'a';
end;

procedure P2;
begin
  var V2: Integer
    =
    5
    +
    1
    ;
  V2 := 'a';
end;

procedure P3;
begin
  var V3: Integer          =               Lost3            ;
  V3 := 'a';
end;

procedure P4;
begin
  var V4: Integer          =               5                V4 := 'b';
end;

procedure P5;
begin
  var V5, W5: Integer      =               5                ;
  V5 := 'a';
end;

procedure P6;
begin
  var V6: Integer          =               True             ;
  V6 := 'a';
end;

begin
end.

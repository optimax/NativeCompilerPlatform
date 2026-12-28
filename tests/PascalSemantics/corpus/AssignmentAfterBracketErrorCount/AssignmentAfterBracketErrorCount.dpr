program AssignmentAfterBracketErrorCount;

{ An assignment after a bracket that a System routine's arguments end at, their parenthesis missing, toward dcc64
  37.0's limit of 100 errors (TO-DO-PAS "Native Pascal: Errors Counted Toward the Limit Around a System Routine's Extra
  Argument, as dcc64", its probes): the "')' expected" at the bracket, the E2066 at the name after it, the assignment's
  E2010, and the "'END' expected" at the parenthesis after it, left out, so that I := Abs(1 ] J := 'x'); in each of many
  routines ends at E2226 in the 26th. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure P01; begin
  I := Abs(1 ] J := 'x');
end;
procedure P02; begin
  I := Abs(1 ] J := 'x');
end;
procedure P03; begin
  I := Abs(1 ] J := 'x');
end;
procedure P04; begin
  I := Abs(1 ] J := 'x');
end;
procedure P05; begin
  I := Abs(1 ] J := 'x');
end;
procedure P06; begin
  I := Abs(1 ] J := 'x');
end;
procedure P07; begin
  I := Abs(1 ] J := 'x');
end;
procedure P08; begin
  I := Abs(1 ] J := 'x');
end;
procedure P09; begin
  I := Abs(1 ] J := 'x');
end;
procedure P10; begin
  I := Abs(1 ] J := 'x');
end;
procedure P11; begin
  I := Abs(1 ] J := 'x');
end;
procedure P12; begin
  I := Abs(1 ] J := 'x');
end;
procedure P13; begin
  I := Abs(1 ] J := 'x');
end;
procedure P14; begin
  I := Abs(1 ] J := 'x');
end;
procedure P15; begin
  I := Abs(1 ] J := 'x');
end;
procedure P16; begin
  I := Abs(1 ] J := 'x');
end;
procedure P17; begin
  I := Abs(1 ] J := 'x');
end;
procedure P18; begin
  I := Abs(1 ] J := 'x');
end;
procedure P19; begin
  I := Abs(1 ] J := 'x');
end;
procedure P20; begin
  I := Abs(1 ] J := 'x');
end;
procedure P21; begin
  I := Abs(1 ] J := 'x');
end;
procedure P22; begin
  I := Abs(1 ] J := 'x');
end;
procedure P23; begin
  I := Abs(1 ] J := 'x');
end;
procedure P24; begin
  I := Abs(1 ] J := 'x');
end;
procedure P25; begin
  I := Abs(1 ] J := 'x');
end;
procedure P26; begin
  I := Abs(1 ] J := 'x');
end;
procedure P27; begin
  I := Abs(1 ] J := 'x');
end;

begin
end.

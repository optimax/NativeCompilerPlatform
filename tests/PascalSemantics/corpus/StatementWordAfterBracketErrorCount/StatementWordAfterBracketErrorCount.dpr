program StatementWordAfterBracketErrorCount;

{ A while after a bracket that a System routine's arguments take within another call's arguments in an assignment's
  value, toward dcc64 37.0's limit of 100 errors (TO-DO-PAS "Native Pascal: A Statement Word After a Bracket and What
  Else a System Routine's Extra Argument Leaves, as dcc64", its probes): I := Abs(Length(S, 1 ] while B do I := 2; in
  each of many routines ends at E2226 in the 21st. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure P01; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P02; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P03; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P04; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P05; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P06; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P07; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P08; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P09; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P10; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P11; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P12; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P13; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P14; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P15; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P16; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P17; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P18; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P19; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P20; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P21; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P22; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;
procedure P23; begin
  I := Abs(Length(S, 1 ] while B do I := 2;
end;

begin
end.

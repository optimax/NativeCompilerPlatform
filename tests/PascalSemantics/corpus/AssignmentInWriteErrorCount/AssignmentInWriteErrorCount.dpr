program AssignmentInWriteErrorCount;

{ An assignment among Write's arguments, toward dcc64 37.0's limit of 100 errors (TO-DO-PAS "Native Pascal: Errors
  Counted Toward the Limit Around a System Routine's Extra Argument, as dcc64", its probes): the "',' or ')' expected" at
  the :=, the E2066 and the E2014 of its value read as the next statement, and the "'END' expected" at the parenthesis
  after it, left out, so that WriteLn(1, J := 'x'); in each of many routines ends at E2226 in the 26th. Written for these
  checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure P01; begin
  WriteLn(1, J := 'x');
end;
procedure P02; begin
  WriteLn(1, J := 'x');
end;
procedure P03; begin
  WriteLn(1, J := 'x');
end;
procedure P04; begin
  WriteLn(1, J := 'x');
end;
procedure P05; begin
  WriteLn(1, J := 'x');
end;
procedure P06; begin
  WriteLn(1, J := 'x');
end;
procedure P07; begin
  WriteLn(1, J := 'x');
end;
procedure P08; begin
  WriteLn(1, J := 'x');
end;
procedure P09; begin
  WriteLn(1, J := 'x');
end;
procedure P10; begin
  WriteLn(1, J := 'x');
end;
procedure P11; begin
  WriteLn(1, J := 'x');
end;
procedure P12; begin
  WriteLn(1, J := 'x');
end;
procedure P13; begin
  WriteLn(1, J := 'x');
end;
procedure P14; begin
  WriteLn(1, J := 'x');
end;
procedure P15; begin
  WriteLn(1, J := 'x');
end;
procedure P16; begin
  WriteLn(1, J := 'x');
end;
procedure P17; begin
  WriteLn(1, J := 'x');
end;
procedure P18; begin
  WriteLn(1, J := 'x');
end;
procedure P19; begin
  WriteLn(1, J := 'x');
end;
procedure P20; begin
  WriteLn(1, J := 'x');
end;
procedure P21; begin
  WriteLn(1, J := 'x');
end;
procedure P22; begin
  WriteLn(1, J := 'x');
end;
procedure P23; begin
  WriteLn(1, J := 'x');
end;
procedure P24; begin
  WriteLn(1, J := 'x');
end;
procedure P25; begin
  WriteLn(1, J := 'x');
end;
procedure P26; begin
  WriteLn(1, J := 'x');
end;
procedure P27; begin
  WriteLn(1, J := 'x');
end;

begin
end.

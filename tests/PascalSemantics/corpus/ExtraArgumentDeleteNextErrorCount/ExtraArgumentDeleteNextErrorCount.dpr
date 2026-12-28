program ExtraArgumentDeleteNextErrorCount;

{ A name after the comma before a System routine's argument beyond its last, read as Delete's next argument in a
  statement, toward dcc64 37.0's limit of 100 errors (TO-DO-PAS "Native Pascal: Errors Counted Toward the Limit Around a
  System Routine's Extra Argument, as dcc64", its probes): the "')' expected" at the comma and one more there, Delete's
  E2035 at the name, and the "'END' expected" after Delete's parenthesis, left out, so that Delete(S, Length(S, I), 2);
  in each of many routines ends at E2226 in the 26th. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure P01; begin
  Delete(S, Length(S, I), 2);
end;
procedure P02; begin
  Delete(S, Length(S, I), 2);
end;
procedure P03; begin
  Delete(S, Length(S, I), 2);
end;
procedure P04; begin
  Delete(S, Length(S, I), 2);
end;
procedure P05; begin
  Delete(S, Length(S, I), 2);
end;
procedure P06; begin
  Delete(S, Length(S, I), 2);
end;
procedure P07; begin
  Delete(S, Length(S, I), 2);
end;
procedure P08; begin
  Delete(S, Length(S, I), 2);
end;
procedure P09; begin
  Delete(S, Length(S, I), 2);
end;
procedure P10; begin
  Delete(S, Length(S, I), 2);
end;
procedure P11; begin
  Delete(S, Length(S, I), 2);
end;
procedure P12; begin
  Delete(S, Length(S, I), 2);
end;
procedure P13; begin
  Delete(S, Length(S, I), 2);
end;
procedure P14; begin
  Delete(S, Length(S, I), 2);
end;
procedure P15; begin
  Delete(S, Length(S, I), 2);
end;
procedure P16; begin
  Delete(S, Length(S, I), 2);
end;
procedure P17; begin
  Delete(S, Length(S, I), 2);
end;
procedure P18; begin
  Delete(S, Length(S, I), 2);
end;
procedure P19; begin
  Delete(S, Length(S, I), 2);
end;
procedure P20; begin
  Delete(S, Length(S, I), 2);
end;
procedure P21; begin
  Delete(S, Length(S, I), 2);
end;
procedure P22; begin
  Delete(S, Length(S, I), 2);
end;
procedure P23; begin
  Delete(S, Length(S, I), 2);
end;
procedure P24; begin
  Delete(S, Length(S, I), 2);
end;
procedure P25; begin
  Delete(S, Length(S, I), 2);
end;
procedure P26; begin
  Delete(S, Length(S, I), 2);
end;
procedure P27; begin
  Delete(S, Length(S, I), 2);
end;

begin
end.

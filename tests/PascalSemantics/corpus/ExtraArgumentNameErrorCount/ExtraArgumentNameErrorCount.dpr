program ExtraArgumentNameErrorCount;

{ A name after the comma before a System routine's argument beyond its last in an assignment's value, toward dcc64
  37.0's limit of 100 errors (TO-DO-PAS "Native Pascal: Errors Counted Toward the Limit Around a System Routine's Extra
  Argument, as dcc64", its probes): the "')' expected" at the comma and one more there, the E2066 at the name, the E2014
  of the statement read from it and one more after it, so that I := Length(S, I); in each of many routines ends at
  E2226 in the 26th. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure P01; begin
  I := Length(S, I);
end;
procedure P02; begin
  I := Length(S, I);
end;
procedure P03; begin
  I := Length(S, I);
end;
procedure P04; begin
  I := Length(S, I);
end;
procedure P05; begin
  I := Length(S, I);
end;
procedure P06; begin
  I := Length(S, I);
end;
procedure P07; begin
  I := Length(S, I);
end;
procedure P08; begin
  I := Length(S, I);
end;
procedure P09; begin
  I := Length(S, I);
end;
procedure P10; begin
  I := Length(S, I);
end;
procedure P11; begin
  I := Length(S, I);
end;
procedure P12; begin
  I := Length(S, I);
end;
procedure P13; begin
  I := Length(S, I);
end;
procedure P14; begin
  I := Length(S, I);
end;
procedure P15; begin
  I := Length(S, I);
end;
procedure P16; begin
  I := Length(S, I);
end;
procedure P17; begin
  I := Length(S, I);
end;
procedure P18; begin
  I := Length(S, I);
end;
procedure P19; begin
  I := Length(S, I);
end;
procedure P20; begin
  I := Length(S, I);
end;
procedure P21; begin
  I := Length(S, I);
end;
procedure P22; begin
  I := Length(S, I);
end;
procedure P23; begin
  I := Length(S, I);
end;
procedure P24; begin
  I := Length(S, I);
end;
procedure P25; begin
  I := Length(S, I);
end;
procedure P26; begin
  I := Length(S, I);
end;
procedure P27; begin
  I := Length(S, I);
end;

begin
end.

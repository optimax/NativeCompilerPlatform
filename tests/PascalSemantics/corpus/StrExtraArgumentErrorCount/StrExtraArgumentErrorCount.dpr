program StrExtraArgumentErrorCount;

{$APPTYPE CONSOLE}

// Str given an argument beyond its last, toward dcc64 37.0's limit of 100 errors (TO-DO-PAS "Native Pascal: What
// Section 16, Items 38 and 50 List After an Error, Further, as dcc64", its probes): its "')' expected" at the comma
// before it one and two more, its constant string's E2064 one, the E2066 after the comma it leaves out one, so that
// Str(J, 'x', 2) in each of many routines ends at E2226 in the 21st, after W1057 and E2064 in each. dcc64's lines.
// Written for these checks.

var
  J: Integer;

procedure P01; begin
  Str(J, 'x', 2);
end;
procedure P02; begin
  Str(J, 'x', 2);
end;
procedure P03; begin
  Str(J, 'x', 2);
end;
procedure P04; begin
  Str(J, 'x', 2);
end;
procedure P05; begin
  Str(J, 'x', 2);
end;
procedure P06; begin
  Str(J, 'x', 2);
end;
procedure P07; begin
  Str(J, 'x', 2);
end;
procedure P08; begin
  Str(J, 'x', 2);
end;
procedure P09; begin
  Str(J, 'x', 2);
end;
procedure P10; begin
  Str(J, 'x', 2);
end;
procedure P11; begin
  Str(J, 'x', 2);
end;
procedure P12; begin
  Str(J, 'x', 2);
end;
procedure P13; begin
  Str(J, 'x', 2);
end;
procedure P14; begin
  Str(J, 'x', 2);
end;
procedure P15; begin
  Str(J, 'x', 2);
end;
procedure P16; begin
  Str(J, 'x', 2);
end;
procedure P17; begin
  Str(J, 'x', 2);
end;
procedure P18; begin
  Str(J, 'x', 2);
end;
procedure P19; begin
  Str(J, 'x', 2);
end;
procedure P20; begin
  Str(J, 'x', 2);
end;
procedure P21; begin
  Str(J, 'x', 2);
end;
procedure P22; begin
  Str(J, 'x', 2);
end;
procedure P23; begin
  Str(J, 'x', 2);
end;
procedure P24; begin
  Str(J, 'x', 2);
end;

begin
end.

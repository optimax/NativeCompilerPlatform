program ExtraArgumentSecondNameErrorCount;

{ A second name after the name read as Copy's next argument, toward dcc64 37.0's limit of 100 errors (TO-DO-PAS "Native
  Pascal: Errors Counted Toward the Limit Around a System Routine's Extra Argument, as dcc64", its probes): the "')'
  expected" at the comma and one more there, Copy's E2008 and E2035 at the first name, the "')' expected" at the second
  and the E2014 after it, two each, so that S := Copy(Length(S, I J), 2); in each of many routines ends at E2226 in the
  13th. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure P01; begin
  S := Copy(Length(S, I J), 2);
end;
procedure P02; begin
  S := Copy(Length(S, I J), 2);
end;
procedure P03; begin
  S := Copy(Length(S, I J), 2);
end;
procedure P04; begin
  S := Copy(Length(S, I J), 2);
end;
procedure P05; begin
  S := Copy(Length(S, I J), 2);
end;
procedure P06; begin
  S := Copy(Length(S, I J), 2);
end;
procedure P07; begin
  S := Copy(Length(S, I J), 2);
end;
procedure P08; begin
  S := Copy(Length(S, I J), 2);
end;
procedure P09; begin
  S := Copy(Length(S, I J), 2);
end;
procedure P10; begin
  S := Copy(Length(S, I J), 2);
end;
procedure P11; begin
  S := Copy(Length(S, I J), 2);
end;
procedure P12; begin
  S := Copy(Length(S, I J), 2);
end;
procedure P13; begin
  S := Copy(Length(S, I J), 2);
end;
procedure P14; begin
  S := Copy(Length(S, I J), 2);
end;

begin
end.

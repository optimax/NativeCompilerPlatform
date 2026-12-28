program SystemArgumentsBeforeE2035;

{$APPTYPE CONSOLE}

// A System routine given fewer arguments than it takes, its arguments checked before its E2035, as dcc64 37.0 checks
// them: Include(J) of no set E2008 alone, Val(1) and Delete(1, 2) E2008, Insert('a', J) E2008 at J, Str(J, J) E2008, a
// semicolon taken as a comma after the arguments given (Delete(1; E2008, then E2035 at the next statement).

var
  J: Integer;
  S: string;
  B: array[0..3] of Byte;
  SS: set of Byte;

procedure Q101; begin
  Include(J);
  J := 'a';
end;
procedure Q102; begin
  Val(1);
  J := 'b';
end;
procedure Q103; begin
  Insert('a', J);
  J := 'c';
end;
procedure Q104; begin
  Delete(1;
  J := 1;
  J := 'd';
end;
procedure Q105; begin
  Str(J, J);
  J := 'e';
end;
procedure Q106; begin
  SetString(S;
  J := 1;
  J := 'f';
end;
procedure Q107; begin
  Insert('a';
  J := 1;
  J := 'g';
end;
procedure Q108; begin
  Include(J;
  J := 'h';
end;
procedure Q109; begin
  Exclude(J;
  J := 'i';
end;
procedure Q110; begin
  Exclude(J);
  J := 'j';
end;
procedure Q111; begin
  Delete(1);
  J := 'k';
end;
procedure Q112; begin
  Val(1, J);
  J := 'l';
end;
procedure Q113; begin
  Str(J);
  J := 'm';
end;
procedure Q114; begin
  SetString(J);
  J := 'n';
end;

begin
end.

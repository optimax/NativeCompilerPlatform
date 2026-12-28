program CallArgumentsEndedStatementWords;

{$APPTYPE CONSOLE}

// A semicolon taken as a System routine's comma before a statement that starts with a reserved word, as dcc64 37.0
// reads it: the argument missing there, E2008 at the word, the statement read (while, repeat, begin, for, case).

var
  J: Integer;
  S: string;
  SS: set of Byte;
  B: array[0..3] of Byte;
  E: Extended;
  A: array of Integer;
  C: Char;

procedure Q101; begin
  SetLength(S;
  while J = 1 do J := 2;
  J := 'a';
end;
procedure Q102; begin
  J := 'b';
end;
procedure Q201; begin
  SetLength(S;
  while J = 'w' do J := 'x';
  J := 'a';
end;
procedure Q202; begin
  J := 'b';
end;
procedure Q301; begin
  SetLength(S;
  repeat J := 'x' until True;
  J := 'a';
end;
procedure Q302; begin
  J := 'b';
end;
procedure Q401; begin
  SetLength(S;
  begin J := 'x' end;
  J := 'a';
end;
procedure Q402; begin
  J := 'b';
end;
procedure Q501; begin
  SetLength(S;
  for J := 1 to 2 do J := 'x';
  J := 'a';
end;
procedure Q502; begin
  J := 'b';
end;
procedure Q601; begin
  SetLength(S;
  case J of 1: J := 'x'; end;
  J := 'a';
end;
procedure Q602; begin
  J := 'b';
end;
procedure Q701; begin
  SetLength(S;
  with S do J := 'x';
  J := 'a';
end;
procedure Q702; begin
  J := 'b';
end;

begin
end.

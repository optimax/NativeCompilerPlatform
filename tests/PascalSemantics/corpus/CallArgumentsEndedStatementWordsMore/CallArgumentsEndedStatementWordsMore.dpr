program CallArgumentsEndedStatementWordsMore;

{$APPTYPE CONSOLE}

// More statements after a semicolon taken as a System routine's comma, as dcc64 37.0 reads them: try, raise,
// inherited, while, repeat, and Delete(S, 1; before a compound statement; Include(J, 1) of no set.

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
  try J := 'x'; finally end;
  J := 'a';
end;
procedure Q102; begin
  J := 'b';
end;
procedure Q201; begin
  SetLength(S;
  raise TObject.Create;
  J := 'a';
end;
procedure Q202; begin
  J := 'b';
end;
procedure Q301; begin
  SetLength(S;
  inherited;
  J := 'a';
end;
procedure Q302; begin
  J := 'b';
end;
procedure Q401; begin
  SetLength(S;
  while J = 1 do J := 'x';
  J := 'a';
end;
procedure Q402; begin
  J := 'b';
end;
procedure Q501; begin
  SetLength(S;
  repeat J := 'x'; until J = 'y';
  J := 'a';
end;
procedure Q502; begin
  J := 'b';
end;
procedure Q601; begin
  Delete(S, 1;
  begin J := 'x'; end;
  J := 'a';
end;
procedure Q602; begin
  J := 'b';
end;
procedure Q701; begin
  Include(J, 1);
  J := 'a';
end;
procedure Q702; begin
  J := 'b';
end;

begin
end.

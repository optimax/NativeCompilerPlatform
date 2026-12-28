program VariantToCharacter;

{ A Variant given to a character, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: Overloads of a Variant and a
  Narrower Integer or String"): E2010, assigned to a Char, an AnsiChar or a WideChar and given to a parameter of one. }

{$APPTYPE CONSOLE}

procedure TakeChar(C: Char); begin end;
procedure TakeAnsiChar(C: AnsiChar); begin end;

var
  V: Variant;
  C: Char;
  A: AnsiChar;
  W: WideChar;
begin
  V := 'A';
  C := V;
  A := V;
  W := V;
  TakeChar(V);
  TakeAnsiChar(V);
end.

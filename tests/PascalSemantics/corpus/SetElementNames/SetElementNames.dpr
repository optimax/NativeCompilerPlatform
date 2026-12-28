program SetElementNames;

{ A set's character elements named AnsiChar in E2010, as dcc64 37.0 names them (TO-DO-PAS "Native Pascal: AnsiChar Named
  in E2010 of a Set's Element"): of in, a constant's and another's, and of a bracketed list's elements of two types; a set
  holds AnsiChars, whatever character type its elements are written in. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TCharSet = set of Char;

procedure P;
begin
end;

var
  I: Integer;
  E: TColor;
  Bo: Boolean;
  CS: TCharSet;
  B: Boolean;
begin
  I := 1; E := Red; Bo := False;
  B := 1 in ['a'];
  Writeln(B);
  B := I in ['a'..'z'];
  Writeln(B);
  B := I in CS;
  Writeln(B);
  B := I in [#200];
  Writeln(B);
  B := I in [Chr(65)];
  Writeln(B);
  B := I in [AnsiChar('a')];
  Writeln(B);
  B := I in [WideChar('a')];
  Writeln(B);
  B := I in [Low(Char)];
  Writeln(B);
  B := E in ['a'];
  Writeln(B);
  B := Bo in ['a'];
  Writeln(B);
  B := P in ['a'];
  Writeln(B);
  B := I in ['a', 'b'] + ['c'];
  Writeln(B);
  B := I in [1, 'a'];
  Writeln(B);
  B := I in ['a', 1];
  Writeln(B);
  B := 'a' in [1];
  Writeln(B);
  B := I in [Red];
  Writeln(B);
  B := Red in CS;
  Writeln(B);
end.

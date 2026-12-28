program CharPointers;

{ A character that is no constant cast to a PChar, a PWideChar or a PAnsiChar (TO-DO-PAS "Native Pascal: PChar of a
  Character Variable"), as dcc64 37.0 casts it: a pointer to the characters of a string made of the character, ending
  with #0, which the routine keeps after the statement, until it ends or the cast is evaluated again (a loop's). A
  PAnsiChar's string is an AnsiString in the system's code page, a WideChar converted to it (the euro sign to 128, a
  macron's letter to its best fit); a PChar's of an AnsiChar is the character that code page gives (128 the euro sign).
  Two casts are two strings; a character of a string, a function's result and a global's are cast too. Its expected
  output is dcc64's, on a system whose code page is 1252. }

{$APPTYPE CONSOLE}

function Len(P: PChar): Integer;
begin
  Result := 0;
  while P[Result] <> #0 do
    Inc(Result);
end;

function LenA(P: PAnsiChar): Integer;
begin
  Result := 0;
  while P[Result] <> #0 do
    Inc(Result);
end;

procedure Two;
var
  C: Char;
  P, Q: PChar;
begin
  C := 'A';
  P := PChar(C);
  C := 'B';
  Q := PChar(C);
  WriteLn('two: ', P^, ' ', P[1] = #0, ' ', Q^, ' ', P <> Q);
end;

var
  C: Char;
  AC: AnsiChar;
  P: PChar;
  PA: PAnsiChar;
  PW: PWideChar;
  I: Integer;
  S: string;
begin
  C := 'x';
  P := PChar(C);
  WriteLn('wide: ', P, ' ', Len(P));
  AC := #$80;
  PA := PAnsiChar(AC);
  WriteLn('ansi: ', Ord(PA^), ' ', Ord(PA[1]), ' ', LenA(PA));
  P := PChar(AC);
  WriteLn('ansi as wide: ', Ord(P^), ' ', Len(P));
  C := 'q';
  PA := PAnsiChar(C);
  WriteLn('wide as ansi: ', PA^, ' ', LenA(PA));
  C := #$20AC;
  PA := PAnsiChar(C);
  WriteLn('euro as ansi: ', Ord(PA^), ' ', LenA(PA));
  C := #$0101;
  PA := PAnsiChar(C);
  WriteLn('a macron as ansi: ', Ord(PA^), ' ', LenA(PA));
  C := 'w';
  PW := PWideChar(C);
  WriteLn('pwidechar: ', PW^, ' ', Len(PW));
  for I := 1 to 3 do
  begin
    C := Chr(Ord('a') + I);
    P := PChar(C);
    Write(P^);
  end;
  WriteLn;
  C := 'k';
  P := PChar(C);
  C := 'z';
  S := P;
  WriteLn('kept: ', S, ' ', P^);
  WriteLn('argument: ', PChar(C));
  I := 66;
  P := PChar(Chr(I));
  WriteLn('expression: ', P^);
  S := 'hello';
  P := PChar(S[2]);
  S := '';
  WriteLn('element: ', P^);
  Two;
end.

(* Output:
wide: x 1
ansi: 128 0 1
ansi as wide: 8364 1
wide as ansi: q 1
euro as ansi: 128 1
a macron as ansi: 97 1
pwidechar: w 1
bcd
kept: k k
argument: z
expression: B
element: e
two: A TRUE B TRUE
*)

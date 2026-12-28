program WideConstantBesideAnsiChars;

{ A character constant of a UTF-16 character type that the ANSI code page holds no byte for, beside an array of AnsiChar
  or a PAnsiChar in a comparison or +, as dcc64 37.0 warns of the AnsiChar it narrows it to (TO-DO-PAS "Native Pascal:
  W1062 for a Wide Constant Beside an Array of AnsiChar or a PAnsiChar" and "Native Pascal: W1062 for an Array of
  AnsiChar Beside a Character the Code Page Has Not"): W1062 twice at the constant, either side, a lone surrogate too;
  after an error on the line the second left out by the flood control. Nothing for a character the code page holds
  or a string constant. }

{$APPTYPE CONSOLE}

const
  KW = #300;
  KE = #$20AC;
  KSW = 'a'#300;

var
  S: string;
  B: Boolean;
  I: Integer;
  A1: array[1..4] of AnsiChar;
  A0: array[0..6] of AnsiChar;
  P: PAnsiChar;
begin
  P := nil;
  B := KW = A1;
  B := A1 = KW;
  B := A1 < #300;
  B := KW = P;
  B := P <> KW;
  S := KW + P;
  S := P + #300;
  S := KW + A1;
  B := #$D800 = A0;
  B := A0 = KW;
  B := A1 = KE;
  B := KE = P;
  B := A1 = KSW;
  S := P + KSW;
  I := 'x'; B := KW = A1;
  I := 'y'; S := P + KW;
  B := A1 =
    KW;
end.

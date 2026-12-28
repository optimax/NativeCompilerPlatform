program CharBesideAnsiChars;

{ A Char that is no constant beside an array of AnsiChar or a PAnsiChar in + or a comparison, as dcc64 37.0 takes it
  (TO-DO-PAS "Native Pascal: W1058 Alone for a Char Joined With an Array of AnsiChar"): converted to a short string,
  W1058 'string' to 'ShortString' on either side, on the line of the Char where it is the right operand; the join an
  AnsiString, given to a short string or an AnsiString without more, to a string W1057 'AnsiString' to 'string'. A typed
  constant is no constant. }

{$APPTYPE CONSOLE}

type
  TAA = array[1..3] of AnsiChar;

const
  KTW: Char = 'w';

var
  S: string;
  A: AnsiString;
  SS: ShortString;
  B: Boolean;
  C: Char;
  AA: TAA;
  PA: PAnsiChar;
begin
  C := 'c';
  PA := nil;
  SS := C + AA;
  SS := AA + C;
  SS := PA + C;
  SS := C + PA;
  B := AA = C;
  B := C = AA;
  B := PA = C;
  B := C = PA;
  SS := AA
    + C;
  SS := AA +
    C;
  SS := C
    + AA;
  SS := KTW + AA;
  SS := AA + KTW;
  A := AA + C;
  S := AA + C;
  B := AA
    = C;
  B := C
    = AA;
  WriteLn(C + AA, B);
end.

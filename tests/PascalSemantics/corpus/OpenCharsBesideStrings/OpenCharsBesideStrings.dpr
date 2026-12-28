program OpenCharsBesideStrings;
{ An open array of characters beside a string or a character in + and the comparisons, as dcc64 37.0 takes it (TO-DO-PAS
  "Native Pascal: An Open Array of Characters Beside a String or a Character, as dcc64", its probes): as an array of
  characters from 0, with its warnings (an array of Char beside a byte string W1058 'Char' to 'AnsiString', an array of
  AnsiChar beside a string W1057 'AnsiChar' to 'string', a Char beside an array of AnsiChar W1058 'string' to
  'ShortString', a wide constant the code page has not W1062 twice) and an array of Char beside a character or a short
  string E2008; but an array of AnsiChar joined with a short string, a character or another array of AnsiChar is an
  AnsiString (W1057 'AnsiString' to 'string' where a string is given it), and two open arrays of characters of one size
  are compared, in any order. Beside a Variant an array of Char is E2008, after W1058 where the Variant is on the left. }

{$APPTYPE CONSOLE}

const
  KW = #300;

var
  B: Boolean;
  R: string;
  RA: AnsiString;
  S: string;
  AnS: AnsiString;
  U8: UTF8String;
  RB: RawByteString;
  SS: ShortString;
  WS: WideString;
  C: Char;
  AC: AnsiChar;
  ACA: array[1..3] of AnsiChar;
  ACA0: array[0..2] of AnsiChar;
  V: Variant;

procedure Chars(const A, A2: array of Char);
begin
  B := A = S;
  B := S < A;
  R := A + S;
  R := 'xy' + A;
  B := A = WS;
  R := WS + A;
  B := A = AnS;
  R := A + AnS;
  R := RB + A;
  R := A + U8;
  B := A = A2;
  B := A < A2;
  B := A2 >= A;
  B := A = C;
  B := C = A;
  R := A + 'x';
  R := A + SS;
  B := A = V;
  B := V = A;
  R := V + A;
end;

procedure AnsiChars(const AA, AA2: array of AnsiChar);
begin
  B := AA = S;
  R := S + AA;
  B := AA = SS;
  R := AA + SS;
  R := SS + AA;
  RA := AA + AC;
  R := AA + C;
  R := C + AA;
  R := AA + 'x';
  R := #200 + AA;
  B := AA = 'xy';
  R := AA + WS;
  B := AA = U8;
  R := AA + RB;
  B := AA = AA2;
  B := AA2 > AA;
  R := AA + AA2;
  R := AA + ACA;
  R := ACA0 + AA;
  B := AA = KW;
  R := AA + KW;
  R := KW + AA;
end;

begin
  Chars(['a'], ['b']);
  AnsiChars(['a'], ['b']);
end.

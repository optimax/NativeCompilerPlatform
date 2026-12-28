program StringCharsErrors;
{ The comparisons and joins of an array of Char that dcc64 37.0 refuses, E2008 on its lines (TO-DO-PAS "Native Pascal:
  Strings Compared With PChars and Character Arrays"): beside a short string, a Char, an AnsiChar or a character
  constant, whatever its index starts at, a Char variable on its left after W1058. The forms it takes beside a string, a
  string constant and a PChar beside a character are taken. }

var
  Wide: array[0..7] of Char;
  FromOne: array[1..4] of Char;
  Short: ShortString;
  Five: string[5];
  C: Char;
  AC: AnsiChar;
  B: Boolean;
  S: string;
  P: PChar;

begin
  B := Short = Wide;
  S := Short + Wide;
  B := Five = FromOne;
  B := Wide = 'a';
  S := Wide + 'x';
  S := 'x' + Wide;
  B := C = Wide;
  S := C + FromOne;
  B := AC = Wide;
  S := Wide + AC;
  B := Wide = 'ab';
  S := S + Wide + P + 'x' + FromOne;
  B := (P = S) and (Wide < S) and (P = 'a') and (C = P) and (FromOne >= S);
end.

program ByteStringJoinWarnings;
{ A byte string joined as a string, as dcc64 37.0 warns of it (TO-DO-PAS "Native Pascal: W1057 for an AnsiString Joined
  With a UTF8String"): + of an AnsiString and a UTF8String, of two byte strings of other code pages, or of a byte string
  and a string or a Char, W1057 for each byte string, the left's first, naming its type and 'string'; beside a
  WideString 'WideString'; Concat's arguments as + joins them. A Variant beside one, a constant, and two byte strings of
  one code page warn of nothing. }
{$APPTYPE CONSOLE}

type
  Cyrillic = type AnsiString(1251);
  Dos = type AnsiString(437);

var
  S: string;
  A, A2: AnsiString;
  U, U2: UTF8String;
  R: RawByteString;
  C: Cyrillic;
  D: Dos;
  W: WideString;
  WC: Char;
  V: Variant;

begin
  WC := 'w';
  S := A + U;
  S := U + A;
  S := A + C;
  S := C + D;
  S := A + U + A;
  S := (A + U) + (U + A);
  S := 'x' + A + U;
  S := S + A;
  S := A + S;
  S := S + U;
  S := S + R;
  S := R + S;
  S := A + WC;
  S := U + WC;
  W := A + U;
  S := A + W;
  S := U + W;
  WriteLn(A + U);
  S := Concat(A, U);
  S := Concat(A, U, A);
  S := Concat(S, A);
  S := Concat(A, S);
  S := A + V;
  A2 := A + 'x';
  U2 := U + U2;
  A2 := A + A2;
  WriteLn(S, A2, U2);
end.

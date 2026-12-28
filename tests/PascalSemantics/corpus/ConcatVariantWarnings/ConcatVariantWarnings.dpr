program ConcatVariantWarnings;
{ Concat of a Variant beside character pointers, arrays of characters and strings, and joins of UTF8Strings and AnsiChars
  beside UTF-16 strings, as dcc64 37.0 warns of them (TO-DO-PAS "Native Pascal: UTF8String Joins, Concat of a Variant and
  AnsiChars Beside UTF-16 Strings, Checked After the Join Tasks", its probes): a Variant beside a character pointer or an
  array of AnsiChar converted to a short string, W1058 'Variant' to 'ShortString', a PChar then to an AnsiString, W1058
  'string' to 'AnsiString', the join an AnsiString; the steps before and after it warned of as any (Concat(S, PA, V)
  W1057 'PAnsiChar' to 'string', Concat(PA, V, S) 'AnsiString' to 'string'); a Variant beside anything else nothing. }

{$APPTYPE CONSOLE}

uses System.Variants;

type
  TAA = array[0..3] of AnsiChar; TA1 = array[1..3] of AnsiChar;
  TA1251 = type AnsiString(1251);

var
  S: string; A: AnsiString; A51: TA1251; U: UTF8String; R: RawByteString; SS: ShortString; W: WideString;
  C: Char; AC: AnsiChar; AA: TAA; A1: TA1; PC: PChar; PA: PAnsiChar; V: Variant;

begin
  PA := 'pa'; PC := 'pc'; AC := 'a'; C := 'c';
  A := Concat(PA, V);
  A := Concat(V, PA);
  A := Concat(AA, V);
  A := Concat(V, AA);
  A := Concat(A1, V);
  A := Concat(V, A1);
  A := Concat(PC, V);
  A := Concat(V, PC);
  S := Concat(PA, V);
  A := Concat(V, PA, PA);
  A := Concat(V, PA, AC);
  V := Concat(S, PA, V);
  S := Concat(PA, V, S);
  V := Concat(AC, V);
  V := Concat(V, AC);
  V := Concat(SS, V);
  V := Concat(A, V);
  V := Concat(U, V);
  V := Concat(S, V);
  V := Concat(C, V);
  V := Concat(V, V);
  V := Concat(V, 'x');
  V := Concat(W, V);
  V := Concat(A51, V);
  S := U + R;
  S := R + U;
  S := U + A;
  S := U + SS;
  S := U + AC;
  S := U + AA;
  S := U + PA;
  S := U + C;
  W := U + W;
  S := U + A51;
  S := Concat(U, R);
  S := Concat(A, U);
  S := AC + S;
  S := S + AC;
  W := AC + W;
  S := PA + S;
  S := S + AA;
  S := A1 + C;
  S := C + PA;
  S := Concat(AC, S);
  S := Concat(S, PA);
  S := Concat(AA, C);
  WriteLn(S, A, A51, R, SS, W);
end.

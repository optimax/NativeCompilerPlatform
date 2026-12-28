program ImplicitStringCasts;

{ The operands of + and Concat converted to a string, as dcc64 37.0 warns of them (TO-DO-PAS "Native Pascal: W1057 for
  an Implicit String Cast"): bytes that are no constant (a short string, an AnsiChar, an array of AnsiChar, a PAnsiChar,
  a byte string) beside UTF-16 text that is no constant (a string, a Char, a PChar) W1057 to 'string', beside a
  WideString to 'WideString', an array of AnsiChar named 'AnsiChar'; bytes of two code pages each to 'string', other
  bytes than a byte string as 'AnsiString'; an array of Char beside a byte string W1058 'Char' to 'AnsiString'. Joins of
  bytes, which dcc64 types a short string or a byte string, given to an AnsiString or a short string warn nothing; a
  UTF-16 string constant beside an AnsiChar is joined as a string. A UTF8String given a lone surrogate W1057 and W1062.
  Each at the operand, on the line of the token after the right operand. }

{$APPTYPE CONSOLE}

type
  TA1251 = type AnsiString(1251);
  TS5 = string[5];
  TAA = array[1..3] of AnsiChar;
  TCA = array[1..3] of Char;

var
  S: string;
  A: AnsiString;
  A51: TA1251;
  U8: UTF8String;
  R: RawByteString;
  SS: ShortString;
  S5: TS5;
  W: WideString;
  C: Char;
  AC: AnsiChar;
  AA: TAA;
  CA: TCA;
  PC: PChar;
  PA: PAnsiChar;
begin
  PC := nil;
  PA := nil;
  C := 'c';
  AC := 'a';
  S := AC + C;
  S := AC;
  S := A + #300;
  U8 := #$D800;
  S := Copy(AA, 1, 2);
  S := AA + AA;
  S := SS + S;
  S := S + S5;
  S := C + AC;
  S := PC + SS;
  S := S + AA;
  S := S + PA;
  W := W + AC;
  W := PA + W;
  S := A + PC;
  S := PC + A51;
  S := A51 + PA;
  S := AA + U8;
  A := A + CA;
  A := CA + A;
  S := Concat(SS, S);
  A := SS + SS;
  A := A + R;
  A := Concat(A, 'x');
  SS := AC + AC;
  SS := Concat(SS, SS);
  A := AC + 'c';
  A := AA + 'xy';
  S := AC
    + C;
  S := S +
    SS;
  S := (S5 + C) + S;
end.

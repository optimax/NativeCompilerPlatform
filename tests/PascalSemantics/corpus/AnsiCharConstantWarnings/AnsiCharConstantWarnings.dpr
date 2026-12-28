program AnsiCharConstantWarnings;
{ AnsiChar constants from #128, their joins with other constants, and byte string constants given to byte strings and
  short strings, and beside them in + and comparisons, as dcc64 37.0 warns of them (TO-DO-PAS "Native Pascal: An AnsiChar
  Constant From #128 Given to a Byte String of Another Code Page", its probes): a join of constants holding a character the
  string's code page has not (#200 + 'x' 'Èx' given to an AnsiString(1251) or (1250)) W1058 and W1062, given to a
  RawByteString W1058 alone, to a short string, a UTF8String, an AnsiString nothing; beside a byte string W1062; a byte
  string constant of another code page that loses a character W1058 'string' to the string's type and W1062 (W1057
  'UTF8String' to 'string' first for UTF8String(#200)), one its own type lost a character of W1062 wherever it is given;
  ShortString('x') a value, its joins an AnsiString's (W1057 'AnsiString' to 'string'). }

{$APPTYPE CONSOLE}

type
  TA1250 = type AnsiString(1250);
  TA1251 = type AnsiString(1251);
  TA1252 = type AnsiString(1252);

const
  K200 = #200;
  KS200 = 'a' + #200;
  KA = AnsiString('ka');
  KAC = AnsiChar(#200);
  KU200 = UTF8String(#200);
  K51 = TA1251(#$0418);
  KR1: RawByteString = #200 + 'x';
  KA51: TA1251 = #200 + 'x';

var
  A: AnsiString; A50: TA1250; A51: TA1251; A52: TA1252; U: UTF8String; R: RawByteString; SS: ShortString;
  B: Boolean;
  I1: TA1251 = 'x' + #200;

procedure TakeA51(const X: TA1251); begin end;
procedure TakeR(const X: RawByteString); begin end;
procedure DefA51(const X: TA1251 = #200 + 'x'); begin end;
function GetA51: TA1251; begin Result := #200 + 'x'; end;
function GetR: RawByteString; begin Result := 'x' + #$20AC; end;

begin
  A := #200;
  A51 := #200;
  U := #200;
  R := #200;
  A := #200 + 'x';
  A50 := #200 + 'x';
  A51 := #200 + 'x';
  A52 := #200 + 'x';
  U := #200 + 'x';
  R := #200 + 'x';
  SS := #200 + 'x';
  A51 := 'x' + #200;
  A51 := #200 + #200;
  A51 := #200#201;
  A51 := KA + #200;
  A51 := K200 + 'x';
  A51 := KAC + 'x';
  A51 := KS200;
  R := KS200;
  A51 := 'x' + #$00C8;
  R := #$20AC + 'x';
  R := #$20AC;
  R := #$0418;
  A51 := #$20AC + 'x';
  A51 := #$0141;
  A := 'x' + #$0141;
  TakeA51(#200 + 'x');
  TakeR('x' + #$20AC);
  DefA51;
  A51 := ShortString('x') + #200;
  U := ShortString('x') + #200;
  A := ShortString('x') + #200;
  A51 := ShortString('x') + 'y';
  A51 := ShortString('x');
  A := AnsiString(#200);
  A50 := AnsiString(#200);
  A51 := AnsiString(#200);
  U := AnsiString(#200);
  A := AnsiString(#$0418);
  A51 := AnsiString(#$0418);
  U := AnsiString(#$0418);
  R := AnsiString(#$0418);
  SS := AnsiString(#$0418);
  A51 := AnsiString('x') + AnsiString(#200);
  A := UTF8String(#200);
  A51 := UTF8String(#200);
  U := UTF8String(#200);
  SS := UTF8String(#200);
  A := UTF8String(#$0418);
  A51 := UTF8String(#$0418);
  A51 := UTF8String('x' + #$00E9);
  A := UTF8String('x' + #$00E9);
  A := TA1251(#200);
  A51 := TA1251(#200);
  U := TA1251(#200);
  SS := TA1251(#200);
  A52 := TA1251('x' + #$0418);
  A51 := TA1252(#200);
  A51 := TA1250(#$0141);
  A51 := RawByteString(#200);
  A51 := RawByteString(#$0418);
  A := KU200;
  A51 := K51;
  A := K51;
  A51 := RawByteString('x') + #200;
  A51 := A51 + KS200;
  A51 := KS200 + A51;
  if A51 = KS200 then A := SS;
  B := A50 < KS200;
  A51 := A51 + ('x' + #200);
  A51 := A51 + #200;
  A51 := A51 + #$00C8;
  R := R + KS200;
  A := A + KS200;
  U := U + KS200;
  SS := SS + KS200;
  if B then A := SS;
end.

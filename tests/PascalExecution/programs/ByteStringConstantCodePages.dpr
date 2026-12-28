program ByteStringConstantCodePages;

// AnsiChar constants from #128, their joins with other constants, byte string constants and RawByteStrings given to byte
// strings of each code page, as dcc64 37.0 gives them (TO-DO-PAS "Native Pascal: An AnsiChar Constant From #128 Given to a
// Byte String of Another Code Page", its probes): an AnsiChar's byte as it is, in the string's code page (A51 := #200 the
// byte $C8, 'И' in 1251); a join of constants as UTF-16 text converted to the string's code page, 'È' the best fit 'E' in
// 1250 and 1251; ShortString('x') a value, its join with #200 an AnsiString's converted; a byte string constant its type's
// bytes converted (AnsiString(#$0418) '?' in every code page, UTF8String(#200) a byte no code page reads); a RawByteString,
// a constant too, as it is, its bytes and code page kept by any byte string it is given to and compared with as bytes.
// Length of a string[N] constant, and of a constant cast to ShortString, the type's greatest length, as dcc64 folds it.
// dcc64 37.0 prints the same, in a program built with {$O-} and with {$O+}.

{$APPTYPE CONSOLE}

uses System.SysUtils;

type
  TA1250 = type AnsiString(1250);
  TA1251 = type AnsiString(1251);
  TA1252 = type AnsiString(1252);
  TS5 = string[5];

const
  K200 = #200;
  KA = AnsiString('ka');
  KAC: AnsiChar = #200;
  KRC = RawByteString('x') + #200;
  K5 = TS5('ab');

var
  A: AnsiString; A50: TA1250; A51: TA1251; A52: TA1252; U: UTF8String; R: RawByteString;
  AC: AnsiChar; S5: TS5;

procedure Show(const Name: string; const X: RawByteString);
var
  I: Integer;
  T: string;
begin
  T := '';
  for I := 1 to Length(X) do T := T + ' ' + IntToHex(Ord(X[I]), 2);
  WriteLn(Name, ' cp=', StringCodePage(X), ' len=', Length(X), ':', T);
end;

procedure TakeA51(const X: TA1251); begin Show('TakeA51(R)', X); end;
procedure TakeU(X: UTF8String); begin Show('TakeU(R)', X); end;
function GetA51: TA1251; begin Result := R; end;

begin
  A := #200; Show('A := #200', A);
  A50 := #200; Show('A50 := #200', A50);
  A51 := #200; Show('A51 := #200', A51);
  A52 := #200; Show('A52 := #200', A52);
  U := #200; Show('U := #200', U);
  R := #200; Show('R := #200', R);
  A51 := #128; Show('A51 := #128', A51);
  A51 := K200; Show('A51 := K200', A51);
  A51 := KAC; Show('A51 := KAC', A51);
  U := KAC; Show('U := KAC', U);
  AC := #200;
  A50 := AC; Show('A50 := AC', A50);
  A51 := AC; Show('A51 := AC', A51);
  U := AC; Show('U := AC', U);
  R := AC; Show('R := AC', R);
  A51 := AnsiChar(200); Show('A51 := AnsiChar(200)', A51);

  A50 := #200 + 'x'; Show('A50 := #200 + ''x''', A50);
  A51 := #200 + 'x'; Show('A51 := #200 + ''x''', A51);
  A52 := #200 + 'x'; Show('A52 := #200 + ''x''', A52);
  A51 := 'x' + #200; Show('A51 := ''x'' + #200', A51);
  A51 := #200 + #200; Show('A51 := #200 + #200', A51);
  A51 := KA + #200; Show('A51 := KA + #200', A51);
  U := #200 + 'x'; Show('U := #200 + ''x''', U);
  R := #200 + 'x'; Show('R := #200 + ''x''', R);
  R := #$20AC + 'x'; Show('R := #$20AC + ''x''', R);
  A51 := #$20AC + 'x'; Show('A51 := #$20AC + ''x''', A51);

  A51 := ShortString('x') + #200; Show('A51 := ShortString(''x'') + #200', A51);
  U := ShortString('x') + #200; Show('U := ShortString(''x'') + #200', U);
  A := ShortString('x') + #200; Show('A := ShortString(''x'') + #200', A);

  A51 := AnsiString(#200); Show('A51 := AnsiString(#200)', A51);
  A51 := AnsiString(#$0418); Show('A51 := AnsiString(#$0418)', A51);
  U := AnsiString(#$0418); Show('U := AnsiString(#$0418)', U);
  A := UTF8String(#200); Show('A := UTF8String(#200)', A);
  A51 := UTF8String('x' + #$00E9); Show('A51 := UTF8String(''x'' + #$00E9)', A51);
  A := TA1251(#200); Show('A := TA1251(#200)', A);
  A52 := TA1251('x' + #$0418); Show('A52 := TA1251(''x'' + #$0418)', A52);
  A51 := TA1250(#$0141); Show('A51 := TA1250(#$0141)', A51);
  U := TA1251(#200); Show('U := TA1251(#200)', U);

  A51 := RawByteString('x') + #200; Show('A51 := RawByteString(''x'') + #200', A51);
  U := RawByteString('x') + #200; Show('U := RawByteString(''x'') + #200', U);
  A51 := KRC; Show('A51 := KRC', A51);
  A51 := RawByteString(#200); Show('A51 := RawByteString(#200)', A51);
  U := RawByteString(#$0418); Show('U := RawByteString(#$0418)', U);
  A51 := RawByteString('x') + #$0418; Show('A51 := RawByteString(''x'') + #$0418', A51);
  A51 := RawByteString('x') + RawByteString('y'); Show('A51 := RawByteString(''x'') + RawByteString(''y'')', A51);
  A := #200'z';
  R := A;
  A51 := R; Show('A51 := R', A51);
  U := R; Show('U := R', U);
  TakeA51(R);
  TakeU(R);
  Show('GetA51', GetA51);
  A51 := TA1251(#$0418'z');
  WriteLn('A51 = R: ', A51 = R, ', R = A51: ', R = A51);
  R := A51;
  A := TA1251(#$0418'z');
  WriteLn('A = R: ', A = R);
  S5 := K5;
  WriteLn('Length: ', Length(ShortString('abc')), ' ', Length(TS5('ab')), ' ', Length(K5), ' ', Length(K5 + K5), ' ', Length(S5),
    ' ', S5, ' ', ShortString('abc'));
end.

(* Output:
A := #200 cp=1252 len=1: C8
A50 := #200 cp=1250 len=1: C8
A51 := #200 cp=1251 len=1: C8
A52 := #200 cp=1252 len=1: C8
U := #200 cp=65001 len=1: C8
R := #200 cp=1252 len=1: C8
A51 := #128 cp=1251 len=1: 80
A51 := K200 cp=1251 len=1: C8
A51 := KAC cp=1251 len=1: C8
U := KAC cp=65001 len=1: C8
A50 := AC cp=1250 len=1: C8
A51 := AC cp=1251 len=1: C8
U := AC cp=65001 len=1: C8
R := AC cp=1252 len=1: C8
A51 := AnsiChar(200) cp=1251 len=1: C8
A50 := #200 + 'x' cp=1250 len=2: 45 78
A51 := #200 + 'x' cp=1251 len=2: 45 78
A52 := #200 + 'x' cp=1252 len=2: C8 78
A51 := 'x' + #200 cp=1251 len=2: 78 45
A51 := #200 + #200 cp=1251 len=2: 45 45
A51 := KA + #200 cp=1251 len=3: 6B 61 45
U := #200 + 'x' cp=65001 len=3: C3 88 78
R := #200 + 'x' cp=1252 len=2: C8 78
R := #$20AC + 'x' cp=1252 len=2: 80 78
A51 := #$20AC + 'x' cp=1251 len=2: 88 78
A51 := ShortString('x') + #200 cp=1251 len=2: 78 45
U := ShortString('x') + #200 cp=65001 len=3: 78 C3 88
A := ShortString('x') + #200 cp=1252 len=2: 78 C8
A51 := AnsiString(#200) cp=1251 len=1: 45
A51 := AnsiString(#$0418) cp=1251 len=1: 3F
U := AnsiString(#$0418) cp=65001 len=1: 3F
A := UTF8String(#200) cp=1252 len=1: 3F
A51 := UTF8String('x' + #$00E9) cp=1251 len=2: 78 65
A := TA1251(#200) cp=1252 len=1: 3F
A52 := TA1251('x' + #$0418) cp=1252 len=2: 78 3F
A51 := TA1250(#$0141) cp=1251 len=1: 4C
U := TA1251(#200) cp=65001 len=2: D0 98
A51 := RawByteString('x') + #200 cp=1252 len=2: 78 C8
U := RawByteString('x') + #200 cp=1252 len=2: 78 C8
A51 := KRC cp=1252 len=2: 78 C8
A51 := RawByteString(#200) cp=1252 len=1: C8
U := RawByteString(#$0418) cp=1252 len=1: 3F
A51 := RawByteString('x') + #$0418 cp=1251 len=2: 78 C8
A51 := RawByteString('x') + RawByteString('y') cp=1252 len=2: 78 79
A51 := R cp=1252 len=2: C8 7A
U := R cp=1252 len=2: C8 7A
TakeA51(R) cp=1252 len=2: C8 7A
TakeU(R) cp=1252 len=2: C8 7A
GetA51 cp=1252 len=2: C8 7A
A51 = R: TRUE, R = A51: TRUE
A = R: FALSE
Length: 255 5 5 4 2 ab abc
*)

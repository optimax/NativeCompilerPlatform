program StringJoinBytes;

// The bytes and code pages of joins of byte strings, short strings, AnsiChars, arrays of AnsiChar and PAnsiChars, and the
// characters of their joins as strings and WideStrings, as dcc64 37.0 joins them (TO-DO-PAS "Native Pascal: Byte String
// Joins Typed as dcc64 Types Them", "Native Pascal: The Types of RawByteString's and WideString's Joins", "Native Pascal:
// WideString Joins Typed WideString as dcc64 Types Them", "Native Pascal: An Array of AnsiChar Joined as a Short String"):
// a RawByteString's bytes joined as they are, in the code page of the left operand's type (R + A in R's, A + R in the ANSI
// code page), an empty one's the other's string itself; two byte strings of one code page their bytes; a byte string of
// another code page beside a short string, and anything beside a WideString, as UTF-16 text; arrays of AnsiChar, AnsiChars
// and short strings their bytes as a short string. dcc64 37.0 prints the same.

{$APPTYPE CONSOLE}

uses System.SysUtils;

type
  TA1251 = type AnsiString(1251);
  TA1252 = type AnsiString(1252);
  TS5 = string[5];
  TAA = array[0..3] of AnsiChar;
  TA1 = array[1..3] of AnsiChar;

var
  A: AnsiString;
  A52: TA1252;
  A51: TA1251;
  U: UTF8String;
  R, R2: RawByteString;
  SS: ShortString;
  S5: TS5;
  AC: AnsiChar;
  AA: TAA;
  A1: TA1;
  PA: PAnsiChar;
  W: WideString;

procedure Show(const Name: string; const X: RawByteString);
var
  I: Integer;
  T: string;
begin
  T := '';
  for I := 1 to Length(X) do T := T + ' ' + IntToHex(Ord(X[I]), 2);
  WriteLn(Name, ' cp=', StringCodePage(X), ' len=', Length(X), ':', T);
end;

procedure ShowShort(const Name: string; const X: ShortString);
var
  I: Integer;
  T: string;
begin
  T := '';
  for I := 1 to Length(X) do T := T + ' ' + IntToHex(Ord(X[I]), 2);
  WriteLn(Name, ' len=', Length(X), ':', T);
end;

procedure ShowText(const Name: string; const X: string);
var
  I: Integer;
  T: string;
begin
  T := '';
  for I := 1 to Length(X) do T := T + ' ' + IntToHex(Ord(X[I]), 4);
  WriteLn(Name, ' len=', Length(X), ':', T);
end;

begin
  A := #$E9'a';
  A52 := #$E9'b';
  A51 := #$0416'c';
  U := UTF8String(#$E9'u');
  SS := #$E9's';
  S5 := #$E8'5';
  AC := #$E0;
  AA := #$E2'a';
  A1 := #$E1'1x';
  PA := 'p'#$E2;
  R := U;
  Show('R', R);
  Show('R + A', R + A);
  Show('A + R', A + R);
  Show('R + U', R + U);
  Show('U + R', U + R);
  Show('R + A51', R + A51);
  Show('A51 + R', A51 + R);
  Show('R + SS', R + SS);
  Show('SS + R', SS + R);
  Show('R + AC', R + AC);
  Show('AC + R', AC + R);
  Show('R + A1', R + A1);
  Show('R + PA', R + PA);
  Show('R + ''x''', R + 'x');
  Show('R + #$E9', R + #$E9);
  Show('R + #300', R + #300);
  Show('Concat(R, A)', Concat(R, A));
  Show('Concat(A, R)', Concat(A, R));
  Show('Concat(R, A51, A)', Concat(R, A51, A));
  R2 := A51;
  Show('R2 + A', R2 + A);
  Show('R2 + R', R2 + R);
  Show('R + R2', R + R2);
  R := '';
  Show('empty R + A', R + A);
  Show('empty R + A51', R + A51);
  Show('empty R + U', R + U);
  Show('A + empty R', A + R);
  Show('A51 + empty R', A51 + R);
  R := U;
  Show('A52 + A', A52 + A);
  Show('A + A52', A + A52);
  Show('SS + A52', SS + A52);
  Show('A52 + SS', A52 + SS);
  Show('SS + SS', SS + SS);
  Show('SS + ''x''', SS + 'x');
  Show('Concat(A, ''x'')', Concat(A, 'x'));
  Show('A1 + PA', A1 + PA);
  Show('PA + A1', PA + A1);
  Show('AA + AC + A', AA + AC + A);
  Show('#200 + #200', #200 + #200);
  ShowShort('S5 + S5', S5 + S5);
  ShowShort('AC + AC', AC + AC);
  ShowShort('S5 + AA', S5 + AA);
  ShowShort('AA + ''x''', AA + 'x');
  ShowShort('AA + AC', AA + AC);
  ShowShort('AA + A1', AA + A1);
  ShowShort('Concat(AA, ''x'', AC)', Concat(AA, 'x', AC));
  ShowText('A51 + SS', A51 + SS);
  ShowText('SS + A51', SS + A51);
  ShowText('U + AC', U + AC);
  ShowText('U + SS', U + SS);
  ShowText('W + A', W + A);
  W := 'w';
  ShowText('W + A', W + A);
  ShowText('A + W', A + W);
  ShowText('W + A51', W + A51);
  ShowText('W + R', W + R);
  ShowText('W + SS', W + SS);
  ShowText('W + AC', W + AC);
  ShowText('W + AA', W + AA);
  ShowText('W + A1', W + A1);
  ShowText('W + PA', W + PA);
  ShowText('Concat(W, A, U)', Concat(W, A, U));
end.

(* Output:
R cp=65001 len=3: C3 A9 75
R + A cp=65001 len=5: C3 A9 75 E9 61
A + R cp=1252 len=5: E9 61 C3 A9 75
R + U cp=65001 len=6: C3 A9 75 C3 A9 75
U + R cp=65001 len=6: C3 A9 75 C3 A9 75
R + A51 cp=65001 len=5: C3 A9 75 C6 63
A51 + R cp=1251 len=5: C6 63 C3 A9 75
R + SS cp=65001 len=5: C3 A9 75 E9 73
SS + R cp=1252 len=5: E9 73 C3 A9 75
R + AC cp=65001 len=4: C3 A9 75 E0
AC + R cp=1252 len=4: E0 C3 A9 75
R + A1 cp=65001 len=6: C3 A9 75 E1 31 78
R + PA cp=65001 len=5: C3 A9 75 70 E2
R + 'x' cp=65001 len=4: C3 A9 75 78
R + #$E9 cp=65001 len=4: C3 A9 75 E9
R + #300 cp=65001 len=4: C3 A9 75 49
Concat(R, A) cp=65001 len=5: C3 A9 75 E9 61
Concat(A, R) cp=1252 len=5: E9 61 C3 A9 75
Concat(R, A51, A) cp=65001 len=7: C3 A9 75 C6 63 E9 61
R2 + A cp=1251 len=4: C6 63 E9 61
R2 + R cp=1251 len=5: C6 63 C3 A9 75
R + R2 cp=65001 len=5: C3 A9 75 C6 63
empty R + A cp=1252 len=2: E9 61
empty R + A51 cp=1251 len=2: C6 63
empty R + U cp=65001 len=3: C3 A9 75
A + empty R cp=1252 len=2: E9 61
A51 + empty R cp=1251 len=2: C6 63
A52 + A cp=1252 len=4: E9 62 E9 61
A + A52 cp=1252 len=4: E9 61 E9 62
SS + A52 cp=1252 len=4: E9 73 E9 62
A52 + SS cp=1252 len=4: E9 62 E9 73
SS + SS cp=1252 len=4: E9 73 E9 73
SS + 'x' cp=1252 len=3: E9 73 78
Concat(A, 'x') cp=1252 len=3: E9 61 78
A1 + PA cp=1252 len=5: E1 31 78 70 E2
PA + A1 cp=1252 len=5: 70 E2 E1 31 78
AA + AC + A cp=1252 len=5: E2 61 E0 E9 61
#200 + #200 cp=1252 len=2: C8 C8
S5 + S5 len=4: E8 35 E8 35
AC + AC len=2: E0 E0
S5 + AA len=4: E8 35 E2 61
AA + 'x' len=3: E2 61 78
AA + AC len=3: E2 61 E0
AA + A1 len=5: E2 61 E1 31 78
Concat(AA, 'x', AC) len=4: E2 61 78 E0
A51 + SS len=4: 0416 0063 00E9 0073
SS + A51 len=4: 00E9 0073 0416 0063
U + AC len=3: 00E9 0075 00E0
U + SS len=4: 00E9 0075 00E9 0073
W + A len=2: 00E9 0061
W + A len=3: 0077 00E9 0061
A + W len=3: 00E9 0061 0077
W + A51 len=3: 0077 0416 0063
W + R len=3: 0077 00E9 0075
W + SS len=3: 0077 00E9 0073
W + AC len=2: 0077 00E0
W + AA len=3: 0077 00E2 0061
W + A1 len=4: 0077 00E1 0031 0078
W + PA len=3: 0077 0070 00E2
Concat(W, A, U) len=5: 0077 00E9 0061 00E9 0075
*)

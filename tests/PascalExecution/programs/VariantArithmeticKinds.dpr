program VariantArithmeticKinds;

{ Integer operations converted to a variant, of the kinds dcc64 37.0 gives them (TO-DO-PAS "Native Pascal: Variant
  Kinds of Arithmetic With a Small Unsigned Operand"): + * div mod of two unsigned operands (a Byte, a Word, an untyped
  constant from 0, SizeOf's value, or such an operation) a Cardinal, else an Integer, - an Integer; with a Cardinal a
  Cardinal beside an unsigned operand, else an Int64; and or xor the least type that holds both, an untyped constant
  taken as the least type of its partner's sign that holds it, an Integer of two unsigned operands a Cardinal, with a
  Cardinal a Cardinal beside an unsigned operand or for and, else an Int64; shl shr its left operand's sign; + and not
  their operand's, - an Integer; Succ, Pred, Abs and Sqr of a small type an Integer. Overloads take W + 1 and the
  others as Integers. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TR = record
    F: Word;
  end;

const
  K = 3;

procedure Show(const Title: string; const V: Variant);
begin
  WriteLn(Title, ': ', VarTypeAsText(VarType(V)), ' ', VarToStr(V));
end;

procedure P(X: Integer); overload;
begin
  WriteLn('Integer ', X);
end;

procedure P(X: Cardinal); overload;
begin
  WriteLn('Cardinal ', X);
end;

function F: Word;
begin
  Result := 11;
end;

var
  B: Byte;
  W: Word;
  S: ShortInt;
  SI: SmallInt;
  I: Integer;
  C: Cardinal;
  N: Int64;
  H: Byte;
  T: string;
  R: TR;
  A: array[0..1] of Word;
begin
  B := 9; W := 7; S := -2; SI := -3; I := 5; C := 6; N := 9; T := 'abc'; R.F := 4; A[0] := 9; A[1] := 0; H := 3;
  Show('B + W', B + W);
  Show('B - W', B - W);
  Show('B * W', B * W);
  Show('B div W', B div W);
  Show('B mod W', B mod W);
  Show('B and W', B and W);
  Show('B or W', B or W);
  Show('B xor W', B xor W);
  Show('W + B', W + B);
  Show('W - B', W - B);
  Show('W * B', W * B);
  Show('W div B', W div B);
  Show('W mod B', W mod B);
  Show('W and B', W and B);
  Show('W or B', W or B);
  Show('W xor B', W xor B);
  Show('W + S', W + S);
  Show('W - S', W - S);
  Show('W * S', W * S);
  Show('W div S', W div S);
  Show('W mod S', W mod S);
  Show('W and S', W and S);
  Show('W or S', W or S);
  Show('W xor S', W xor S);
  Show('B + SI', B + SI);
  Show('B - SI', B - SI);
  Show('B * SI', B * SI);
  Show('B div SI', B div SI);
  Show('B mod SI', B mod SI);
  Show('B and SI', B and SI);
  Show('B or SI', B or SI);
  Show('B xor SI', B xor SI);
  Show('S + SI', S + SI);
  Show('S - SI', S - SI);
  Show('S * SI', S * SI);
  Show('S div SI', S div SI);
  Show('S mod SI', S mod SI);
  Show('S and SI', S and SI);
  Show('S or SI', S or SI);
  Show('S xor SI', S xor SI);
  Show('B + C', B + C);
  Show('B - C', B - C);
  Show('B * C', B * C);
  Show('B div C', B div C);
  Show('B mod C', B mod C);
  Show('B and C', B and C);
  Show('B or C', B or C);
  Show('B xor C', B xor C);
  Show('C + S', C + S);
  Show('C - S', C - S);
  Show('C * S', C * S);
  Show('C div S', C div S);
  Show('C mod S', C mod S);
  Show('C and S', C and S);
  Show('C or S', C or S);
  Show('C xor S', C xor S);
  Show('C + I', C + I);
  Show('C - I', C - I);
  Show('C * I', C * I);
  Show('C div I', C div I);
  Show('C mod I', C mod I);
  Show('C and I', C and I);
  Show('C or I', C or I);
  Show('C xor I', C xor I);
  Show('B + I', B + I);
  Show('B - I', B - I);
  Show('B * I', B * I);
  Show('B div I', B div I);
  Show('B mod I', B mod I);
  Show('B and I', B and I);
  Show('B or I', B or I);
  Show('B xor I', B xor I);
  Show('B + 2', B + 2);
  Show('B - 2', B - 2);
  Show('B * 2', B * 2);
  Show('B div 2', B div 2);
  Show('B mod 2', B mod 2);
  Show('B and 2', B and 2);
  Show('B or 2', B or 2);
  Show('B xor 2', B xor 2);
  Show('2 + W', 2 + W);
  Show('2 - W', 2 - W);
  Show('2 * W', 2 * W);
  Show('2 div W', 2 div W);
  Show('2 mod W', 2 mod W);
  Show('2 and W', 2 and W);
  Show('2 or W', 2 or W);
  Show('2 xor W', 2 xor W);
  Show('W + 300', W + 300);
  Show('W - 300', W - 300);
  Show('W * 300', W * 300);
  Show('W div 300', W div 300);
  Show('W mod 300', W mod 300);
  Show('W and 300', W and 300);
  Show('W or 300', W or 300);
  Show('W xor 300', W xor 300);
  Show('B + 300', B + 300);
  Show('B - 300', B - 300);
  Show('B * 300', B * 300);
  Show('B div 300', B div 300);
  Show('B mod 300', B mod 300);
  Show('B and 300', B and 300);
  Show('B or 300', B or 300);
  Show('B xor 300', B xor 300);
  Show('W + 70000', W + 70000);
  Show('W - 70000', W - 70000);
  Show('W * 70000', W * 70000);
  Show('W div 70000', W div 70000);
  Show('W mod 70000', W mod 70000);
  Show('W and 70000', W and 70000);
  Show('W or 70000', W or 70000);
  Show('W xor 70000', W xor 70000);
  Show('B + (-2)', B + (-2));
  Show('B - (-2)', B - (-2));
  Show('B * (-2)', B * (-2));
  Show('B div (-2)', B div (-2));
  Show('B mod (-2)', B mod (-2));
  Show('B and (-2)', B and (-2));
  Show('B or (-2)', B or (-2));
  Show('B xor (-2)', B xor (-2));
  Show('S + 2', S + 2);
  Show('S - 2', S - 2);
  Show('S * 2', S * 2);
  Show('S div 2', S div 2);
  Show('S mod 2', S mod 2);
  Show('S and 2', S and 2);
  Show('S or 2', S or 2);
  Show('S xor 2', S xor 2);
  Show('SI + 2', SI + 2);
  Show('SI - 2', SI - 2);
  Show('SI * 2', SI * 2);
  Show('SI div 2', SI div 2);
  Show('SI mod 2', SI mod 2);
  Show('SI and 2', SI and 2);
  Show('SI or 2', SI or 2);
  Show('SI xor 2', SI xor 2);
  Show('S + 300', S + 300);
  Show('S - 300', S - 300);
  Show('S * 300', S * 300);
  Show('S div 300', S div 300);
  Show('S mod 300', S mod 300);
  Show('S and 300', S and 300);
  Show('S or 300', S or 300);
  Show('S xor 300', S xor 300);
  Show('C + 2', C + 2);
  Show('C - 2', C - 2);
  Show('C * 2', C * 2);
  Show('C div 2', C div 2);
  Show('C mod 2', C mod 2);
  Show('C and 2', C and 2);
  Show('C or 2', C or 2);
  Show('C xor 2', C xor 2);
  Show('C + (-2)', C + (-2));
  Show('C - (-2)', C - (-2));
  Show('C * (-2)', C * (-2));
  Show('C div (-2)', C div (-2));
  Show('C mod (-2)', C mod (-2));
  Show('C and (-2)', C and (-2));
  Show('C or (-2)', C or (-2));
  Show('C xor (-2)', C xor (-2));
  Show('B shl H', B shl H);
  Show('B shr H', B shr H);
  Show('W shl H', W shl H);
  Show('W shr H', W shr H);
  Show('S shl H', S shl H);
  Show('S shr H', S shr H);
  Show('I shl H', I shl H);
  Show('I shr H', I shr H);
  Show('C shl H', C shl H);
  Show('C shr H', C shr H);
  Show('2 shl H', 2 shl H);
  Show('2 shr H', 2 shr H);
  Show('70000 shl H', 70000 shl H);
  Show('70000 shr H', 70000 shr H);
  Show('(-2) shl H', (-2) shl H);
  Show('(-2) shr H', (-2) shr H);
  Show('W + 1', W + 1);
  Show('(W + 1) * 2', (W + 1) * 2);
  Show('(W + 1) - 1', (W + 1) - 1);
  Show('(W - 1) + 1', (W - 1) + 1);
  Show('(W + 1) + I', (W + 1) + I);
  Show('(W + 1) + S', (W + 1) + S);
  Show('(W + 1) and 2', (W + 1) and 2);
  Show('(W + 1) and S', (W + 1) and S);
  Show('(W + 1) and W', (W + 1) and W);
  Show('(W + 1) and C', (W + 1) and C);
  Show('(W + 1) + C', (W + 1) + C);
  Show('(W + 1) or (-2)', (W + 1) or (-2));
  Show('(W - 1) and 2', (W - 1) and 2);
  Show('(B and 2) + W', (B and 2) + W);
  Show('(B and 2) + S', (B and 2) + S);
  Show('(C + W) and S', (C + W) and S);
  Show('(B + B) and (-2)', (B + B) and (-2));
  Show('W + B + S', W + B + S);
  Show('W + B + C', W + B + C);
  Show('W * B - 1', W * B - 1);
  Show('-W', -W);
  Show('-W + 1', -W + 1);
  Show('+W', +W);
  Show('not W', not W);
  Show('not B', not B);
  Show('not (W + 1)', not (W + 1));
  Show('(not W) + 1', (not W) + 1);
  Show('not (B and 2)', not (B and 2));
  Show('not (B + 1)', not (B + 1));
  Show('Byte(W + 1) + 1', Byte(W + 1) + 1);
  Show('Word(B) + 1', Word(B) + 1);
  Show('Integer(W) + 1', Integer(W) + 1);
  Show('Cardinal(W) + I', Cardinal(W) + I);
  Show('W + K', W + K);
  Show('W + Byte(1)', W + Byte(1));
  Show('High(W) + W', High(W) + W);
  Show('Succ(W)', Succ(W));
  Show('Succ(W) + 1', Succ(W) + 1);
  Show('Pred(W)', Pred(W));
  Show('Abs(W) + 1', Abs(W) + 1);
  Show('Sqr(W) + 1', Sqr(W) + 1);
  Show('Succ(C) + 1', Succ(C) + 1);
  Show('F + 1', F + 1);
  Show('R.F + 1', R.F + 1);
  Show('A[0] + 1', A[0] + 1);
  Show('A[0] and 2', A[0] and 2);
  Show('Length(T) + W', Length(T) + W);
  Show('MaxInt + W', MaxInt + W);
  Show('(W shl 2) + 1', (W shl 2) + 1);
  Show('(W shl 2) + I', (W shl 2) + I);
  Show('(C shl 2) + I', (C shl 2) + I);
  Show('(B shl 2) + C', (B shl 2) + C);
  Show('SizeOf(C) * W', SizeOf(C) * W);
  Show('SizeOf(C) div W', SizeOf(C) div W);
  Show('SizeOf(C) and W', SizeOf(C) and W);
  Show('SizeOf(C) shl B', SizeOf(C) shl B);
  Show('SizeOf(C) + I', SizeOf(C) + I);
  Show('SizeOf(C) and I', SizeOf(C) and I);
  Show('SizeOf(C) and B', SizeOf(C) and B);
  Show('SizeOf(C) xor C', SizeOf(C) xor C);
  Show('SizeOf(C) * W + 1', SizeOf(C) * W + 1);
  Show('W * SizeOf(C) + I', W * SizeOf(C) + I);
  Show('4 * W', 4 * W);
  Show('4 * B', 4 * B);
  Show('W + (-1)', W + (-1));
  Show('-2 + W', -2 + W);
  Show('(W + 1) + N', (W + 1) + N);
  Show('NativeInt(W) + 1', NativeInt(W) + 1);
  P(W + 1);
  P(4 * B);
  P(SizeOf(C) * W);
  P(W div 2);
  P((B and 2) + W);
end.

(* Output:
B + W: Cardinal 16
B - W: Integer 2
B * W: Cardinal 63
B div W: Cardinal 1
B mod W: Cardinal 2
B and W: Word 1
B or W: Word 15
B xor W: Word 14
W + B: Cardinal 16
W - B: Integer -2
W * B: Cardinal 63
W div B: Cardinal 0
W mod B: Cardinal 7
W and B: Word 1
W or B: Word 15
W xor B: Word 14
W + S: Integer 5
W - S: Integer 9
W * S: Integer -14
W div S: Integer -3
W mod S: Integer 1
W and S: Integer 6
W or S: Integer -1
W xor S: Integer -7
B + SI: Integer 6
B - SI: Integer 12
B * SI: Integer -27
B div SI: Integer -3
B mod SI: Integer 0
B and SI: Smallint 9
B or SI: Smallint -3
B xor SI: Smallint -12
S + SI: Integer -5
S - SI: Integer 1
S * SI: Integer 6
S div SI: Integer 0
S mod SI: Integer -2
S and SI: Smallint -4
S or SI: Smallint -1
S xor SI: Smallint 3
B + C: Cardinal 15
B - C: Cardinal 3
B * C: Cardinal 54
B div C: Cardinal 1
B mod C: Cardinal 3
B and C: Cardinal 0
B or C: Cardinal 15
B xor C: Cardinal 15
C + S: Int64 4
C - S: Int64 8
C * S: Int64 -12
C div S: Int64 -3
C mod S: Int64 0
C and S: Cardinal 6
C or S: Int64 -2
C xor S: Int64 -8
C + I: Int64 11
C - I: Int64 1
C * I: Int64 30
C div I: Int64 1
C mod I: Int64 1
C and I: Cardinal 4
C or I: Int64 7
C xor I: Int64 3
B + I: Integer 14
B - I: Integer 4
B * I: Integer 45
B div I: Integer 1
B mod I: Integer 4
B and I: Integer 1
B or I: Integer 13
B xor I: Integer 12
B + 2: Cardinal 11
B - 2: Integer 7
B * 2: Cardinal 18
B div 2: Cardinal 4
B mod 2: Cardinal 1
B and 2: Byte 0
B or 2: Byte 11
B xor 2: Byte 11
2 + W: Cardinal 9
2 - W: Integer -5
2 * W: Cardinal 14
2 div W: Cardinal 0
2 mod W: Cardinal 2
2 and W: Word 2
2 or W: Word 7
2 xor W: Word 5
W + 300: Cardinal 307
W - 300: Integer -293
W * 300: Cardinal 2100
W div 300: Cardinal 0
W mod 300: Cardinal 7
W and 300: Word 4
W or 300: Word 303
W xor 300: Word 299
B + 300: Cardinal 309
B - 300: Integer -291
B * 300: Cardinal 2700
B div 300: Cardinal 0
B mod 300: Cardinal 9
B and 300: Word 8
B or 300: Word 301
B xor 300: Word 293
W + 70000: Cardinal 70007
W - 70000: Integer -69993
W * 70000: Cardinal 490000
W div 70000: Cardinal 0
W mod 70000: Cardinal 7
W and 70000: Cardinal 0
W or 70000: Cardinal 70007
W xor 70000: Cardinal 70007
B + (-2): Integer 7
B - (-2): Integer 11
B * (-2): Integer -18
B div (-2): Integer -4
B mod (-2): Integer 1
B and (-2): Smallint 8
B or (-2): Smallint -1
B xor (-2): Smallint -9
S + 2: Integer 0
S - 2: Integer -4
S * 2: Integer -4
S div 2: Integer -1
S mod 2: Integer 0
S and 2: ShortInt 2
S or 2: ShortInt -2
S xor 2: ShortInt -4
SI + 2: Integer -1
SI - 2: Integer -5
SI * 2: Integer -6
SI div 2: Integer -1
SI mod 2: Integer -1
SI and 2: Smallint 0
SI or 2: Smallint -1
SI xor 2: Smallint -1
S + 300: Integer 298
S - 300: Integer -302
S * 300: Integer -600
S div 300: Integer 0
S mod 300: Integer -2
S and 300: Smallint 300
S or 300: Smallint -2
S xor 300: Smallint -302
C + 2: Cardinal 8
C - 2: Cardinal 4
C * 2: Cardinal 12
C div 2: Cardinal 3
C mod 2: Cardinal 0
C and 2: Cardinal 2
C or 2: Cardinal 6
C xor 2: Cardinal 4
C + (-2): Int64 4
C - (-2): Int64 8
C * (-2): Int64 -12
C div (-2): Int64 -3
C mod (-2): Int64 0
C and (-2): Cardinal 6
C or (-2): Int64 -2
C xor (-2): Int64 -8
B shl H: Cardinal 72
B shr H: Cardinal 1
W shl H: Cardinal 56
W shr H: Cardinal 0
S shl H: Integer -16
S shr H: Integer 536870911
I shl H: Integer 40
I shr H: Integer 0
C shl H: Cardinal 48
C shr H: Cardinal 0
2 shl H: Cardinal 16
2 shr H: Cardinal 0
70000 shl H: Cardinal 560000
70000 shr H: Cardinal 8750
(-2) shl H: Integer -16
(-2) shr H: Integer 536870911
W + 1: Cardinal 8
(W + 1) * 2: Cardinal 16
(W + 1) - 1: Integer 7
(W - 1) + 1: Integer 7
(W + 1) + I: Integer 13
(W + 1) + S: Integer 6
(W + 1) and 2: Cardinal 0
(W + 1) and S: Integer 8
(W + 1) and W: Cardinal 0
(W + 1) and C: Cardinal 0
(W + 1) + C: Cardinal 14
(W + 1) or (-2): Integer -2
(W - 1) and 2: Integer 2
(B and 2) + W: Cardinal 7
(B and 2) + S: Integer -2
(C + W) and S: Cardinal 12
(B + B) and (-2): Integer 18
W + B + S: Integer 14
W + B + C: Cardinal 22
W * B - 1: Integer 62
-W: Integer -7
-W + 1: Integer -6
+W: Cardinal 7
not W: Word 65528
not B: Byte 246
not (W + 1): Cardinal 4294967287
(not W) + 1: Cardinal 65529
not (B and 2): Byte 255
not (B + 1): Cardinal 4294967285
Byte(W + 1) + 1: Cardinal 9
Word(B) + 1: Cardinal 10
Integer(W) + 1: Integer 8
Cardinal(W) + I: Int64 12
W + K: Cardinal 10
W + Byte(1): Cardinal 8
High(W) + W: Cardinal 65542
Succ(W): Integer 8
Succ(W) + 1: Integer 9
Pred(W): Integer 6
Abs(W) + 1: Integer 8
Sqr(W) + 1: Integer 50
Succ(C) + 1: Cardinal 8
F + 1: Cardinal 12
R.F + 1: Cardinal 5
A[0] + 1: Cardinal 10
A[0] and 2: Word 0
Length(T) + W: Integer 10
MaxInt + W: Integer -2147483642
(W shl 2) + 1: Cardinal 29
(W shl 2) + I: Integer 33
(C shl 2) + I: Int64 29
(B shl 2) + C: Cardinal 42
SizeOf(C) * W: Cardinal 28
SizeOf(C) div W: Cardinal 0
SizeOf(C) and W: Cardinal 4
SizeOf(C) shl B: Cardinal 2048
SizeOf(C) + I: Integer 9
SizeOf(C) and I: Integer 4
SizeOf(C) and B: Cardinal 0
SizeOf(C) xor C: Cardinal 2
SizeOf(C) * W + 1: Cardinal 29
W * SizeOf(C) + I: Integer 33
4 * W: Cardinal 28
4 * B: Cardinal 36
W + (-1): Integer 6
-2 + W: Integer 5
(W + 1) + N: Int64 17
NativeInt(W) + 1: Int64 8
Integer 8
Integer 36
Integer 28
Integer 3
Integer 7
*)

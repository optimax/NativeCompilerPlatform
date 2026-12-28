program IntegerOperationTypes;

{ The types dcc64 37.0 gives integer operations, as overloads take them, and the widths they compute in (TO-DO-PAS
  "Native Pascal: The Types of Integer Operations as dcc64's"): + - * div mod an Integer, beside a Cardinal a Cardinal
  where the other operand is unsigned (W + 1 too, an Integer dcc64 takes as unsigned), else an Int64, beside a UInt64 a
  UInt64 where both are unsigned; and or xor the least type that holds both, an untyped constant taken as its partner's
  type where that holds it, else as the least type that holds it (B and 2 a Byte, B and 300 a SmallInt), beside a
  Cardinal a Cardinal for and and where the other operand is unsigned, else an Int64, beside a UInt64 a UInt64 for and
  and where both are unsigned; typed constants (a typecast's, High's, MaxInt) of their types, SizeOf's value an
  unsigned Integer; unary - of a Cardinal an Int64, of a UInt64 a UInt64, unary + of one its type; Succ and Pred of a
  type narrower than a Cardinal an Integer, Abs of a Cardinal an Integer, Sqr of a Cardinal a Cardinal and of a UInt64
  a UInt64; a subrange of 4 or 8 bytes within an Integer's or an Int64's bounds an Integer or an Int64. Each line:
  the expression, its variant's kind and value, then the overload P chooses and the value it is given. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TSR = 0..200;
  TSN = -5..5;
  TSB = 1..70000;
  TCS = 0..4294967295;
  TNS = 0..5000000000;

const
  K = 3;
  KS = ShortInt(2);

procedure Show(const Title: string; const V: Variant);
begin
  Write(Title, ': ', VarTypeAsText(VarType(V)), ' ', VarToStr(V));
end;

procedure P(X: Byte); overload;
begin
  WriteLn(' Byte ', X);
end;

procedure P(X: Word); overload;
begin
  WriteLn(' Word ', X);
end;

procedure P(X: ShortInt); overload;
begin
  WriteLn(' ShortInt ', X);
end;

procedure P(X: SmallInt); overload;
begin
  WriteLn(' SmallInt ', X);
end;

procedure P(X: Integer); overload;
begin
  WriteLn(' Integer ', X);
end;

procedure P(X: Cardinal); overload;
begin
  WriteLn(' Cardinal ', X);
end;

procedure P(X: Int64); overload;
begin
  WriteLn(' Int64 ', X);
end;

procedure P(X: UInt64); overload;
begin
  WriteLn(' UInt64 ', X);
end;

var
  B, BB: Byte;
  W, WW: Word;
  S, SS: ShortInt;
  I, II: Integer;
  C, CC: Cardinal;
  L: LongWord;
  N: Int64;
  U, UU: UInt64;
  SR: TSR;
  SN: TSN;
  SB: TSB;
  CS: TCS;
  NS: TNS;
  A: array[0..1] of Word;
begin
  B := 200; W := 7; S := -2; I := 5; C := 6; L := 12; N := 9; U := 13; SR := 150; SN := -4; SB := 3;
  CS := 3000000000; NS := 4000000000; A[0] := 9; A[1] := 0;
  BB := 255; WW := 65535; SS := -1; II := MaxInt; CC := $FFFFFFFF; UU := $FFFFFFFFFFFFFFFF;
  Show('B and 2', B and 2); P(B and 2);
  Show('S and 2', S and 2); P(S and 2);
  Show('B and 300', B and 300); P(B and 300);
  Show('B or 40000', B or 40000); P(B or 40000);
  Show('B and (-2)', B and (-2)); P(B and (-2));
  Show('W and 300', W and 300); P(W and 300);
  Show('W xor (-2)', W xor (-2)); P(W xor (-2));
  Show('S or 300', S or 300); P(S or 300);
  Show('S and 3000000000', S and 3000000000); P(S and 3000000000);
  Show('C and (-2)', C and (-2)); P(C and (-2));
  Show('C or (-2)', C or (-2)); P(C or (-2));
  Show('C and I', C and I); P(C and I);
  Show('C or I', C or I); P(C or I);
  Show('C or 2', C or 2); P(C or 2);
  Show('L and 2', L and 2); P(L and 2);
  Show('A[0] and 2', A[0] and 2); P(A[0] and 2);
  Show('U and 2', U and 2); P(U and 2);
  Show('U and S', U and S); P(U and S);
  Show('U or 300', U or 300); P(U or 300);
  Show('N and U', N and U); P(N and U);
  Show('B and K', B and K); P(B and K);
  Show('C and KS', C and KS); P(C and KS);
  Show('B and High(Word)', B and High(Word)); P(B and High(Word));
  Show('B and SizeOf(C)', B and SizeOf(C)); P(B and SizeOf(C));
  Show('C and Integer(2)', C and Integer(2)); P(C and Integer(2));
  Show('C or Integer(2)', C or Integer(2)); P(C or Integer(2));
  Show('C or Word(2)', C or Word(2)); P(C or Word(2));
  Show('not (B and 2)', not (B and 2)); P(not (B and 2));
  Show('not (S and 2)', not (S and 2)); P(not (S and 2));
  Show('not (C and I)', not (C and I)); P(not (C and I));
  Show('(W + 1) + C', (W + 1) + C); P((W + 1) + C);
  Show('(W + 1) - C', (W + 1) - C); P((W + 1) - C);
  Show('C - (W + 1)', C - (W + 1)); P(C - (W + 1));
  Show('(W + 1) div C', (W + 1) div C); P((W + 1) div C);
  Show('(W + 1) and C', (W + 1) and C); P((W + 1) and C);
  Show('(W + 1) or C', (W + 1) or C); P((W + 1) or C);
  Show('(C + W) and S', (C + W) and S); P((C + W) and S);
  Show('W + B + C', W + B + C); P(W + B + C);
  Show('(C shr 2) and S', (C shr 2) and S); P((C shr 2) and S);
  Show('(B shl 2) + C', (B shl 2) + C); P((B shl 2) + C);
  Show('SizeOf(C) xor C', SizeOf(C) xor C); P(SizeOf(C) xor C);
  Show('SizeOf(C) or C', SizeOf(C) or C); P(SizeOf(C) or C);
  Show('(4 * W) + C', (4 * W) + C); P((4 * W) + C);
  Show('(not (W + 1)) + C', (not (W + 1)) + C); P((not (W + 1)) + C);
  Show('Sqr(W + 1) + C', Sqr(W + 1) + C); P(Sqr(W + 1) + C);
  Show('(W - 1) + C', (W - 1) + C); P((W - 1) + C);
  Show('(W - 1) or C', (W - 1) or C); P((W - 1) or C);
  Show('(W - 1) and C', (W - 1) and C); P((W - 1) and C);
  Show('(S shl 2) + C', (S shl 2) + C); P((S shl 2) + C);
  Show('((W + 1) and S) + C', ((W + 1) and S) + C); P(((W + 1) and S) + C);
  Show('Abs(W + 1) + C', Abs(W + 1) + C); P(Abs(W + 1) + C);
  Show('Succ(W) + C', Succ(W) + C); P(Succ(W) + C);
  Show('B + U', B + U); P(B + U);
  Show('W - U', W - U); P(W - U);
  Show('C * U', C * U); P(C * U);
  Show('(W + 1) + U', (W + 1) + U); P((W + 1) + U);
  Show('(W - 1) and U', (W - 1) and U); P((W - 1) and U);
  Show('U + SizeOf(I)', U + SizeOf(I)); P(U + SizeOf(I));
  Show('U xor (W + 1)', U xor (W + 1)); P(U xor (W + 1));
  Show('SB + U', SB + U); P(SB + U);
  Show('Integer(2) + C', Integer(2) + C); P(Integer(2) + C);
  Show('C + KS', C + KS); P(C + KS);
  Show('C - KS', C - KS); P(C - KS);
  Show('C + High(Integer)', C + High(Integer)); P(C + High(Integer));
  Show('Byte(2) + C', Byte(2) + C); P(Byte(2) + C);
  Show('C + K', C + K); P(C + K);
  Show('C + MaxInt', C + MaxInt); P(C + MaxInt);
  Show('C + SizeOf(I)', C + SizeOf(I)); P(C + SizeOf(I));
  Show('C + (-2)', C + (-2)); P(C + (-2));
  Show('-C', -C); P(-C);
  Show('-U', -U); P(-U);
  Show('+C', +C); P(+C);
  Show('+U', +U); P(+U);
  Show('+B', +B); P(+B);
  Show('-B', -B); P(-B);
  Show('not SB', not SB); P(not SB);
  Show('-(C + 1)', -(C + 1)); P(-(C + 1));
  Show('Succ(W)', Succ(W)); P(Succ(W));
  Show('Pred(W)', Pred(W)); P(Pred(W));
  Show('Succ(B)', Succ(B)); P(Succ(B));
  Show('Pred(S)', Pred(S)); P(Pred(S));
  Show('Succ(SR)', Succ(SR)); P(Succ(SR));
  Show('Succ(SB)', Succ(SB)); P(Succ(SB));
  Show('Succ(C)', Succ(C)); P(Succ(C));
  Show('Succ(U)', Succ(U)); P(Succ(U));
  Show('Succ(N)', Succ(N)); P(Succ(N));
  Show('Abs(C)', Abs(C)); P(Abs(C));
  Show('Abs(CS)', Abs(CS)); P(Abs(CS));
  Show('Abs(U)', Abs(U)); P(Abs(U));
  Show('Sqr(C)', Sqr(C)); P(Sqr(C));
  Show('Sqr(U)', Sqr(U)); P(Sqr(U));
  Show('Sqr(CS)', Sqr(CS)); P(Sqr(CS));
  Show('Sqr(SB)', Sqr(SB)); P(Sqr(SB));
  Show('Sqr(W)', Sqr(W)); P(Sqr(W));
  Show('Succ(C and I)', Succ(C and I)); P(Succ(C and I));
  Show('SR + C', SR + C); P(SR + C);
  Show('SR and 2', SR and 2); P(SR and 2);
  Show('SN and 2', SN and 2); P(SN and 2);
  Show('SR and 300', SR and 300); P(SR and 300);
  Show('SR or SN', SR or SN); P(SR or SN);
  Show('SB + C', SB + C); P(SB + C);
  Show('SB and 2', SB and 2); P(SB and 2);
  Show('SB - 1', SB - 1); P(SB - 1);
  Show('SB and I', SB and I); P(SB and I);
  Show('SB * 2', SB * 2); P(SB * 2);
  Show('CS + C', CS + C); P(CS + C);
  Show('CS + 1', CS + 1); P(CS + 1);
  Show('CS and I', CS and I); P(CS and I);
  Show('CS + I', CS + I); P(CS + I);
  Show('-CS', -CS); P(-CS);
  Show('(WW + WW) * 70000', (WW + WW) * 70000); P((WW + WW) * 70000);
  Show('WW * WW', WW * WW); P(WW * WW);
  Show('WW * WW * 2', WW * WW * 2); P(WW * WW * 2);
  Show('CC + CC', CC + CC); P(CC + CC);
  Show('CC * 2', CC * 2); P(CC * 2);
  Show('(WW + 1) + CC', (WW + 1) + CC); P((WW + 1) + CC);
  Show('(WW + 1) - CC', (WW + 1) - CC); P((WW + 1) - CC);
  Show('(WW - 1) + CC', (WW - 1) + CC); P((WW - 1) + CC);
  Show('0 - CC', 0 - CC); P(0 - CC);
  Show('WW - CC', WW - CC); P(WW - CC);
  Show('(BB shl 30) + CC', (BB shl 30) + CC); P((BB shl 30) + CC);
  Show('(BB shl 30) or CC', (BB shl 30) or CC); P((BB shl 30) or CC);
  Show('CC and SS', CC and SS); P(CC and SS);
  Show('CC or SS', CC or SS); P(CC or SS);
  Show('CC xor SS', CC xor SS); P(CC xor SS);
  Show('CC and II', CC and II); P(CC and II);
  Show('CC or II', CC or II); P(CC or II);
  Show('II + CC', II + CC); P(II + CC);
  Show('BB + UU', BB + UU); P(BB + UU);
  Show('WW - UU', WW - UU); P(WW - UU);
  Show('CC + UU', CC + UU); P(CC + UU);
  Show('UU and SS', UU and SS); P(UU and SS);
  Show('UU and II', UU and II); P(UU and II);
  Show('Succ(WW)', Succ(WW)); P(Succ(WW));
  Show('Pred(WW - WW)', Pred(WW - WW)); P(Pred(WW - WW));
  Show('Sqr(WW)', Sqr(WW)); P(Sqr(WW));
  Show('Sqr(CC)', Sqr(CC)); P(Sqr(CC));
  Show('-CC', -CC); P(-CC);
  Show('-WW', -WW); P(-WW);
  Show('not CC', not CC); P(not CC);
  Show('not (WW + 1)', not (WW + 1)); P(not (WW + 1));
  Show('BB and 300', BB and 300); P(BB and 300);
  Show('SS and 200', SS and 200); P(SS and 200);
  Show('WW or (-1)', WW or (-1)); P(WW or (-1));
  Show('II + II', II + II); P(II + II);
  Show('Succ(II)', Succ(II)); P(Succ(II));
  Show('Succ(CC)', Succ(CC)); P(Succ(CC));
  Show('SizeOf(C) * CC', SizeOf(C) * CC); P(SizeOf(C) * CC);
  Write('SB:'); P(SB);
  Write('NS:'); P(NS);
  Write('SR:'); P(SR);
  Write('CS:'); P(CS);
  Write('not NS:'); P(not NS);
  // Under $Q+ Succ of a Byte or a Word computes in an Integer, (WW + 1) + CC in a Cardinal.
  {$Q+}
  try
    Write('Succ(BB):'); P(Succ(BB));
    Write('Succ(WW):'); P(Succ(WW));
    Write('(WW + 1) + CC:'); P((WW + 1) + CC);
  except
    on E: Exception do WriteLn(' ', E.ClassName);
  end;
  {$Q-}
  // Under $R+ Succ(BB) is an Integer 256 assigned to a Byte.
  {$R+}
  try
    BB := Succ(BB);
    WriteLn('BB := Succ(BB): ', BB);
  except
    on E: Exception do WriteLn('BB := Succ(BB): ', E.ClassName);
  end;
  {$R-}
end.

(* Output:
B and 2: Byte 0 Byte 0
S and 2: ShortInt 2 ShortInt 2
B and 300: Word 8 SmallInt 8
B or 40000: Word 40136 Word 40136
B and (-2): Smallint 200 SmallInt 200
W and 300: Word 4 Word 4
W xor (-2): Integer -7 Integer -7
S or 300: Smallint -2 SmallInt -2
S and 3000000000: Cardinal 3000000000 Cardinal 3000000000
C and (-2): Cardinal 6 Cardinal 6
C or (-2): Int64 -2 Int64 -2
C and I: Cardinal 4 Cardinal 4
C or I: Int64 7 Int64 7
C or 2: Cardinal 6 Cardinal 6
L and 2: Cardinal 0 Cardinal 0
A[0] and 2: Word 0 Word 0
U and 2: UInt64 0 UInt64 0
U and S: UInt64 12 UInt64 12
U or 300: UInt64 301 UInt64 301
N and U: UInt64 9 UInt64 9
B and K: Byte 0 Byte 0
C and KS: Cardinal 2 Cardinal 2
B and High(Word): Word 200 Word 200
B and SizeOf(C): Cardinal 0 Integer 0
C and Integer(2): Cardinal 2 Cardinal 2
C or Integer(2): Int64 6 Int64 6
C or Word(2): Cardinal 6 Cardinal 6
not (B and 2): Byte 255 Byte 255
not (S and 2): ShortInt -3 ShortInt -3
not (C and I): Cardinal 4294967291 Cardinal 4294967291
(W + 1) + C: Cardinal 14 Cardinal 14
(W + 1) - C: Cardinal 2 Cardinal 2
C - (W + 1): Cardinal 4294967294 Cardinal 4294967294
(W + 1) div C: Cardinal 1 Cardinal 1
(W + 1) and C: Cardinal 0 Cardinal 0
(W + 1) or C: Cardinal 14 Cardinal 14
(C + W) and S: Cardinal 12 Cardinal 12
W + B + C: Cardinal 213 Cardinal 213
(C shr 2) and S: Cardinal 0 Cardinal 0
(B shl 2) + C: Cardinal 806 Cardinal 806
SizeOf(C) xor C: Cardinal 2 Cardinal 2
SizeOf(C) or C: Cardinal 6 Cardinal 6
(4 * W) + C: Cardinal 34 Cardinal 34
(not (W + 1)) + C: Cardinal 4294967293 Cardinal 4294967293
Sqr(W + 1) + C: Cardinal 70 Cardinal 70
(W - 1) + C: Int64 12 Int64 12
(W - 1) or C: Int64 6 Int64 6
(W - 1) and C: Cardinal 6 Cardinal 6
(S shl 2) + C: Int64 -2 Int64 -2
((W + 1) and S) + C: Int64 14 Int64 14
Abs(W + 1) + C: Int64 14 Int64 14
Succ(W) + C: Int64 14 Int64 14
B + U: UInt64 213 UInt64 213
W - U: UInt64 18446744073709551610 UInt64 18446744073709551610
C * U: UInt64 78 UInt64 78
(W + 1) + U: UInt64 21 UInt64 21
(W - 1) and U: UInt64 4 UInt64 4
U + SizeOf(I): UInt64 17 UInt64 17
U xor (W + 1): UInt64 5 UInt64 5
SB + U: UInt64 16 UInt64 16
Integer(2) + C: Int64 8 Int64 8
C + KS: Int64 8 Int64 8
C - KS: Int64 4 Int64 4
C + High(Integer): Int64 2147483653 Int64 2147483653
Byte(2) + C: Cardinal 8 Cardinal 8
C + K: Cardinal 9 Cardinal 9
C + MaxInt: Int64 2147483653 Int64 2147483653
C + SizeOf(I): Cardinal 10 Cardinal 10
C + (-2): Int64 4 Int64 4
-C: Int64 -6 Int64 -6
-U: UInt64 18446744073709551603 UInt64 18446744073709551603
+C: Cardinal 6 Cardinal 6
+U: UInt64 13 UInt64 13
+B: Cardinal 200 Integer 200
-B: Integer -200 Integer -200
not SB: Cardinal 4294967292 Integer -4
-(C + 1): Int64 -7 Int64 -7
Succ(W): Integer 8 Integer 8
Pred(W): Integer 6 Integer 6
Succ(B): Integer 201 Integer 201
Pred(S): Integer -3 Integer -3
Succ(SR): Integer 151 Integer 151
Succ(SB): Integer 4 Integer 4
Succ(C): Cardinal 7 Cardinal 7
Succ(U): UInt64 14 UInt64 14
Succ(N): Int64 10 Int64 10
Abs(C): Integer 6 Integer 6
Abs(CS): Integer 1294967296 Integer 1294967296
Abs(U): Int64 13 Int64 13
Sqr(C): Cardinal 36 Cardinal 36
Sqr(U): UInt64 169 UInt64 169
Sqr(CS): Cardinal 3800301568 Cardinal 3800301568
Sqr(SB): Cardinal 9 Integer 9
Sqr(W): Integer 49 Integer 49
Succ(C and I): Cardinal 5 Cardinal 5
SR + C: Cardinal 156 Cardinal 156
SR and 2: Byte 2 Byte 2
SN and 2: ShortInt 0 ShortInt 0
SR and 300: Word 4 SmallInt 4
SR or SN: Smallint -2 SmallInt -2
SB + C: Cardinal 9 Cardinal 9
SB and 2: Cardinal 2 Integer 2
SB - 1: Integer 2 Integer 2
SB and I: Integer 1 Integer 1
SB * 2: Cardinal 6 Integer 6
CS + C: Cardinal 3000000006 Cardinal 3000000006
CS + 1: Cardinal 3000000001 Cardinal 3000000001
CS and I: Cardinal 0 Cardinal 0
CS + I: Int64 3000000005 Int64 3000000005
-CS: Int64 -3000000000 Int64 -3000000000
(WW + WW) * 70000: Cardinal 584965408 Integer 584965408
WW * WW: Cardinal 4294836225 Integer -131071
WW * WW * 2: Cardinal 4294705154 Integer -262142
CC + CC: Cardinal 4294967294 Cardinal 4294967294
CC * 2: Cardinal 4294967294 Cardinal 4294967294
(WW + 1) + CC: Cardinal 65535 Cardinal 65535
(WW + 1) - CC: Cardinal 65537 Cardinal 65537
(WW - 1) + CC: Int64 4295032829 Int64 4295032829
0 - CC: Cardinal 1 Cardinal 1
WW - CC: Cardinal 65536 Cardinal 65536
(BB shl 30) + CC: Cardinal 3221225471 Cardinal 3221225471
(BB shl 30) or CC: Cardinal 4294967295 Cardinal 4294967295
CC and SS: Cardinal 4294967295 Cardinal 4294967295
CC or SS: Int64 -1 Int64 -1
CC xor SS: Int64 -4294967296 Int64 -4294967296
CC and II: Cardinal 2147483647 Cardinal 2147483647
CC or II: Int64 4294967295 Int64 4294967295
II + CC: Int64 6442450942 Int64 6442450942
BB + UU: UInt64 254 UInt64 254
WW - UU: UInt64 65536 UInt64 65536
CC + UU: UInt64 4294967294 UInt64 4294967294
UU and SS: UInt64 18446744073709551615 UInt64 18446744073709551615
UU and II: UInt64 2147483647 UInt64 2147483647
Succ(WW): Integer 65536 Integer 65536
Pred(WW - WW): Integer -1 Integer -1
Sqr(WW): Integer -131071 Integer -131071
Sqr(CC): Cardinal 1 Cardinal 1
-CC: Int64 -4294967295 Int64 -4294967295
-WW: Integer -65535 Integer -65535
not CC: Cardinal 0 Cardinal 0
not (WW + 1): Cardinal 4294901759 Integer -65537
BB and 300: Word 44 SmallInt 44
SS and 200: Smallint 200 SmallInt 200
WW or (-1): Integer -1 Integer -1
II + II: Integer -2 Integer -2
Succ(II): Integer -2147483648 Integer -2147483648
Succ(CC): Cardinal 0 Cardinal 0
SizeOf(C) * CC: Cardinal 4294967292 Cardinal 4294967292
SB: Integer 3
NS: Int64 4000000000
SR: Byte 150
CS: Cardinal 3000000000
not NS: Int64 -4000000001
Succ(BB): Integer 256
Succ(WW): Integer 65536
(WW + 1) + CC: EIntOverflow
BB := Succ(BB): ERangeError
*)

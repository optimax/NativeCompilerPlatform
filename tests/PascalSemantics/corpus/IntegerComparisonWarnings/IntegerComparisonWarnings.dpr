program IntegerComparisonWarnings;
{$APPTYPE CONSOLE}
{$HINTS OFF}
{$WARN USE_BEFORE_DEF OFF}

// dcc64 37.0's W1024 (an integer operation of a Cardinal-sized operand widened to an Int64), W1023 (a comparison of an
// unsigned integer with one that may be negative), W1021 and W1022 (a comparison of an integer value with a constant
// always false or true over the value's range), on the line of the right operand's last token (TO-DO-PAS "Native
// Pascal: Warnings W1024 and W1021").

type
  T0 = 0..10;
  T1 = 1..10;
  T2 = 0..200;
  T3 = 200..250;
  T4 = 0..40000;
  T5 = 5..70000;
  T6 = -5..200;
  T7 = 100..127;
  T8 = 100..128;
  T9 = 0..300;
  T10 = 0..32767;
  TR = 0..70000;
  TS = 5..10;
  TN = -5..10;
  TN4 = -5..70000;
  TC = 0..4000000000;
  TE = (e0, e1, e2);
  TSub = e0..e1;

const
  K = 300;
  KC = Cardinal(7);

var
  I: Integer; C: Cardinal; B: Byte; S: ShortInt; W: Word; M: SmallInt; L: Int64; U: UInt64;
  A0: T0; A1: T1; A2: T2; A3: T3; A4: T4; A5: T5; A6: T6; A7: T7; A8: T8; A9: T9; A10: T10;
  R: TR; T: TS; N: TN; N4: TN4; C2: TC; AC: AnsiChar; WC: WideChar; Bo: Boolean; E: TE; ES: TSub;
  X: Int64; Y: Boolean;

begin
  // W1024: + - * div mod or xor of a Cardinal and an operand that may be negative; not and, shl, nor beside 8 bytes.
  X := C + I;
  X := I + C;
  X := C - I;
  X := C * I;
  X := C div I;
  X := C mod I;
  X := C and I;
  X := C or I;
  X := C xor I;
  X := C + S;
  X := C + M;
  X := C + B;
  X := C + W;
  X := C + 5;
  X := C + (-5);
  X := Cardinal(MaxInt) + MaxInt;
  X := C + R;
  X := C + L;
  X := I + 3000000000;
  X := C + Integer(5);
  X := -C;
  X := C2 + I;
  X := R + I;
  X := C - B;
  X := Cardinal(5) + (-5);
  X := KC - 1;
  X := C or (-5);
  X := C + Ord(B);
  X := C + Ord(S);
  X := C shl I;
  X := C + A0;
  X := C + A7;
  X := C - A0;
  X := C + A9;
  X := C +
    I;
  X := C
    + I;
  X := Cardinal(5) +
    (-5);

  // W1023: an unsigned operand beside one that may be negative, of its size or less, or of any size beside a Cardinal.
  Y := C > I;
  Y := I > C;
  Y := C = I;
  Y := C > S;
  Y := C > B;
  Y := L > I;
  Y := U > I;
  Y := C > 5;
  Y := C > R;
  Y := I > C2;
  Y := I > W;
  Y := S > B;
  Y := S > W;
  Y := M > W;
  Y := S > C;
  Y := M > B;
  Y := B > W;
  Y := A0 > B;
  Y := A4 > M;
  Y := C > B + 1;
  Y := C > W + 1;
  Y := C > MaxInt;
  Y := C > Integer(5);
  Y := I > KC;
  Y := C < B - 1;
  Y := I > Cardinal(5);
  Y := (C) <> I;
  Y := C * 2 > I;
  Y := C > A0;
  Y := C > A8;
  Y := A8 > S;
  Y := A6 > W;
  Y := C2 > S;
  Y := N4 > C;
  Y := C + I > 0;
  Y := A0 < W;
  Y := A6 < B;
  Y := A10 > W;
  Y := A9 > W;
  Y := C >
    I;
  Y := C > (I +
    1);

  // W1021 and W1022, then W1023: a value against a constant over the value's range.
  Y := C > -1;
  Y := C >= 0;
  Y := C < 0;
  Y := C > 0;
  Y := C <= 0;
  Y := C <> -1;
  Y := C > 4294967295;
  Y := 0 > C;
  Y := B > 255;
  Y := B >= 0;
  Y := B < 256;
  Y := B = 300;
  Y := B <> 300;
  Y := B <= 255;
  Y := B > High(Byte);
  Y := B > K;
  Y := 255 >= B;
  Y := 300 < B;
  Y := B + 1 > 1000;
  Y := (B + 1) < 0;
  Y := B + 0 > 300;
  Y := Ord(B) < 0;
  Y := S < -128;
  Y := S > 127;
  Y := S = 200;
  Y := S > 300;
  Y := B = -1;
  Y := W < 0;
  Y := W > 70000;
  Y := W >= 65535;
  Y := W > 65535;
  Y := M > 40000;
  Y := I > MaxInt;
  Y := I < Low(Integer);
  Y := I >= Low(Integer);
  Y := I < -2147483648;
  Y := I > 3000000000;
  Y := I = 2147483648;
  Y := (I) > MaxInt;
  Y := I + 0 > MaxInt;
  Y := I > 0;
  Y := I > 5000000000;
  Y := C < 5000000000;
  Y := B > 5000000000;
  Y := L > 5000000000;
  Y := L < -9223372036854775807;
  Y := U < 0;
  Y := 5 > 3;
  Y := B
    > 300;
  Y := B > (300
    );
  if B > 300 then Writeln('x');
  while S < -200 do Writeln('y');

  // A subrange's range: its host type's, the least of ShortInt, Byte, SmallInt, Word, Integer and Cardinal that holds
  // it; from 0 of 2 bytes or more from 0.
  Y := R < 0;
  Y := R > 70000;
  Y := R >= 0;
  Y := R = 4294967295;
  Y := R > 2147483647;
  Y := R = 2147483648;
  Y := T < 5;
  Y := T > 10;
  Y := T <= 10;
  Y := T < 0;
  Y := N < -128;
  Y := N < -5;
  Y := N > 127;
  Y := N4 < -2147483648;
  Y := N4 > 2147483647;
  Y := C2 < 0;
  Y := C2 > 4294967295;
  Y := C2 = 4000000001;
  Y := A0 < 0;
  Y := A1 < 0;
  Y := A2 < 0;
  Y := A2 > 255;
  Y := A3 < 0;
  Y := A3 > 255;
  Y := A4 < 0;
  Y := A5 < 0;
  Y := A5 > 2147483647;
  Y := A6 < -32768;
  Y := A6 > 32767;
  Y := A1 > 127;
  Y := A1 > 255;
  Y := A7 > 127;
  Y := A7 < -128;
  Y := A8 > 255;
  Y := A8 < 0;
  Y := A0 > 255;
  Y := A0 > 127;
  Y := A0 = 300;
  Y := A9 < 0;
  Y := A9 > 32767;
  Y := A10 < 0;

  // Characters, Booleans and enumerations: none.
  Y := AC > #255;
  Y := WC > #$FFFF;
  Y := Bo > True;
  Y := E > e2;
  Y := ES > e1;
  Y := ES = e2;
  Writeln(X, Y);
end.

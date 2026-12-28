program MathStrUtils;
{ System.Types, System.Math and System.StrUtils (TO-DO-PAS "Native Pascal: The Run-Time Library", its fourth part):
  TPoint's operators, TRect and TSize; Min, Max, InRange, EnsureRange, Sign, Floor and Ceil, IntPower, Ldexp and Frexp
  (subnormal numbers, underflow and overflow), RoundTo's half to even and SimpleRoundTo's half away from 0, Hypot past
  its square's overflow, the angles, sums and means; NaN and the infinities, constants folded of a real divided by 0;
  SameValue, IsZero and CompareValue; StrUtils' parts, searches with and without case, replacing, stuffing, PosEx,
  IndexStr and SplitString; IfThen's overloads from Math, StrUtils and the program together, the program's Max beside
  Math's of its signature, which it does not hide, Max(3, 5) and Max(Int64(3), 5) Math's of two ShortInts, as dcc64
  37.0 takes them (TO-DO-PAS "Native Pascal: A Program's Overload Beside a Used Unit's of One Signature"); [A, B] given
  to an open array in a program with no dynamic array of its own.
  The output is dcc64 37.0's (TO-DO-PAS "Native Pascal: MathStrUtils' Expected Output Beside dcc64's") but for the
  sixth line's Floor64 and Ceil64, which Delphi lacks: Ldexp of an integer the Single overload's, as dcc64 takes it
  (Ldexp(1, -1074) 0, and Frexp of it 0 0); MinDouble the least normal Double, 2^-1022 (MinDouble / 2 not 0);
  EndsStr('', 'x') True; the accented letters of the last line as dcc64 reads this file as UTF-8, given a BOM or
  --codepage:65001 (without either it reads it as ANSI, and that line is FALSE TRUE -1 TRUE). }
uses
  SysUtils, Types, Math, StrUtils;

const
  Undefined = 0.0 / 0.0;
  Huge = 1.0 / 0.0;

function Max(const A, B: Integer): Integer; overload;
begin
  Result := -1;
end;

function IfThen(AValue: Boolean; const ATrue, AFalse: Char): Char; overload;
begin
  if AValue then Result := ATrue else Result := AFalse;
end;

var
  P: TPoint;
  R: TRect;
  S: TSize;
  M, D: Double;
  E: Integer;
  Q, Rm: Word;
  Parts: TStringDynArray;
  Part: string;
begin
  P := Point(3, 4) + TPoint.Create(1, 1);
  P.Offset(-4, -5);
  WriteLn(P.X, ' ', P.Y, ' ', P.IsZero, ' ', Point(1, 2) = Point(1, 2), ' ', Point(1, 2) <> Point(2, 1), ' ', (Point(5, 5) - Point(2, 3)).Y);
  R := Bounds(10, 20, 30, 40);
  WriteLn(R.Width, ' ', R.Height, ' ', R.Contains(Point(39, 59)), ' ', R.Contains(Point(40, 59)), ' ', R.CenterPoint.X, ',', R.CenterPoint.Y, ' ', R.IsEmpty);
  R.Inflate(5, -25);
  R.Offset(1, 1);
  WriteLn(R.Left, ' ', R.Top, ' ', R.Right, ' ', R.Bottom, ' ', R.IsEmpty, ' ', Rect(0, 0, 0, 5).IsEmpty);
  S := TSize.Create(7, 8);
  S.Width := S.Width * 2;
  WriteLn(S.cx, ' ', S.Height, ' ', LessThanValue, ' ', GreaterThanValue);

  WriteLn(Min(3, 5), ' ', Max(3.5, 2.5):0:1, ' ', Min(Int64(-7), 2), ' ', Max(3, 5), ' ', Max(Int64(3), 5), ' ', EnsureRange(15, 0, 10), ' ', EnsureRange(-0.5, 0.0, 1.0):0:1, ' ', InRange(5, 1, 9), ' ', InRange(10, 1, 9));
  { Floor64 and Ceil64 are npas's own: Delphi 13's Math has neither. dcc64 37.0, given Floor and Ceil in their place,
    writes 727379967 -727379967 for them, those Integer results wrapped. }
  WriteLn(Sign(-3), ' ', Sign(Int64(7)), ' ', Sign(0.0), ' ', Sign(-0.5), ' ', Floor(-2.5), ' ', Ceil(-2.5), ' ', Floor(2.5), ' ', Ceil(2.5), ' ', Floor(3.0), ' ', Ceil(3.0), ' ', Floor64(-1E12 - 0.5), ' ', Ceil64(1E12 + 0.5));
  WriteLn(IntPower(2, 10):0:0, ' ', IntPower(2, -2):0:4, ' ', IntPower(-3, 3):0:0, ' ', IntPower(5, 0):0:0, ' ', Ldexp(3, 4):0:0, ' ', Ldexp(1, -1074) > 0, ' ', Ldexp(1, -1075) = 0, ' ', Ldexp(1, 1024) = Huge);
  Frexp(48, M, E);
  Write(M:0:4, ' ', E);
  Frexp(-0.1, M, E);
  Write(' ', M:0:4, ' ', E);
  Frexp(Ldexp(1, -1074), M, E);
  WriteLn(' ', M:0:4, ' ', E);
  WriteLn(RoundTo(0.125, -2):0:2, ' ', RoundTo(0.375, -2):0:2, ' ', RoundTo(1250, 2):0:0, ' ', RoundTo(1350, 2):0:0, ' ', RoundTo(-2.5, 0):0:0, ' ', SimpleRoundTo(0.125):0:2, ' ', SimpleRoundTo(-0.125):0:2, ' ', SimpleRoundTo(1250, 2):0:0);
  WriteLn(Hypot(3, 4):0:1, ' ', Hypot(3E200, 4E200) / 1E200:0:1, ' ', Hypot(0, -2):0:1, ' ', RadToDeg(Pi):0:1, ' ', DegToRad(90):0:6, ' ', RadToGrad(Pi):0:1, ' ', CycleToRad(0.5):0:6, ' ', RadToCycle(Pi):0:2);
  WriteLn(Sum([1, 2, 3.5]):0:1, ' ', SumInt([1, 2, 3]), ' ', SumOfSquares([1, 2, 3]):0:0, ' ', Mean([1, 2, 3, 4]):0:2, ' ', MaxValue([1, 7, 3]):0:0, ' ', MinValue([1, -7, 3]):0:0, ' ', MaxIntValue([4, -2, 9]), ' ', MinIntValue([4, -2, 9]));
  D := Undefined;
  WriteLn(IsNan(D), ' ', IsNan(NaN), ' ', IsNan(1.0), ' ', D = D, ' ', IsInfinite(Huge), ' ', IsInfinite(NegInfinity), ' ', IsInfinite(MaxDouble), ' ', Huge > MaxDouble, ' ', -Huge = NegInfinity, ' ', MinDouble > 0, ' ', MinDouble / 2 = 0);
  WriteLn(SameValue(1.0, 1.0 + 1E-14), ' ', SameValue(1.0, 1.001), ' ', SameValue(1.0, 1.001, 0.01), ' ', IsZero(1E-13), ' ', IsZero(1E-11), ' ', IsZero(0.5, 1.0), ' ', CompareValue(2, 3), ' ', CompareValue(3.0, 2.0), ' ', CompareValue(1.0, 1.0 + 1E-14), ' ', CompareValue(Int64(5), 5));
  DivMod(1000, 7, Q, Rm);
  WriteLn(Q, ' ', Rm, ' ', IfThen(True, 1, 2), ' ', IfThen(False, 1.5, 2.5):0:1, ' ', IfThen(True, 'yes', 'no'), ' [', IfThen(False, 'yes'), '] ', Ord(IfThen(False, 'a', 'b')), ' ', IfThen(False, Int64(1)), ' ', IfThen(True, Int64(1)));

  WriteLn(LeftStr('Pascal', 3), ' ', RightStr('Pascal', 3), ' ', MidStr('Pascal', 2, 3), ' ', MidStr('Pascal', 5, 10), ' [', RightStr('ab', 5), '] [', LeftStr('ab', -1), ']');
  WriteLn(ContainsStr('Hello', 'ell'), ' ', ContainsStr('Hello', 'ELL'), ' ', ContainsText('Hello', 'ELL'), ' ', ContainsStr('Hello', ''));
  WriteLn(StartsStr('He', 'Hello'), ' ', StartsText('he', 'Hello'), ' ', StartsStr('', 'x'), ' ', EndsStr('lo', 'Hello'), ' ', EndsText('LO', 'Hello'), ' ', EndsStr('', 'x'), ' ', EndsStr('Hello!', 'Hello'), ' ', StartsStr('Hello!', 'Hello'));
  WriteLn(ReplaceStr('a-b-A-b', 'b', 'c'), ' ', ReplaceText('a-b-A-B', 'b', 'c'), ' ', ReverseString('abc'), ' [', ReverseString(''), '] ', DupeString('ab', 3), ' [', DupeString('x', 0), ']');
  WriteLn(StuffString('abcdef', 2, 3, 'XY'), ' ', PosEx('a', 'banana', 3), ' ', PosEx('a', 'banana', 7), ' ', PosEx('a', 'banana', 0), ' ', PosEx('na', 'banana'));
  WriteLn(IndexStr('b', ['a', 'b', 'c']), ' ', IndexStr('B', ['a', 'b']), ' ', IndexText('B', ['a', 'b']), ' ', MatchStr('c', ['a', 'b']), ' ', MatchText('A', ['a']));
  Parts := SplitString('a,b;;c,', ',;');
  Write(Length(Parts));
  for Part in Parts do
    Write(' [', Part, ']');
  WriteLn(' ', Length(SplitString('', ',')), ' ', Length(SplitString('abc', ',')));
  WriteLn(AnsiStartsText('É', 'école'), ' ', AnsiContainsText('ÉCOLE', 'col'), ' ', AnsiIndexText('ÉCOLE', ['x', 'école']), ' ', AnsiEndsStr('le', 'école'));
end.

(* Output:
0 0 TRUE TRUE TRUE 2
30 40 TRUE FALSE 25,40 FALSE
6 46 46 36 TRUE TRUE
14 8 -1 1
3 3.5 -7 5 5 10 0.0 TRUE FALSE
-1 1 0 -1 -3 -2 2 3 3 3 -1000000000001 1000000000001
1024 0.2500 -27 1 48 FALSE TRUE TRUE
0.7500 6 -0.8000 -3 0.0000 0
0.12 0.38 1200 1400 -2 0.13 -0.13 1300
5.0 5.0 2.0 180.0 1.570796 200.0 3.141593 0.50
6.5 6 14 2.50 7 -7 9 -2
TRUE TRUE FALSE FALSE TRUE TRUE FALSE TRUE TRUE TRUE FALSE
TRUE FALSE TRUE TRUE FALSE TRUE -1 1 0 0
142 6 1 2.5 yes [] 98 0 1
Pas cal asc al [ab] []
TRUE FALSE TRUE FALSE
TRUE TRUE TRUE TRUE TRUE TRUE FALSE FALSE
a-c-A-c a-c-A-c cba [] ababab []
aXYef 4 0 0 3
1 -1 1 FALSE TRUE
5 [a] [b] [] [c] [] 0 1
TRUE TRUE 1 TRUE
*)

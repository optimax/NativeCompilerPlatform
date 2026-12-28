program SizeOfConstants;

{ SizeOf of constants as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: SizeOf of an Untyped Integer Constant as dcc64's"):
  an untyped integer constant (a literal, an operator's result, Succ, Pred or Sqr of a constant, a constant declared as one,
  Ord of one) the size of the least integer type that holds its value, an unsigned one for a value from 0; a typecast's, a
  typed function's (Abs, Hi, Length, High of an integer type, Ord of a typed integer or of a character), System's MaxInt
  and a character its type's. SizeOf(Ord(E)) of an enumeration's value is the Language Reference's section 16, item 13. }

{$APPTYPE CONSOLE}

const
  C = 2 + 3;
  D = 300;
  E = -129;
  F = 5000000000;
  H = Byte(5);
  K = Integer(5);
  L = High(Byte);
  M = Low(ShortInt);
  N = 'A';
  P = Ord('A');
  Q = Length('abc');
  S = $FF;
  T = Succ(255);
  U = C * 100;
  W = Ord(5);
  X = Ord(True);
  Y = Abs(-5);
  Z = Hi(1000);

type
  TE = (eA, eB, eC);
{$Z4}
  TF = (fA, fB);
{$Z1}
  TS5 = string[5];

var
  S5: TS5;

begin
  S5 := 'abc';
  Writeln(SizeOf(5), ' ', SizeOf(200), ' ', SizeOf(256), ' ', SizeOf(40000), ' ', SizeOf(65536));
  Writeln(SizeOf(-1), ' ', SizeOf(-128), ' ', SizeOf(-129), ' ', SizeOf(-200), ' ', SizeOf(-32769));
  Writeln(SizeOf(3000000000), ' ', SizeOf(5000000000), ' ', SizeOf(0), ' ', SizeOf(255), ' ', SizeOf(65535));
  Writeln(SizeOf(4294967295), ' ', SizeOf(4294967296), ' ', SizeOf(-2147483648), ' ', SizeOf(-2147483649), ' ', SizeOf(127));
  Writeln(SizeOf(C), ' ', SizeOf(D), ' ', SizeOf(E), ' ', SizeOf(F), ' ', SizeOf(H), ' ', SizeOf(K), ' ', SizeOf(L));
  Writeln(SizeOf(M), ' ', SizeOf(N), ' ', SizeOf(P), ' ', SizeOf(Q), ' ', SizeOf(S), ' ', SizeOf(T), ' ', SizeOf(U));
  Writeln(SizeOf(W), ' ', SizeOf(X), ' ', SizeOf(Y), ' ', SizeOf(Z), ' ', SizeOf((2 + 3)), ' ', SizeOf((C * 100)));
  Writeln(SizeOf(Ord(5)), ' ', SizeOf(Pred(5)), ' ', SizeOf(Succ(255)), ' ', SizeOf(Sqr(20)), ' ', SizeOf(Succ(Byte(255))));
  Writeln(SizeOf(Abs(-5)), ' ', SizeOf(MaxInt), ' ', SizeOf(Integer(5)), ' ', SizeOf(Byte(5)), ' ', SizeOf('A'));
  Writeln(SizeOf(Ord('A')), ' ', SizeOf(eB), ' ', SizeOf(fB));
  Writeln(SizeOf(High(Byte)), ' ', SizeOf(Low(Integer)), ' ', SizeOf(Length('abc')), ' ', SizeOf(SizeOf(Integer)), ' ', SizeOf(Ord(True)));
  Writeln(SizeOf(Hi(1000)), ' ', SizeOf(Lo(1000)), ' ', SizeOf(Sqr(70000)), ' ', SizeOf(Pred(0)), ' ', SizeOf(Succ(-129)));
  Writeln(SizeOf($FF), ' ', SizeOf($100), ' ', SizeOf(MaxLongInt), ' ', SizeOf(High(Int64)), ' ', SizeOf(High(Cardinal)));
  Writeln(SizeOf(Ord(Integer(5))), ' ', SizeOf(Ord(Int64(5))), ' ', SizeOf(Ord(AnsiChar('A'))), ' ', SizeOf(Ord(C)), ' ', SizeOf(Ord(300)));
  Writeln(SizeOf(Sqr(15)), ' ', SizeOf(Sqr(16)), ' ', SizeOf(Sqr(-20)), ' ', SizeOf(Sqr(Byte(20))), ' ', SizeOf(Sqr(Int64(3))));
  Writeln(SizeOf(Pred(-128)), ' ', SizeOf(Succ(127)), ' ', SizeOf(Pred(256)), ' ', SizeOf(Succ(65535)), ' ', SizeOf(Succ(32767)));
  Writeln(SizeOf(Succ(Integer(5))), ' ', SizeOf(Succ(Word(5))), ' ', SizeOf(Succ(Cardinal(5))), ' ', SizeOf(Ord(Succ(5))), ' ', SizeOf(Succ(Ord(5))));
  Writeln(SizeOf(-C), ' ', SizeOf(not C), ' ', SizeOf(-(-128)), ' ', SizeOf(not 0), ' ', SizeOf(Ord(-1)), ' ', SizeOf(Ord(5000000000)));
  Writeln(SizeOf(Ord(Byte(5))), ' ', SizeOf(Ord(Word(5))), ' ', SizeOf(Ord(Cardinal(5))), ' ', SizeOf(High(S5)), ' ', SizeOf(2.5), ' ', SizeOf('ab'));
end.
(* Output:
1 1 2 2 4
1 1 2 2 4
4 8 1 1 2
4 8 4 8 1
1 2 2 8 1 4 1
1 2 2 4 1 2 2
1 1 4 1 1 2
1 1 2 2 2
4 4 4 1 2
2 1 4
1 4 4 4 1
1 1 8 1 1
1 2 4 8 4
4 4 1 1 2
1 2 2 2 1
2 1 1 4 2
1 1 1 1 1
1 1 1 1 1 4
1 2 4 1 8 8
*)

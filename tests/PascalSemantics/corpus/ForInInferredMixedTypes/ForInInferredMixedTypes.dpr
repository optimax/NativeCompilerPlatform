program ForInInferredMixedTypes;

{ A for-in loop's inline variable without its type over a bracketed list, or lists joined by +, of elements of mixed
  types, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A for-in Over a Bracketed List Joined With a Range or a Set,
  as dcc64"): E2624 for an integer and a real, a character or a string and an integer, a Boolean or an enumeration and an
  integer, a real literal of at most four decimals (a currency's) and another real; the variable then an Integer
  (S := X 'string' and 'Integer', X:0:1 E2054, X.Foo E2671). None for integers of any types, characters and strings, two
  currency literals, a Currency and a currency literal, two reals of variables, nor where the variable has its type. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green);

var
  D, E: Double;
  S1: Single;
  C: Currency;
  B: Boolean;
  W: Word;
  K: Cardinal;
  S: string;
  I: Integer;
  P: Pointer;

begin
  for var X in [2.5] + [1] do Write(' ', X:0:1);
  for var X in [1] + [2.5] do Write(' ', X:0:1);
  for var X in ['a'] + [1] do Write(' ', X);
  for var X in [1] + ['a'] do Write(' ', X);
  for var X in ['a'] + ['bc'] do Write(' ', X);
  for var X in [1] + [Int64(5)] do Write(' ', X);
  for var X in [Byte(1)] + [300] do Write(' ', X);
  for var X in [2.5, 1] do Write(' ', X:0:1);
  for var X in [1] + [2] + [2.5] do Write(' ', X);
  for var X in [Single(1.5)] + [2.5] do Write(' ', X);
  for D in [2.5] + [1] do Write(' ', D:0:1);
  for var X in [2.5, 3.5] do Writeln(X);
  for var X in [2.5, 1.0] do Writeln(X);
  for var X in [2.5, 1e300] do Writeln(X);
  for var X in [2.5, 0.12345] do Writeln(X);
  for var X in [D, 2.5] do Writeln(X);
  for var X in [D, E] do Writeln(X);
  for var X in [S1, D] do Writeln(X);
  for var X in [C, 2.5] do Writeln(X);
  for var X in [1, True] do Writeln(X);
  for var X in [1, Red] do Writeln(X);
  for var X in [W, K] do Writeln(X);
  for var X in [B, False] do Writeln(X);
  for var X in [AnsiChar('a'), 'b'] do Writeln(X);
  for var X in ['abc', 1] do Writeln(X);
  for var X in [D, 1] do Writeln(X);
  for var X in [1, D] do Writeln(X);
  for var X in [2.5, 1] do
  begin
    S := X;
    I := X;
    P := X;
    X.Foo;
  end;
  for var X in [True, 1] do Write(X:0:2);
end.

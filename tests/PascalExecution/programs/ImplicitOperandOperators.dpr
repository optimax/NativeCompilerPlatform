program ImplicitOperandOperators;

{ A binary operator's operand converted by a record's class operator Implicit to find the record's operator, as dcc64
  37.0 finds it (TO-DO-PAS "Native Pascal: An Operand Converted by a Class Operator Implicit, as dcc64"). Of the
  operators of the operator's name that each operand's record declares, those whose parameters take the operands as a
  call's parameters take its arguments, by the language's conversions or by a record's Implicit (from a string literal,
  a variable, a constant or a function's result, on either side; a record's value by its own record's Implicit or by the
  other's), ranked as overloads are: a conversion of the language's before one by an operator (D - 5 of Subtract(TNum;
  Double) before Subtract(TNum, TNum) through Implicit(Integer)), of two records that each take a value by an operator
  the one that converts to the other (also among a routine's overloads), a Variant's value to the operator from Double
  before the one from Integer. Generic records too, in the generic body (Self + X through Implicit(const X: T)). The
  conversion's managed record is released at the statement's end, the last made first; a comparison's before the branch
  it chooses runs. Its expected output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TDuo = record
    S: string;
    class operator Add(const A, B: TDuo): TDuo;
    class operator Equal(const A, B: TDuo): Boolean;
    class operator LessThan(const A, B: TDuo): Boolean;
    class operator Implicit(const S: string): TDuo;
  end;

  TNum = record
    S: string;
    class operator Subtract(const A: TNum; B: Double): TNum;
    class operator Subtract(const A, B: TNum): TNum;
    class operator Add(A, B: TNum): TNum;
    class operator Implicit(I: Integer): TNum;
    class operator Implicit(const S: string): TNum;
  end;

  TWide = record
    S: string;
    class operator Multiply(const A, B: TWide): TWide;
    class operator Implicit(W: Word): TWide;
    class operator Implicit(X: Double): TWide;
  end;

  TTrio = record
    T: string;
    class operator Implicit(const S: string): TTrio;
  end;

  TPair = record
    S: string;
    class operator Add(const A: TPair; const B: TTrio): TPair;
    class operator Subtract(const A, B: TPair): TPair;
    class operator Implicit(const T: TTrio): TPair;
  end;

  TQuad = record
    Q: string;
    class operator Implicit(const Q: TQuad): TPair;
  end;

  TLow = record
    L: string;
    class operator Implicit(const S: string): TLow;
  end;

  THigh = record
    H: string;
    class operator Implicit(const S: string): THigh;
    class operator Implicit(const H: THigh): TLow;
    class operator Add(const A: THigh; const B: TLow): THigh;
    class operator Add(const A, B: THigh): THigh;
  end;

  TOne = record
    S: string;
    class operator Subtract(const A, B: TOne): TOne;
    class operator Implicit(I: Integer): TOne;
  end;

  TBox<T> = record
    V: T;
    class operator Add(const A, B: TBox<T>): TBox<T>;
    class operator Equal(const A, B: TBox<T>): Boolean;
    class operator Implicit(const X: T): TBox<T>;
    function Plus(const X: T): TBox<T>;
  end;

  TKept = record
    S: string;
    class operator Initialize(out K: TKept);
    class operator Finalize(var K: TKept);
    class operator Add(const A, B: TKept): TKept;
    class operator Equal(const A, B: TKept): Boolean;
    class operator Implicit(const S: string): TKept;
  end;

class operator TDuo.Add(const A, B: TDuo): TDuo;
begin
  WriteLn('  Add(', A.S, ', ', B.S, ')');
  Result.S := A.S + B.S;
end;

class operator TDuo.Equal(const A, B: TDuo): Boolean;
begin
  WriteLn('  Equal(', A.S, ', ', B.S, ')');
  Result := A.S = B.S;
end;

class operator TDuo.LessThan(const A, B: TDuo): Boolean;
begin
  WriteLn('  LessThan(', A.S, ', ', B.S, ')');
  Result := A.S < B.S;
end;

class operator TDuo.Implicit(const S: string): TDuo;
begin
  WriteLn('  Implicit(', S, ')');
  Result.S := '<' + S + '>';
end;

class operator TNum.Subtract(const A: TNum; B: Double): TNum;
begin
  WriteLn('  Subtract(TNum; Double) ', A.S, ' ', FloatToStr(B));
  Result.S := A.S + '-' + FloatToStr(B);
end;

class operator TNum.Subtract(const A, B: TNum): TNum;
begin
  WriteLn('  Subtract(TNum, TNum) ', A.S, ' ', B.S);
  Result.S := A.S + '-' + B.S;
end;

class operator TNum.Add(A, B: TNum): TNum;
begin
  WriteLn('  Add(TNum, TNum) ', A.S, ' ', B.S);
  Result.S := A.S + '+' + B.S;
end;

class operator TNum.Implicit(I: Integer): TNum;
begin
  WriteLn('  Implicit(Integer) ', I);
  Result.S := '#' + IntToStr(I);
end;

class operator TNum.Implicit(const S: string): TNum;
begin
  WriteLn('  Implicit(string) ', S);
  Result.S := '"' + S + '"';
end;

class operator TWide.Multiply(const A, B: TWide): TWide;
begin
  WriteLn('  Multiply ', A.S, ' ', B.S);
  Result.S := A.S + '*' + B.S;
end;

class operator TWide.Implicit(W: Word): TWide;
begin
  WriteLn('  Implicit(Word) ', W);
  Result.S := 'w' + IntToStr(W);
end;

class operator TWide.Implicit(X: Double): TWide;
begin
  WriteLn('  Implicit(Double) ', FloatToStr(X));
  Result.S := 'x' + FloatToStr(X);
end;

class operator TTrio.Implicit(const S: string): TTrio;
begin
  WriteLn('  TTrio.Implicit(string) ', S);
  Result.T := '{' + S + '}';
end;

class operator TPair.Add(const A: TPair; const B: TTrio): TPair;
begin
  WriteLn('  Add(TPair, TTrio) ', A.S, ' ', B.T);
  Result.S := A.S + B.T;
end;

class operator TPair.Subtract(const A, B: TPair): TPair;
begin
  WriteLn('  Subtract(TPair, TPair) ', A.S, ' ', B.S);
  Result.S := A.S + '-' + B.S;
end;

class operator TPair.Implicit(const T: TTrio): TPair;
begin
  WriteLn('  TPair.Implicit(TTrio) ', T.T);
  Result.S := '(' + T.T + ')';
end;

class operator TQuad.Implicit(const Q: TQuad): TPair;
begin
  WriteLn('  TQuad.Implicit(TQuad) ', Q.Q);
  Result.S := '|' + Q.Q + '|';
end;

class operator TLow.Implicit(const S: string): TLow;
begin
  WriteLn('  TLow.Implicit(string) ', S);
  Result.L := S;
end;

class operator THigh.Implicit(const S: string): THigh;
begin
  WriteLn('  THigh.Implicit(string) ', S);
  Result.H := S;
end;

class operator THigh.Implicit(const H: THigh): TLow;
begin
  WriteLn('  THigh.Implicit(THigh): TLow ', H.H);
  Result.L := H.H;
end;

class operator THigh.Add(const A: THigh; const B: TLow): THigh;
begin
  WriteLn('  Add(THigh, TLow) ', A.H, ' ', B.L);
  Result.H := A.H + B.L;
end;

class operator THigh.Add(const A, B: THigh): THigh;
begin
  WriteLn('  Add(THigh, THigh) ', A.H, ' ', B.H);
  Result.H := A.H + B.H;
end;

class operator TOne.Subtract(const A, B: TOne): TOne;
begin
  WriteLn('  TOne.Subtract ', A.S, ' ', B.S);
  Result.S := A.S + '-' + B.S;
end;

class operator TOne.Implicit(I: Integer): TOne;
begin
  WriteLn('  TOne.Implicit(Integer) ', I);
  Result.S := IntToStr(I);
end;

class operator TBox<T>.Add(const A, B: TBox<T>): TBox<T>;
begin
  WriteLn('  TBox.Add');
  Result := A;
end;

class operator TBox<T>.Equal(const A, B: TBox<T>): Boolean;
begin
  WriteLn('  TBox.Equal');
  Result := True;
end;

class operator TBox<T>.Implicit(const X: T): TBox<T>;
begin
  WriteLn('  TBox.Implicit');
  Result.V := X;
end;

function TBox<T>.Plus(const X: T): TBox<T>;
begin
  Result := Self + X;
end;

class operator TKept.Initialize(out K: TKept);
begin
  K.S := '';
end;

class operator TKept.Finalize(var K: TKept);
begin
  // Only a conversion's value, which starts with '<', so that a result's temporary is left out.
  if (K.S <> '') and (K.S[1] = '<') then WriteLn('  released ', K.S);
end;

class operator TKept.Add(const A, B: TKept): TKept;
begin
  WriteLn('  TKept.Add ', A.S, ' ', B.S);
  Result.S := '(' + A.S + B.S + ')';
end;

class operator TKept.Equal(const A, B: TKept): Boolean;
begin
  WriteLn('  TKept.Equal ', A.S, ' ', B.S);
  Result := A.S = B.S;
end;

class operator TKept.Implicit(const S: string): TKept;
begin
  WriteLn('  TKept.Implicit ', S);
  Result.S := '<' + S + '>';
end;

procedure TakeA(const B: TLow); overload;
begin
  WriteLn('  TakeA(TLow) ', B.L);
end;

procedure TakeA(const B: THigh); overload;
begin
  WriteLn('  TakeA(THigh) ', B.H);
end;

const
  K = 'k';

function F(const X: string): string;
begin
  WriteLn('  F(', X, ')');
  Result := X + X;
end;

procedure Strings;
var
  D, E: TDuo;
  S: string;
begin
  WriteLn('-- TDuo: a literal, a variable, a constant and a function''s result on each side');
  D.S := 'd';
  S := 's';
  E := D + 'w';
  WriteLn(E.S);
  E := 'w' + D;
  WriteLn(E.S);
  E := D + S;
  WriteLn(E.S);
  E := S + D;
  WriteLn(E.S);
  E := D + K;
  WriteLn(E.S);
  E := K + D;
  WriteLn(E.S);
  E := D + F('f');
  WriteLn(E.S);
  E := F('g') + D;
  WriteLn(E.S);
  E := F('a') + D + F('b');
  WriteLn(E.S);
  WriteLn((D + 'x').S);
  WriteLn('-- TDuo: comparisons');
  if D = 'w' then WriteLn('equal') else WriteLn('not equal');
  if '<d>' = D then WriteLn('equal') else WriteLn('not equal');
  WriteLn(D < S);
end;

procedure Numbers;
var
  N, M: TNum;
  W, X: TWide;
  I: Integer;
  B: Byte;
  V: Variant;
  O: TOne;
begin
  WriteLn('-- TNum: the language''s conversions before an Implicit');
  N.S := 'n';
  I := 3;
  B := 4;
  V := 2.5;
  M := N - 5;
  WriteLn(M.S);
  M := N - I;
  WriteLn(M.S);
  M := N - B;
  WriteLn(M.S);
  M := 5 - N;
  WriteLn(M.S);
  M := 'q' - N;
  WriteLn(M.S);
  M := N - V;
  WriteLn(M.S);
  M := N + 7;
  WriteLn(M.S);
  M := 'p' + N;
  WriteLn(M.S);
  WriteLn('-- TWide: an operand to the Implicit that takes it best');
  W.S := 'w';
  X := W * B;
  WriteLn(X.S);
  X := W * I;
  WriteLn(X.S);
  X := W * 5;
  WriteLn(X.S);
  X := 2.5 * W;
  WriteLn(X.S);
  WriteLn('-- TOne: a Variant through its one Implicit');
  O.S := 'o';
  V := 6;
  O := O - V;
  WriteLn(O.S);
end;

procedure Records;
var
  P, R: TPair;
  T: TTrio;
  Q: TQuad;
  H, G: THigh;
begin
  WriteLn('-- TPair: another record''s operand, by its Implicit or the other''s');
  P.S := 'p';
  T.T := 't';
  Q.Q := 'q';
  R := P + 'w';
  WriteLn(R.S);
  R := P + T;
  WriteLn(R.S);
  R := P - T;
  WriteLn(R.S);
  R := T - P;
  WriteLn(R.S);
  R := P - Q;
  WriteLn(R.S);
  R := Q - P;
  WriteLn(R.S);
  WriteLn('-- THigh: of two records taking a string, the one that converts to the other');
  H.H := 'h';
  G := H + 'w';
  WriteLn(G.H);
  TakeA('w');
end;

procedure Generics;
var
  B, C: TBox<Integer>;
  BS: TBox<string>;
  I: Integer;
begin
  WriteLn('-- TBox<T>: an instance''s and the generic body''s');
  B.V := 3;
  I := 4;
  C := B + 5;
  WriteLn(C.V);
  C := 5 + B;
  WriteLn(C.V);
  C := B + I;
  WriteLn(C.V);
  WriteLn(B = 3);
  WriteLn(3 = B);
  C := B.Plus(6);
  WriteLn(C.V);
  BS.V := 's';
  BS := BS + 'w';
  WriteLn(BS.V);
  BS := BS.Plus('x');
  WriteLn(BS.V);
end;

procedure Released;
var
  D, E: TKept;
begin
  WriteLn('-- TKept: the conversions'' values released');
  D.S := 'd';
  E := D + 'w';
  WriteLn('after ', E.S);
  E := 'a' + D + 'b';
  WriteLn('after ', E.S);
  if D = 'd' then WriteLn('equal') else WriteLn('not equal');
  WriteLn('end of the statements');
end;

begin
  try
    Strings;
    Numbers;
    Records;
    Generics;
    Released;
  except
    on X: Exception do WriteLn(X.ClassName, ': ', X.Message);
  end;
end.

(* Output:
-- TDuo: a literal, a variable, a constant and a function's result on each side
  Implicit(w)
  Add(d, <w>)
d<w>
  Implicit(w)
  Add(<w>, d)
<w>d
  Implicit(s)
  Add(d, <s>)
d<s>
  Implicit(s)
  Add(<s>, d)
<s>d
  Implicit(k)
  Add(d, <k>)
d<k>
  Implicit(k)
  Add(<k>, d)
<k>d
  F(f)
  Implicit(ff)
  Add(d, <ff>)
d<ff>
  F(g)
  Implicit(gg)
  Add(<gg>, d)
<gg>d
  F(a)
  Implicit(aa)
  Add(<aa>, d)
  F(b)
  Implicit(bb)
  Add(<aa>d, <bb>)
<aa>d<bb>
  Implicit(x)
  Add(d, <x>)
d<x>
-- TDuo: comparisons
  Implicit(w)
  Equal(d, <w>)
not equal
  Implicit(<d>)
  Equal(<<d>>, d)
not equal
  Implicit(s)
  LessThan(d, <s>)
FALSE
-- TNum: the language's conversions before an Implicit
  Subtract(TNum; Double) n 5
n-5
  Subtract(TNum; Double) n 3
n-3
  Subtract(TNum; Double) n 4
n-4
  Implicit(Integer) 5
  Subtract(TNum, TNum) #5 n
#5-n
  Implicit(string) q
  Subtract(TNum, TNum) "q" n
"q"-n
  Subtract(TNum; Double) n 2.5
n-2.5
  Implicit(Integer) 7
  Add(TNum, TNum) n #7
n+#7
  Implicit(string) p
  Add(TNum, TNum) "p" n
"p"+n
-- TWide: an operand to the Implicit that takes it best
  Implicit(Word) 4
  Multiply w w4
w*w4
  Implicit(Double) 3
  Multiply w x3
w*x3
  Implicit(Word) 5
  Multiply w w5
w*w5
  Implicit(Double) 2.5
  Multiply x2.5 w
x2.5*w
-- TOne: a Variant through its one Implicit
  TOne.Implicit(Integer) 6
  TOne.Subtract o 6
o-6
-- TPair: another record's operand, by its Implicit or the other's
  TTrio.Implicit(string) w
  Add(TPair, TTrio) p {w}
p{w}
  Add(TPair, TTrio) p t
pt
  TPair.Implicit(TTrio) t
  Subtract(TPair, TPair) p (t)
p-(t)
  TPair.Implicit(TTrio) t
  Subtract(TPair, TPair) (t) p
(t)-p
  TQuad.Implicit(TQuad) q
  Subtract(TPair, TPair) p |q|
p-|q|
  TQuad.Implicit(TQuad) q
  Subtract(TPair, TPair) |q| p
|q|-p
-- THigh: of two records taking a string, the one that converts to the other
  THigh.Implicit(string) w
  Add(THigh, THigh) h w
hw
  THigh.Implicit(string) w
  TakeA(THigh) w
-- TBox<T>: an instance's and the generic body's
  TBox.Implicit
  TBox.Add
3
  TBox.Implicit
  TBox.Add
5
  TBox.Implicit
  TBox.Add
3
  TBox.Implicit
  TBox.Equal
TRUE
  TBox.Implicit
  TBox.Equal
TRUE
  TBox.Implicit
  TBox.Add
3
  TBox.Implicit
  TBox.Add
s
  TBox.Implicit
  TBox.Add
s
-- TKept: the conversions' values released
  TKept.Implicit w
  TKept.Add d <w>
  released <w>
after (d<w>)
  TKept.Implicit a
  TKept.Add <a> d
  TKept.Implicit b
  TKept.Add (<a>d) <b>
  released <b>
  released <a>
after ((<a>d)<b>)
  TKept.Implicit d
  TKept.Equal d <d>
  released <d>
not equal
end of the statements
*)

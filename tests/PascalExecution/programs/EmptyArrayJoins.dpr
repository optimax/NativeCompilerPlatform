program EmptyArrayJoins;
{ A dynamic array joined with an empty one, as dcc64 37.0 joins it (TO-DO-PAS "Native Pascal: A Dynamic Array Joined
  With an Empty One Returned Itself", its probes): + of two dynamic arrays, the one that is not empty itself (A + E,
  E + A, A + [], [] + A, A + D of a length set to 0, Pass(A) + E, TInts(A) + E), shared after it; a chain of + and the
  Concat calls in it joined in one, a new array of three or more operands, through parentheses too ((A + E) + E,
  A + (E + E), Concat(A, E) + E, Concat(A + E, E), E + Concat(A, E)), the operands' own two where they are two ((A + E),
  Concat(A + E), E + Concat(A)); a join of bracketed lists alone one operand ([] + [] + A), others each one (A + [] + [],
  [] + A + []); arrays of strings, typed constants and initialized variables of joined lists too. Written for these
  checks. }
{$APPTYPE CONSOLE}

type
  TInts = array of Integer;

const
  C1: TInts = [1] + [2, 3];

var
  A, E, C, D: TInts;
  S, T: TArray<string>;
  V: TInts = [4] + [5];

procedure Report(const Name: string; const X, Y: TInts);
begin
  Writeln(Name, ' same=', Pointer(X) = Pointer(Y), ' len=', Length(X));
end;

function Pass(const X: TInts): TInts;
begin
  Result := X;
end;

begin
  Writeln(Length(C1), ' ', C1[0], C1[1], C1[2]);
  Writeln(Length(V), ' ', V[0], V[1]);
  A := [1, 2, 3];
  E := nil;
  C := A + E;
  Report('A+E', C, A);
  C := E + A;
  Report('E+A', C, A);
  C := A + [];
  Report('A+[]', C, A);
  C := [] + A;
  Report('[]+A', C, A);
  C := A + E + E;
  Report('A+E+E', C, A);
  C := E + A + E;
  Report('E+A+E', C, A);
  C := Concat(A, E);
  Report('Concat(A,E)', C, A);
  C := Concat(E, A);
  Report('Concat(E,A)', C, A);
  C := Concat(A, E, E);
  Report('Concat(A,E,E)', C, A);
  C := Concat(A, []);
  Report('Concat(A,[])', C, A);
  C := Concat(A);
  Report('Concat(A)', C, A);
  C := E + E;
  Report('E+E', C, E);
  C := A + A;
  Report('A+A', C, A);
  SetLength(D, 0);
  C := A + D;
  Report('A+D', C, A);
  C := (A + E) + E;
  Report('(A+E)+E', C, A);
  C := A + (E + E);
  Report('A+(E+E)', C, A);
  C := (A + E);
  Report('(A+E)', C, A);
  C := Concat(A, E) + E;
  Report('Concat(A,E)+E', C, A);
  C := Pass(A + E);
  Report('Pass(A+E)', C, A);
  C := A + [] + [];
  Report('A+[]+[]', C, A);
  C := [] + [] + A;
  Report('[]+[]+A', C, A);
  C := [] + A + [];
  Report('[]+A+[]', C, A);
  C := E + E + E;
  Report('E+E+E', C, E);
  C := Pass(A) + E;
  Report('Pass(A)+E', C, A);
  C := Concat(A + E, E);
  Report('Concat(A+E,E)', C, A);
  C := Concat(Concat(A, E), E);
  Report('Concat(Concat(A,E),E)', C, A);
  C := Concat(A + E);
  Report('Concat(A+E)', C, A);
  C := E + Concat(A, E);
  Report('E+Concat(A,E)', C, A);
  C := E + Concat(A);
  Report('E+Concat(A)', C, A);
  C := Copy(A) + E;
  Report('Copy(A)+E', C, A);
  C := TInts(A) + E;
  Report('TInts(A)+E', C, A);
  C := A + E;
  C := C + E;
  Report('C+E', C, A);
  C := A + E;
  C[0] := 99;
  Writeln('A[0]=', A[0]);
  S := ['x', 'y'];
  T := S + [];
  Writeln('S+[] same=', Pointer(T) = Pointer(S));
  T := nil;
  T := T + S;
  Writeln('nil+S same=', Pointer(T) = Pointer(S));
  A := [5];
  C := A + E;
  A := nil;
  Writeln(Length(C), ' ', C[0]);
end.

(* Output:
3 123
2 45
A+E same=TRUE len=3
E+A same=TRUE len=3
A+[] same=TRUE len=3
[]+A same=TRUE len=3
A+E+E same=FALSE len=3
E+A+E same=FALSE len=3
Concat(A,E) same=TRUE len=3
Concat(E,A) same=TRUE len=3
Concat(A,E,E) same=FALSE len=3
Concat(A,[]) same=TRUE len=3
Concat(A) same=TRUE len=3
E+E same=TRUE len=0
A+A same=FALSE len=6
A+D same=TRUE len=3
(A+E)+E same=FALSE len=3
A+(E+E) same=FALSE len=3
(A+E) same=TRUE len=3
Concat(A,E)+E same=FALSE len=3
Pass(A+E) same=TRUE len=3
A+[]+[] same=FALSE len=3
[]+[]+A same=TRUE len=3
[]+A+[] same=FALSE len=3
E+E+E same=TRUE len=0
Pass(A)+E same=TRUE len=3
Concat(A+E,E) same=FALSE len=3
Concat(Concat(A,E),E) same=FALSE len=3
Concat(A+E) same=TRUE len=3
E+Concat(A,E) same=FALSE len=3
E+Concat(A) same=TRUE len=3
Copy(A)+E same=FALSE len=3
TInts(A)+E same=TRUE len=3
C+E same=TRUE len=3
A[0]=99
S+[] same=TRUE
nil+S same=TRUE
1 5
*)

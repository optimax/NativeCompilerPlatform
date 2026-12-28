program ConcatArrayErrors;

{ Concat of dynamic arrays, of the first argument's type, or of the first later one's after a bracketed list, as dcc64
  37.0 types it (TO-DO-PAS "Native Pascal: Concat of Dynamic Arrays"): E2010 'string' and 'TInts' for its result given
  to a string, 'TInts' and 'TArray<Integer>' for another named type's array, 'string' and 'TInts' for a string beside
  it, 'Integer' and 'Char' for a bracketed list's element of another type; E2008 for a number, a character, nil, and two
  arrays of no name; E2008 for a bracketed list beside a string. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TInts = array of Integer;
  TInts2 = array of Integer;

var
  A, B: TInts;
  A2: TInts2;
  D: array of Integer;
  D1: array of Integer;
  D2: array of Integer;
  T: TArray<Integer>;
  SA: TArray<string>;
  S: string;
  I: Integer;

begin
  A := Concat(A, B);
  A := Concat(A, [1, 2]);
  A := Concat([1], A, B);
  S := Concat(A, B);
  I := Concat(A, B);
  S := Concat(D, D);
  S := Concat(T, T);
  S := Concat(A, [1]);
  S := Concat([1], A);
  A := Concat(A, T);
  A := Concat(A, A2);
  A := Concat(A, D);
  A := Concat(A, SA);
  A := Concat(A, 5);
  A := Concat(A, 'x');
  A := Concat(A, S);
  A := Concat(A, nil);
  T := Concat(A, A);
  D := Concat(A, A);
  A := Concat(T, T);
  A := Concat(A, ['x']);
  A := Concat(A, [1, 'x']);
  A := Concat(A, 'xy');
  D1 := Concat(D1, D2);
  A := Concat(A, A, 5);
  A := Concat(A, 5, 'x');
  S := Concat('x', [1]);
end.

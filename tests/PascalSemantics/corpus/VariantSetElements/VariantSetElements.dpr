program VariantSetElements;

{ A Variant, a real, a string, a pointer or nil as a bracketed list's element, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: A Variant as a Set Element"): a first element of a type that is no ordinal, a range's bound too, E2001;
  a later one, or one of an ordinal type the first's is not compatible with, E2010 naming the first's type as a list's
  (an integer type's 'Integer') and its own, in, an assignment, an operator, a typecast and a set parameter alike; a
  Char before in a list in error whose first element is a character still W1050; a list given to an open array or
  inserted in a dynamic array no set; the set after a Variant's in not checked, E2015 at the in alone. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TSub = 1..10;
  TS = set of Byte;
  TCS = set of TColor;

procedure TakeSet(S: TS);
begin
end;

procedure TakeCS(S: TCS);
begin
end;

procedure TakeOpen(const A: array of Variant);
begin
end;

procedure TakeConst(const A: array of const);
begin
end;

var
  V: Variant;
  O: OleVariant;
  I, X: Integer;
  S: TS;
  CS: TCS;
  B: Boolean;
  C: Char;
  A: AnsiChar;
  Bt: Byte;
  W: Word;
  Sub: TSub;
  E: TColor;
  R: Double;
  Cu: Currency;
  Str: string;
  P: Pointer;
  DA: array of Variant;
  SA: array of string;
begin
  B := I in [V];
  S := [V];
  B := I in [1, V];
  B := I in [V, 1];
  B := I in [I, V];
  S := [1, V];
  S := [V..5];
  S := [1..V];
  S := S + [V];
  S := [V] + S;
  B := [V] = S;
  B := I in [O];
  S := [V, O];
  CS := [Red, V];
  B := E in [E, V];
  B := (I in [V]) and (I in [1, V]);
  B := not (I in [V]);
  B := I in [(V)];
  B := I in [V + 1];
  B := I in [Integer(V)];
  S := TS([V]);
  B := I in [R];
  B := I in [1, R];
  B := I in [Str];
  B := I in [1, Str];
  B := I in [P];
  B := I in [1, P];
  B := I in [1, 1.5];
  B := I in [1.5];
  B := I in [1, 'abc'];
  B := I in [nil];
  B := I in [1, nil];
  S := [Bt, C];
  S := [W, E];
  S := [Sub, C];
  S := [C, Bt];
  S := [E, Sub];
  S := [Sub, R];
  S := [W, V];
  S := [I, Cu];
  S := [I, Bt, V];
  S := [I..R];
  S := [C..V];
  B := C in ['a', V];
  B := C in [C, V];
  B := C in [A, V];
  B := C in ['a', 1];
  B := C in ['a', 1.5];
  B := C in ['a', I];
  B := C in ['a', V] + [I];
  B := C in [1, V];
  B := C in [V];
  B := A in ['a', V];
  B := I in ['a', V];
  TakeSet([V]);
  TakeSet([1, V]);
  TakeSet([1, 'a']);
  TakeSet(['a', 1]);
  TakeSet([1.5]);
  TakeSet([1, R]);
  TakeSet(['a']);
  TakeSet([1..V]);
  TakeCS([Red, V]);
  TakeCS([E, 1]);
  TakeOpen([V]);
  TakeConst([V, 1]);
  DA := [V, 1];
  DA := DA + [V];
  Insert([V], DA, 0);
  Insert(['abc', 'd'], SA, 0);
  for X in [V..2] do ;
  for X in [1..V] do ;
  B := V in [V];
  B := V in [1, V];
  B := V in [1.5];
  B := V in ['a', 1];
  B := V in [R,       1, 2, 3, 4, 5];
  B := V in [1, 2] + [V];
  B := V in [Missing];
end.

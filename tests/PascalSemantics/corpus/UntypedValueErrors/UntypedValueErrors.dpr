program UntypedValueErrors;
{ An untyped parameter's value where a value of a type is wanted (TO-DO-PAS "Native Pascal: An Untyped Parameter's Other
  Uses Refused by the Binder, as dcc64"; the Language Reference's section 16, item 249, removed), as dcc64 37.0 reports
  it, naming it as it names a procedure's call, 'procedure, untyped pointer or untyped parameter': assigned, beside an
  operator, as a condition, a case's selector, a for loop's bound, with's record and raise's object, given to parameters
  of types and in bracketed lists, as a statement, called, a member's, an element's and a pointer's target, written to;
  a const one's and an out one's, in a nested routine, in a routine that is called and in ones that are not; spread over
  lines, each error on its line. A typecast of one, its address and an untyped parameter's argument are taken. Written
  for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TRec = record
    F: Integer;
  end;

  TEn = (e1, e2);
  TSet = set of 0..31;
  TDyn = array of Integer;

var
  I: Integer;
  S: string;
  B: Boolean;
  P: Pointer;
  O: TObject;
  V: Variant;
  E: TEn;
  R: TRec;
  ST: TSet;

procedure TakeInt(A: Integer); begin end;
procedure TakeVarInt(var A: Integer); begin end;
procedure TakeOutInt(out A: Integer); begin end;
procedure TakeRec(A: TRec); begin end;
procedure TakeVarRec(var A: TRec); begin end;
procedure TakeOpen(const A: array of Integer); begin end;
procedure TakeVarOpen(var A: array of Integer); begin end;
procedure TakeConsts(const A: array of const); begin end;
procedure TakeDyn(A: TDyn); begin end;
procedure TakeSet(A: TSet); begin end;
procedure TakeVariant(A: Variant); begin end;
procedure TakeUntyped(var A); begin end;
procedure TakeConstUntyped(const A); begin end;

procedure Assigned(var X);
begin
  S := X;
  I := X;
  V := X;
  E := X;
  R := X;
  ST := [X];
  I := (X);
  X := 1;
  X := X;
  X := (X);
  X := 12345678901234;
end;

procedure Operators(var X);
begin
  B := X = 1;
  B := X = X;
  B := 1 = X;
  B := X <> 0;
  B := X > 1;
  I := X + 1;
  I := 1 + X;
  I := X * 2;
  I := X div 2;
  I := X shl 1;
  I := -X;
  B := not X;
  B := X and True;
  B := X in [1];
  S := 'a' + X;
  B := X is TObject;
  O := X as TObject;
  B := (X) = 1;
  I := Integer(X) + X;
end;

procedure Statements(var X);
var
  J: Integer;
begin
  if X then ;
  while X do ;
  if (X) then ;
  case X of
    1: ;
  end;
  for J := X to 2 do ;
  with X do ;
  raise X;
  X;
  (X);
  I := X.F;
  I := X[0];
  P := X^;
end;

procedure Called(var X);
begin
  X();
end;

procedure Arguments(var X);
begin
  TakeInt(X);
  TakeVarInt(X);
  TakeOutInt(X);
  TakeRec(X);
  TakeVarRec(X);
  TakeOpen(X);
  TakeVarOpen(X);
  TakeOpen([1, X]);
  TakeConsts(X);
  TakeConsts([X]);
  TakeDyn(X);
  TakeDyn([X]);
  TakeSet([X]);
  TakeVariant(X);
  TakeInt((X));
  TakeUntyped((X));
end;

procedure Taken(var X);
begin
  TakeUntyped(X);
  TakeConstUntyped(X);
  TakeConstUntyped((X));
  I := Integer(X);
  P := Pointer(X);
  P := @X;
  R := TRec(X);
  Integer(X) := 1;
end;

procedure ConstUses(const X);
begin
  X := 1;
  I := X;
  B := X = 1;
  TakeVarInt(X);
end;

procedure OutUses(out X);
begin
  X := 1;
  I := X;
  B := X <> 0;
end;

procedure Outer(var X);

  procedure Inner;
  begin
    I := X;
    B := X = 1;
  end;

begin
  Inner;
end;

procedure Spread(var X);
begin
  S
    :=
    X
    ;
  X
    :=
    1
    ;
  S := Concat(
    X
    ,
    S
    )
    ;
  TakeConsts(
    [
    X
    ]
    )
    ;
  B := X
    is
    TObject
    ;
  I := X
    .
    F
    ;
  I := X
    [
    0
    ]
    ;
  P := X
    ^
    ;
end;

var
  N: Integer;
begin
  Operators(N);
  Taken(N);
  Outer(N);
end.

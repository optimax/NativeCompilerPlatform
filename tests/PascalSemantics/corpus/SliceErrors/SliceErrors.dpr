program SliceErrors;

{ Slice as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2193 for Slice()"): only named bare as an argument given to an
  open array parameter. Anywhere else E2193 at its name, its arguments not read: Slice() and Slice(A) as statements,
  assigned, written, in an expression or a condition, given to a static array's parameter, System.Slice, Slice named
  without parentheses; a third argument also wants its ')' at the comma before it (E2029, which the flood control leaves
  out beside the E2193), after which dcc64 reads on up to the next end. Given to an open array: Slice() E2029 "Expression
  expected", Slice(A) E2035, an argument in error alone, a third argument E2029 "')' expected" and the skip, Slice named
  without parentheses "'(' expected"; and Slice(A, 2) given to a const and a var open array, and of an open array
  parameter, taken. Its arguments' errors given to an open array are the corpus's SliceArgumentErrors. }

{$APPTYPE CONSOLE}

type
  TA = array[0..4] of Integer;

var
  A: TA;
  I: Integer;

procedure Take(const X: array of Integer);
begin
end;

procedure TakeVar(var X: array of Integer);
begin
end;

procedure TakeStatic(const X: TA);
begin
end;

procedure Taken(const X: array of Integer);
begin
  Take(Slice(A, 2));
  TakeVar(Slice(A, I));
  Take(Slice(X, 1));
end;

procedure EmptyStatement;
begin
  Slice();
  WriteLn(Missing1);
end;

procedure Statements;
begin
  Slice(A);
  Slice(A, 2);
  Slice(Nope, 2);
  Slice(A, Nope);
  Slice(I, 'x');
  WriteLn(Missing2);
end;

procedure Values;
begin
  I := Slice();
  I := Slice(A);
  I := Slice(
    A, 2);
  I := Length(Slice(A, 2));
  I := Slice(A, 2) + 1;
  WriteLn(Slice());
  WriteLn(Slice(A, 2));
  if Slice() = 0 then;
  TakeStatic(Slice(A, 2));
  Take(System.Slice(A, 2));
  System.Slice(A, 2);
  WriteLn(Missing3);
end;

procedure Named;
begin
  I := Slice;
  Slice;
  Take(Slice);
  WriteLn(Missing4);
end;

procedure ThirdStatement;
begin
  Slice(A, 2, 3);
  WriteLn(Missing5);
end;

procedure GivenEmpty;
begin
  Take(Slice());
  Take(Slice(A));
  Take(Slice(Nope2));
  WriteLn(Missing6);
end;

procedure GivenThird;
begin
  Take(Slice(A, 2, 3));
  WriteLn(Missing7);
end;

procedure GivenFourth;
begin
  Take(Slice(A, 2, 3, 4));
end;

begin
end.

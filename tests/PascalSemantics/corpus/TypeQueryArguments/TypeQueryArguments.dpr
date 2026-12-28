program TypeQueryArguments;
{ What dcc64 37.0 reports of the arguments of Default, IsManagedType, HasWeakRef and GetTypeKind (TO-DO-PAS "Native
  Pascal: Default of a Value and IsManagedType of a Variable, as dcc64"; tests\PascalExecution' TypeQueriesOfValues):
  IsManagedType, HasWeakRef and GetTypeKind of a value taken, of its type, reading nothing of it, so that a variable
  named only there is H2164 and a value only they read H2077, but the operand of a typecast to a long string or an
  interface type (string(P), IInterface(Q)), which dcc64 reads; Default of a value, not a type's name (a variable, a
  field, an element, a dereference, an untyped parameter's value, a constant, a parenthesized value, a negation, a
  function's name or call, a typecast) E2537 at it; a binary operation as the argument of any of the four E2029 at its
  first operator, the rest of the block not read, as dcc64 parses a type's name or a factor there. Written for these
  checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TPlain = record
    V: Integer;
  end;

function One: Integer;
begin
  Result := 1;
end;

procedure Queries;
var
  I: Integer;
  N: Integer;
  R: TPlain;
  P: Pointer;
  Q: Pointer;
  B: Pointer;
begin
  I := 1;
  P := nil;
  Q := nil;
  B := nil;
  WriteLn(IsManagedType(I), IsManagedType(N), HasWeakRef(R.V), Ord(GetTypeKind(-I)));
  WriteLn(IsManagedType(string(P)), HasWeakRef(IInterface(Q)), IsManagedType(TObject(B)));
end;

procedure Defaults(var X; const Y);
var
  I: Integer;
  S: string;
  R: TPlain;
  P: ^Integer;
  A: array[0..1] of Integer;
begin
  I := Default(I);
  S := Default(S);
  R := Default(R);
  R.V := Default(R.V);
  P := nil;
  A[0] := Default(A[1]);
  R.V := Default(P^);
  I := Default(X);
  WriteLn(Default(Y));
  S := Default('abc');
  I := Default(5);
  S := Default((S));
  I := Default(-I);
  I := Default(One);
  I := Default(One());
  I := Default(Integer(I));
  I := Default(Integer);
  WriteLn(I, S, R.V, A[0]);
end;

procedure Factor;
var
  I: Integer;
begin
  I := 1;
  WriteLn(IsManagedType(I * 2 + 1));
  I := 'a';
end;

procedure DefaultFactor;
var
  I: Integer;
begin
  I := 1;
  I := Default(I + 1);
  Missing := 2;
end;

var
  J: Integer;
begin
  Defaults(J, J);
  Queries;
  Factor;
  DefaultFactor;
  J := 1;
  WriteLn(Ord(GetTypeKind(J shl 1)));
  J := 'a';
end.

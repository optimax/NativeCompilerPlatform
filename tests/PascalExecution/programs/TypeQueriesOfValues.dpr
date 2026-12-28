program TypeQueriesOfValues;
{ IsManagedType, HasWeakRef and GetTypeKind of a value, of its type, as dcc64 37.0 takes them (TO-DO-PAS "Native
  Pascal: Default of a Value and IsManagedType of a Variable, as dcc64"; tests\PascalSemantics' corpus
  TypeQueryArguments): of variables of each kind of type ([Weak] W's type its own, no weak reference), of a field, an
  element, a dereference, a constant, a literal, nil, a function's name and its call, a parenthesized value, an
  address, a negation and typecasts, none of them read or called; of an untyped parameter's value, of no type, False,
  False and tkUnknown, of a var, a const and an out one. Written for these checks; dcc64 37.0's output at -O0 and
  -O2. }

{$APPTYPE CONSOLE}

type
  TPlain = record
    V: Integer;
  end;
  TManaged = record
    S: string;
  end;
  IFoo = interface
  end;
  TColor = (cRed, cGreen);
  THolder = class
    F: string;
    G: Integer;
  end;

const
  K = 5;

function Text: string;
begin
  Result := 'x';
end;

procedure Untyped(var X; const Y; out Z);
begin
  WriteLn(IsManagedType(X), ' ', HasWeakRef(X), ' ', Ord(GetTypeKind(X)));
  WriteLn(IsManagedType(Y), ' ', HasWeakRef((Y)), ' ', Ord(GetTypeKind(Y)));
  WriteLn(IsManagedType(Z), ' ', HasWeakRef(Z), ' ', Ord(GetTypeKind(Z)));
end;

var
  I: Integer;
  S: string;
  R: TPlain;
  M: TManaged;
  F: IFoo;
  [Weak] W: IFoo;
  O: THolder;
  A: TArray<Integer>;
  V: Variant;
  D: Double;
  C: Char;
  E: TColor;
  P: ^string;
  Arr: array[0..2] of string;
begin
  I := 1;
  WriteLn(IsManagedType(I), ' ', HasWeakRef(I), ' ', Ord(GetTypeKind(I)));
  WriteLn(IsManagedType(S), ' ', HasWeakRef(S), ' ', Ord(GetTypeKind(S)));
  WriteLn(IsManagedType(R), ' ', HasWeakRef(R), ' ', Ord(GetTypeKind(R)));
  WriteLn(IsManagedType(M), ' ', HasWeakRef(M), ' ', Ord(GetTypeKind(M)));
  WriteLn(IsManagedType(F), ' ', HasWeakRef(F), ' ', Ord(GetTypeKind(F)));
  WriteLn(IsManagedType(W), ' ', HasWeakRef(W), ' ', Ord(GetTypeKind(W)));
  WriteLn(IsManagedType(O), ' ', HasWeakRef(O), ' ', Ord(GetTypeKind(O)));
  WriteLn(IsManagedType(A), ' ', HasWeakRef(A), ' ', Ord(GetTypeKind(A)));
  WriteLn(IsManagedType(V), ' ', HasWeakRef(V), ' ', Ord(GetTypeKind(V)));
  WriteLn(IsManagedType(D), ' ', HasWeakRef(D), ' ', Ord(GetTypeKind(D)));
  WriteLn(IsManagedType(C), ' ', HasWeakRef(C), ' ', Ord(GetTypeKind(C)));
  WriteLn(IsManagedType(E), ' ', HasWeakRef(E), ' ', Ord(GetTypeKind(E)));
  WriteLn(IsManagedType(R.V), ' ', IsManagedType(M.S), ' ', IsManagedType(O.F), ' ', IsManagedType(O.G));
  WriteLn(IsManagedType(P^), ' ', IsManagedType(Arr[1]), ' ', IsManagedType(Arr), ' ', IsManagedType(P));
  WriteLn(IsManagedType(K), ' ', IsManagedType('abc'), ' ', IsManagedType(5), ' ', IsManagedType(nil));
  WriteLn(IsManagedType(Text), ' ', IsManagedType(Text()), ' ', IsManagedType((S)), ' ', IsManagedType(@S));
  WriteLn(IsManagedType(-I), ' ', IsManagedType(string(P)), ' ', IsManagedType(IInterface(P)));
  WriteLn(IsManagedType(Byte(I)), ' ', HasWeakRef(Byte(I)), ' ', Ord(GetTypeKind(Byte(I))));
  WriteLn(Ord(GetTypeKind(Text)), ' ', Ord(GetTypeKind(-I)), ' ', Ord(GetTypeKind(Arr[0])), ' ', Ord(GetTypeKind(O.G)));
  Untyped(I, S, M);
  WriteLn(I);
end.

(* Output:
FALSE FALSE 1
TRUE FALSE 18
FALSE FALSE 14
TRUE FALSE 14
TRUE FALSE 15
TRUE FALSE 15
FALSE FALSE 7
TRUE FALSE 17
TRUE FALSE 12
FALSE FALSE 4
FALSE FALSE 9
FALSE FALSE 3
FALSE TRUE TRUE FALSE
TRUE TRUE TRUE FALSE
FALSE TRUE FALSE FALSE
TRUE TRUE TRUE FALSE
FALSE TRUE TRUE
FALSE FALSE 1
18 1 18 1
FALSE FALSE 0
FALSE FALSE 0
FALSE FALSE 0
1
*)

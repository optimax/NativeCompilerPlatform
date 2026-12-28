program GenericNestedTypesApart;

{$APPTYPE CONSOLE}

// An enumeration, a set and a subrange a generic record declares, each instance's its own type, as dcc64 37.0 tells them
// apart (TO-DO-PAS "Native Pascal: TypeInfo of a Generic Record's Own Enumeration, and Its Instances' Nested Types Told Apart,
// as dcc64"): E2010 between two instances' enumerations and sets, between an instance's and the definition's member named bare
// ('TDuo<T>.TKind'), and between an instance's set and another instance's member in brackets ('Set'), the sets named with
// their type arguments' units ('TDuo<System.Integer>.TKinds'); one instance's taken, and two instances' subranges of Integer
// assigned. dcc64's lines and messages. Written for these checks.

type
  TDuo<T> = record
  type
    TKind = (kA, kB, kC);
    TKinds = set of TKind;
    TSmall = 1..5;
  var
    A: T;
    K: TKind;
    S: TKinds;
    N: TSmall;
  end;

var
  M: TDuo<Integer>;
  N: TDuo<Byte>;
  X: TDuo<Integer>.TKind;
  Y: TDuo<Byte>.TKind;

begin
  M.K := kA;
  M.K := N.K;
  X := M.K;
  Y := M.K;
  M.S := N.S;
  M.S := [TDuo<Integer>.TKind.kA];
  M.S := [TDuo<Byte>.TKind.kA];
  M.N := N.N;
  WriteLn(Ord(M.K));
end.

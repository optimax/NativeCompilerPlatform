program VariantDynamicArrayAssigned;

{ A variant given to a dynamic array without a typecast, as dcc64 37.0 converts it, as TDyn(V) (TO-DO-PAS "Native Pascal:
  A Variant Given to a Dynamic Array Without a Typecast"): assigned (D := V, a TArray<Integer>, an anonymous array of
  Integer), given to a const and a value parameter, a generic one's too, and assigned to a function's Result; of strings,
  of two dimensions and of variants; a variant that is no array, Null and Unassigned EVariantInvalidArgError. dcc64 37.0
  prints the same. }
{$APPTYPE CONSOLE}
uses System.SysUtils, System.Variants;
type
  TDyn = array of Integer;
  TStrs = array of string;
  TDyn2 = array of array of Double;
  TVars = array of Variant;

procedure Show(const D: TDyn);
var
  I: Integer;
begin
  Write(Length(D), ':');
  for I := 0 to High(D) do Write(' ', D[I]);
  WriteLn;
end;

procedure ShowValue(D: TDyn);
begin
  Show(D);
end;

procedure ShowStrs(S: TStrs);
var
  I: Integer;
begin
  Write(Length(S), ':');
  for I := 0 to High(S) do Write(' ', S[I]);
  WriteLn;
end;

procedure ShowGeneric(const D: TArray<Integer>);
begin
  WriteLn('generic ', Length(D));
end;

function Make(const V: Variant): TDyn;
begin
  Result := V;
end;

var
  V, W: Variant;
  D: TDyn;
  S: TStrs;
  D2: TDyn2;
  G: TArray<Integer>;
  A: array of Integer;
  Vs: TVars;
begin
  V := VarArrayOf([1, 2, 3]);
  D := V;
  Show(D);
  Show(V);
  ShowValue(V);
  ShowGeneric(V);
  G := V;
  WriteLn('G ', Length(G), ' ', G[2]);
  A := V;
  WriteLn('A ', Length(A), ' ', A[0]);
  D := Make(V);
  Show(D);
  W := VarArrayOf(['a', 'bc']);
  S := W;
  ShowStrs(S);
  ShowStrs(W);
  V := VarArrayCreate([0, 1, 0, 1], varDouble);
  V[1, 1] := 2.5;
  D2 := V;
  WriteLn('D2 ', Length(D2), ' ', Length(D2[1]), ' ', D2[1][1]:0:1);
  Vs := W;
  WriteLn('Vs ', Length(Vs), ' ', Vs[1]);
  V := VarArrayOf([7, 8]);
  D := TDyn(V);
  Show(D);
  try
    V := 5;
    D := V;
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
  V := Null;
  try
    D := V;
    WriteLn('null ', Length(D));
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
  V := Unassigned;
  try
    D := V;
    WriteLn('unassigned ', Length(D));
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
3: 1 2 3
3: 1 2 3
3: 1 2 3
generic 3
G 3 3
A 3 1
3: 1 2 3
2: a bc
2: a bc
D2 2 2 2.5
Vs 2 bc
2: 7 8
EVariantInvalidArgError: Invalid argument
EVariantInvalidArgError: Invalid argument
EVariantInvalidArgError: Invalid argument
*)

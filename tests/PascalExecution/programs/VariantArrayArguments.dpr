program VariantArrayArguments;

{ The routines of variant arrays given a variant that is no array, or indexes and dimensions an array does not have, as
  dcc64 37.0 raises their errors (TO-DO-PAS "Native Pascal: V[I] of a Non-Array and a Date's Text as dcc64's"): V[I],
  V[I, J], V[I] := X, VarArrayGet, VarArrayPut, VarArrayLowBound, VarArrayHighBound and VarArrayRedim of an integer, a
  string, Empty or Null raise EVariantInvalidArgError, where VarArrayDimCount is 0; an array given another count of
  indexes than its dimensions, or an index beyond its bounds, raises EVariantBadIndexError, as does a dimension it does
  not have given to VarArrayLowBound or VarArrayHighBound. The output at the end is dcc64 37.0's. }

uses
  System.SysUtils, System.Variants;

var
  V, W: Variant;
  K: Integer;

procedure Report(const Title: string; E: Exception);
begin
  WriteLn(Title, ': ', E.ClassName, ': ', E.Message);
end;

procedure Probe(const Name: string; const X: Variant; Redim: Boolean);
begin
  WriteLn('== ', Name);
  V := X;
  try
    W := V[0];
    WriteLn('get ', VarToStr(W));
  except
    on E: Exception do Report('get', E);
  end;
  V := X;
  try
    V[0] := 1;
    WriteLn('put');
  except
    on E: Exception do Report('put', E);
  end;
  V := X;
  try
    W := V[0, 1];
    WriteLn('get two ', VarToStr(W));
  except
    on E: Exception do Report('get two', E);
  end;
  V := X;
  try
    V[0, 1] := 1;
    WriteLn('put two');
  except
    on E: Exception do Report('put two', E);
  end;
  V := X;
  try
    W := VarArrayGet(V, [0]);
    WriteLn('VarArrayGet ', VarToStr(W));
  except
    on E: Exception do Report('VarArrayGet', E);
  end;
  V := X;
  try
    VarArrayPut(V, 1, [0]);
    WriteLn('VarArrayPut');
  except
    on E: Exception do Report('VarArrayPut', E);
  end;
  V := X;
  WriteLn('VarArrayDimCount ', VarArrayDimCount(V));
  try
    K := VarArrayLowBound(V, 1);
    WriteLn('VarArrayLowBound ', K);
  except
    on E: Exception do Report('VarArrayLowBound', E);
  end;
  try
    K := VarArrayHighBound(V, 1);
    WriteLn('VarArrayHighBound ', K);
  except
    on E: Exception do Report('VarArrayHighBound', E);
  end;
  try
    K := VarArrayLowBound(V, 3);
    WriteLn('VarArrayLowBound of 3 ', K);
  except
    on E: Exception do Report('VarArrayLowBound of 3', E);
  end;
  try
    K := VarArrayHighBound(V, 0);
    WriteLn('VarArrayHighBound of 0 ', K);
  except
    on E: Exception do Report('VarArrayHighBound of 0', E);
  end;
  if Redim then
  begin
    V := X;
    try
      VarArrayRedim(V, 4);
      WriteLn('VarArrayRedim ', VarArrayHighBound(V, 1));
    except
      on E: Exception do Report('VarArrayRedim', E);
    end;
  end;
end;

begin
  Probe('integer', 5, True);
  Probe('string', 'abc', True);
  Probe('empty', Unassigned, True);
  Probe('null', Null, True);
  Probe('one dimension', VarArrayOf([7, 8]), True);
  Probe('two dimensions', VarArrayCreate([0, 1, 0, 1], varVariant), False);
  Probe('no elements', VarArrayCreate([0, -1], varInteger), True);
end.

(* Output:
== integer
get: EVariantInvalidArgError: Invalid argument
put: EVariantInvalidArgError: Invalid argument
get two: EVariantInvalidArgError: Invalid argument
put two: EVariantInvalidArgError: Invalid argument
VarArrayGet: EVariantInvalidArgError: Invalid argument
VarArrayPut: EVariantInvalidArgError: Invalid argument
VarArrayDimCount 0
VarArrayLowBound: EVariantInvalidArgError: Invalid argument
VarArrayHighBound: EVariantInvalidArgError: Invalid argument
VarArrayLowBound of 3: EVariantInvalidArgError: Invalid argument
VarArrayHighBound of 0: EVariantInvalidArgError: Invalid argument
VarArrayRedim: EVariantInvalidArgError: Invalid argument
== string
get: EVariantInvalidArgError: Invalid argument
put: EVariantInvalidArgError: Invalid argument
get two: EVariantInvalidArgError: Invalid argument
put two: EVariantInvalidArgError: Invalid argument
VarArrayGet: EVariantInvalidArgError: Invalid argument
VarArrayPut: EVariantInvalidArgError: Invalid argument
VarArrayDimCount 0
VarArrayLowBound: EVariantInvalidArgError: Invalid argument
VarArrayHighBound: EVariantInvalidArgError: Invalid argument
VarArrayLowBound of 3: EVariantInvalidArgError: Invalid argument
VarArrayHighBound of 0: EVariantInvalidArgError: Invalid argument
VarArrayRedim: EVariantInvalidArgError: Invalid argument
== empty
get: EVariantInvalidArgError: Invalid argument
put: EVariantInvalidArgError: Invalid argument
get two: EVariantInvalidArgError: Invalid argument
put two: EVariantInvalidArgError: Invalid argument
VarArrayGet: EVariantInvalidArgError: Invalid argument
VarArrayPut: EVariantInvalidArgError: Invalid argument
VarArrayDimCount 0
VarArrayLowBound: EVariantInvalidArgError: Invalid argument
VarArrayHighBound: EVariantInvalidArgError: Invalid argument
VarArrayLowBound of 3: EVariantInvalidArgError: Invalid argument
VarArrayHighBound of 0: EVariantInvalidArgError: Invalid argument
VarArrayRedim: EVariantInvalidArgError: Invalid argument
== null
get: EVariantInvalidArgError: Invalid argument
put: EVariantInvalidArgError: Invalid argument
get two: EVariantInvalidArgError: Invalid argument
put two: EVariantInvalidArgError: Invalid argument
VarArrayGet: EVariantInvalidArgError: Invalid argument
VarArrayPut: EVariantInvalidArgError: Invalid argument
VarArrayDimCount 0
VarArrayLowBound: EVariantInvalidArgError: Invalid argument
VarArrayHighBound: EVariantInvalidArgError: Invalid argument
VarArrayLowBound of 3: EVariantInvalidArgError: Invalid argument
VarArrayHighBound of 0: EVariantInvalidArgError: Invalid argument
VarArrayRedim: EVariantInvalidArgError: Invalid argument
== one dimension
get 7
put
get two: EVariantBadIndexError: Variant or safe array index out of bounds
put two: EVariantBadIndexError: Variant or safe array index out of bounds
VarArrayGet 7
VarArrayPut
VarArrayDimCount 1
VarArrayLowBound 0
VarArrayHighBound 1
VarArrayLowBound of 3: EVariantBadIndexError: Variant or safe array index out of bounds
VarArrayHighBound of 0: EVariantBadIndexError: Variant or safe array index out of bounds
VarArrayRedim 4
== two dimensions
get: EVariantBadIndexError: Variant or safe array index out of bounds
put: EVariantBadIndexError: Variant or safe array index out of bounds
get two 
put two
VarArrayGet: EVariantBadIndexError: Variant or safe array index out of bounds
VarArrayPut: EVariantBadIndexError: Variant or safe array index out of bounds
VarArrayDimCount 2
VarArrayLowBound 0
VarArrayHighBound 1
VarArrayLowBound of 3: EVariantBadIndexError: Variant or safe array index out of bounds
VarArrayHighBound of 0: EVariantBadIndexError: Variant or safe array index out of bounds
== no elements
get: EVariantBadIndexError: Variant or safe array index out of bounds
put: EVariantBadIndexError: Variant or safe array index out of bounds
get two: EVariantBadIndexError: Variant or safe array index out of bounds
put two: EVariantBadIndexError: Variant or safe array index out of bounds
VarArrayGet: EVariantBadIndexError: Variant or safe array index out of bounds
VarArrayPut: EVariantBadIndexError: Variant or safe array index out of bounds
VarArrayDimCount 1
VarArrayLowBound 0
VarArrayHighBound -1
VarArrayLowBound of 3: EVariantBadIndexError: Variant or safe array index out of bounds
VarArrayHighBound of 0: EVariantBadIndexError: Variant or safe array index out of bounds
VarArrayRedim 4
*)

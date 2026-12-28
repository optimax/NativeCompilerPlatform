program VariantNegationNoNumber;

{ -V and not V of a variant that holds no number, as dcc64 37.0's (TO-DO-PAS "Native Pascal: Negation and not of a
  Variant That Holds No Number"): of an Unknown, a Dispatch, an Error and a variant array EVariantTypeCastError 'Invalid
  variant type conversion'; of a text that reads as no number an EVariantTypeCastError naming its kind; the others'
  results beside them. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

procedure Negate(const Name: string; const V: Variant);
var
  R: Variant;
begin
  Write(Name, ':');
  try
    R := -V;
    Write(' -V ', VarType(R), ' ', VarToStr(R));
  except
    on E: Exception do
      Write(' -V ', E.ClassName, ' ', E.Message);
  end;
  try
    R := not V;
    Write(' | not V ', VarType(R), ' ', VarToStr(R));
  except
    on E: Exception do
      Write(' | not V ', E.ClassName, ' ', E.Message);
  end;
  WriteLn;
end;

var
  U: IInterface;
  D: IDispatch;
  V: Variant;
begin
  U := TInterfacedObject.Create;
  Negate('Unknown', U);
  U := nil;
  V := U;
  Negate('Unknown nil', V);
  D := nil;
  V := D;
  Negate('Dispatch nil', V);
  Negate('Error 5', VarAsError(5));
  Negate('Error 0', VarAsError(0));
  Negate('Integer array', VarArrayCreate([0, 1], varInteger));
  Negate('Variant array', VarArrayCreate([0, 1], varVariant));
  Negate('Empty', Unassigned);
  Negate('Null', Null);
  Negate('Integer', 5);
  Negate('Boolean', True);
  Negate('Double', 1.5);
  Negate('string 5', '5');
  Negate('string abc', 'abc');
end.

(* Output:
Unknown: -V EVariantTypeCastError Invalid variant type conversion | not V EVariantTypeCastError Invalid variant type conversion
Unknown nil: -V EVariantTypeCastError Invalid variant type conversion | not V EVariantTypeCastError Invalid variant type conversion
Dispatch nil: -V EVariantTypeCastError Invalid variant type conversion | not V EVariantTypeCastError Invalid variant type conversion
Error 5: -V EVariantTypeCastError Invalid variant type conversion | not V EVariantTypeCastError Invalid variant type conversion
Error 0: -V EVariantTypeCastError Invalid variant type conversion | not V EVariantTypeCastError Invalid variant type conversion
Integer array: -V EVariantTypeCastError Invalid variant type conversion | not V EVariantTypeCastError Invalid variant type conversion
Variant array: -V EVariantTypeCastError Invalid variant type conversion | not V EVariantTypeCastError Invalid variant type conversion
Empty: -V 2 0 | not V 16 -1
Null: -V 1  | not V 1 
Integer: -V 2 -5 | not V 17 250
Boolean: -V 2 -1 | not V 11 False
Double: -V 6 -1.5 | not V 3 -3
string 5: -V 5 -5 | not V 3 -6
string abc: -V EVariantTypeCastError Could not convert variant of type (UnicodeString) into type (Double) | not V EVariantTypeCastError Could not convert variant of type (UnicodeString) into type (Boolean)
*)

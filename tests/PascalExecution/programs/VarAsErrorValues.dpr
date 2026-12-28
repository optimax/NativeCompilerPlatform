program VarAsErrorValues;

{ System.Variants' VarAsError, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: VarAsError in System.Variants"): a
  variant of kind varError (10, 'Error') holding the HRESULT given (Delphi's VError, read here through VInteger), which a
  copy, an OleVariant and an element of a variant array keep, VarIsType takes as varError and the other VarIs routines as
  nothing; converted to an Integer, a string, a Double or a Boolean an EVariantTypeCastError naming Error (the string's
  OleStr), beside an operator or compared an EVariantInvalidOpError, VarCompareValue beside Empty vrNotEqual. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

var
  V, W, Empty: Variant;
  OV: OleVariant;
  I: Integer;
  S: string;
  D: Double;
  B: Boolean;

procedure Attempt(const What: string; Step: Integer);
begin
  try
    case Step of
      1: I := V;
      2: S := V;
      3: D := V;
      4: B := V;
      5: W := V + 1;
      6: B := V = 1;
      7: S := VarToStr(V);
      8: W := VarAsType(V, varInteger);
      9: B := VarSameValue(V, W);
      10: B := V = V;
      11: W := VarAsType(V, varError);
      12: W := VarAsType(1, varError);
      13: B := V = Null;
      14: S := VarToStrDef(V, 'default');
      15: I := Ord(VarCompareValue(V, Empty));
    end;
    WriteLn(What, ': ok ', I, ' ', S, ' ', B);
  except
    on E: Exception do
      WriteLn(What, ': ', E.ClassName, ' ', E.Message);
  end;
end;

begin
  V := VarAsError(-2147467259);
  WriteLn(VarType(V), ' ', TVarData(V).VType, ' ', TVarData(V).VInteger);
  WriteLn(VarTypeAsText(VarType(V)), ' ', VarIsEmpty(V), ' ', VarIsNull(V), ' ', VarIsClear(V), ' ', VarIsNumeric(V), ' ',
    VarIsOrdinal(V), ' ', VarIsType(V, varError), ' ', VarIsArray(V), ' ', VarIsStr(V));
  W := V;
  WriteLn(VarType(W), ' ', TVarData(W).VInteger);
  OV := VarAsError(0);
  WriteLn(VarType(OV), ' ', TVarData(OV).VInteger);
  V := VarAsError(HRESULT($80020004));
  WriteLn(TVarData(V).VInteger);
  V := VarAsError(7);
  WriteLn(TVarData(V).VInteger);
  Attempt('Integer', 1);
  Attempt('string', 2);
  Attempt('Double', 3);
  Attempt('Boolean', 4);
  Attempt('V + 1', 5);
  Attempt('V = 1', 6);
  Attempt('VarToStr', 7);
  Attempt('VarAsType Integer', 8);
  Attempt('VarSameValue', 9);
  Attempt('V = V', 10);
  Attempt('VarAsType Error', 11);
  Attempt('VarAsType 1 Error', 12);
  Attempt('V = Null', 13);
  Attempt('VarToStrDef', 14);
  Attempt('VarCompareValue', 15);
  W := VarArrayOf([VarAsError(3), 4]);
  WriteLn(VarType(W[0]), ' ', TVarData(W[0]).VInteger, ' ', VarType(W[1]));
  VarClear(V);
  WriteLn(VarType(V));
end.

(* Output:
10 10 -2147467259
Error FALSE FALSE FALSE FALSE FALSE TRUE FALSE FALSE
10 -2147467259
10 0
-2147352572
7
Integer: EVariantTypeCastError Could not convert variant of type (Error) into type (Integer)
string: EVariantTypeCastError Could not convert variant of type (Error) into type (OleStr)
Double: EVariantTypeCastError Could not convert variant of type (Error) into type (Double)
Boolean: EVariantTypeCastError Could not convert variant of type (Error) into type (Boolean)
V + 1: EVariantInvalidOpError Invalid variant operation
V = 1: EVariantInvalidOpError Invalid variant operation
VarToStr: EVariantTypeCastError Could not convert variant of type (Error) into type (OleStr)
VarAsType Integer: EVariantTypeCastError Could not convert variant of type (Error) into type (Integer)
VarSameValue: EVariantInvalidOpError Invalid variant operation
V = V: EVariantInvalidOpError Invalid variant operation
VarAsType Error: ok 0  FALSE
VarAsType 1 Error: EVariantTypeCastError Could not convert variant of type (Byte) into type (Error)
V = Null: EVariantInvalidOpError Invalid variant operation
VarToStrDef: EVariantTypeCastError Could not convert variant of type (Error) into type (OleStr)
VarCompareValue: ok 3  FALSE
10 3 17
0
*)

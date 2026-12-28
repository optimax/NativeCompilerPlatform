program VarIsErrorKinds;

{ System.Variants' VarIsError and TVarData's VError, as dcc64 37.0's (TO-DO-PAS "Native Pascal: VarIsError and
  TVarData's VError"): True for an Error only, its HRESULT given out, which is left as it is for any other kind, a
  variant array too; VError the HRESULT's 4 bytes at the value's place, read and written as an Integer's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

procedure Show(const Name: string; const V: Variant);
var
  R: HRESULT;
begin
  R := 12345;
  Write(Name, ': ', VarIsError(V), ' ');
  Write(VarIsError(V, R), ' ', R);
  WriteLn;
end;

var
  V, E, A: Variant;
  R: HRESULT;
begin
  Show('Empty', Unassigned);
  Show('Null', Null);
  Show('Integer', 5);
  Show('Int64', Int64(-5));
  Show('string', 'abc');
  Show('Error 0', VarAsError(0));
  Show('Error fail', VarAsError(HRESULT($80004005)));
  Show('Error 7', VarAsError(7));
  Show('Error -1', VarAsError(-1));
  Show('Boolean', True);
  Show('Double', 1.5);
  Show('Currency', Currency(2.5));
  Show('Date', TDateTime(3));
  A := VarArrayCreate([0, 1], varVariant);
  A[0] := VarAsError(5);
  Show('Array', A);
  Show('Array element', A[0]);
  Show('Array element 1', A[1]);
  E := VarAsError(-2147352572);
  WriteLn(TVarData(E).VError, ' ', TVarData(E).VType = varError, ' ', VarType(E), ' ', SizeOf(TVarData(E).VError));
  TVarData(E).VError := 99;
  WriteLn(TVarData(E).VError, ' ', VarIsError(E), ' ', VarIsError(E, R), ' ', R);
  V := 5;
  WriteLn(TVarData(V).VError, ' ', TVarData(V).VInteger);
  V := Integer(-7);
  WriteLn(TVarData(V).VError);
  TVarData(V).VError := 42;
  WriteLn(V, ' ', VarType(V));
  V := 1.5;
  WriteLn(VarIsError(V), ' ', VarIsError(V, R), ' ', R);
  R := 77;
  WriteLn(VarIsError(Unassigned, R), ' ', R);
  WriteLn(VarIsError(VarAsError(3), R), ' ', R);
end.

(* Output:
Empty: FALSE FALSE 12345
Null: FALSE FALSE 12345
Integer: FALSE FALSE 12345
Int64: FALSE FALSE 12345
string: FALSE FALSE 12345
Error 0: TRUE TRUE 0
Error fail: TRUE TRUE -2147467259
Error 7: TRUE TRUE 7
Error -1: TRUE TRUE -1
Boolean: FALSE FALSE 12345
Double: FALSE FALSE 12345
Currency: FALSE FALSE 12345
Date: FALSE FALSE 12345
Array: FALSE FALSE 12345
Array element: TRUE TRUE 5
Array element 1: FALSE FALSE 12345
-2147352572 TRUE 10 4
99 TRUE TRUE 99
5 5
-7
42 3
FALSE FALSE 99
FALSE 77
TRUE 3
*)

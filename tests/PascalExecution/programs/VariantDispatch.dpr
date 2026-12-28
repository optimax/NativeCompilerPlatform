program VariantDispatch;
{ A variant of an IDispatch (TO-DO-PAS "Native Pascal: A Variant of an IDispatch as dcc64's"), as dcc64 37.0 makes it: a
  varDispatch, of an interface that descends from IDispatch and of a dispinterface too, a nil one's VarIsClear but not
  VarIsEmpty, which an array of varDispatch takes and an IDispatch, an IUnknown and an IInterface take back, where an
  IDispatch takes nothing else but Empty (EVariantTypeCastError naming Dispatch, a varUnknown's too); - and not of one
  EVariantNotImplError (Invoke giving no default value), of a nil one EVariantTypeCastError, its conversions to a number,
  a string or a Boolean EVariantTypeCastError naming Dispatch. Variants of interfaces and Errors compared (TO-DO-PAS
  "Native Pascal: Variants of Interfaces and Errors Compared as dcc64's"): =, <>, <, VarSameValue and VarCompareValue of a
  varDispatch, a varUnknown or a varError EVariantInvalidOpError, beside Null or Empty VarSameValue False and
  VarCompareValue vrNotEqual (3); - and not of a varUnknown or a varError EVariantTypeCastError. }
uses
  System.SysUtils, System.Variants;

type
  IDual = interface(IDispatch)
    ['{3A1C2B55-6F1E-4F7B-9B0D-0C6E8E2B9A11}']
    function Twice(X: Integer): Integer; safecall;
  end;

  DDual = dispinterface
    ['{3A1C2B55-6F1E-4F7B-9B0D-0C6E8E2B9A11}']
    function Twice(X: Integer): Integer; dispid 1;
  end;

  IPlain = interface
    ['{5B2D3C66-7A2F-4A8C-8C1E-1D7F9F3CAB22}']
    function Thrice(X: Integer): Integer;
  end;

  TDisp = class(TInterfacedObject, IDispatch, IDual, IPlain)
    function GetTypeInfoCount(out Count: Integer): HResult; stdcall;
    function GetTypeInfo(Index, LocaleID: Integer; out TypeInfo): HResult; stdcall;
    function GetIDsOfNames(const IID: TGUID; Names: Pointer; NameCount, LocaleID: Integer; DispIDs: Pointer): HResult; stdcall;
    function Invoke(DispID: Integer; const IID: TGUID; LocaleID: Integer; Flags: Word; var Params; VarResult, ExcepInfo,
      ArgErr: Pointer): HResult; stdcall;
    function Twice(X: Integer): Integer; safecall;
    function Thrice(X: Integer): Integer;
  end;

function TDisp.GetTypeInfoCount(out Count: Integer): HResult;
begin
  Count := 0;
  Result := 0;
end;

function TDisp.GetTypeInfo(Index, LocaleID: Integer; out TypeInfo): HResult;
begin
  Result := E_NOTIMPL;
end;

function TDisp.GetIDsOfNames(const IID: TGUID; Names: Pointer; NameCount, LocaleID: Integer; DispIDs: Pointer): HResult;
begin
  Result := E_NOTIMPL;
end;

function TDisp.Invoke(DispID: Integer; const IID: TGUID; LocaleID: Integer; Flags: Word; var Params; VarResult, ExcepInfo,
  ArgErr: Pointer): HResult;
begin
  Result := E_NOTIMPL;
end;

function TDisp.Twice(X: Integer): Integer;
begin
  Result := 2 * X;
end;

function TDisp.Thrice(X: Integer): Integer;
begin
  Result := 3 * X;
end;

var
  D, D2: IDispatch;
  Dual: IDual;
  Disp: DDual;
  P: IPlain;
  U: IUnknown;
  I: IInterface;
  V, W, A, E, N, M: Variant;
  O: OleVariant;
  R: TVariantRelationship;

procedure Try1(const Name: string; Proc: TProc);
begin
  try
    Proc;
  except
    on X: Exception do
      WriteLn(Name, ' ', X.ClassName, ': ', X.Message);
  end;
end;

procedure TakeDisp(const X: IDispatch);
begin
  WriteLn('TakeDisp ', X <> nil);
end;

procedure TakeVar(const X: Variant);
begin
  WriteLn('TakeVar ', VarType(X));
end;

function GetDisp: IDispatch;
begin
  Result := D;
end;

begin
  D := TDisp.Create;
  V := D;
  WriteLn('V := D ', VarType(V), ' ', VarTypeAsText(VarType(V)), ' ', VarIsType(V, varDispatch), ' ', VarIsType(V, varUnknown));
  O := D;
  WriteLn('O := D ', VarType(O));
  V := Variant(D);
  WriteLn('Variant(D) ', VarType(V));
  D2 := nil;
  V := D2;
  WriteLn('V := nil ', VarType(V), ' ', VarIsEmpty(V), ' ', VarIsClear(V));
  U := D;
  V := U;
  WriteLn('V := U ', VarType(V));
  I := D;
  V := I;
  WriteLn('V := I ', VarType(V));
  Dual := D as IDual;
  V := Dual;
  WriteLn('V := Dual ', VarType(V));
  O := Dual;
  WriteLn('O := Dual ', VarType(O));
  Disp := DDual(Dual);
  V := Disp;
  WriteLn('V := Disp ', VarType(V));
  P := D as IPlain;
  V := P;
  WriteLn('V := P ', VarType(V));
  TakeVar(D);
  TakeVar(GetDisp);
  W := GetDisp;
  WriteLn('W := GetDisp ', VarType(W));
  WriteLn(VarIsType(W, [varUnknown, varDispatch]), ' ', VarIsType(W, [varUnknown, varError]));

  A := VarArrayCreate([0, 1], varDispatch);
  WriteLn('A[1] ', VarType(A[1]));
  Try1('A[0] := D', procedure begin A[0] := D; WriteLn('A[0] := D ', VarType(A[0])); end);
  Try1('A[1] := U', procedure begin A[1] := U; WriteLn('A[1] := U ', VarType(A[1])); end);
  Try1('D2 := A[1]', procedure begin D2 := A[1]; WriteLn('D2 := A[1] ', D2 = nil); end);
  Try1('D2 := A[0]', procedure begin D2 := A[0]; WriteLn('D2 := A[0] ', D2 = D); end);

  W := D;
  Try1('D2 := W', procedure begin D2 := W; WriteLn('D2 := W ', D2 = D); end);
  Try1('U := W', procedure begin U := W; WriteLn('U := W ', U <> nil); end);
  Try1('I := W', procedure begin I := W; WriteLn('I := W ', I <> nil); end);
  Try1('TakeDisp(W)', procedure begin TakeDisp(W); end);
  O := D;
  Try1('D2 := O', procedure begin D2 := O; WriteLn('D2 := O ', D2 = D); end);
  U := D;
  W := U;
  Try1('D2 := W of U', procedure begin D2 := W; WriteLn('D2 := W of U ', D2 = D); end);
  W := Unassigned;
  Try1('D2 := Empty', procedure begin D2 := D; D2 := W; WriteLn('D2 := Empty ', D2 = nil); end);
  W := Null;
  Try1('D2 := Null', procedure begin D2 := W; WriteLn('D2 := Null ', D2 = nil); end);
  W := 5;
  Try1('D2 := 5', procedure begin D2 := W; WriteLn('D2 := 5 ', D2 = nil); end);
  W := 'abc';
  Try1('D2 := abc', procedure begin D2 := W; WriteLn('D2 := abc ', D2 = nil); end);
  D2 := nil;
  W := D2;
  Try1('-nil', procedure begin V := -W; WriteLn('-nil ', VarType(V)); end);
  Try1('not nil', procedure begin V := not W; WriteLn('not nil ', VarType(V)); end);
  Try1('nil = nil', procedure begin WriteLn('nil = nil ', W = W); end);
  Try1('VarToStr nil', procedure begin WriteLn('VarToStr nil ', VarToStr(W)); end);
  Try1('D2 := nil', procedure begin D2 := D; D2 := W; WriteLn('D2 := nil ', D2 = nil); end);

  V := D;
  W := D;
  E := VarAsError(5);
  N := Null;
  M := Unassigned;
  Try1('V = W', procedure begin WriteLn('V = W ', V = W); end);
  Try1('V <> W', procedure begin WriteLn('V <> W ', V <> W); end);
  Try1('V < W', procedure begin WriteLn('V < W ', V < W); end);
  Try1('V = 1', procedure begin WriteLn('V = 1 ', V = 1); end);
  Try1('V = N', procedure begin WriteLn('V = N ', V = N); end);
  Try1('V = M', procedure begin WriteLn('V = M ', V = M); end);
  Try1('E = 5', procedure begin WriteLn('E = 5 ', E = 5); end);
  Try1('E = E', procedure begin WriteLn('E = E ', E = E); end);
  Try1('E = N', procedure begin WriteLn('E = N ', E = N); end);
  Try1('-V', procedure begin W := -V; WriteLn('-V ', VarType(W)); end);
  Try1('not V', procedure begin W := not V; WriteLn('not V ', VarType(W)); end);
  Try1('V + 1', procedure begin W := V + 1; WriteLn('V + 1 ', VarType(W)); end);
  Try1('-E', procedure begin W := -E; WriteLn('-E ', VarType(W)); end);
  Try1('not E', procedure begin W := not E; WriteLn('not E ', VarType(W)); end);
  Try1('Integer(V)', procedure begin WriteLn(Integer(V)); end);
  Try1('Double(V)', procedure begin WriteLn(Double(V)); end);
  Try1('string(V)', procedure begin WriteLn(string(V)); end);
  Try1('Boolean(V)', procedure begin WriteLn(Boolean(V)); end);
  Try1('VarToStr(V)', procedure begin WriteLn(VarToStr(V)); end);
  Try1('VarAsType(V, varUnknown)', procedure begin W := VarAsType(V, varUnknown); WriteLn('VarAsType(V, varUnknown) ', VarType(W)); end);
  Try1('VarAsType(V, varDispatch)', procedure begin W := VarAsType(V, varDispatch); WriteLn('VarAsType(V, varDispatch) ', VarType(W)); end);
  Try1('VarAsType(V, varInteger)', procedure begin W := VarAsType(V, varInteger); WriteLn('VarAsType(V, varInteger) ', VarType(W)); end);
  U := TInterfacedObject.Create;
  W := U;
  Try1('VarAsType(U, varDispatch)', procedure begin V := VarAsType(W, varDispatch); WriteLn('VarAsType(U, varDispatch) ', VarType(V)); end);
  Try1('-U', procedure begin V := -W; WriteLn('-U ', VarType(V)); end);
  Try1('not U', procedure begin V := not W; WriteLn('not U ', VarType(V)); end);
  Try1('U = U', procedure begin WriteLn('U = U ', W = W); end);
  Try1('U + 1', procedure begin V := W + 1; end);
  Try1('D2 := W of a plain U', procedure begin D2 := W; WriteLn('D2 := W of a plain U ', D2 <> nil); end);
  V := D;
  Try1('VarSameValue(V, V)', procedure begin WriteLn('VarSameValue(V, V) ', VarSameValue(V, V)); end);
  Try1('VarSameValue(V, N)', procedure begin WriteLn('VarSameValue(V, N) ', VarSameValue(V, N)); end);
  Try1('VarSameValue(V, M)', procedure begin WriteLn('VarSameValue(V, M) ', VarSameValue(V, M)); end);
  Try1('VarSameValue(E, E)', procedure begin WriteLn('VarSameValue(E, E) ', VarSameValue(E, E)); end);
  Try1('VarSameValue(E, N)', procedure begin WriteLn('VarSameValue(E, N) ', VarSameValue(E, N)); end);
  Try1('VarCompareValue(V, V)', procedure begin R := VarCompareValue(V, V); WriteLn('VarCompareValue(V, V) ', Ord(R)); end);
  Try1('VarCompareValue(V, N)', procedure begin R := VarCompareValue(V, N); WriteLn('VarCompareValue(V, N) ', Ord(R)); end);
  Try1('VarCompareValue(N, E)', procedure begin R := VarCompareValue(N, E); WriteLn('VarCompareValue(N, E) ', Ord(R)); end);
  Try1('VarCompareValue(M, W)', procedure begin R := VarCompareValue(M, W); WriteLn('VarCompareValue(M, W) ', Ord(R)); end);
  Try1('VarCompareValue(E, 5)', procedure begin R := VarCompareValue(E, 5); WriteLn('VarCompareValue(E, 5) ', Ord(R)); end);

  V := Unassigned;
  W := Unassigned;
  A := Unassigned;
  O := Unassigned;
  D2 := nil;
  Dual := nil;
  Disp := nil;
  P := nil;
  U := nil;
  I := nil;
  D := nil;
  WriteLn('end');
end.

(* Output:
V := D 9 Dispatch TRUE FALSE
O := D 9
Variant(D) 9
V := nil 9 FALSE TRUE
V := U 13
V := I 13
V := Dual 9
O := Dual 9
V := Disp 9
V := P 13
TakeVar 9
TakeVar 9
W := GetDisp 9
TRUE FALSE
A[1] 9
A[0] := D 9
A[1] := U EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Dispatch)
D2 := A[1] TRUE
D2 := A[0] TRUE
D2 := W TRUE
U := W TRUE
I := W TRUE
TakeDisp TRUE
D2 := O TRUE
D2 := W of U EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Dispatch)
D2 := Empty TRUE
D2 := Null EVariantTypeCastError: Could not convert variant of type (Null) into type (Dispatch)
D2 := 5 EVariantTypeCastError: Could not convert variant of type (Byte) into type (Dispatch)
D2 := abc EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Dispatch)
-nil EVariantTypeCastError: Invalid variant type conversion
not nil EVariantTypeCastError: Invalid variant type conversion
nil = nil nil = nil EVariantInvalidOpError: Invalid variant operation
VarToStr nil VarToStr nil EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (OleStr)
D2 := nil TRUE
V = W V = W EVariantInvalidOpError: Invalid variant operation
V <> W V <> W EVariantInvalidOpError: Invalid variant operation
V < W V < W EVariantInvalidOpError: Invalid variant operation
V = 1 V = 1 EVariantInvalidOpError: Invalid variant operation
V = N V = N EVariantInvalidOpError: Invalid variant operation
V = M V = M EVariantInvalidOpError: Invalid variant operation
E = 5 E = 5 EVariantInvalidOpError: Invalid variant operation
E = E E = E EVariantInvalidOpError: Invalid variant operation
E = N E = N EVariantInvalidOpError: Invalid variant operation
-V EVariantNotImplError: Operation not supported
not V EVariantNotImplError: Operation not supported
V + 1 EVariantInvalidOpError: Invalid variant operation
-E EVariantTypeCastError: Invalid variant type conversion
not E EVariantTypeCastError: Invalid variant type conversion
Integer(V) EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (Integer)
Double(V) EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (Double)
string(V) EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (OleStr)
Boolean(V) EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (Boolean)
VarToStr(V) EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (OleStr)
VarAsType(V, varUnknown) 13
VarAsType(V, varDispatch) 9
VarAsType(V, varInteger) EVariantTypeCastError: Could not convert variant of type (Dispatch) into type (Integer)
VarAsType(U, varDispatch) EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Dispatch)
-U EVariantTypeCastError: Invalid variant type conversion
not U EVariantTypeCastError: Invalid variant type conversion
U = U U = U EVariantInvalidOpError: Invalid variant operation
U + 1 EVariantInvalidOpError: Invalid variant operation
D2 := W of a plain U EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Dispatch)
VarSameValue(V, V) VarSameValue(V, V) EVariantInvalidOpError: Invalid variant operation
VarSameValue(V, N) FALSE
VarSameValue(V, M) FALSE
VarSameValue(E, E) VarSameValue(E, E) EVariantInvalidOpError: Invalid variant operation
VarSameValue(E, N) FALSE
VarCompareValue(V, V) EVariantInvalidOpError: Invalid variant operation
VarCompareValue(V, N) 3
VarCompareValue(N, E) 3
VarCompareValue(M, W) 3
VarCompareValue(E, 5) EVariantInvalidOpError: Invalid variant operation
end
*)

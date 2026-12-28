program ComUnknownArgumentCounts;

{ An IUnknown given to Windows, an external routine's parameter by value or const (OleRun, which asks for IRunnableObject)
  and a COM method's const one (IBindCtx's RegisterObjectBound and RevokeObjectBound, which count it), and a COM
  reference given to an external routine's const COM interface, are given uncounted, as dcc64 37.0 gives them (TO-DO-PAS
  "Native Pascal: An IUnknown Argument of an External Routine Counted as dcc64's"): an IInterface, a Native Pascal
  interface and a COM reference of a local, a global, an object's field, a record's field (a local's and a global's), an
  element and a var parameter; an object, its typecast to a COM interface (ICom(L), of a local, a global, a field and a
  function's result, in parentheses too) and a function's result; a TInterfacedObject's count before and after. The
  object's _AddRef and _Release write the counts. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, System.SysUtils, Winapi.ActiveX;

type
  ICom = interface(IUnknown)
    ['{88888888-2222-4333-8444-555555555581}']
    function Com: Integer; stdcall;
  end;

  ICom2 = interface(IUnknown)
    ['{88888888-2222-4333-8444-555555555582}']
    function Com2: Integer; stdcall;
  end;

  IPas = interface
    ['{88888888-2222-4333-8444-555555555585}']
    function Pas: Integer;
  end;

  TLogged = class(TObject, IInterface, ICom, ICom2, IPas)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Com2: Integer; stdcall;
    function Pas: Integer;
  end;

  TCounted = class(TInterfacedObject, ICom)
    function Com: Integer; stdcall;
    destructor Destroy; override;
  end;

  THolder = class
    C: ICom;
    U: IUnknown;
    P: IPas;
    L: TLogged;
  end;

  TRec = record
    U: IUnknown;
    C: ICom;
  end;

function OleRunV(pUnknown: IUnknown): HResult; stdcall; external 'ole32.dll' name 'OleRun';
function OleRunC(const pUnknown: IUnknown): HResult; stdcall; external 'ole32.dll' name 'OleRun';
function OleRunComV(p: ICom): HResult; stdcall; external 'ole32.dll' name 'OleRun';
function OleRunComC(const p: ICom): HResult; stdcall; external 'ole32.dll' name 'OleRun';

var
  GC: ICom;
  GU: IUnknown;
  GP: IPas;
  GL: TLogged;
  GA: array[0..1] of IUnknown;
  GR: TRec;

function GuidName(const IID: TGUID): string;
begin
  if IsEqualGUID(IID, ICom) then Result := 'ICom'
  else if IsEqualGUID(IID, ICom2) then Result := 'ICom2'
  else if IsEqualGUID(IID, IPas) then Result := 'IPas'
  else if IsEqualGUID(IID, IInterface) then Result := 'IInterface'
  else if IsEqualGUID(IID, StringToGUID('{00000126-0000-0000-C000-000000000046}')) then Result := 'IRunnableObject'
  else Result := GUIDToString(IID);
end;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [query ', GuidName(IID));
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
  Write(' ', Result = 0, ']');
end;

function TLogged._AddRef: Integer;
begin
  Inc(Count);
  Write(' [addref ', Count, ']');
  Result := Count;
end;

function TLogged._Release: Integer;
begin
  Dec(Count);
  Write(' [release ', Count, ']');
  Result := Count;
end;

function TLogged.Com: Integer; begin Result := 1; end;
function TLogged.Com2: Integer; begin Result := 2; end;
function TLogged.Pas: Integer; begin Result := 4; end;

function TCounted.Com: Integer; begin Result := 21; end;

destructor TCounted.Destroy;
begin
  Write(' [counted destroyed]');
  inherited;
end;

function MakeLogged: TLogged;
begin
  Result := GL;
end;

function MakeCom(L: TLogged): ICom;
begin
  Result := L;
end;

procedure ByVar(var C: ICom; var U: IUnknown; var P: IPas; var L: TLogged);
begin
  Write('var C C'); Write(' = ', OleRunC(C)); WriteLn;
  Write('var C ComC'); Write(' = ', OleRunComC(C)); WriteLn;
  Write('var U V'); Write(' = ', OleRunV(U)); WriteLn;
  Write('var U C'); Write(' = ', OleRunC(U)); WriteLn;
  Write('var P C'); Write(' = ', OleRunC(P)); WriteLn;
  Write('var L C'); Write(' = ', OleRunC(L)); WriteLn;
end;

procedure ByVarBound(const BC: IBindCtx; var U: IUnknown; var C: ICom);
begin
  Write('Register var U'); Write(' ', BC.RegisterObjectBound(U)); WriteLn;
  Write('Revoke var U'); Write(' ', BC.RevokeObjectBound(U)); WriteLn;
  Write('Register var C'); Write(' ', BC.RegisterObjectBound(C)); WriteLn;
  Write('Revoke var C'); Write(' ', BC.RevokeObjectBound(C)); WriteLn;
end;

procedure Logged;
var
  L: TLogged;
  C: ICom;
  U: IUnknown;
  P: IPas;
  H: THolder;
  R: TRec;
  A: array[0..1] of IUnknown;
  BC: IBindCtx;
begin
  WriteLn('TLogged');
  L := TLogged.Create;
  GL := L;
  Write('C := L'); C := L; WriteLn;
  Write('U := L'); U := L; WriteLn;
  Write('P := L'); P := L; WriteLn;
  Write('GC := L'); GC := L; WriteLn;
  Write('GU := L'); GU := L; WriteLn;
  Write('GP := L'); GP := L; WriteLn;
  H := THolder.Create;
  Write('H.C := L'); H.C := L; WriteLn;
  Write('H.U := L'); H.U := L; WriteLn;
  Write('H.P := L'); H.P := L; WriteLn;
  H.L := L;
  Write('R.U := L'); R.U := L; WriteLn;
  Write('R.C := L'); R.C := L; WriteLn;
  Write('GR.U := L'); GR.U := L; WriteLn;
  Write('GR.C := L'); GR.C := L; WriteLn;
  Write('A[1] := L'); A[1] := L; WriteLn;
  Write('GA[1] := L'); GA[1] := L; WriteLn;
  Write('C V'); Write(' = ', OleRunV(C)); WriteLn;
  Write('C C'); Write(' = ', OleRunC(C)); WriteLn;
  Write('U V'); Write(' = ', OleRunV(U)); WriteLn;
  Write('U C'); Write(' = ', OleRunC(U)); WriteLn;
  Write('GU V'); Write(' = ', OleRunV(GU)); WriteLn;
  Write('GU C'); Write(' = ', OleRunC(GU)); WriteLn;
  Write('GP C'); Write(' = ', OleRunC(GP)); WriteLn;
  Write('GC C'); Write(' = ', OleRunC(GC)); WriteLn;
  Write('H.U C'); Write(' = ', OleRunC(H.U)); WriteLn;
  Write('H.P C'); Write(' = ', OleRunC(H.P)); WriteLn;
  Write('H.C C'); Write(' = ', OleRunC(H.C)); WriteLn;
  Write('R.U C'); Write(' = ', OleRunC(R.U)); WriteLn;
  Write('GR.U C'); Write(' = ', OleRunC(GR.U)); WriteLn;
  Write('A[1] C'); Write(' = ', OleRunC(A[1])); WriteLn;
  Write('GA[1] C'); Write(' = ', OleRunC(GA[1])); WriteLn;
  Write('C ComC'); Write(' = ', OleRunComC(C)); WriteLn;
  Write('GC ComV'); Write(' = ', OleRunComV(GC)); WriteLn;
  Write('GC ComC'); Write(' = ', OleRunComC(GC)); WriteLn;
  Write('H.C ComC'); Write(' = ', OleRunComC(H.C)); WriteLn;
  Write('R.C ComC'); Write(' = ', OleRunComC(R.C)); WriteLn;
  Write('GR.C ComC'); Write(' = ', OleRunComC(GR.C)); WriteLn;
  Write('L V'); Write(' = ', OleRunV(L)); WriteLn;
  Write('L C'); Write(' = ', OleRunC(L)); WriteLn;
  Write('GL C'); Write(' = ', OleRunC(GL)); WriteLn;
  Write('L ComC'); Write(' = ', OleRunComC(L)); WriteLn;
  Write('MakeLogged C'); Write(' = ', OleRunC(MakeLogged)); WriteLn;
  Write('MakeCom V'); Write(' = ', OleRunV(MakeCom(L))); WriteLn;
  Write('ICom(L) V'); Write(' = ', OleRunV(ICom(L))); WriteLn;
  Write('ICom(L) C'); Write(' = ', OleRunC(ICom(L))); WriteLn;
  Write('ICom2(L) V'); Write(' = ', OleRunV(ICom2(L))); WriteLn;
  Write('ICom(GL) V'); Write(' = ', OleRunV(ICom(GL))); WriteLn;
  Write('ICom(H.L) C'); Write(' = ', OleRunC(ICom(H.L))); WriteLn;
  Write('ICom(MakeLogged) V'); Write(' = ', OleRunV(ICom(MakeLogged))); WriteLn;
  Write('(ICom(L)) C'); Write(' = ', OleRunC((ICom(L)))); WriteLn;
  Write('IUnknown(L) C'); Write(' = ', OleRunC(IUnknown(L))); WriteLn;
  Write('IUnknown(GC) C'); Write(' = ', OleRunC(IUnknown(GC))); WriteLn;
  ByVar(C, U, P, L);
  Write('GU := ICom(L)'); GU := ICom(L); WriteLn;
  Write('GU := ICom(MakeLogged)'); GU := ICom(MakeLogged); WriteLn;
  Write('CreateBindCtx'); Write(' ', CreateBindCtx(0, BC)); WriteLn;
  Write('Register U'); Write(' ', BC.RegisterObjectBound(U)); WriteLn;
  Write('Revoke U'); Write(' ', BC.RevokeObjectBound(U)); WriteLn;
  Write('Register GU'); Write(' ', BC.RegisterObjectBound(GU)); WriteLn;
  Write('Revoke GU'); Write(' ', BC.RevokeObjectBound(GU)); WriteLn;
  Write('Register H.U'); Write(' ', BC.RegisterObjectBound(H.U)); WriteLn;
  Write('Revoke H.U'); Write(' ', BC.RevokeObjectBound(H.U)); WriteLn;
  Write('Register GP'); Write(' ', BC.RegisterObjectBound(GP)); WriteLn;
  Write('Revoke GP'); Write(' ', BC.RevokeObjectBound(GP)); WriteLn;
  Write('Register GA[1]'); Write(' ', BC.RegisterObjectBound(GA[1])); WriteLn;
  Write('Revoke GA[1]'); Write(' ', BC.RevokeObjectBound(GA[1])); WriteLn;
  Write('Register H.C'); Write(' ', BC.RegisterObjectBound(H.C)); WriteLn;
  Write('Revoke H.C'); Write(' ', BC.RevokeObjectBound(H.C)); WriteLn;
  Write('Register ICom(L)'); Write(' ', BC.RegisterObjectBound(ICom(L))); WriteLn;
  Write('Revoke ICom(L)'); Write(' ', BC.RevokeObjectBound(ICom(L))); WriteLn;
  Write('Register GL'); Write(' ', BC.RegisterObjectBound(GL)); WriteLn;
  Write('Revoke GL'); Write(' ', BC.RevokeObjectBound(GL)); WriteLn;
  ByVarBound(BC, U, C);
  Write('BC := nil'); BC := nil; WriteLn;
  Write('nil all'); C := nil; U := nil; P := nil; GC := nil; GU := nil; GP := nil; H.C := nil; H.U := nil; H.P := nil;
  R.U := nil; R.C := nil; GR.U := nil; GR.C := nil; A[1] := nil; GA[1] := nil; WriteLn;
  H.Free;
  WriteLn('end');
end;

procedure Counted;
var
  T: TCounted;
  C: ICom;
begin
  WriteLn('TCounted');
  T := TCounted.Create;
  C := T;
  WriteLn('RefCount ', T.RefCount);
  Write('ICom(T) V'); Write(' = ', OleRunV(ICom(T))); WriteLn(', RefCount ', T.RefCount);
  Write('T C'); Write(' = ', OleRunC(T)); WriteLn(', RefCount ', T.RefCount);
  Write('C ComC'); Write(' = ', OleRunComC(C)); WriteLn(', RefCount ', T.RefCount);
  Write('C := nil'); C := nil; WriteLn;
end;

begin
  Logged;
  Counted;
  WriteLn('done');
end.

(* Output:
TLogged
C := L [addref 1]
U := L [addref 2]
P := L [addref 3]
GC := L [addref 4]
GU := L [addref 5]
GP := L [addref 6]
H.C := L [addref 7]
H.U := L [addref 8]
H.P := L [addref 9]
R.U := L [addref 10]
R.C := L [addref 11]
GR.U := L [addref 12]
GR.C := L [addref 13]
A[1] := L [addref 14]
GA[1] := L [addref 15]
C V =  [query IRunnableObject FALSE]0
C C =  [query IRunnableObject FALSE]0
U V =  [query IRunnableObject FALSE]0
U C =  [query IRunnableObject FALSE]0
GU V =  [query IRunnableObject FALSE]0
GU C =  [query IRunnableObject FALSE]0
GP C =  [query IRunnableObject FALSE]0
GC C =  [query IRunnableObject FALSE]0
H.U C =  [query IRunnableObject FALSE]0
H.P C =  [query IRunnableObject FALSE]0
H.C C =  [query IRunnableObject FALSE]0
R.U C =  [query IRunnableObject FALSE]0
GR.U C =  [query IRunnableObject FALSE]0
A[1] C =  [query IRunnableObject FALSE]0
GA[1] C =  [query IRunnableObject FALSE]0
C ComC =  [query IRunnableObject FALSE]0
GC ComV =  [query IRunnableObject FALSE]0
GC ComC =  [query IRunnableObject FALSE]0
H.C ComC =  [query IRunnableObject FALSE]0
R.C ComC =  [query IRunnableObject FALSE]0
GR.C ComC =  [query IRunnableObject FALSE]0
L V =  [query IRunnableObject FALSE]0
L C =  [query IRunnableObject FALSE]0
GL C =  [query IRunnableObject FALSE]0
L ComC =  [query IRunnableObject FALSE]0
MakeLogged C =  [query IRunnableObject FALSE]0
MakeCom V =  [addref 16] [query IRunnableObject FALSE]0
ICom(L) V =  [query IRunnableObject FALSE]0
ICom(L) C =  [query IRunnableObject FALSE]0
ICom2(L) V =  [query IRunnableObject FALSE]0
ICom(GL) V =  [query IRunnableObject FALSE]0
ICom(H.L) C =  [query IRunnableObject FALSE]0
ICom(MakeLogged) V =  [query IRunnableObject FALSE]0
(ICom(L)) C =  [query IRunnableObject FALSE]0
IUnknown(L) C =  [query IRunnableObject FALSE]0
IUnknown(GC) C =  [query IRunnableObject FALSE]0
var C C =  [query IRunnableObject FALSE]0
var C ComC =  [query IRunnableObject FALSE]0
var U V =  [query IRunnableObject FALSE]0
var U C =  [query IRunnableObject FALSE]0
var P C =  [query IRunnableObject FALSE]0
var L C =  [query IRunnableObject FALSE]0
GU := ICom(L) [addref 17] [release 16]
GU := ICom(MakeLogged) [addref 17] [release 16]
CreateBindCtx 0
Register U  [addref 17]0
Revoke U  [release 16]0
Register GU  [addref 17]0
Revoke GU  [release 16]0
Register H.U  [addref 17]0
Revoke H.U  [release 16]0
Register GP  [addref 17]0
Revoke GP  [release 16]0
Register GA[1]  [addref 17]0
Revoke GA[1]  [release 16]0
Register H.C  [addref 17]0
Revoke H.C  [release 16]0
Register ICom(L)  [addref 17]0
Revoke ICom(L)  [release 16]0
Register GL  [addref 17]0
Revoke GL  [release 16]0
Register var U  [addref 17]0
Revoke var U  [release 16]0
Register var C  [addref 17]0
Revoke var C  [release 16]0
BC := nil
nil all [release 15] [release 14] [release 13] [release 12] [release 11] [release 10] [release 9] [release 8] [release 7] [release 6] [release 5] [release 4] [release 3] [release 2] [release 1]
end
 [release 0]TCounted
RefCount 1
ICom(T) V = 0, RefCount 1
T C = 0, RefCount 1
C ComC = 0, RefCount 1
C := nil [counted destroyed]
done
*)

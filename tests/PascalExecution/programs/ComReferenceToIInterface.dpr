program ComReferenceToIInterface;

{ A COM reference converted to IInterface without as (U := C), as dcc64 37.0 counts and calls it (TO-DO-PAS "Native Pascal:
  A COM Reference Converted to IInterface Counted as dcc64's"): its object's own, counted once where a variable takes it
  (a local, a global, an object's field, a dynamic array's element, an inline variable; from a local, a COM descendant, a
  global, a field, a const or var parameter), by the class's _AddRef, and not at all given to a const parameter, a value
  parameter counting it once on entry; its QueryInterface, as cast, _AddRef and _Release are the class's; U = (C as
  IInterface) asks the object once, its reference kept to the routine's end, and is False: two pointers into the object,
  which differ (TO-DO-PAS "Native Pascal: A COM Reference Compared With Its IInterface as dcc64's"). nil gives nil. A class that
  does not list IInterface (a Native Pascal interface its IInterface, or COM interfaces alone) and a TInterfacedObject
  count and answer so too; a stream of Windows' own is answered by Windows. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, Winapi.ActiveX, System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{44444444-2222-4333-8444-555555555541}']
    function Com: Integer; stdcall;
  end;

  ICom2 = interface(ICom)
    ['{44444444-2222-4333-8444-555555555542}']
    function Com2: Integer; stdcall;
  end;

  IPas = interface
    ['{44444444-2222-4333-8444-555555555545}']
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

  TBare = class(TObject, ICom, IPas)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Pas: Integer;
  end;

  TComOnly = class(TObject, ICom)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
  end;

  TCounted = class(TInterfacedObject, ICom, IPas)
    function Com: Integer; stdcall;
    function Pas: Integer;
  end;

  THolder = class
    Com: ICom;
    Unk: IInterface;
  end;

var
  GlobalCom: ICom;
  GlobalUnk: IInterface;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write('  query');
  if IsEqualGUID(IID, ICom) then Write(' ICom')
  else if IsEqualGUID(IID, ICom2) then Write(' ICom2')
  else if IsEqualGUID(IID, IPas) then Write(' IPas')
  else if IsEqualGUID(IID, IInterface) then Write(' IInterface')
  else Write(' other');
  if GetInterface(IID, Obj) then
    Result := 0
  else
    Result := E_NOINTERFACE;
  WriteLn(' ', Result = 0);
end;

function TLogged._AddRef: Integer;
begin
  Inc(Count);
  WriteLn('  addref ', Count);
  Result := Count;
end;

function TLogged._Release: Integer;
begin
  Dec(Count);
  WriteLn('  release ', Count);
  Result := Count;
end;

function TLogged.Com: Integer;
begin
  Result := 1;
end;

function TLogged.Com2: Integer;
begin
  Result := 2;
end;

function TLogged.Pas: Integer;
begin
  Result := 4;
end;

function TBare.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write('  bare query');
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
  WriteLn(' ', Result = 0);
end;

function TBare._AddRef: Integer;
begin
  Inc(Count);
  WriteLn('  bare addref ', Count);
  Result := Count;
end;

function TBare._Release: Integer;
begin
  Dec(Count);
  WriteLn('  bare release ', Count);
  Result := Count;
end;

function TBare.Com: Integer;
begin
  Result := 11;
end;

function TBare.Pas: Integer;
begin
  Result := 14;
end;

function TComOnly.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write('  com only query');
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
  WriteLn(' ', Result = 0);
end;

function TComOnly._AddRef: Integer;
begin
  Inc(Count);
  WriteLn('  com only addref ', Count);
  Result := Count;
end;

function TComOnly._Release: Integer;
begin
  Dec(Count);
  WriteLn('  com only release ', Count);
  Result := Count;
end;

function TComOnly.Com: Integer;
begin
  Result := 31;
end;

function TCounted.Com: Integer;
begin
  Result := 21;
end;

function TCounted.Pas: Integer;
begin
  Result := 24;
end;

procedure TakeConst(const U: IInterface);
begin
  WriteLn('  take const ', U <> nil);
end;

procedure TakeValue(U: IInterface);
begin
  WriteLn('  take value ', U <> nil);
end;

procedure TakeUnnamed(U: IInterface);
begin
  WriteLn('  take unnamed');
end;

procedure FromConst(const C: ICom);
var
  U: IInterface;
begin
  WriteLn('from const');
  U := C;
  U := nil;
  WriteLn('from const end');
end;

procedure FromVar(var C: ICom);
var
  U: IInterface;
begin
  WriteLn('from var');
  U := C;
  U := nil;
  WriteLn('from var end');
end;

procedure Local(L: TLogged);
var
  C: ICom;
  C2: ICom2;
  U: IInterface;
  P: IPas;
  H: THolder;
  A: array of IInterface;
begin
  WriteLn('local');
  C := ICom(L);
  U := C;
  WriteLn(' ', U <> nil);
  WriteLn(' query ', U.QueryInterface(IPas, P) = S_OK);
  WriteLn(' ', P.Pas);
  P := nil;
  WriteLn(' as ', (U as IPas).Pas);
  WriteLn(' counts ', U._AddRef, ' ', U._Release);
  WriteLn(' compared');
  if U = (C as IInterface) then WriteLn(' equal') else WriteLn(' unequal');
  U := nil;
  WriteLn(' again');
  U := C;
  U := C;
  U := nil;
  WriteLn(' descendant');
  C2 := ICom2(L);
  U := C2;
  U := nil;
  C2 := nil;
  WriteLn(' global');
  GlobalCom := C;
  U := GlobalCom;
  U := nil;
  GlobalCom := nil;
  WriteLn(' to global');
  GlobalUnk := C;
  GlobalUnk := nil;
  WriteLn(' field');
  H := THolder.Create;
  H.Com := C;
  U := H.Com;
  U := nil;
  H.Unk := C;
  H.Unk := nil;
  H.Com := nil;
  H.Free;
  WriteLn(' element');
  SetLength(A, 1);
  A[0] := C;
  A := nil;
  WriteLn(' parameters');
  TakeConst(C);
  TakeValue(C);
  TakeUnnamed(C);
  FromConst(C);
  FromVar(C);
  WriteLn(' inline');
  var V: IInterface := C;
  V := nil;
  WriteLn(' nil');
  C := nil;
  U := C;
  WriteLn(' ', U = nil);
  TakeConst(C);
  WriteLn('local end');
end;

procedure Bare;
var
  B: TBare;
  C: ICom;
  U: IInterface;
  P: IPas;
begin
  WriteLn('bare');
  B := TBare.Create;
  C := B;
  U := C;
  P := U as IPas;
  WriteLn(' ', P.Pas);
  P := nil;
  WriteLn(' ', Supports(U, IPas));
  U := nil;
  C := nil;
  WriteLn(' count ', B.Count);
  B.Free;
  WriteLn('bare end');
end;

procedure ComOnly;
var
  B: TComOnly;
  C: ICom;
  U: IInterface;
begin
  WriteLn('com only');
  B := TComOnly.Create;
  C := B;
  U := C;
  WriteLn(' ', Supports(U, ICom));
  U := nil;
  C := nil;
  WriteLn(' count ', B.Count);
  B.Free;
  WriteLn('com only end');
end;

procedure Counted;
var
  C: ICom;
  U: IInterface;
  T: TCounted;
begin
  WriteLn('counted');
  T := TCounted.Create;
  C := T;
  WriteLn(' ', T.RefCount);
  U := C;
  WriteLn(' ', T.RefCount);
  C := nil;
  WriteLn(' ', T.RefCount, ' ', (U as IPas).Pas);
  U := nil;
  WriteLn('counted end');
end;

procedure Foreign;
var
  Stream: IStream;
  U: IInterface;
begin
  WriteLn('foreign');
  if CreateStreamOnHGlobal(0, True, Stream) <> S_OK then WriteLn(' no stream');
  U := Stream;
  WriteLn(' ', U <> nil, ' ', Supports(U, IStream), ' ', Supports(U, IPersistFile));
  U := nil;
  Stream := nil;
  WriteLn('foreign end');
end;

var
  L: TLogged;
begin
  L := TLogged.Create;
  Local(L);
  WriteLn('count ', L.Count);
  L.Free;
  Bare;
  ComOnly;
  Counted;
  Foreign;
  WriteLn('end');
end.

(* Output:
local
  addref 1
  addref 2
 TRUE
 query   query IPas  addref 3
 TRUE
TRUE
 4
  release 2
 as   query IPas  addref 3
 TRUE
4
 counts   addref 4
4   release 3
3
 compared
  query IInterface  addref 4
 TRUE
 unequal
  release 3
 again
  addref 4
  addref 5
  release 4
  release 3
 descendant
  addref 4
  addref 5
  release 4
  release 3
 global
  addref 4
  addref 5
  release 4
  release 3
 to global
  addref 4
  release 3
 field
  addref 4
  addref 5
  release 4
  addref 5
  release 4
  release 3
 element
  addref 4
  release 3
 parameters
  take const TRUE
  addref 4
  take value TRUE
  release 3
  take unnamed
from const
  addref 4
  release 3
from const end
from var
  addref 4
  release 3
from var end
 inline
  addref 4
  release 3
 nil
  release 2
 TRUE
  take const FALSE
local end
  release 1
  release 0
count 0
bare
  bare addref 1
  bare addref 2
  bare query  bare addref 3
 TRUE
 14
  bare release 2
   bare query  bare addref 3
 TRUE
  bare release 2
TRUE
  bare release 1
  bare release 0
 count 0
bare end
com only
  com only addref 1
  com only addref 2
   com only query  com only addref 3
 TRUE
  com only release 2
TRUE
  com only release 1
  com only release 0
 count 0
com only end
counted
 1
 2
 1 24
counted end
foreign
 TRUE TRUE FALSE
foreign end
end
*)

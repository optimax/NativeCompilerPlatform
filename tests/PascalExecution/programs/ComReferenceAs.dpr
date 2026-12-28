program ComReferenceAs;

{ A COM reference's as cast to a COM interface, as dcc64 37.0 asks and counts it (TO-DO-PAS "Native Pascal: A COM
  Reference's as Asks Its Object's QueryInterface"): the object's own QueryInterface is called once, for the interface
  asked, also where it is the reference's own interface or a base of it, and counts the reference it gives once, whatever
  place takes it (a local, a global, an object's field, an array's element, an inline variable, a with statement, the
  variable cast itself) or in an expression or a const argument, kept to the routine's end; a source read from a const or
  var parameter, a global or an object's field is not counted for the query; a refusal is EIntfCastError, the place
  unchanged; nil gives nil, asking nothing. A class with its own QueryInterface, _AddRef and _Release shows the calls,
  one that does not list IInterface too; a TInterfacedObject's RefCount, and a stream of Windows' own refusing an
  interface, beside them. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, Winapi.ActiveX, System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{22222222-2222-4333-8444-555555555571}']
    function Com: Integer; stdcall;
  end;

  ICom2 = interface(ICom)
    ['{22222222-2222-4333-8444-555555555572}']
    function Com2: Integer; stdcall;
  end;

  IOther = interface(IUnknown)
    ['{22222222-2222-4333-8444-555555555573}']
    function Other: Integer; stdcall;
  end;

  INotListed = interface(IUnknown)
    ['{22222222-2222-4333-8444-555555555574}']
    function NotListed: Integer; stdcall;
  end;

  TLogged = class(TObject, IInterface, ICom, ICom2, IOther)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Com2: Integer; stdcall;
    function Other: Integer; stdcall;
  end;

  { A COM class that does not list IInterface. }
  TBare = class(TObject, ICom)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
  end;

  TCounted = class(TInterfacedObject, ICom, ICom2, IOther)
    function Com: Integer; stdcall;
    function Com2: Integer; stdcall;
    function Other: Integer; stdcall;
    destructor Destroy; override;
  end;

  THolder = class
    Field: IOther;
    Source: ICom;
  end;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write('  query');
  if IsEqualGUID(IID, ICom) then Write(' ICom')
  else if IsEqualGUID(IID, ICom2) then Write(' ICom2')
  else if IsEqualGUID(IID, IOther) then Write(' IOther')
  else if IsEqualGUID(IID, INotListed) then Write(' INotListed')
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

function TLogged.Other: Integer;
begin
  Result := 3;
end;

function TBare.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  WriteLn('  bare query');
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
end;

function TBare._AddRef: Integer;
begin
  WriteLn('  bare addref');
  Result := 2;
end;

function TBare._Release: Integer;
begin
  WriteLn('  bare release');
  Result := 1;
end;

function TBare.Com: Integer;
begin
  Result := 21;
end;

function TCounted.Com: Integer;
begin
  Result := 11;
end;

function TCounted.Com2: Integer;
begin
  Result := 12;
end;

function TCounted.Other: Integer;
begin
  Result := 13;
end;

destructor TCounted.Destroy;
begin
  WriteLn('  destroy');
  inherited;
end;

var
  Global: IOther;
  GlobalSource: ICom;

procedure TakeConst(const O: IOther);
begin
  WriteLn('  take const ', O.Other);
end;

procedure Same(L: TLogged);
var
  C, D: ICom;
begin
  WriteLn('same');
  C := L;
  D := C as ICom;
  WriteLn(' ', D.Com);
  D := nil;
  C := nil;
  WriteLn('same end');
end;

procedure ToBase(L: TLogged);
var
  C2: ICom2;
  C: ICom;
begin
  WriteLn('to base');
  C2 := L;
  C := C2 as ICom;
  WriteLn(' ', C.Com);
  C := nil;
  C2 := nil;
  WriteLn('to base end');
end;

procedure ToDescendant(L: TLogged);
var
  C2: ICom2;
  C: ICom;
begin
  WriteLn('to descendant');
  C := ICom(L);
  C2 := C as ICom2;
  WriteLn(' ', C2.Com2);
  WriteLn(' again');
  C2 := C as ICom2;
  C2 := nil;
  C := nil;
  WriteLn('to descendant end');
end;

procedure Unrelated(L: TLogged);
var
  C: ICom;
  O: IOther;
begin
  WriteLn('unrelated');
  C := ICom(L);
  O := C as IOther;
  WriteLn(' ', O.Other);
  O := nil;
  C := nil;
  WriteLn('unrelated end');
end;

procedure Refused(L: TLogged);
var
  C: ICom;
  O: IOther;
  N: INotListed;
begin
  WriteLn('refused');
  C := ICom(L);
  O := C as IOther;
  try
    N := C as INotListed;
    WriteLn(' not reached');
  except
    on E: Exception do WriteLn(' ', E.ClassName, ': ', E.Message);
  end;
  WriteLn(' ', N = nil, ' ', O.Other);
  O := nil;
  C := nil;
  WriteLn('refused end');
end;

procedure NilSource;
var
  C: ICom;
  O: IOther;
begin
  WriteLn('nil');
  C := nil;
  O := C as IOther;
  WriteLn(' ', O = nil);
  WriteLn('nil end');
end;

procedure InExpression(L: TLogged);
var
  C: ICom;
begin
  WriteLn('expression');
  C := ICom(L);
  WriteLn(' ', (C as IOther).Other);
  WriteLn(' ', (C as ICom2).Com2);
  TakeConst(C as IOther);
  C := nil;
  WriteLn('expression end');
end;

procedure WithStatement(L: TLogged);
var
  C: ICom;
begin
  WriteLn('with');
  C := ICom(L);
  with C as IOther do
    WriteLn(' ', Other);
  WriteLn(' after');
  C := nil;
  WriteLn('with end');
end;

procedure Places(L: TLogged);
var
  C: ICom;
  H: THolder;
  A: array[0..1] of IOther;
begin
  WriteLn('places');
  C := ICom(L);
  Global := C as IOther;
  H := THolder.Create;
  H.Field := C as IOther;
  A[1] := C as IOther;
  WriteLn(' held');
  Global := nil;
  H.Field := nil;
  A[1] := nil;
  H.Free;
  C := nil;
  WriteLn('places end');
end;

procedure InlineVariable(L: TLogged);
var
  C: ICom;
begin
  WriteLn('inline');
  C := ICom(L);
  var O := C as IOther;
  WriteLn(' ', O.Other);
  O := nil;
  C := nil;
  WriteLn('inline end');
end;

procedure SelfAssign(L: TLogged);
var
  C: ICom;
begin
  WriteLn('self assign');
  C := ICom(L);
  C := C as ICom2;
  WriteLn(' ', C.Com);
  C := nil;
  WriteLn('self assign end');
end;

procedure Nested(L: TLogged);
var
  C: ICom;
  O: IOther;
begin
  WriteLn('nested');
  C := ICom(L);
  O := (C as ICom2) as IOther;
  WriteLn(' ', O.Other);
  O := nil;
  C := nil;
  WriteLn('nested end');
end;

procedure InLoop(L: TLogged);
var
  C: ICom;
  I: Integer;
begin
  WriteLn('loop');
  C := ICom(L);
  for I := 1 to 2 do
    WriteLn(' ', (C as IOther).Other);
  C := nil;
  WriteLn('loop end');
end;

procedure FromConst(const C: ICom);
var
  O: IOther;
begin
  WriteLn('from const');
  O := C as IOther;
  WriteLn(' ', O.Other);
  O := nil;
  WriteLn('from const end');
end;

procedure FromVar(var C: ICom);
var
  O: IOther;
begin
  WriteLn('from var');
  O := C as IOther;
  WriteLn(' ', O.Other);
  O := nil;
  WriteLn('from var end');
end;

procedure Sources(L: TLogged);
var
  C: ICom;
  H: THolder;
  O: IOther;
begin
  WriteLn('sources');
  C := ICom(L);
  FromConst(C);
  FromVar(C);
  C := nil;
  WriteLn('from global');
  GlobalSource := ICom(L);
  O := GlobalSource as IOther;
  WriteLn(' ', O.Other);
  O := nil;
  GlobalSource := nil;
  WriteLn('from field');
  H := THolder.Create;
  H.Source := ICom(L);
  O := H.Source as IOther;
  WriteLn(' ', O.Other);
  O := nil;
  H.Source := nil;
  H.Free;
  WriteLn('sources end');
end;

procedure Bare;
var
  B: TBare;
  C, D: ICom;
begin
  WriteLn('bare');
  B := TBare.Create;
  C := B;
  D := C as ICom;
  WriteLn(' ', D.Com);
  D := nil;
  C := nil;
  B.Free;
  WriteLn('bare end');
end;

procedure Counted;
var
  T: TCounted;
  C: ICom;
  C2: ICom2;
  O: IOther;
begin
  WriteLn('counted');
  T := TCounted.Create;
  C := T;
  WriteLn(' ', T.RefCount);
  C2 := C as ICom2;
  WriteLn(' ', T.RefCount, ' ', C2.Com2);
  O := C2 as IOther;
  WriteLn(' ', T.RefCount, ' ', O.Other);
  C2 := nil;
  O := nil;
  WriteLn(' ', T.RefCount);
  C := nil;
  WriteLn('counted end');
end;

procedure Foreign;
var
  Stream: IStream;
  Persist: IPersistFile;
begin
  WriteLn('foreign');
  if CreateStreamOnHGlobal(0, True, Stream) <> S_OK then WriteLn(' no stream');
  try
    Persist := Stream as IPersistFile;
    WriteLn(' not reached');
  except
    on E: Exception do WriteLn(' ', E.ClassName, ': ', E.Message);
  end;
  WriteLn(' ', Persist = nil);
  Stream := Stream as IStream;
  WriteLn(' ', Stream <> nil);
  Stream := nil;
  WriteLn('foreign end');
end;

var
  L: TLogged;
begin
  L := TLogged.Create;
  Same(L);
  ToBase(L);
  ToDescendant(L);
  Unrelated(L);
  Refused(L);
  NilSource;
  InExpression(L);
  WithStatement(L);
  Places(L);
  InlineVariable(L);
  SelfAssign(L);
  Nested(L);
  InLoop(L);
  Sources(L);
  WriteLn('count ', L.Count);
  L.Free;
  Bare;
  Counted;
  Foreign;
  WriteLn('end');
end.
(* Output:
same
  addref 1
  query ICom  addref 2
 TRUE
 1
  release 1
  release 0
same end
to base
  addref 1
  query ICom  addref 2
 TRUE
 1
  release 1
  release 0
to base end
to descendant
  addref 1
  query ICom2  addref 2
 TRUE
 2
 again
  query ICom2  addref 3
 TRUE
  release 2
  release 1
  release 0
to descendant end
unrelated
  addref 1
  query IOther  addref 2
 TRUE
 3
  release 1
  release 0
unrelated end
refused
  addref 1
  query IOther  addref 2
 TRUE
  query INotListed FALSE
 EIntfCastError: Interface not supported
 TRUE 3
  release 1
  release 0
refused end
nil
 TRUE
nil end
expression
  addref 1
   query IOther  addref 2
 TRUE
3
   query ICom2  addref 3
 TRUE
2
  query IOther  addref 4
 TRUE
  take const 3
  release 3
expression end
  release 2
  release 1
  release 0
with
  addref 1
  query IOther  addref 2
 TRUE
 3
 after
  release 1
with end
  release 0
places
  addref 1
  query IOther  addref 2
 TRUE
  query IOther  addref 3
 TRUE
  query IOther  addref 4
 TRUE
 held
  release 3
  release 2
  release 1
  release 0
places end
inline
  addref 1
  query IOther  addref 2
 TRUE
 3
  release 1
  release 0
inline end
self assign
  addref 1
  query ICom2  addref 2
 TRUE
  release 1
 1
  release 0
self assign end
nested
  addref 1
  query ICom2  addref 2
 TRUE
  query IOther  addref 3
 TRUE
 3
  release 2
  release 1
nested end
  release 0
loop
  addref 1
   query IOther  addref 2
 TRUE
3
   query IOther  addref 3
 TRUE
  release 2
3
  release 1
loop end
  release 0
sources
  addref 1
from const
  query IOther  addref 2
 TRUE
 3
  release 1
from const end
from var
  query IOther  addref 2
 TRUE
 3
  release 1
from var end
  release 0
from global
  addref 1
  query IOther  addref 2
 TRUE
 3
  release 1
  release 0
from field
  addref 1
  query IOther  addref 2
 TRUE
 3
  release 1
  release 0
sources end
count 0
bare
  bare addref
  bare query
  bare addref
 21
  bare release
  bare release
bare end
counted
 1
 2 12
 3 13
 1
  destroy
counted end
foreign
 EIntfCastError: Interface not supported
 TRUE
 TRUE
foreign end
end
*)

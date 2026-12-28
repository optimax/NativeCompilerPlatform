program ComAsCounts;

{ An object's or a Pascal interface's as cast to a COM interface, counted as dcc64 37.0 counts it (TO-DO-PAS "Native
  Pascal: A COM Interface's as Counted Once"): the QueryInterface of the object's IInterface, or of the interface, gives
  the reference, counted once, by QueryInterface, whatever place takes it (a local, a global, an object's field, an
  array's element, an inline variable) or in an expression, kept to the routine's end; a place's old reference released
  after the query; a refusal EIntfCastError, the place unchanged; a nil object nil, asking nothing. A class with its own
  QueryInterface, _AddRef and _Release shows the calls. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{22222222-2222-4333-8444-555555555551}']
    function Com: Integer; stdcall;
  end;

  INotListed = interface(IUnknown)
    ['{22222222-2222-4333-8444-555555555552}']
    function NotListed: Integer; stdcall;
  end;

  IPas = interface
    ['{22222222-2222-4333-8444-555555555553}']
    function Pas: Integer;
  end;

  TLogged = class(TObject, IInterface, ICom, IPas)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Pas: Integer;
  end;

  THolder = class
    Field: ICom;
  end;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write('  query');
  if IsEqualGUID(IID, ICom) then Write(' ICom')
  else if IsEqualGUID(IID, INotListed) then Write(' INotListed')
  else if IsEqualGUID(IID, IPas) then Write(' IPas')
  else if IsEqualGUID(IID, IInterface) then Write(' IInterface')
  else Write(' other');
  WriteLn;
  if GetInterface(IID, Obj) then
    Result := 0
  else
    Result := E_NOINTERFACE;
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

function TLogged.Pas: Integer;
begin
  Result := 2;
end;

var
  Global: ICom;

procedure Local(L: TLogged);
var
  C: ICom;
begin
  WriteLn('local');
  C := L as ICom;
  WriteLn(' com ', C.Com);
  WriteLn(' again');
  C := L as ICom;
  WriteLn(' nil');
  C := nil;
  WriteLn('local end');
end;

procedure InExpression(L: TLogged);
begin
  WriteLn('expression');
  WriteLn(' com ', (L as ICom).Com);
  WriteLn('expression end');
end;

procedure FromPascal(L: TLogged);
var
  P: IPas;
  C: ICom;
begin
  WriteLn('from pascal');
  P := L;
  WriteLn(' as');
  C := P as ICom;
  WriteLn(' com ', C.Com, ' ', (P as ICom).Com);
  C := nil;
  P := nil;
  WriteLn('from pascal end');
end;

procedure Places(L: TLogged);
var
  H: THolder;
  A: array[0..1] of ICom;
begin
  WriteLn('places');
  Global := L as ICom;
  H := THolder.Create;
  H.Field := L as ICom;
  A[1] := L as ICom;
  WriteLn(' held ', Global <> nil, ' ', H.Field <> nil, ' ', A[1] <> nil, ' ', A[0] = nil);
  Global := nil;
  H.Field := nil;
  A[1] := nil;
  H.Free;
  WriteLn('places end');
end;

procedure InlineVariable(L: TLogged);
begin
  WriteLn('inline');
  var C := L as ICom;
  WriteLn(' com ', C.Com);
  C := nil;
  WriteLn('inline end');
end;

procedure Refused(L: TLogged);
var
  C: ICom;
  N: INotListed;
begin
  WriteLn('refused');
  C := L as ICom;
  try
    N := L as INotListed;
    WriteLn(' not reached');
  except
    on E: Exception do WriteLn(' ', E.ClassName, ': ', E.Message);
  end;
  WriteLn(' kept ', C.Com, ' ', N = nil);
  C := nil;
  WriteLn('refused end');
end;

procedure InLoop(L: TLogged);
var
  I: Integer;
begin
  WriteLn('loop');
  for I := 1 to 2 do
    WriteLn(' com ', (L as ICom).Com);
  WriteLn('loop end');
end;

procedure NilObject;
var
  L: TLogged;
  C: ICom;
begin
  WriteLn('nil object');
  L := nil;
  C := L as ICom;
  WriteLn(' nil ', C = nil);
end;

var
  L: TLogged;
begin
  L := TLogged.Create;
  Local(L);
  InExpression(L);
  FromPascal(L);
  Places(L);
  InlineVariable(L);
  Refused(L);
  InLoop(L);
  NilObject;
  WriteLn('count ', L.Count);
  L.Free;
  WriteLn('end');
end.
(* Output:
local
  query ICom
  addref 1
 com 1
 again
  query ICom
  addref 2
  release 1
 nil
  release 0
local end
expression
 com   query ICom
  addref 1
1
expression end
  release 0
from pascal
  addref 1
 as
  query ICom
  addref 2
 com 1   query ICom
  addref 3
1
  release 2
  release 1
from pascal end
  release 0
places
  query ICom
  addref 1
  query ICom
  addref 2
  query ICom
  addref 3
 held TRUE TRUE TRUE TRUE
  release 2
  release 1
  release 0
places end
inline
  query ICom
  addref 1
 com 1
  release 0
inline end
refused
  query ICom
  addref 1
  query INotListed
 EIntfCastError: Interface not supported
 kept 1 TRUE
  release 0
refused end
loop
 com   query ICom
  addref 1
1
 com   query ICom
  addref 2
  release 1
1
loop end
  release 0
nil object
 nil TRUE
count 0
end
*)

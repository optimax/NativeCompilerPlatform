program ComReferenceAsPascal;

{ A COM reference's as cast to a Native Pascal interface, IInterface too, as dcc64 37.0 asks and counts it (TO-DO-PAS
  "Native Pascal: A COM Reference's as to a Pascal Interface"): the object's own QueryInterface is called once, for the
  interface asked, a descendant of the one a place takes too, and counts the reference it gives once, whatever takes it (a
  local, an inline variable, a with statement, a function's result, an expression or a const argument, kept to the
  routine's end); a source that is a COM interface's descendant, a const or var parameter, a global or an object's field
  is not counted for the query; a refusal is EIntfCastError, the place unchanged; nil gives nil, asking nothing. A class
  with its own QueryInterface, _AddRef and _Release shows the calls, one that does not list IInterface refusing it too; a
  TInterfacedObject's RefCount, and a stream of Windows' own, which has no Pascal interface, beside them. dcc64's
  output. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, Winapi.ActiveX, System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{22222222-2222-4333-8444-555555555591}']
    function Com: Integer; stdcall;
  end;

  ICom2 = interface(ICom)
    ['{22222222-2222-4333-8444-555555555592}']
    function Com2: Integer; stdcall;
  end;

  IPas = interface
    ['{22222222-2222-4333-8444-555555555595}']
    function Pas: Integer;
  end;

  IPas2 = interface(IPas)
    ['{22222222-2222-4333-8444-555555555596}']
    function Pas2: Integer;
  end;

  IPasNotListed = interface
    ['{22222222-2222-4333-8444-555555555597}']
    function PasNotListed: Integer;
  end;

  TLogged = class(TObject, IInterface, ICom, ICom2, IPas, IPas2)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Com2: Integer; stdcall;
    function Pas: Integer;
    function Pas2: Integer;
  end;

  TBare = class(TObject, ICom, IPas)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Pas: Integer;
  end;

  TCounted = class(TInterfacedObject, ICom, IPas)
    function Com: Integer; stdcall;
    function Pas: Integer;
  end;

  THolder = class
    Field: ICom;
  end;

var
  GlobalCom: ICom;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write('  query');
  if IsEqualGUID(IID, ICom) then Write(' ICom')
  else if IsEqualGUID(IID, ICom2) then Write(' ICom2')
  else if IsEqualGUID(IID, IPas) then Write(' IPas')
  else if IsEqualGUID(IID, IPas2) then Write(' IPas2')
  else if IsEqualGUID(IID, IPasNotListed) then Write(' IPasNotListed')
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

function TLogged.Pas2: Integer;
begin
  Result := 5;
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

function TCounted.Com: Integer;
begin
  Result := 21;
end;

function TCounted.Pas: Integer;
begin
  Result := 24;
end;

procedure TakeConst(const P: IPas);
begin
  WriteLn('  take const ', P.Pas);
end;

function AsPas(const C: ICom): IPas;
begin
  WriteLn('  as pas');
  Result := C as IPas;
end;

procedure Listed(L: TLogged);
var
  C: ICom;
  P: IPas;
begin
  WriteLn('listed');
  C := ICom(L);
  P := C as IPas;
  WriteLn(' ', P.Pas);
  P := C as IPas;
  WriteLn(' again ', P.Pas);
  P := nil;
  C := nil;
  WriteLn('listed end');
end;

procedure Descendant(L: TLogged);
var
  C: ICom;
  P2: IPas2;
  P: IPas;
begin
  WriteLn('descendant');
  C := ICom(L);
  P2 := C as IPas2;
  WriteLn(' ', P2.Pas2);
  P := C as IPas2;
  WriteLn(' ', P.Pas);
  P := nil;
  P2 := nil;
  C := nil;
  WriteLn('descendant end');
end;

procedure Refused(L: TLogged);
var
  C: ICom;
  N: IPasNotListed;
begin
  WriteLn('refused');
  C := ICom(L);
  try
    N := C as IPasNotListed;
    WriteLn(' not refused');
  except
    on E: Exception do WriteLn(' ', E.ClassName);
  end;
  WriteLn(' ', N = nil);
  C := nil;
  WriteLn('refused end');
end;

procedure ToInterface(L: TLogged);
var
  C: ICom;
  U: IInterface;
begin
  WriteLn('to IInterface');
  C := ICom(L);
  U := C as IInterface;
  WriteLn(' ', U <> nil);
  WriteLn(' ', (U as IPas).Pas);
  U := nil;
  C := nil;
  WriteLn('to IInterface end');
end;

procedure NilSource;
var
  C: ICom;
  P: IPas;
begin
  WriteLn('nil');
  C := nil;
  P := C as IPas;
  WriteLn(' ', P = nil);
  WriteLn('nil end');
end;

procedure InExpression(L: TLogged);
var
  C: ICom;
begin
  WriteLn('in expression');
  C := ICom(L);
  WriteLn(' ', (C as IPas).Pas);
  TakeConst(C as IPas);
  if (C as IPas2) <> nil then WriteLn(' compared');
  WriteLn(' still in expression');
  C := nil;
  WriteLn('in expression end');
end;

procedure WithStatement(L: TLogged);
var
  C: ICom;
begin
  WriteLn('with');
  C := ICom(L);
  with C as IPas do
    WriteLn(' ', Pas);
  WriteLn(' after with');
  C := nil;
  WriteLn('with end');
end;

procedure InlineVariable(L: TLogged);
begin
  WriteLn('inline');
  var C: ICom := ICom(L);
  var P := C as IPas;
  WriteLn(' ', P.Pas);
  P := nil;
  C := nil;
  WriteLn('inline end');
end;

procedure FunctionResult(L: TLogged);
var
  C: ICom;
  P: IPas;
begin
  WriteLn('function result');
  C := ICom(L);
  P := AsPas(C);
  WriteLn(' ', P.Pas);
  P := nil;
  C := nil;
  WriteLn('function result end');
end;

procedure FromComDescendant(L: TLogged);
var
  C2: ICom2;
  P: IPas;
begin
  WriteLn('from ICom2');
  C2 := ICom2(L);
  P := C2 as IPas;
  WriteLn(' ', P.Pas);
  P := nil;
  C2 := nil;
  WriteLn('from ICom2 end');
end;

procedure FromConst(const C: ICom);
var
  P: IPas;
begin
  WriteLn('from const');
  P := C as IPas;
  WriteLn(' ', P.Pas);
  P := nil;
  WriteLn('from const end');
end;

procedure FromVar(var C: ICom);
var
  P: IPas;
begin
  WriteLn('from var');
  P := C as IPas;
  WriteLn(' ', P.Pas);
  P := nil;
  WriteLn('from var end');
end;

procedure Sources(L: TLogged);
var
  C: ICom;
  H: THolder;
  P: IPas;
begin
  WriteLn('sources');
  C := ICom(L);
  FromConst(C);
  FromVar(C);
  GlobalCom := C;
  WriteLn(' global');
  P := GlobalCom as IPas;
  WriteLn(' ', P.Pas);
  P := nil;
  GlobalCom := nil;
  H := THolder.Create;
  H.Field := C;
  WriteLn(' field');
  P := H.Field as IPas;
  WriteLn(' ', P.Pas);
  P := nil;
  H.Field := nil;
  H.Free;
  C := nil;
  WriteLn('sources end');
end;

procedure Bare;
var
  B: TBare;
  C: ICom;
  P: IPas;
begin
  WriteLn('bare');
  B := TBare.Create;
  C := B;
  P := C as IPas;
  WriteLn(' ', P.Pas);
  P := nil;
  try
    WriteLn(' ', (C as IInterface) <> nil);
  except
    on E: Exception do WriteLn(' ', E.ClassName);
  end;
  C := nil;
  WriteLn(' count ', B.Count);
  B.Free;
  WriteLn('bare end');
end;

procedure Counted;
var
  C: ICom;
  P: IPas;
begin
  WriteLn('counted');
  C := TCounted.Create;
  P := C as IPas;
  WriteLn(' ', P.Pas, ' ', (P as TCounted).RefCount);
  C := nil;
  WriteLn(' ', (P as TCounted).RefCount);
  P := nil;
  WriteLn('counted end');
end;

procedure Foreign;
var
  Stream: IStream;
  P: IPas;
begin
  WriteLn('foreign');
  if CreateStreamOnHGlobal(0, True, Stream) <> S_OK then WriteLn(' no stream');
  try
    P := Stream as IPas;
    WriteLn(' not refused');
  except
    on E: Exception do WriteLn(' ', E.ClassName);
  end;
  WriteLn(' ', (Stream as IInterface) <> nil);
  Stream := nil;
  WriteLn('foreign end');
end;

var
  L: TLogged;
begin
  L := TLogged.Create;
  Listed(L);
  Descendant(L);
  Refused(L);
  ToInterface(L);
  NilSource;
  InExpression(L);
  WithStatement(L);
  InlineVariable(L);
  FunctionResult(L);
  FromComDescendant(L);
  Sources(L);
  WriteLn('count ', L.Count);
  L.Free;
  Bare;
  Counted;
  Foreign;
  WriteLn('end');
end.
(* Output:
listed
  addref 1
  query IPas  addref 2
 TRUE
 4
  query IPas  addref 3
 TRUE
  release 2
 again 4
  release 1
  release 0
listed end
descendant
  addref 1
  query IPas2  addref 2
 TRUE
 5
  query IPas2  addref 3
 TRUE
 4
  release 2
  release 1
  release 0
descendant end
refused
  addref 1
  query IPasNotListed FALSE
 EIntfCastError
 TRUE
  release 0
refused end
to IInterface
  addref 1
  query IInterface  addref 2
 TRUE
 TRUE
   query IPas  addref 3
 TRUE
4
  release 2
  release 1
to IInterface end
  release 0
nil
 TRUE
nil end
in expression
  addref 1
   query IPas  addref 2
 TRUE
4
  query IPas  addref 3
 TRUE
  take const 4
  query IPas2  addref 4
 TRUE
 compared
 still in expression
  release 3
in expression end
  release 2
  release 1
  release 0
with
  addref 1
  query IPas  addref 2
 TRUE
 4
 after with
  release 1
with end
  release 0
inline
  addref 1
  query IPas  addref 2
 TRUE
 4
  release 1
  release 0
inline end
function result
  addref 1
  as pas
  query IPas  addref 2
 TRUE
 4
  release 1
  release 0
function result end
from ICom2
  addref 1
  query IPas  addref 2
 TRUE
 4
  release 1
  release 0
from ICom2 end
sources
  addref 1
from const
  query IPas  addref 2
 TRUE
 4
  release 1
from const end
from var
  query IPas  addref 2
 TRUE
 4
  release 1
from var end
  addref 2
 global
  query IPas  addref 3
 TRUE
 4
  release 2
  release 1
  addref 2
 field
  query IPas  addref 3
 TRUE
 4
  release 2
  release 1
  release 0
sources end
count 0
bare
  bare addref 1
  bare query  bare addref 2
 TRUE
 14
  bare release 1
   bare query FALSE
 EIntfCastError
  bare release 0
 count 0
bare end
counted
 24 2
 1
counted end
foreign
 EIntfCastError
 TRUE
foreign end
end
*)

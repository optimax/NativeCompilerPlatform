program InterfaceQueriedIntoBase;

{ An interface asked for by the GUID of a descendant into a variable of its base, as dcc64 37.0 stores and calls it (TO-DO-PAS
  "Native Pascal: An Interface Asked Into a Variable of Its Base as dcc64's"): QueryInterface(IPas2, P) of a P of IPas,
  called on a COM reference or a Native Pascal interface, an object's GetInterface and Supports of an interface or an object
  store the reference, counted once, the variable released first where it held one, and P's methods are its base's,
  called through it, its as cast and QueryInterface too; so into an IInterface, whose QueryInterface, _AddRef and _Release
  are the object's, and into a global, an object's field and a var parameter; a refusal leaves nil. A class with its own
  QueryInterface, _AddRef and _Release shows the calls. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{44444444-2222-4333-8444-555555555531}']
    function Com: Integer; stdcall;
  end;

  IPas = interface
    ['{44444444-2222-4333-8444-555555555535}']
    function Pas: Integer;
  end;

  IPas2 = interface(IPas)
    ['{44444444-2222-4333-8444-555555555536}']
    function Pas2: Integer;
  end;

  IPasNotListed = interface
    ['{44444444-2222-4333-8444-555555555537}']
    function PasNotListed: Integer;
  end;

  TLogged = class(TObject, IInterface, ICom, IPas, IPas2)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Pas: Integer;
    function Pas2: Integer;
  end;

  THolder = class
    Pas: IPas;
  end;

var
  GlobalPas: IPas;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write('  query');
  if IsEqualGUID(IID, ICom) then Write(' ICom')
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

function TLogged.Pas: Integer;
begin
  Result := 4;
end;

function TLogged.Pas2: Integer;
begin
  Result := 5;
end;

procedure IntoVar(var P: IPas; const C: ICom);
begin
  WriteLn(' into var ', C.QueryInterface(IPas2, P) = S_OK);
  WriteLn(' ', P.Pas);
end;

procedure Run(L: TLogged);
var
  C: ICom;
  P0: IPas;
  P: IPas;
  U: IInterface;
  H: THolder;
begin
  WriteLn('com query');
  C := ICom(L);
  WriteLn(' ', C.QueryInterface(IPas2, P) = S_OK);
  WriteLn(' ', P.Pas);
  WriteLn(' again ', C.QueryInterface(IPas2, P) = S_OK);
  WriteLn(' ', P.Pas, ' ', (P as IPas2).Pas2);
  P := nil;
  WriteLn('pascal query');
  P0 := L;
  WriteLn(' ', P0.QueryInterface(IPas2, P) = S_OK);
  WriteLn(' ', P.Pas);
  P := nil;
  WriteLn('get interface');
  WriteLn(' ', L.GetInterface(IPas2, P));
  WriteLn(' ', P.Pas);
  P := nil;
  WriteLn('supports');
  WriteLn(' ', Supports(P0, IPas2, P));
  WriteLn(' ', P.Pas);
  P := nil;
  WriteLn(' ', Supports(L, IPas2, P));
  WriteLn(' ', P.Pas);
  P := nil;
  WriteLn('unknown');
  WriteLn(' ', P0.QueryInterface(IPas2, U) = S_OK);
  WriteLn(' ', U.QueryInterface(IPas, P) = S_OK);
  WriteLn(' ', P.Pas);
  P := nil;
  WriteLn(' ', U._AddRef, ' ', U._Release);
  U := nil;
  WriteLn('places');
  WriteLn(' ', P0.QueryInterface(IPas2, GlobalPas) = S_OK);
  WriteLn(' ', GlobalPas.Pas);
  GlobalPas := nil;
  H := THolder.Create;
  WriteLn(' ', P0.QueryInterface(IPas2, H.Pas) = S_OK);
  WriteLn(' ', H.Pas.Pas);
  H.Pas := nil;
  H.Free;
  IntoVar(P, C);
  P := nil;
  WriteLn('refused');
  WriteLn(' ', P0.QueryInterface(IPasNotListed, P) = S_OK, ' ', P = nil);
  P0 := nil;
  C := nil;
  WriteLn('run end');
end;

var
  L: TLogged;
begin
  L := TLogged.Create;
  Run(L);
  WriteLn('count ', L.Count);
  L.Free;
  WriteLn('end');
end.

(* Output:
com query
  addref 1
   query IPas2  addref 2
 TRUE
TRUE
 4
 again   release 1
  query IPas2  addref 2
 TRUE
TRUE
 4   query IPas2  addref 3
 TRUE
5
  release 2
pascal query
  addref 3
   query IPas2  addref 4
 TRUE
TRUE
 4
  release 3
get interface
   addref 4
TRUE
 4
  release 3
supports
   query IPas2  addref 4
 TRUE
TRUE
 4
  release 3
   addref 4
  query IPas2  addref 5
 TRUE
  release 4
TRUE
 4
  release 3
unknown
   query IPas2  addref 4
 TRUE
TRUE
   query IPas  addref 5
 TRUE
TRUE
 4
  release 4
   addref 5
5   release 4
4
  release 3
places
   query IPas2  addref 4
 TRUE
TRUE
 4
  release 3
   query IPas2  addref 4
 TRUE
TRUE
 4
  release 3
 into var   query IPas2  addref 4
 TRUE
TRUE
 4
  release 3
refused
   query IPasNotListed FALSE
FALSE TRUE
  release 2
  release 1
run end
  release 0
count 0
end
*)

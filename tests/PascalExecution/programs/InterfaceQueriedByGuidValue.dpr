program InterfaceQueriedByGuidValue;

{ An interface asked for by a TGUID variable, not by its name, into a variable of a base, as dcc64 37.0 stores and calls it
  (TO-DO-PAS "Native Pascal: An Interface's Descendant Asked by a TGUID Variable Into a Variable of Its Base"):
  QueryInterface(G, P) of a P of IPas with G holding IPas2's or IPas3's GUID, or IPas's own, called on a COM reference or
  a Native Pascal interface, an object's GetInterface and Supports of an object, an interface or a COM reference store the
  reference, counted once, the variable released first where it held one, and P's methods are its base's, called through
  it, its as cast too; so into an IPas2 asked for IPas3, into an IInterface, whose QueryInterface, _AddRef and _Release are
  the object's, and into a global, an object's field and a var parameter; a refusal leaves nil. A class with its own
  QueryInterface, _AddRef and _Release shows the calls. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{66666666-2222-4333-8444-555555555541}']
    function Com: Integer; stdcall;
  end;

  IPas = interface
    ['{66666666-2222-4333-8444-555555555545}']
    function Pas: Integer;
  end;

  IPas2 = interface(IPas)
    ['{66666666-2222-4333-8444-555555555546}']
    function Pas2: Integer;
  end;

  IPas3 = interface(IPas2)
    ['{66666666-2222-4333-8444-555555555547}']
    function Pas3: Integer;
  end;

  TLogged = class(TObject, IInterface, ICom, IPas, IPas2, IPas3)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Pas: Integer;
    function Pas2: Integer;
    function Pas3: Integer;
  end;

  THolder = class
    Pas: IPas;
  end;

var
  GlobalPas: IPas;

function GuidName(const IID: TGUID): string;
begin
  if IsEqualGUID(IID, ICom) then Result := 'ICom'
  else if IsEqualGUID(IID, IPas) then Result := 'IPas'
  else if IsEqualGUID(IID, IPas2) then Result := 'IPas2'
  else if IsEqualGUID(IID, IPas3) then Result := 'IPas3'
  else if IsEqualGUID(IID, IInterface) then Result := 'IInterface'
  else Result := GUIDToString(IID);
end;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write('  query ', GuidName(IID));
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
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

function TLogged.Com: Integer; begin Result := 1; end;
function TLogged.Pas: Integer; begin Result := 4; end;
function TLogged.Pas2: Integer; begin Result := 5; end;
function TLogged.Pas3: Integer; begin Result := 6; end;

procedure IntoVar(const G: TGUID; var P: IPas; const C: ICom);
begin
  WriteLn('var param ', C.QueryInterface(G, P) = 0);
  WriteLn('  P.Pas ', P.Pas);
end;

procedure Queries;
var
  L: TLogged;
  C: ICom;
  X: IPas3;
  P: IPas;
  P2: IPas2;
  U: IInterface;
  G: TGUID;
  H: THolder;
  Found: Boolean;
begin
  WriteLn('queries');
  L := TLogged.Create;
  C := L;
  X := L;
  G := IPas2;
  WriteLn('C.QueryInterface(G, P) ', C.QueryInterface(G, P) = 0);
  WriteLn('  P.Pas ', P.Pas);
  G := IPas3;
  WriteLn('X.QueryInterface(G, P) ', X.QueryInterface(G, P) = 0);
  WriteLn('  P.Pas ', P.Pas);
  WriteLn('  P2 := P as IPas2');
  P2 := P as IPas2;
  WriteLn('  P2.Pas2 ', P2.Pas2);
  WriteLn('X.QueryInterface(G, P2) ', X.QueryInterface(G, P2) = 0);
  WriteLn('  P2.Pas ', P2.Pas, ' P2.Pas2 ', P2.Pas2);
  G := IPas;
  WriteLn('X.QueryInterface(G, P) ', X.QueryInterface(G, P) = 0);
  WriteLn('  P.Pas ', P.Pas);
  G := IPas2;
  WriteLn('L.GetInterface(G, P) ', L.GetInterface(G, P));
  WriteLn('  P.Pas ', P.Pas);
  WriteLn('Supports(L, G, P) ', Supports(L, G, P));
  WriteLn('  P.Pas ', P.Pas);
  WriteLn('Supports(X, G, P) ', Supports(X, G, P));
  WriteLn('  P.Pas ', P.Pas);
  WriteLn('Supports(C, G, P) ', Supports(C, G, P));
  WriteLn('  P.Pas ', P.Pas);
  G := IPas3;
  WriteLn('C.QueryInterface(G, U) ', C.QueryInterface(G, U) = 0);
  WriteLn('  U.QueryInterface(IPas, P) ', U.QueryInterface(IPas, P) = 0);
  WriteLn('  P.Pas ', P.Pas);
  WriteLn('  U._AddRef ', U._AddRef);
  WriteLn('  U._Release ', U._Release);
  G := IPas2;
  WriteLn('X.QueryInterface(G, GlobalPas) ', X.QueryInterface(G, GlobalPas) = 0);
  WriteLn('  GlobalPas.Pas ', GlobalPas.Pas);
  H := THolder.Create;
  WriteLn('X.QueryInterface(G, H.Pas) ', X.QueryInterface(G, H.Pas) = 0);
  WriteLn('  H.Pas.Pas ', H.Pas.Pas);
  IntoVar(G, P, C);
  G := StringToGUID('{66666666-2222-4333-8444-555555555599}');
  WriteLn('C.QueryInterface(G, P) none ', C.QueryInterface(G, P) = 0, ' ', P = nil);
  Found := Supports(X, G, P);
  WriteLn('Supports none ', Found, ' ', P = nil);
  GlobalPas := nil;
  H.Pas := nil;
  H.Free;
  WriteLn('end');
end;

begin
  Queries;
  WriteLn('done');
end.

(* Output:
queries
  addref 1
  addref 2
C.QueryInterface(G, P)   query IPas2  addref 3
 TRUE
TRUE
  P.Pas 4
X.QueryInterface(G, P)   release 2
  query IPas3  addref 3
 TRUE
TRUE
  P.Pas 4
  P2 := P as IPas2
  query IPas2  addref 4
 TRUE
  P2.Pas2 5
X.QueryInterface(G, P2)   release 3
  query IPas3  addref 4
 TRUE
TRUE
  P2.Pas 4 P2.Pas2 5
X.QueryInterface(G, P)   release 3
  query IPas  addref 4
 TRUE
TRUE
  P.Pas 4
L.GetInterface(G, P)   release 3
  addref 4
TRUE
  P.Pas 4
Supports(L, G, P)   release 3
  addref 4
  query IPas2  addref 5
 TRUE
  release 4
TRUE
  P.Pas 4
Supports(X, G, P)   release 3
  query IPas2  addref 4
 TRUE
TRUE
  P.Pas 4
Supports(C, G, P)   release 3
  query IPas2  addref 4
 TRUE
TRUE
  P.Pas 4
C.QueryInterface(G, U)   query IPas3  addref 5
 TRUE
TRUE
  U.QueryInterface(IPas, P)   release 4
  query IPas  addref 5
 TRUE
TRUE
  P.Pas 4
  U._AddRef   addref 6
6
  U._Release   release 5
5
X.QueryInterface(G, GlobalPas)   query IPas2  addref 6
 TRUE
TRUE
  GlobalPas.Pas 4
X.QueryInterface(G, H.Pas)   query IPas2  addref 7
 TRUE
TRUE
  H.Pas.Pas 4
var param   release 6
  query IPas2  addref 7
 TRUE
TRUE
  P.Pas 4
C.QueryInterface(G, P) none   release 6
  query {66666666-2222-4333-8444-555555555599} FALSE
FALSE TRUE
  query {66666666-2222-4333-8444-555555555599} FALSE
Supports none FALSE TRUE
  release 5
  release 4
end
  release 3
  release 2
  release 1
  release 0
done
*)

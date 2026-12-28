program InterfaceParameterEntryCounts;

{ A value parameter of an interface type, as dcc64 37.0 counts it on entry (TO-DO-PAS "Native Pascal: A Value Interface
  Parameter Counted Once at Entry as dcc64's"): a routine that names it counts it once, an _AddRef on entry and a _Release
  after its locals at its end (or where it raises or exits), a COM interface and a Native Pascal one alike, whatever the
  argument (a local, an object, a global, a function's Native Pascal result, an as cast to a Native Pascal or a COM
  interface, an interface converted to IInterface, nil), for a plain routine and a virtual method, and also where the
  routine assigns it, takes its address, gives it to a var parameter, a nested routine reads it or an anonymous method
  captures it (which counts its own copy too); one the routine does not name is not counted. Several objects of a class with
  its own _AddRef and _Release show the order. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{44444444-2222-4333-8444-555555555521}']
    function Com: Integer; stdcall;
  end;

  ICom2 = interface(ICom)
    ['{44444444-2222-4333-8444-555555555522}']
    function Com2: Integer; stdcall;
  end;

  IPas = interface
    ['{44444444-2222-4333-8444-555555555525}']
    function Pas: Integer;
  end;

  IPas2 = interface(IPas)
    ['{44444444-2222-4333-8444-555555555526}']
    function Pas2: Integer;
  end;

  TLogged = class(TObject, IInterface, ICom, ICom2, IPas, IPas2)
    Count: Integer;
    Name: string;
    Tag: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Com2: Integer; stdcall;
    function Pas: Integer;
    function Pas2: Integer;
  end;

  TTaker = class
    procedure TakePas(P: IPas); virtual;
    procedure TakeCom(C: ICom); virtual;
  end;

var
  A, B, C, D: TLogged;
  GlobalPas: IPas;
  GlobalCom: ICom;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write('  ', Name, 'query');
  if IsEqualGUID(IID, ICom) then Write(' ICom')
  else if IsEqualGUID(IID, ICom2) then Write(' ICom2')
  else if IsEqualGUID(IID, IPas) then Write(' IPas')
  else if IsEqualGUID(IID, IPas2) then Write(' IPas2')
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
  WriteLn('  ', Name, 'addref ', Count);
  Result := Count;
end;

function TLogged._Release: Integer;
begin
  Dec(Count);
  WriteLn('  ', Name, 'release ', Count);
  Result := Count;
end;

function TLogged.Com: Integer;
begin
  Result := Tag * 10 + 1;
end;

function TLogged.Com2: Integer;
begin
  Result := Tag * 10 + 2;
end;

function TLogged.Pas: Integer;
begin
  Result := Tag * 10 + 4;
end;

function TLogged.Pas2: Integer;
begin
  Result := Tag * 10 + 5;
end;

procedure TTaker.TakePas(P: IPas);
begin
  WriteLn('  method take pas ', P.Pas);
end;

procedure TTaker.TakeCom(C: ICom);
begin
  WriteLn('  method take com ', C.Com);
end;

function MakePas(L: TLogged): IPas;
begin
  Result := L;
end;

procedure TakePas(P: IPas);
begin
  WriteLn('  take pas ', P.Pas);
end;

procedure TakeCom(C: ICom);
begin
  WriteLn('  take com ', C.Com);
end;

procedure TakeUnknown(U: IInterface);
begin
  WriteLn('  take unknown ', U <> nil);
end;

procedure TakeTwo(P: IPas; C: ICom);
begin
  WriteLn('  take two ', P.Pas, ' ', C.Com);
end;

procedure TakeUnnamed(P: IPas);
begin
  WriteLn('  take unnamed');
end;

procedure TakeAssigned(P: IPas);
begin
  WriteLn('  take assigned ', P <> nil);
  P := nil;
  WriteLn('  assigned nil');
end;

procedure Arguments;
var
  P: IPas;
  C: ICom;
  T: TTaker;
begin
  WriteLn('pas local');
  P := A;
  TakePas(P);
  WriteLn('com local');
  C := ICom(A);
  TakeCom(C);
  WriteLn('object to pas');
  TakePas(A);
  WriteLn('object to com');
  TakeCom(A);
  WriteLn('global pas');
  GlobalPas := P;
  TakePas(GlobalPas);
  GlobalPas := nil;
  WriteLn('global com');
  GlobalCom := C;
  TakeCom(GlobalCom);
  GlobalCom := nil;
  WriteLn('pas result');
  TakePas(MakePas(A));
  WriteLn('com as pas');
  TakePas(C as IPas);
  WriteLn('com as com2');
  TakeCom(C as ICom2);
  WriteLn('pas as pas2');
  TakePas(P as IPas2);
  WriteLn('pas to unknown');
  TakeUnknown(P);
  WriteLn('com to unknown');
  TakeUnknown(C);
  WriteLn('two');
  TakeTwo(P, C);
  WriteLn('unnamed');
  TakeUnnamed(P);
  WriteLn('assigned');
  TakeAssigned(P);
  WriteLn('nil');
  TakeAssigned(nil);
  WriteLn('methods');
  T := TTaker.Create;
  T.TakePas(P);
  T.TakeCom(C);
  T.Free;
  P := nil;
  C := nil;
  WriteLn('arguments end');
end;

procedure Order(P: IPas; Q: ICom; const K: IPas);
var
  L: IPas;
  M: ICom;
begin
  WriteLn(' order');
  L := B;
  M := ICom(D);
  WriteLn(' ', P.Pas, ' ', Q.Com, ' ', L.Pas, ' ', MakePas(C).Pas, ' ', K.Pas);
  WriteLn(' order end');
end;

procedure OrderRaise(P: IPas);
var
  L: IPas;
begin
  WriteLn(' raise');
  L := B;
  WriteLn(' ', P.Pas, ' ', L.Pas, ' ', MakePas(C).Pas);
  raise Exception.Create('x');
end;

procedure OrderExit(P: IPas; Q: ICom);
var
  L: IPas;
begin
  WriteLn(' exit');
  L := B;
  if P.Pas > 0 then
    Exit;
  WriteLn(' not here', Q.Com);
end;

procedure Nested(P: IPas);

  procedure Inner;
  begin
    WriteLn(' inner ', P.Pas);
  end;

begin
  WriteLn(' nested');
  Inner;
  WriteLn(' nested end');
end;

procedure Anonymous(P: IPas);
var
  F: TFunc<Integer>;
begin
  WriteLn(' anonymous');
  F := function: Integer begin Result := P.Pas; end;
  WriteLn(' ', F());
  F := nil;
  WriteLn(' anonymous end');
end;

procedure Twice(P: IPas; L: TLogged);
begin
  WriteLn(' twice ', P.Pas);
  P := L;
  WriteLn(' ', P.Pas);
  P := MakePas(L);
  WriteLn(' twice end');
end;

procedure ByVar(var X: IPas);
begin
  WriteLn(' by var ', X.Pas);
end;

procedure SetVar(var X: IPas; L: TLogged);
begin
  WriteLn(' set var');
  X := L;
end;

procedure PassedOn(P: IPas; L: TLogged);
begin
  WriteLn(' passed on');
  ByVar(P);
  SetVar(P, L);
  WriteLn(' ', P.Pas);
  WriteLn(' passed on end');
end;

procedure ReadOnly(P: IPas);
begin
  WriteLn(' read only');
  ByVar(P);
  WriteLn(' read only end');
end;

procedure Address(P: IPas);
var
  Q: ^IPas;
begin
  WriteLn(' address');
  Q := @P;
  WriteLn(' ', Q^.Pas);
  WriteLn(' address end');
end;

begin
  A := TLogged.Create;
  A.Name := 'A';
  B := TLogged.Create;
  B.Name := 'B';
  B.Tag := 1;
  C := TLogged.Create;
  C.Name := 'C';
  C.Tag := 2;
  D := TLogged.Create;
  D.Name := 'D';
  D.Tag := 3;
  Arguments;
  WriteLn('order');
  Order(A, ICom(C), D);
  WriteLn('raise');
  try
    OrderRaise(A);
  except
    on E: Exception do WriteLn(' caught ', E.Message);
  end;
  WriteLn('exit');
  OrderExit(A, ICom(C));
  WriteLn('nested');
  Nested(A);
  WriteLn('anonymous');
  Anonymous(A);
  WriteLn('twice');
  Twice(A, B);
  WriteLn('passed on');
  PassedOn(A, B);
  WriteLn('read only');
  ReadOnly(A);
  WriteLn('address');
  Address(A);
  WriteLn('counts ', A.Count, ' ', B.Count, ' ', C.Count, ' ', D.Count);
  A.Free;
  B.Free;
  C.Free;
  D.Free;
  WriteLn('end');
end.

(* Output:
pas local
  Aaddref 1
  Aaddref 2
  take pas 4
  Arelease 1
com local
  Aaddref 2
  Aaddref 3
  take com 1
  Arelease 2
object to pas
  Aaddref 3
  take pas 4
  Arelease 2
object to com
  Aaddref 3
  take com 1
  Arelease 2
global pas
  Aaddref 3
  Aaddref 4
  take pas 4
  Arelease 3
  Arelease 2
global com
  Aaddref 3
  Aaddref 4
  take com 1
  Arelease 3
  Arelease 2
pas result
  Aaddref 3
  Aaddref 4
  take pas 4
  Arelease 3
com as pas
  Aquery IPas  Aaddref 4
 TRUE
  Aaddref 5
  take pas 4
  Arelease 4
com as com2
  Aquery ICom2  Aaddref 5
 TRUE
  Aaddref 6
  take com 1
  Arelease 5
pas as pas2
  Aquery IPas2  Aaddref 6
 TRUE
  Aaddref 7
  take pas 4
  Arelease 6
pas to unknown
  Aaddref 7
  take unknown TRUE
  Arelease 6
com to unknown
  Aaddref 7
  take unknown TRUE
  Arelease 6
two
  Aaddref 7
  Aaddref 8
  take two 4 1
  Arelease 7
  Arelease 6
unnamed
  take unnamed
assigned
  Aaddref 7
  take assigned TRUE
  Arelease 6
  assigned nil
nil
  take assigned FALSE
  assigned nil
methods
  Aaddref 7
  method take pas 4
  Arelease 6
  Aaddref 7
  method take com 1
  Arelease 6
  Arelease 5
  Arelease 4
arguments end
  Arelease 3
  Arelease 2
  Arelease 1
  Arelease 0
order
  Aaddref 1
  Caddref 1
 order
  Baddref 1
  Daddref 1
 4 21 14   Caddref 2
24 34
 order end
  Crelease 1
  Drelease 0
  Brelease 0
  Arelease 0
  Crelease 0
raise
  Aaddref 1
 raise
  Baddref 1
 4 14   Caddref 1
24
  Crelease 0
  Brelease 0
  Arelease 0
 caught x
exit
  Aaddref 1
  Caddref 1
 exit
  Baddref 1
  Brelease 0
  Arelease 0
  Crelease 0
nested
  Aaddref 1
 nested
 inner 4
 nested end
  Arelease 0
anonymous
  Aaddref 1
  Aaddref 2
 anonymous
 4
 anonymous end
  Arelease 1
  Arelease 0
twice
  Aaddref 1
 twice 4
  Baddref 1
  Arelease 0
 14
  Baddref 2
  Brelease 1
 twice end
  Brelease 0
passed on
  Aaddref 1
 passed on
 by var 4
 set var
  Baddref 1
  Arelease 0
 14
 passed on end
  Brelease 0
read only
  Aaddref 1
 read only
 by var 4
 read only end
  Arelease 0
address
  Aaddref 1
 address
 4
 address end
  Arelease 0
counts 0 0 0 0
end
*)

program AsQueries;

{ An as cast with an interface, as dcc64 37.0 asks and counts it (TO-DO-PAS "Native Pascal: An Object's as Through Its
  IInterface's QueryInterface"): an object's as calls the QueryInterface of the object's IInterface, which it does not
  count, and an interface's its own; the reference found is counted once, by QueryInterface, and is the place's it is
  assigned to, or kept to the routine's end in an expression; where QueryInterface refuses, EIntfCastError, though
  GetInterface would give the interface; a nil object nil, asking nothing. A class with its own QueryInterface, _AddRef
  and _Release shows the calls; a TInterfacedObject made for the cast is destroyed when the reference goes. dcc64's
  output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IFoo = interface
    ['{11111111-2222-4333-8444-555555555551}']
    function Foo: Integer;
  end;

  IBar = interface
    ['{11111111-2222-4333-8444-555555555552}']
    function Bar: Integer;
  end;

  IBaz = interface
    ['{11111111-2222-4333-8444-555555555553}']
    function Baz: Integer;
  end;

  TLogged = class(TObject, IInterface, IFoo, IBar)
    Count: Integer;
    Refuse: Boolean;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Foo: Integer;
    function Bar: Integer;
  end;

  TLoggedChild = class(TLogged)
  end;

  TCounted = class(TInterfacedObject, IFoo)
    destructor Destroy; override;
    function Foo: Integer;
  end;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write('  query');
  if IsEqualGUID(IID, IFoo) then Write(' IFoo')
  else if IsEqualGUID(IID, IBar) then Write(' IBar')
  else if IsEqualGUID(IID, IBaz) then Write(' IBaz')
  else if IsEqualGUID(IID, IInterface) then Write(' IInterface')
  else Write(' other');
  WriteLn;
  if Refuse then
    Exit(E_NOINTERFACE);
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

function TLogged.Foo: Integer;
begin
  Result := 7;
end;

function TLogged.Bar: Integer;
begin
  Result := 8;
end;

destructor TCounted.Destroy;
begin
  WriteLn('  destroy counted');
  inherited;
end;

function TCounted.Foo: Integer;
begin
  Result := 9;
end;

procedure Counted;
var
  F: IFoo;
begin
  WriteLn('counted');
  F := TCounted.Create as IFoo;
  WriteLn(' count ', TCounted(F as TObject).RefCount, ' foo ', F.Foo);
  F := nil;
  WriteLn('counted end');
end;

procedure Local(L: TLogged);
var
  F: IFoo;
begin
  WriteLn('local');
  F := L as IFoo;
  WriteLn(' got ', F.Foo);
  F := nil;
  WriteLn('local end');
end;

procedure InExpression(L: TLogged);
begin
  WriteLn('expression');
  WriteLn(' foo ', (L as IFoo).Foo);
  WriteLn('expression end');
end;

procedure Refused(L: TLogged);
var
  Z: IBaz;
begin
  WriteLn('refused');
  try
    Z := L as IBaz;
    WriteLn(' not reached');
  except
    on E: Exception do WriteLn(' ', E.ClassName, ': ', E.Message);
  end;
  WriteLn('refused end');
end;

procedure RefusedByQuery(L: TLogged);
var
  F: IFoo;
begin
  WriteLn('refused by query');
  L.Refuse := True;
  try
    F := L as IFoo;
    WriteLn(' not reached');
  except
    on E: Exception do WriteLn(' ', E.ClassName, ': ', E.Message);
  end;
  L.Refuse := False;
  WriteLn('refused by query end');
end;

procedure FromInterface(L: TLogged);
var
  F: IFoo;
  B: IBar;
begin
  WriteLn('from interface');
  F := L;
  WriteLn(' as bar');
  B := F as IBar;
  WriteLn(' bar ', B.Bar);
  WriteLn(' expression ', (F as IBar).Bar);
  B := nil;
  F := nil;
  WriteLn('from interface end');
end;

procedure NilObject;
var
  L: TLogged;
  F: IFoo;
begin
  WriteLn('nil object');
  L := nil;
  F := L as IFoo;
  WriteLn(' nil ', F = nil);
end;

procedure Child(L: TLoggedChild);
var
  F: IFoo;
begin
  WriteLn('child');
  F := L as IFoo;
  F := nil;
  WriteLn('child end');
end;

var
  L: TLogged;
  C: TLoggedChild;
  G: IFoo;
begin
  L := TLogged.Create;
  Local(L);
  InExpression(L);
  Refused(L);
  RefusedByQuery(L);
  FromInterface(L);
  NilObject;
  C := TLoggedChild.Create;
  Child(C);
  WriteLn('global');
  G := L as IFoo;
  G := nil;
  WriteLn('count ', L.Count, ' ', C.Count);
  L.Free;
  C.Free;
  Counted;
  WriteLn('end');
end.
(* Output:
local
  query IFoo
  addref 1
 got 7
  release 0
local end
expression
 foo   query IFoo
  addref 1
7
expression end
  release 0
refused
  query IBaz
 EIntfCastError: Interface not supported
refused end
refused by query
  query IFoo
 EIntfCastError: Interface not supported
refused by query end
from interface
  addref 1
 as bar
  query IBar
  addref 2
 bar 8
 expression   query IBar
  addref 3
8
  release 2
  release 1
from interface end
  release 0
nil object
 nil TRUE
child
  query IFoo
  addref 1
  release 0
child end
global
  query IFoo
  addref 1
  release 0
count 0 0
counted
 count 1 foo 9
  destroy counted
counted end
end
*)

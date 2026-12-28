program SupportsObjects;

{ SysUtils' Supports of an object, as dcc64 37.0 asks it (TO-DO-PAS "Native Pascal: Supports of an Object Whose Count Is
  0 Frees It"): through the object's IInterface where its class lists one, a reference counted until Supports returns,
  then by GetInterface. An object whose count is 0 is destroyed by Supports(O, IID), whether it gives the interface or
  not, and by Supports(O, IID, Intf) where it does not, Intf holding it where it does; an object an interface holds keeps
  its count. A class with its own counting shows the calls: one that lists IInterface is asked by its own QueryInterface,
  one that does not is asked by GetInterface alone. dcc64's output. }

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

  TFoo = class(TInterfacedObject, IFoo)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Foo: Integer;
  end;

  { Lists IFoo only; counts printed, never destroyed by them. }
  TLogged = class(TObject, IFoo)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Foo: Integer;
  end;

  { Lists IInterface too. }
  TListing = class(TObject, IInterface, IFoo)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Foo: Integer;
  end;

  TPlain = class
  end;

constructor TFoo.Create(const AName: string);
begin
  Name := AName;
end;

destructor TFoo.Destroy;
begin
  WriteLn('  destroy ', Name);
  inherited;
end;

function TFoo.Foo: Integer;
begin
  Result := 7;
end;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  WriteLn('  query');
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
  Result := 8;
end;

function TListing.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  WriteLn('  listing query');
  if GetInterface(IID, Obj) then
    Result := 0
  else
    Result := E_NOINTERFACE;
end;

function TListing._AddRef: Integer;
begin
  Inc(Count);
  WriteLn('  listing addref ', Count);
  Result := Count;
end;

function TListing._Release: Integer;
begin
  Dec(Count);
  WriteLn('  listing release ', Count);
  Result := Count;
end;

function TListing.Foo: Integer;
begin
  Result := 9;
end;

procedure Given;
var
  O: TFoo;
begin
  WriteLn('given, count 0');
  O := TFoo.Create('a');
  WriteLn('  result ', Supports(O, IFoo));
  WriteLn('given end');
end;

procedure NotGiven;
var
  O: TFoo;
begin
  WriteLn('not given, count 0');
  O := TFoo.Create('b');
  WriteLn('  result ', Supports(O, IBar));
  WriteLn('not given end');
end;

procedure GivenInto;
var
  O: TFoo;
  F: IFoo;
begin
  WriteLn('given into F, count 0');
  O := TFoo.Create('c');
  WriteLn('  result ', Supports(O, IFoo, F));
  WriteLn('  count ', O.RefCount);
  F := nil;
  WriteLn('given into end');
end;

procedure NotGivenInto;
var
  O: TFoo;
  B: IBar;
begin
  WriteLn('not given into B, count 0');
  O := TFoo.Create('d');
  WriteLn('  result ', Supports(O, IBar, B), ' ', B = nil);
  WriteLn('not given into end');
end;

procedure Held;
var
  O: TFoo;
  Holder, F: IFoo;
  B: IBar;
begin
  WriteLn('held');
  O := TFoo.Create('e');
  Holder := O;
  WriteLn('  count ', O.RefCount);
  WriteLn('  result ', Supports(O, IFoo), ' count ', O.RefCount);
  WriteLn('  result ', Supports(O, IBar), ' count ', O.RefCount);
  WriteLn('  result ', Supports(O, IFoo, F), ' count ', O.RefCount);
  WriteLn('  result ', Supports(O, IBar, B), ' count ', O.RefCount);
  F := nil;
  WriteLn('  count ', O.RefCount);
  Holder := nil;
  WriteLn('held end');
end;

procedure Logged;
var
  L: TLogged;
  F: IFoo;
  B: IBar;
begin
  WriteLn('logged');
  L := TLogged.Create;
  WriteLn('  result ', Supports(L, IFoo));
  WriteLn('  result ', Supports(L, IBar));
  WriteLn('  result ', Supports(L, IFoo, F));
  F := nil;
  WriteLn('  result ', Supports(L, IBar, B));
  WriteLn('  result ', Supports(L, IInterface));
  L.Free;
  WriteLn('logged end');
end;

procedure Listing;
var
  L: TListing;
  F: IFoo;
  B: IBar;
begin
  WriteLn('listing');
  L := TListing.Create;
  WriteLn('  result ', Supports(L, IFoo));
  WriteLn('  result ', Supports(L, IBar));
  WriteLn('  result ', Supports(L, IFoo, F));
  F := nil;
  WriteLn('  result ', Supports(L, IBar, B));
  L.Free;
  WriteLn('listing end');
end;

procedure Plain;
var
  P: TPlain;
  F: IFoo;
  O: TFoo;
begin
  P := TPlain.Create;
  WriteLn('plain ', Supports(P, IFoo), ' ', Supports(P, IFoo, F));
  P.Free;
  O := nil;
  WriteLn('nil ', Supports(O, IFoo), ' ', Supports(O, IFoo, F));
end;

begin
  Given;
  NotGiven;
  GivenInto;
  NotGivenInto;
  Held;
  Logged;
  Listing;
  Plain;
  WriteLn('end');
end.
(* Output:
given, count 0
  result   destroy a
TRUE
given end
not given, count 0
  result   destroy b
FALSE
not given end
given into F, count 0
  result TRUE
  count 1
  destroy c
given into end
not given into B, count 0
  result   destroy d
FALSE TRUE
not given into end
held
  count 1
  result TRUE count 1
  result FALSE count 1
  result TRUE count 2
  result FALSE count 2
  count 1
  destroy e
held end
logged
  result   addref 1
  release 0
TRUE
  result FALSE
  result   addref 1
TRUE
  release 0
  result FALSE
  result FALSE
logged end
listing
  result   listing addref 1
  listing query
  listing addref 2
  listing release 1
  listing release 0
TRUE
  result   listing addref 1
  listing query
  listing release 0
FALSE
  result   listing addref 1
  listing query
  listing addref 2
  listing release 1
TRUE
  listing release 0
  result   listing addref 1
  listing query
  listing release 0
FALSE
listing end
plain FALSE FALSE
nil FALSE FALSE
end
*)

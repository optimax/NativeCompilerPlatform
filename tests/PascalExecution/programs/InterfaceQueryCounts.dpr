program InterfaceQueryCounts;
{ An IInterface queried as a COM interface and as a Native Pascal one counted as dcc64 37.0 counts it, which npas did not
  until TO-DO-PAS "Native Pascal: An IInterface Queried as an Interface Its Class Lists Without IInterface, Counted as
  dcc64's": an as cast of an interface that a global, an object's field or a var parameter holds asks the reference where
  it is, not counted for the query, where npas counted it once more around the query (seen by a class's own _AddRef as
  one count more after it, its IInterface counted by TInterfacedObject's where the class does not list IInterface). Of a
  class that lists IInterface and of one that does not, from a local, an out parameter and a function's result too: as,
  Supports, QueryInterface and a method called on the cast. Each _AddRef and _Release of the classes' own is written.
  Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  ICom = interface(IUnknown)
    ['{6F1B8C52-3A0D-4E77-9B61-2C4D5E6F7A81}']
    procedure Hello; stdcall;
  end;

  IFoo = interface(IInterface)
    ['{7A2C9D63-4B1E-4F88-AC72-3D5E6F708B93}']
    procedure Foo;
  end;

  TListed = class(TInterfacedObject, IInterface, ICom, IFoo)
    Name: string;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    procedure Hello; stdcall;
    procedure Foo;
    destructor Destroy; override;
  end;

  TNotListed = class(TInterfacedObject, ICom, IFoo)
    Name: string;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    procedure Hello; stdcall;
    procedure Foo;
    destructor Destroy; override;
  end;

  THolder = class
    FU: IInterface;
  end;

function TListed._AddRef: Integer;
begin
  Result := inherited _AddRef;
  Writeln('  AddRef ', Name, ' ', Result);
end;

function TListed._Release: Integer;
begin
  Writeln('  Release ', Name, ' ', RefCount - 1);
  Result := inherited _Release;
end;

procedure TListed.Hello;
begin
  Writeln('  Hello ', Name, ' ', RefCount);
end;

procedure TListed.Foo;
begin
  Writeln('  Foo ', Name, ' ', RefCount);
end;

destructor TListed.Destroy;
begin
  Writeln('  Destroy ', Name);
  inherited;
end;

function TNotListed._AddRef: Integer;
begin
  Result := inherited _AddRef;
  Writeln('  AddRef ', Name, ' ', Result);
end;

function TNotListed._Release: Integer;
begin
  Writeln('  Release ', Name, ' ', RefCount - 1);
  Result := inherited _Release;
end;

procedure TNotListed.Hello;
begin
  Writeln('  Hello ', Name, ' ', RefCount);
end;

procedure TNotListed.Foo;
begin
  Writeln('  Foo ', Name, ' ', RefCount);
end;

destructor TNotListed.Destroy;
begin
  Writeln('  Destroy ', Name);
  inherited;
end;

function Make(L: Boolean; const Name: string): IInterface;
var
  OL: TListed;
  ON: TNotListed;
begin
  if L then
  begin
    OL := TListed.Create;
    OL.Name := Name;
    Result := OL;
  end
  else
  begin
    ON := TNotListed.Create;
    ON.Name := Name;
    Result := ON;
  end;
end;

procedure Give(L: Boolean; const Name: string; out U: IInterface);
begin
  U := Make(L, Name);
end;

var
  GU: IInterface;
  GC: ICom;

procedure Queries(const Title: string; var U: IInterface);
var
  C: ICom;
  F: IFoo;
begin
  Writeln(Title);
  Writeln(' C := U as ICom');
  C := U as ICom;
  C.Hello;
  C := nil;
  Writeln(' U.QueryInterface(ICom, C)');
  if U.QueryInterface(ICom, C) = 0 then C.Hello;
  C := nil;
  Writeln(' F := U as IFoo');
  F := U as IFoo;
  F.Foo;
  F := nil;
  Writeln(' (U as ICom).Hello');
  (U as ICom).Hello;
  Writeln(' GC := U as ICom');
  GC := U as ICom;
  GC.Hello;
  GC := nil;
  Writeln(' done');
end;

procedure Places(L: Boolean);
var
  H: THolder;
  C: ICom;
begin
  Writeln('Places ', L);
  GU := Make(L, 'G');
  Writeln(' global assigned');
  C := GU as ICom;
  C.Hello;
  C := nil;
  (GU as ICom).Hello;
  GU := nil;
  Give(L, 'O', GU);
  Writeln(' global from out');
  C := GU as ICom;
  C.Hello;
  C := nil;
  GU := nil;
  H := THolder.Create;
  H.FU := Make(L, 'H');
  Writeln(' field');
  C := H.FU as ICom;
  C.Hello;
  C := nil;
  H.FU := nil;
  H.Free;
  GU := Make(L, 'V');
  Queries(' var parameter of a global', GU);
  GU := nil;
  Writeln(' end');
end;

procedure Locals(L: Boolean);
var
  U: IInterface;
  C: ICom;
begin
  Writeln('Locals ', L);
  U := Make(L, 'L');
  Writeln(' C := U as ICom');
  C := U as ICom;
  C.Hello;
  C := nil;
  Writeln(' Supports');
  if Supports(U, ICom, C) then C.Hello;
  C := nil;
  Writeln(' QueryInterface');
  if U.QueryInterface(ICom, C) = 0 then C.Hello;
  C := nil;
  U := nil;
  Give(L, 'P', U);
  Writeln(' from out');
  C := U as ICom;
  C.Hello;
  C := nil;
  if Supports(U, ICom, C) then C.Hello;
  C := nil;
  U := nil;
  Writeln(' from a result');
  C := Make(L, 'R') as ICom;
  C.Hello;
  C := nil;
  if Supports(Make(L, 'S'), ICom, C) then C.Hello;
  C := nil;
  Writeln(' end');
end;

begin
  Places(True);
  Places(False);
  Locals(True);
  Locals(False);
  Writeln('end');
end.

(* Output:
Places TRUE
  AddRef G 1
  AddRef G 2
 global assigned
  AddRef G 3
  Hello G 3
  Release G 2
  AddRef G 3
  Hello G 3
  Release G 2
  AddRef O 1
  AddRef O 2
  Release O 1
 global from out
  AddRef O 2
  Hello O 2
  Release O 1
  Release O 0
  Destroy O
  AddRef H 1
  AddRef H 2
 field
  AddRef H 3
  Hello H 3
  Release H 2
  Release H 1
  AddRef V 1
  AddRef V 2
 var parameter of a global
 C := U as ICom
  AddRef V 3
  Hello V 3
  Release V 2
 U.QueryInterface(ICom, C)
  AddRef V 3
  Hello V 3
  Release V 2
 F := U as IFoo
  AddRef V 3
  Foo V 3
  Release V 2
 (U as ICom).Hello
  AddRef V 3
  Hello V 3
 GC := U as ICom
  AddRef V 4
  Hello V 4
  Release V 3
 done
  Release V 2
  Release V 1
 end
  Release V 0
  Destroy V
  Release H 0
  Destroy H
  Release G 1
  Release G 0
  Destroy G
Places FALSE
 global assigned
  AddRef G 3
  Hello G 3
  Release G 2
  AddRef G 3
  Hello G 3
 global from out
  AddRef O 2
  Hello O 2
  Release O 1
  Destroy O
 field
  AddRef H 3
  Hello H 3
  Release H 2
 var parameter of a global
 C := U as ICom
  AddRef V 3
  Hello V 3
  Release V 2
 U.QueryInterface(ICom, C)
  AddRef V 3
  Hello V 3
  Release V 2
 F := U as IFoo
  AddRef V 3
  Foo V 3
  Release V 2
 (U as ICom).Hello
  AddRef V 3
  Hello V 3
 GC := U as ICom
  AddRef V 4
  Hello V 4
  Release V 3
 done
  Release V 2
 end
  Destroy V
  Destroy H
  Release G 1
  Destroy G
Locals TRUE
  AddRef L 1
 C := U as ICom
  AddRef L 2
  Hello L 2
  Release L 1
 Supports
  AddRef L 2
  Hello L 2
  Release L 1
 QueryInterface
  AddRef L 2
  Hello L 2
  Release L 1
  Release L 0
  Destroy L
  AddRef P 1
  AddRef P 2
  Release P 1
 from out
  AddRef P 2
  Hello P 2
  Release P 1
  AddRef P 2
  Hello P 2
  Release P 1
  Release P 0
  Destroy P
 from a result
  AddRef R 1
  AddRef R 2
  Hello R 2
  Release R 1
  AddRef S 1
  AddRef S 2
  Hello S 2
  Release S 1
 end
  Release S 0
  Destroy S
  Release R 0
  Destroy R
Locals FALSE
 C := U as ICom
  AddRef L 2
  Hello L 2
  Release L 1
 Supports
  AddRef L 2
  Hello L 2
  Release L 1
 QueryInterface
  AddRef L 2
  Hello L 2
  Release L 1
  Destroy L
 from out
  AddRef P 2
  Hello P 2
  Release P 1
  AddRef P 2
  Hello P 2
  Release P 1
  Destroy P
 from a result
  AddRef R 2
  Hello R 2
  Release R 1
  AddRef S 2
  Hello S 2
  Release S 1
 end
  Destroy S
  Destroy R
end
*)

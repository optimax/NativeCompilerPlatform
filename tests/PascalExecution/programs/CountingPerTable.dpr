program CountingPerTable;

{ Each interface table counting by its own _AddRef and _Release (TO-DO-PAS "Native Pascal: Tables That Count or Ask by
  Their Own Methods"), as dcc64 37.0 counts: a TInterfacedObject's descendant that declares its own and lists IFoo counts
  an IFoo reference, and an IInterface taken from one, by its own, and the IInterface its ancestor lists (the object
  converted to IInterface, Supports and as of IInterface, which TInterfacedObject's QueryInterface answers) by
  TInterfacedObject's; a descendant's own beside an ancestor's IFoo counts IFoo by TInterfacedObject's, an interface
  derived from IFoo by its own, and that one converted to IFoo by its own too; a descendant that declares none counts
  as its ancestor. COM interfaces alike, through their tables (a COM reference's own _AddRef and _Release, its copies,
  and the IInterface it converts to, ComReferenceTables of each table). dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IFoo = interface
    ['{5A1E0001-1111-4222-8333-444455556601}']
    function Foo: Integer;
  end;

  IBar = interface
    ['{5A1E0001-1111-4222-8333-444455556602}']
    function Bar: Integer;
  end;

  IBaz = interface(IFoo)
    ['{5A1E0001-1111-4222-8333-444455556603}']
    function Baz: Integer;
  end;

  ICom = interface(IUnknown)
    ['{5A1E0002-1111-4222-8333-444455556601}']
    function Com: Integer; stdcall;
  end;

  ICom2 = interface(IUnknown)
    ['{5A1E0002-1111-4222-8333-444455556602}']
    function Com2: Integer; stdcall;
  end;

  { Its own _AddRef and _Release, listing IFoo beside TInterfacedObject's IInterface. }
  TMine = class(TInterfacedObject, IFoo)
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Foo: Integer;
    destructor Destroy; override;
  end;

  TBase = class(TInterfacedObject, IFoo)
    function Foo: Integer;
  end;

  { Its own for IBar and IBaz; TBase's IFoo and TInterfacedObject's IInterface take TInterfacedObject's. }
  TChild = class(TBase, IBar, IBaz)
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Bar: Integer;
    function Baz: Integer;
    destructor Destroy; override;
  end;

  { A descendant of TMine without its own: its IBar takes TMine's. }
  TGrand = class(TMine, IBar)
    function Bar: Integer;
  end;

  { Its own, listing a COM interface beside TInterfacedObject's IInterface. }
  TComMine = class(TInterfacedObject, ICom)
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    destructor Destroy; override;
  end;

  TComBase = class(TInterfacedObject, ICom)
    function Com: Integer; stdcall;
  end;

  { Its own for ICom2 and IBar; TComBase's ICom and TInterfacedObject's IInterface take TInterfacedObject's. }
  TComChild = class(TComBase, ICom2, IBar)
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com2: Integer; stdcall;
    function Bar: Integer;
    destructor Destroy; override;
  end;

  { Its own for IBar alone; its ancestor's ICom, its first COM interface, takes TInterfacedObject's. }
  TComPas = class(TComBase, IBar)
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Bar: Integer;
    destructor Destroy; override;
  end;

function TMine._AddRef: Integer;
begin
  Result := inherited _AddRef;
  Write(' [TMine._AddRef ', Result, ']');
end;

function TMine._Release: Integer;
begin
  Write(' [TMine._Release ', FRefCount - 1, ']');
  Result := inherited _Release;
end;

function TMine.Foo: Integer; begin Result := 1; end;

destructor TMine.Destroy;
begin
  Write(' [', ClassName, ' destroyed]');
  inherited;
end;

function TBase.Foo: Integer; begin Result := 1; end;

function TChild._AddRef: Integer;
begin
  Result := inherited _AddRef;
  Write(' [TChild._AddRef ', Result, ']');
end;

function TChild._Release: Integer;
begin
  Write(' [TChild._Release ', FRefCount - 1, ']');
  Result := inherited _Release;
end;

function TChild.Bar: Integer; begin Result := 2; end;
function TChild.Baz: Integer; begin Result := 3; end;

destructor TChild.Destroy;
begin
  Write(' [', ClassName, ' destroyed]');
  inherited;
end;

function TGrand.Bar: Integer; begin Result := 2; end;

function TComMine._AddRef: Integer;
begin
  Result := inherited _AddRef;
  Write(' [TComMine._AddRef ', Result, ']');
end;

function TComMine._Release: Integer;
begin
  Write(' [TComMine._Release ', FRefCount - 1, ']');
  Result := inherited _Release;
end;

function TComMine.Com: Integer; begin Result := 1; end;

destructor TComMine.Destroy;
begin
  Write(' [', ClassName, ' destroyed]');
  inherited;
end;

function TComBase.Com: Integer; begin Result := 1; end;

function TComChild._AddRef: Integer;
begin
  Result := inherited _AddRef;
  Write(' [TComChild._AddRef ', Result, ']');
end;

function TComChild._Release: Integer;
begin
  Write(' [TComChild._Release ', FRefCount - 1, ']');
  Result := inherited _Release;
end;

function TComChild.Com2: Integer; begin Result := 2; end;
function TComChild.Bar: Integer; begin Result := 3; end;

destructor TComChild.Destroy;
begin
  Write(' [', ClassName, ' destroyed]');
  inherited;
end;

function TComPas._AddRef: Integer;
begin
  Result := inherited _AddRef;
  Write(' [TComPas._AddRef ', Result, ']');
end;

function TComPas._Release: Integer;
begin
  Write(' [TComPas._Release ', FRefCount - 1, ']');
  Result := inherited _Release;
end;

function TComPas.Bar: Integer; begin Result := 3; end;

destructor TComPas.Destroy;
begin
  Write(' [', ClassName, ' destroyed]');
  inherited;
end;

procedure Take(const I: IInterface);
begin
  Write(' take');
end;

procedure TakeFoo(F: IFoo);
begin
  Write(' take foo');
end;

procedure Mine;
var
  O: TMine;
  F, G: IFoo;
  U: IInterface;
begin
  WriteLn('TMine');
  O := TMine.Create;
  Write('F := O'); F := O; WriteLn(' count ', O.RefCount);
  Write('G := F'); G := F; WriteLn(' count ', O.RefCount);
  Write('G := nil'); G := nil; WriteLn(' count ', O.RefCount);
  Write('U := F'); U := F; WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn(' count ', O.RefCount);
  Write('U := O'); U := O; WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn(' count ', O.RefCount);
  Write('Supports(O, IInterface, U)'); Write(' ', Supports(O, IInterface, U)); WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn(' count ', O.RefCount);
  Write('U := F as IInterface'); U := F as IInterface; WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn(' count ', O.RefCount);
  Write('Supports(F, IInterface, U)'); Write(' ', Supports(F, IInterface, U)); WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn(' count ', O.RefCount);
  Write('Supports(F, IFoo, G)'); Write(' ', Supports(F, IFoo, G)); WriteLn(' count ', O.RefCount);
  Write('G := nil'); G := nil; WriteLn(' count ', O.RefCount);
  Write('O.GetInterface(IFoo, G)'); Write(' ', O.GetInterface(IFoo, G)); WriteLn(' count ', O.RefCount);
  Write('G := nil'); G := nil; WriteLn(' count ', O.RefCount);
  Write('Take(F)'); Take(F); WriteLn(' count ', O.RefCount);
  Write('TakeFoo(O)'); TakeFoo(O); WriteLn(' count ', O.RefCount);
  Write('U := F; F := nil'); U := F; F := nil; WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn;
end;

procedure Child;
var
  O: TChild;
  F: IFoo;
  B: IBar;
  Z: IBaz;
  U: IInterface;
begin
  WriteLn('TChild');
  O := TChild.Create;
  Write('B := O'); B := O; WriteLn(' count ', O.RefCount);
  Write('F := O'); F := O; WriteLn(' count ', O.RefCount);
  Write('F := nil'); F := nil; WriteLn(' count ', O.RefCount);
  Write('Z := O'); Z := O; WriteLn(' count ', O.RefCount);
  Write('F := Z'); F := Z; WriteLn(' count ', O.RefCount);
  Write('U := F'); U := F; WriteLn(' count ', O.RefCount);
  Write('U := nil; F := nil'); U := nil; F := nil; WriteLn(' count ', O.RefCount);
  Write('Supports(B, IFoo, F)'); Write(' ', Supports(B, IFoo, F)); WriteLn(' count ', O.RefCount);
  Write('F := nil'); F := nil; WriteLn(' count ', O.RefCount);
  Write('U := B'); U := B; WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn(' count ', O.RefCount);
  Write('U := O'); U := O; WriteLn(' count ', O.RefCount);
  Write('Z := nil'); Z := nil; WriteLn(' count ', O.RefCount);
  Write('B := nil'); B := nil; WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn;
end;

procedure Grand;
var
  O: TGrand;
  F: IFoo;
  B: IBar;
  U: IInterface;
begin
  WriteLn('TGrand');
  O := TGrand.Create;
  Write('B := O'); B := O; WriteLn(' count ', O.RefCount);
  Write('F := O'); F := O; WriteLn(' count ', O.RefCount);
  Write('U := O'); U := O; WriteLn(' count ', O.RefCount);
  Write('U := B'); U := B; WriteLn(' count ', O.RefCount);
  Write('F := nil'); F := nil; WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn(' count ', O.RefCount);
  Write('B := nil'); B := nil; WriteLn;
end;

procedure ComMine;
var
  O: TComMine;
  C, D: ICom;
  U: IInterface;
begin
  WriteLn('TComMine');
  O := TComMine.Create;
  Write('C := O'); C := O; WriteLn(' count ', O.RefCount);
  Write('D := C'); D := C; WriteLn(' count ', O.RefCount);
  Write('D := nil'); D := nil; WriteLn(' count ', O.RefCount);
  Write('U := C'); U := C; WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn(' count ', O.RefCount);
  Write('U := O'); U := O; WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn(' count ', O.RefCount);
  Write('Supports(C, ICom, D)'); Write(' ', Supports(C, ICom, D)); WriteLn(' count ', O.RefCount);
  Write('D := nil'); D := nil; WriteLn(' count ', O.RefCount);
  Write('Supports(C, IInterface, U)'); Write(' ', Supports(C, IInterface, U)); WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn(' count ', O.RefCount);
  Write('D := C as ICom'); D := C as ICom; WriteLn(' count ', O.RefCount);
  Write('D := nil'); D := nil; WriteLn(' count ', O.RefCount);
  Write('C._AddRef'); Write(' ', C._AddRef); WriteLn(' count ', O.RefCount);
  Write('C._Release'); Write(' ', C._Release); WriteLn(' count ', O.RefCount);
  Write('C := nil'); C := nil; WriteLn;
end;

procedure ComChild;
var
  O: TComChild;
  C: ICom;
  C2: ICom2;
  B: IBar;
  U: IInterface;
begin
  WriteLn('TComChild');
  O := TComChild.Create;
  Write('C2 := O'); C2 := O; WriteLn(' count ', O.RefCount);
  Write('C := O'); C := O; WriteLn(' count ', O.RefCount);
  Write('B := O'); B := O; WriteLn(' count ', O.RefCount);
  Write('U := C2'); U := C2; WriteLn(' count ', O.RefCount);
  Write('U := B'); U := B; WriteLn(' count ', O.RefCount);
  Write('U := O'); U := O; WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn(' count ', O.RefCount);
  Write('Supports(C2, ICom, C)'); Write(' ', Supports(C2, ICom, C)); WriteLn(' count ', O.RefCount);
  Write('Supports(C, ICom2, C2)'); Write(' ', Supports(C, ICom2, C2)); WriteLn(' count ', O.RefCount);
  Write('C._AddRef'); Write(' ', C._AddRef); WriteLn(' count ', O.RefCount);
  Write('C._Release'); Write(' ', C._Release); WriteLn(' count ', O.RefCount);
  Write('C2._AddRef'); Write(' ', C2._AddRef); WriteLn(' count ', O.RefCount);
  Write('C2._Release'); Write(' ', C2._Release); WriteLn(' count ', O.RefCount);
  Write('C := nil'); C := nil; WriteLn(' count ', O.RefCount);
  Write('B := nil'); B := nil; WriteLn(' count ', O.RefCount);
  Write('C2 := nil'); C2 := nil; WriteLn;
end;

procedure ComPas;
var
  O: TComPas;
  C: ICom;
  B: IBar;
  U: IInterface;
begin
  WriteLn('TComPas');
  O := TComPas.Create;
  Write('C := O'); C := O; WriteLn(' count ', O.RefCount);
  Write('B := O'); B := O; WriteLn(' count ', O.RefCount);
  Write('U := C'); U := C; WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn(' count ', O.RefCount);
  Write('U := B'); U := B; WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn(' count ', O.RefCount);
  Write('B := nil'); B := nil; WriteLn(' count ', O.RefCount);
  Write('Supports(C, IBar, B)'); Write(' ', Supports(C, IBar, B)); WriteLn(' count ', O.RefCount);
  Write('Supports(C, IInterface, U)'); Write(' ', Supports(C, IInterface, U)); WriteLn(' count ', O.RefCount);
  Write('U := nil'); U := nil; WriteLn(' count ', O.RefCount);
  Write('C._AddRef'); Write(' ', C._AddRef); WriteLn(' count ', O.RefCount);
  Write('C._Release'); Write(' ', C._Release); WriteLn(' count ', O.RefCount);
  Write('C := nil'); C := nil; WriteLn(' count ', O.RefCount);
  Write('B := nil'); B := nil; WriteLn;
end;

begin
  Mine;
  Child;
  Grand;
  ComMine;
  ComChild;
  ComPas;
  WriteLn('done');
end.

(* Output:
TMine
F := O [TMine._AddRef 1] count 1
G := F [TMine._AddRef 2] count 2
G := nil [TMine._Release 1] count 1
U := F [TMine._AddRef 2] count 2
U := nil [TMine._Release 1] count 1
U := O count 2
U := nil count 1
Supports(O, IInterface, U) TRUE count 2
U := nil count 1
U := F as IInterface count 2
U := nil count 1
Supports(F, IInterface, U) TRUE count 2
U := nil count 1
Supports(F, IFoo, G)  [TMine._AddRef 2]TRUE count 2
G := nil [TMine._Release 1] count 1
O.GetInterface(IFoo, G)  [TMine._AddRef 2]TRUE count 2
G := nil [TMine._Release 1] count 1
Take(F) take count 1
TakeFoo(O) take foo count 1
U := F; F := nil [TMine._AddRef 2] [TMine._Release 1] count 1
U := nil [TMine._Release 0] [TMine destroyed]
TChild
B := O [TChild._AddRef 1] count 1
F := O count 2
F := nil count 1
Z := O [TChild._AddRef 2] count 2
F := Z [TChild._AddRef 3] count 3
U := F [TChild._AddRef 4] count 4
U := nil; F := nil [TChild._Release 3] [TChild._Release 2] count 2
Supports(B, IFoo, F) TRUE count 3
F := nil count 2
U := B [TChild._AddRef 3] count 3
U := nil [TChild._Release 2] count 2
U := O count 3
Z := nil [TChild._Release 2] count 2
B := nil [TChild._Release 1] count 1
U := nil [TChild destroyed]
TGrand
B := O [TMine._AddRef 1] count 1
F := O [TMine._AddRef 2] count 2
U := O count 3
U := B [TMine._AddRef 4] count 3
F := nil [TMine._Release 2] count 2
U := nil [TMine._Release 1] count 1
B := nil [TMine._Release 0] [TGrand destroyed]
TComMine
C := O [TComMine._AddRef 1] count 1
D := C [TComMine._AddRef 2] count 2
D := nil [TComMine._Release 1] count 1
U := C [TComMine._AddRef 2] count 2
U := nil [TComMine._Release 1] count 1
U := O count 2
U := nil count 1
Supports(C, ICom, D)  [TComMine._AddRef 2]TRUE count 2
D := nil [TComMine._Release 1] count 1
Supports(C, IInterface, U) TRUE count 2
U := nil count 1
D := C as ICom [TComMine._AddRef 2] count 2
D := nil [TComMine._Release 1] count 1
C._AddRef  [TComMine._AddRef 2]2 count 2
C._Release  [TComMine._Release 1]1 count 1
C := nil [TComMine._Release 0] [TComMine destroyed]
TComChild
C2 := O [TComChild._AddRef 1] count 1
C := O count 2
B := O [TComChild._AddRef 3] count 3
U := C2 [TComChild._AddRef 4] count 4
U := B [TComChild._AddRef 5] [TComChild._Release 4] count 4
U := O [TComChild._Release 4] count 4
U := nil count 3
Supports(C2, ICom, C) TRUE count 3
Supports(C, ICom2, C2)  [TComChild._Release 2] [TComChild._AddRef 3]TRUE count 3
C._AddRef 4 count 4
C._Release 3 count 3
C2._AddRef  [TComChild._AddRef 4]4 count 4
C2._Release  [TComChild._Release 3]3 count 3
C := nil count 2
B := nil [TComChild._Release 1] count 1
C2 := nil [TComChild._Release 0] [TComChild destroyed]
TComPas
C := O count 1
B := O [TComPas._AddRef 2] count 2
U := C count 3
U := nil count 2
U := B [TComPas._AddRef 3] count 3
U := nil [TComPas._Release 2] count 2
B := nil [TComPas._Release 1] count 1
Supports(C, IBar, B)  [TComPas._AddRef 2]TRUE count 2
Supports(C, IInterface, U) TRUE count 3
U := nil count 2
C._AddRef 3 count 3
C._Release 2 count 2
C := nil count 1
B := nil [TComPas._Release 0] [TComPas destroyed]
done
*)

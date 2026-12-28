program ComUnknownPointers;

{ An IInterface given to Windows where it takes an IUnknown, an external routine's parameter by value or const (OleRun, which
  asks for IRunnableObject) and a COM method's const one (IBindCtx's RegisterObjectBound and RevokeObjectBound, which count
  it), is the pointer the reference holds, not counted, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: An IInterface
  Given to Windows as the Pointer It Holds"): Windows asks and counts by the table of the interface it was taken from. An
  IInterface taken from a COM reference of each table (the first COM interface's, IBar's and IBarEx's of their own routines,
  IBaz's of the class's), from a Native Pascal interface, from the object and by as (TInterfacedObject's IInterface, whose
  routines no COM table of the class takes), and a COM reference given as it is; of a class that lists IInterface itself
  (TOwn), a Native Pascal interface's table of its own QueryInterface (TPasQuery's IPas2), a descendant of no interfaces of
  its own (TMineChild), and one whose first COM interface is its own (TMineFirst); a COM object of Windows'; nil. The
  counts before and after. The classes of tables in another unit, a .nlib too. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, Winapi.ActiveX, ComReferenceTablesUnit;

type
  IPas2 = interface
    ['{5A1E0005-1111-4222-8333-444455556607}']
    function Pas2: Integer;
  end;

  { It lists IInterface, whose table takes its own three, as IFoo's does; IBar's asks BarQuery. }
  TOwn = class(TInterfacedObject, IInterface, IFoo, IBar)
    function IBar.QueryInterface = BarQuery;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function BarQuery(const IID: TGUID; out Obj): HResult; stdcall;
    function Foo: Integer; stdcall;
    function Bar: Integer; stdcall;
    destructor Destroy; override;
  end;

  { IPas2's table asks PasQuery, which no COM table of the class takes. }
  TPasQuery = class(TInterfacedObject, IFoo, IPas2)
    function IPas2.QueryInterface = PasQuery;
    function PasQuery(const IID: TGUID; out Obj): HResult; stdcall;
    function Foo: Integer; stdcall;
    function Pas2: Integer;
    destructor Destroy; override;
  end;

  TMineChild = class(TMine)
  end;

  { IQux, its first COM interface, takes its own QueryInterface; TMine's IFoo takes TMine's. }
  TMineFirst = class(TMine, IQux)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function Qux: Integer; stdcall;
  end;

function OleRunC(const unknown: IUnknown): HResult; stdcall; external 'ole32.dll' name 'OleRun';
function OleRunV(unknown: IUnknown): HResult; stdcall; external 'ole32.dll' name 'OleRun';

function TOwn.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [own query ', GuidName(IID));
  Result := inherited QueryInterface(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TOwn._AddRef: Integer;
begin
  Result := inherited _AddRef;
  Write(' [own addref ', Result, ']');
end;

function TOwn._Release: Integer;
begin
  Write(' [own release ', FRefCount - 1, ']');
  Result := inherited _Release;
end;

function TOwn.BarQuery(const IID: TGUID; out Obj): HResult;
begin
  Write(' [own bar query ', GuidName(IID));
  Result := inherited QueryInterface(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TOwn.Foo: Integer; begin Result := 1; end;
function TOwn.Bar: Integer; begin Result := 2; end;

destructor TOwn.Destroy;
begin
  Write(' [', ClassName, ' destroyed]');
  inherited;
end;

function TPasQuery.PasQuery(const IID: TGUID; out Obj): HResult;
begin
  Write(' [pas query ', GuidName(IID));
  Result := inherited QueryInterface(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TPasQuery.Foo: Integer; begin Result := 1; end;
function TPasQuery.Pas2: Integer; begin Result := 7; end;

destructor TPasQuery.Destroy;
begin
  Write(' [', ClassName, ' destroyed]');
  inherited;
end;

function TMineFirst.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [first query ', GuidName(IID));
  Result := inherited QueryInterface(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TMineFirst.Qux: Integer; begin Result := 6; end;

{ OleRun through a Pascal routine's const IUnknown. }
procedure RunConst(const U: IUnknown);
begin
  Write(' = ', OleRunC(U));
end;

{ OleRun through a Pascal routine's IUnknown by value. }
procedure RunValue(U: IUnknown);
begin
  Write(' = ', OleRunV(U));
end;

procedure Mine;
var
  M: TMine;
  F: IFoo;
  B: IBar;
  Z: IBaz;
  P: IPas;
  X: IBarEx;
  U: IInterface;
  BC: IBindCtx;
begin
  WriteLn('TMine');
  M := TMine.Create;
  Counted := M;
  Write('references'); F := M; B := M; Z := M; P := M; X := M; Count;
  Write('U := M'); U := M; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('  OleRunV(U)'); Write(' = ', OleRunV(U)); Count;
  Write('U := F'); U := F; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('  OleRunV(U)'); Write(' = ', OleRunV(U)); Count;
  Write('U := B'); U := B; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('  OleRunV(U)'); Write(' = ', OleRunV(U)); Count;
  Write('  RunConst(U)'); RunConst(U); Count;
  Write('  RunValue(U)'); RunValue(U); Count;
  Write('U := Z'); U := Z; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('U := X'); U := X; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('U := P'); U := P; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('OleRunC(F)'); Write(' = ', OleRunC(F)); Count;
  Write('OleRunC(B)'); Write(' = ', OleRunC(B)); Count;
  Write('OleRunV(B)'); Write(' = ', OleRunV(B)); Count;
  Write('RunConst(B)'); RunConst(B); Count;
  Write('OleRunC(Z)'); Write(' = ', OleRunC(Z)); Count;
  Write('OleRunC(X)'); Write(' = ', OleRunC(X)); Count;
  Write('OleRunV(X)'); Write(' = ', OleRunV(X)); Count;
  Write('OleRunC(P)'); Write(' = ', OleRunC(P)); Count;
  Write('OleRunC(M)'); Write(' = ', OleRunC(M)); Count;
  Write('OleRunC(nil)'); Write(' = ', OleRunC(nil)); Count;
  Write('CreateBindCtx'); Write(' ', CreateBindCtx(0, BC)); Count;
  Write('U := B'); U := B; Count;
  Write('  Register(U)'); Write(' ', BC.RegisterObjectBound(U)); Count;
  Write('  Revoke(U)'); Write(' ', BC.RevokeObjectBound(U)); Count;
  Write('Register(X)'); Write(' ', BC.RegisterObjectBound(X)); Count;
  Write('Revoke(X)'); Write(' ', BC.RevokeObjectBound(X)); Count;
  Write('Register(M)'); Write(' ', BC.RegisterObjectBound(M)); Count;
  Write('Register(F)'); Write(' ', BC.RegisterObjectBound(F)); Count;
  Write('OleRunC(M as IInterface)'); Write(' = ', OleRunC(M as IInterface)); Count;
  Write('BC := nil'); BC := nil; Count;
  Write('U := nil'); U := nil; Count;
  Write('references := nil'); F := nil; B := nil; Z := nil; P := nil; X := nil; WriteLn;
end;

procedure CountTables;
var
  C: TCount;
  F: IFoo;
  B: IBar;
  Z: IBaz;
  U: IInterface;
  BC: IBindCtx;
begin
  WriteLn('TCount');
  C := TCount.Create;
  Counted := C;
  Write('references'); F := C; B := C; Z := C; Count;
  Write('U := C'); U := C; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('U := B'); U := B; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('  OleRunV(U)'); Write(' = ', OleRunV(U)); Count;
  Write('OleRunC(Z)'); Write(' = ', OleRunC(Z)); Count;
  Write('CreateBindCtx'); Write(' ', CreateBindCtx(0, BC)); Count;
  Write('  Register(U)'); Write(' ', BC.RegisterObjectBound(U)); Count;
  Write('  Register(F)'); Write(' ', BC.RegisterObjectBound(F)); Count;
  Write('  Register(C)'); Write(' ', BC.RegisterObjectBound(C)); Count;
  Write('  Revoke(U)'); Write(' ', BC.RevokeObjectBound(U)); Count;
  Write('BC := nil'); BC := nil; Count;
  Write('U := nil'); U := nil; Count;
  Write('references := nil'); F := nil; B := nil; Z := nil; WriteLn;
end;

procedure Own;
var
  O: TOwn;
  F: IFoo;
  B: IBar;
  U: IInterface;
begin
  WriteLn('TOwn');
  O := TOwn.Create;
  Counted := O;
  Write('references'); F := O; B := O; Count;
  Write('U := O'); U := O; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('  OleRunV(U)'); Write(' = ', OleRunV(U)); Count;
  Write('U := F'); U := F; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('U := B'); U := B; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('OleRunC(B)'); Write(' = ', OleRunC(B)); Count;
  Write('OleRunC(O)'); Write(' = ', OleRunC(O)); Count;
  Write('U := nil'); U := nil; Count;
  Write('references := nil'); F := nil; B := nil; WriteLn;
end;

procedure PasQuery;
var
  Q: TPasQuery;
  F: IFoo;
  P2: IPas2;
  U: IInterface;
begin
  WriteLn('TPasQuery');
  Q := TPasQuery.Create;
  Counted := Q;
  Write('references'); F := Q; P2 := Q; Count;
  Write('U := P2'); U := P2; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('OleRunC(P2)'); Write(' = ', OleRunC(P2)); Count;
  Write('U := F'); U := F; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('U := Q'); U := Q; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('Supports(Q, IPas2, P2)'); Write(' ', Supports(Q, IPas2, P2)); Count;
  Write('  OleRunC(P2)'); Write(' = ', OleRunC(P2)); Count;
  Write('U := nil'); U := nil; Count;
  Write('references := nil'); F := nil; P2 := nil; WriteLn;
end;

procedure MineChild;
var
  M: TMineChild;
  F: IFoo;
  B: IBar;
  U: IInterface;
begin
  WriteLn('TMineChild');
  M := TMineChild.Create;
  Counted := M;
  Write('references'); F := M; B := M; Count;
  Write('U := M'); U := M; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('U := B'); U := B; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('Supports(M, IInterface, U)'); Write(' ', Supports(M, IInterface, U)); Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('U := nil'); U := nil; Count;
  Write('references := nil'); F := nil; B := nil; WriteLn;
end;

procedure MineFirst;
var
  M: TMineFirst;
  F: IFoo;
  B: IBar;
  Q: IQux;
  U: IInterface;
begin
  WriteLn('TMineFirst');
  M := TMineFirst.Create;
  Counted := M;
  Write('references'); F := M; B := M; Q := M; Count;
  Write('U := Q'); U := Q; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('U := F'); U := F; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('U := B'); U := B; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('U := M'); U := M; Count;
  Write('  OleRunC(U)'); Write(' = ', OleRunC(U)); Count;
  Write('OleRunC(Q)'); Write(' = ', OleRunC(Q)); Count;
  Write('OleRunC(F)'); Write(' = ', OleRunC(F)); Count;
  Write('U := nil'); U := nil; Count;
  Write('references := nil'); F := nil; B := nil; Q := nil; WriteLn;
end;

procedure Windows;
var
  BC: IBindCtx;
  U: IInterface;
begin
  WriteLn('Windows'' object');
  Write('CreateBindCtx'); WriteLn(' ', CreateBindCtx(0, BC));
  Write('OleRunC(BC)'); WriteLn(' = ', OleRunC(BC));
  U := BC;
  Write('OleRunC(U)'); WriteLn(' = ', OleRunC(U));
  Write('RunValue(U)'); RunValue(U); WriteLn;
  U := nil;
  BC := nil;
end;

begin
  Mine;
  CountTables;
  Own;
  PasQuery;
  MineChild;
  MineFirst;
  Windows;
  WriteLn('done');
end.

(* Output:
TMine
references [addref 1] [bar addref 2] [addref 3] [addref 4] [addref 5] count 5
U := M count 6
  OleRunC(U) = 0 count 6
  OleRunV(U) = 0 count 6
U := F [addref 7] count 6
  OleRunC(U) =  [query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
  OleRunV(U) =  [query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
U := B [bar addref 7] [release 6] count 6
  OleRunC(U) =  [bar query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
  OleRunV(U) =  [bar query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
  RunConst(U) =  [bar query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
  RunValue(U) [bar addref 7] =  [bar query {00000126-0000-0000-C000-000000000046} FALSE]0 [bar release 6] count 6
U := Z [addref 7] [bar release 6] count 6
  OleRunC(U) =  [query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
U := X [addref 7] [release 6] count 6
  OleRunC(U) =  [ex query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
U := P [addref 7] [release 6] count 6
  OleRunC(U) =  [query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
OleRunC(F) =  [query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
OleRunC(B) =  [bar query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
OleRunV(B) =  [bar query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
RunConst(B) =  [bar query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
OleRunC(Z) =  [query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
OleRunC(X) =  [ex query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
OleRunV(X) =  [ex query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
OleRunC(P) =  [query {00000126-0000-0000-C000-000000000046} FALSE]0 count 6
OleRunC(M) = 0 count 6
OleRunC(nil) = -2147024809 count 6
CreateBindCtx 0 count 6
U := B [bar addref 7] [release 6] count 6
  Register(U)  [bar addref 7]0 count 7
  Revoke(U)  [bar release 6]0 count 6
Register(X)  [addref 7]0 count 7
Revoke(X)  [release 6]0 count 6
Register(M) 0 count 7
Register(F)  [addref 8]0 count 8
OleRunC(M as IInterface) = 0 count 9
BC := nil [release 8] count 7
U := nil [bar release 6] count 6
references := nil [release 5] [bar release 4] [release 3] [release 2] [release 1]
 [TMine destroyed]TCount
references [addref 1] [bar addref 2] [bar addref 3] count 3
U := C count 4
  OleRunC(U) = 0 count 4
U := B [bar addref 5] count 4
  OleRunC(U) =  [query {00000126-0000-0000-C000-000000000046} FALSE]0 count 4
  OleRunV(U) =  [query {00000126-0000-0000-C000-000000000046} FALSE]0 count 4
OleRunC(Z) =  [query {00000126-0000-0000-C000-000000000046} FALSE]0 count 4
CreateBindCtx 0 count 4
  Register(U)  [bar addref 5]0 count 5
  Register(F)  [addref 6]0 count 6
  Register(C) 0 count 7
  Revoke(U)  [bar release 6]0 count 6
BC := nil [release 4] count 4
U := nil [bar release 3] count 3
references := nil [release 2] [bar release 1] [bar release 0] [TCount destroyed]
TOwn
references [own addref 1] [own addref 2] count 2
U := O [own addref 3] count 3
  OleRunC(U) =  [own query {00000126-0000-0000-C000-000000000046} FALSE]0 count 3
  OleRunV(U) =  [own query {00000126-0000-0000-C000-000000000046} FALSE]0 count 3
U := F [own addref 4] [own release 3] count 3
  OleRunC(U) =  [own query {00000126-0000-0000-C000-000000000046} FALSE]0 count 3
U := B [own addref 4] [own release 3] count 3
  OleRunC(U) =  [own bar query {00000126-0000-0000-C000-000000000046} FALSE]0 count 3
OleRunC(B) =  [own bar query {00000126-0000-0000-C000-000000000046} FALSE]0 count 3
OleRunC(O) =  [own query {00000126-0000-0000-C000-000000000046} FALSE]0 count 3
U := nil [own release 2] count 2
references := nil [own release 1] [own release 0] [TOwn destroyed]
TPasQuery
references count 2
U := P2 count 3
  OleRunC(U) =  [pas query {00000126-0000-0000-C000-000000000046} FALSE]0 count 3
OleRunC(P2) =  [pas query {00000126-0000-0000-C000-000000000046} FALSE]0 count 3
U := F count 3
  OleRunC(U) = 0 count 3
U := Q count 3
  OleRunC(U) = 0 count 3
Supports(Q, IPas2, P2) TRUE count 3
  OleRunC(P2) =  [pas query {00000126-0000-0000-C000-000000000046} FALSE]0 count 3
U := nil count 2
references := nil [TPasQuery destroyed]
TMineChild
references [addref 1] [bar addref 2] count 2
U := M count 3
  OleRunC(U) = 0 count 3
U := B [bar addref 4] count 3
  OleRunC(U) =  [bar query {00000126-0000-0000-C000-000000000046} FALSE]0 count 3
Supports(M, IInterface, U)  [bar release 2]TRUE count 3
  OleRunC(U) = 0 count 3
U := nil count 2
references := nil [release 1] [bar release 0] [TMineChild destroyed]
TMineFirst
references [addref 1] [bar addref 2] [addref 3] count 3
U := Q [addref 4] count 4
  OleRunC(U) =  [first query {00000126-0000-0000-C000-000000000046} [query {00000126-0000-0000-C000-000000000046} FALSE] FALSE]0 count 4
U := F [addref 5] [release 4] count 4
  OleRunC(U) =  [query {00000126-0000-0000-C000-000000000046} FALSE]0 count 4
U := B [bar addref 5] [release 4] count 4
  OleRunC(U) =  [bar query {00000126-0000-0000-C000-000000000046} FALSE]0 count 4
U := M [bar release 4] count 4
  OleRunC(U) = 0 count 4
OleRunC(Q) =  [first query {00000126-0000-0000-C000-000000000046} [query {00000126-0000-0000-C000-000000000046} FALSE] FALSE]0 count 4
OleRunC(F) =  [query {00000126-0000-0000-C000-000000000046} FALSE]0 count 4
U := nil count 3
references := nil [release 2] [bar release 1] [release 0] [TMineFirst destroyed]
Windows' object
CreateBindCtx 0
OleRunC(BC) = 0
OleRunC(U) = 0
RunValue(U) = 0
done
*)

(* Libraries: ComReferenceTablesUnit *)

program QueryPerTable;

{ Each COM interface's table asking its own QueryInterface (TO-DO-PAS "Native Pascal: Tables That Count or Ask by Their
  Own Methods"), as dcc64 37.0's tables ask it: a clause IBar.QueryInterface = BarQuery beside COM interfaces IFoo and
  IBaz has Windows (OleRun, which asks for IRunnableObject) ask IBar's table by BarQuery and IFoo's by the class's own; a
  descendant that declares its own QueryInterface and lists IBar beside an ancestor's IFoo has IBar's table ask its own
  and IFoo's TInterfacedObject's. The compiler's own queries of a COM reference (Supports, as, QueryInterface, the
  reference converted to IInterface) ask the table the reference points to (ComReferenceTables asks each table); and
  queries of the object ask TInterfacedObject's, which the IInterface its ancestor lists takes. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, System.SysUtils;

type
  IFoo = interface(IUnknown)
    ['{5A1E0003-1111-4222-8333-444455556601}']
    function Foo: Integer; stdcall;
  end;

  IBar = interface(IUnknown)
    ['{5A1E0003-1111-4222-8333-444455556602}']
    function Bar: Integer; stdcall;
  end;

  IBaz = interface(IUnknown)
    ['{5A1E0003-1111-4222-8333-444455556603}']
    function Baz: Integer; stdcall;
  end;

  IPas = interface
    ['{5A1E0003-1111-4222-8333-444455556604}']
    function Pas: Integer;
  end;

  IRunnable = interface(IUnknown)
    ['{00000126-0000-0000-C000-000000000046}']
    function GetRunningClass(out clsid: TGUID): HResult; stdcall;
    function Run(bindctx: Pointer): HResult; stdcall;
    function IsRunning: BOOL; stdcall;
    function LockRunning(fLock: BOOL; fLastUnlockCloses: BOOL): HResult; stdcall;
    function SetContainedObject(fContained: BOOL): HResult; stdcall;
  end;

  TQuerying = class(TInterfacedObject)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
  end;

  { IFoo's, IBaz's and IRunnable's tables ask TQuerying's QueryInterface, IBar's BarQuery, which refuses IBaz and
    IRunnableObject, IInterface's TInterfacedObject's. }
  TMine = class(TQuerying, IFoo, IBar, IBaz, IPas, IRunnable)
    function IBar.QueryInterface = BarQuery;
    function BarQuery(const IID: TGUID; out Obj): HResult; stdcall;
    function Foo: Integer; stdcall;
    function Bar: Integer; stdcall;
    function Baz: Integer; stdcall;
    function Pas: Integer;
    function GetRunningClass(out clsid: TGUID): HResult; stdcall;
    function Run(bindctx: Pointer): HResult; stdcall;
    function IsRunning: BOOL; stdcall;
    function LockRunning(fLock: BOOL; fLastUnlockCloses: BOOL): HResult; stdcall;
    function SetContainedObject(fContained: BOOL): HResult; stdcall;
  end;

  TBase = class(TInterfacedObject, IFoo)
    function Foo: Integer; stdcall;
  end;

  { Its own QueryInterface for IBar, which refuses IFoo; TBase's IFoo asks TInterfacedObject's. }
  TChild = class(TBase, IBar)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function Bar: Integer; stdcall;
  end;

function OleRunFoo(pUnknown: IFoo): HResult; stdcall; external 'ole32.dll' name 'OleRun';
function OleRunBar(pUnknown: IBar): HResult; stdcall; external 'ole32.dll' name 'OleRun';

function GuidName(const IID: TGUID): string;
begin
  if IsEqualGUID(IID, IFoo) then Result := 'IFoo'
  else if IsEqualGUID(IID, IBar) then Result := 'IBar'
  else if IsEqualGUID(IID, IBaz) then Result := 'IBaz'
  else if IsEqualGUID(IID, IPas) then Result := 'IPas'
  else if IsEqualGUID(IID, IRunnable) then Result := 'IRunnableObject'
  else if IsEqualGUID(IID, IInterface) then Result := 'IInterface'
  else Result := GUIDToString(IID);
end;

function TQuerying.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [query ', GuidName(IID));
  Result := inherited QueryInterface(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TMine.BarQuery(const IID: TGUID; out Obj): HResult;
begin
  Write(' [bar query ', GuidName(IID));
  if IsEqualGUID(IID, IBaz) or IsEqualGUID(IID, IRunnable) then
  begin
    Pointer(Obj) := nil;
    Result := E_NOINTERFACE;
  end
  else if GetInterface(IID, Obj) then Result := 0
  else Result := E_NOINTERFACE;
  Write(' ', Result = 0, ']');
end;

function TMine.Foo: Integer; begin Result := 1; end;
function TMine.Bar: Integer; begin Result := 2; end;
function TMine.Baz: Integer; begin Result := 3; end;
function TMine.Pas: Integer; begin Result := 4; end;

function TMine.GetRunningClass(out clsid: TGUID): HResult;
begin
  FillChar(clsid, SizeOf(clsid), 0);
  Result := 0;
end;

function TMine.Run(bindctx: Pointer): HResult;
begin
  Write(' [Run]');
  Result := 0;
end;

function TMine.IsRunning: BOOL; begin Result := False; end;
function TMine.LockRunning(fLock: BOOL; fLastUnlockCloses: BOOL): HResult; begin Result := 0; end;
function TMine.SetContainedObject(fContained: BOOL): HResult; begin Result := 0; end;

function TBase.Foo: Integer; begin Result := 1; end;

function TChild.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [child query ', GuidName(IID));
  if IsEqualGUID(IID, IFoo) then
  begin
    Pointer(Obj) := nil;
    Result := E_NOINTERFACE;
  end
  else
    Result := inherited QueryInterface(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TChild.Bar: Integer; begin Result := 2; end;

procedure Mine;
var
  O: TMine;
  F: IFoo;
  B: IBar;
  Z: IBaz;
  P: IPas;
  U: IInterface;
begin
  WriteLn('TMine');
  O := TMine.Create;
  F := O;
  B := O;
  Write('OleRun(F)'); WriteLn(' = ', OleRunFoo(F));
  Write('OleRun(B)'); WriteLn(' = ', OleRunBar(B));
  Write('Supports(F, IBaz)'); WriteLn(' = ', Supports(F, IBaz));
  Write('Supports(F, IPas, P)'); WriteLn(' = ', Supports(F, IPas, P));
  P := nil;
  Write('F.QueryInterface(IBaz, Z)'); WriteLn(' = ', F.QueryInterface(IBaz, Z) = 0);
  Z := nil;
  try
    Write('F as IBaz');
    Z := F as IBaz;
    WriteLn(' gives ', Z.Baz);
  except
    on E: Exception do WriteLn(' raises ', E.ClassName);
  end;
  Z := nil;
  try
    Write('F as IPas');
    P := F as IPas;
    WriteLn(' gives ', P.Pas);
  except
    on E: Exception do WriteLn(' raises ', E.ClassName);
  end;
  P := nil;
  U := F;
  Write('Supports(U from F, IBaz)'); WriteLn(' = ', Supports(U, IBaz));
  U := O;
  Write('Supports(U from O, IBaz)'); WriteLn(' = ', Supports(U, IBaz));
  U := nil;
  Write('Supports(O, IBaz)'); WriteLn(' = ', Supports(O, IBaz));
  P := O;
  Write('Supports(P, IBaz)'); WriteLn(' = ', Supports(P, IBaz));
  P := nil;
end;

procedure Child;
var
  O: TChild;
  F: IFoo;
  B: IBar;
  U: IInterface;
begin
  WriteLn('TChild');
  O := TChild.Create;
  F := O;
  B := O;
  Write('OleRun(F)'); WriteLn(' = ', OleRunFoo(F));
  Write('OleRun(B)'); WriteLn(' = ', OleRunBar(B));
  Write('Supports(B, IFoo)'); WriteLn(' = ', Supports(B, IFoo));
  Write('B.QueryInterface(IFoo, F)'); WriteLn(' = ', B.QueryInterface(IFoo, F) = 0);
  F := O;
  try
    Write('B as IFoo');
    F := B as IFoo;
    WriteLn(' gives ', F.Foo);
  except
    on E: Exception do WriteLn(' raises ', E.ClassName);
  end;
  F := O;
  U := B;
  Write('Supports(U from B, IFoo)'); WriteLn(' = ', Supports(U, IFoo));
  U := O;
  Write('Supports(U from O, IFoo)'); WriteLn(' = ', Supports(U, IFoo));
  U := nil;
  Write('Supports(O, IFoo)'); WriteLn(' = ', Supports(O, IFoo));
end;

begin
  Mine;
  Child;
  WriteLn('done');
end.

(* Output:
TMine
OleRun(F) =  [query IRunnableObject TRUE] [Run]0
OleRun(B) =  [bar query IRunnableObject FALSE]0
Supports(F, IBaz) =  [query IBaz TRUE]TRUE
Supports(F, IPas, P) =  [query IPas TRUE]TRUE
F.QueryInterface(IBaz, Z) =  [query IBaz TRUE]TRUE
F as IBaz [query IBaz TRUE] gives 3
F as IPas [query IPas TRUE] gives 4
Supports(U from F, IBaz) =  [query IBaz TRUE]TRUE
Supports(U from O, IBaz) = TRUE
Supports(O, IBaz) = TRUE
Supports(P, IBaz) =  [query IBaz TRUE]TRUE
TChild
OleRun(F) = 0
OleRun(B) =  [child query IRunnableObject FALSE]0
Supports(B, IFoo) =  [child query IFoo FALSE]FALSE
B.QueryInterface(IFoo, F) =  [child query IFoo FALSE]FALSE
B as IFoo [child query IFoo FALSE] raises EIntfCastError
Supports(U from B, IFoo) =  [child query IFoo FALSE]FALSE
Supports(U from O, IFoo) = TRUE
Supports(O, IFoo) = TRUE
done
*)

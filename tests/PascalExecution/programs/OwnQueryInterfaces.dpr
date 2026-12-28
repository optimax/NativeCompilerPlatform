program OwnQueryInterfaces;

{ A class's own QueryInterface asked through the interfaces it lists, where an ancestor lists IInterface (TO-DO-PAS
  "Native Pascal: A Class's Own QueryInterface Asked Through Its Interfaces"), as dcc64 37.0 asks it: each listed
  interface's table takes the QueryInterface found from the class that lists it up, so a TInterfacedObject's descendant
  that declares its own and lists COM interfaces is asked by it through a COM reference (Supports, as, QueryInterface,
  the reference converted to IInterface, and Windows' own, OleRun's for IRunnableObject), but by TInterfacedObject's
  through the IInterface its ancestor lists (Supports, as and GetInterface of the object, the object converted to
  IInterface); a descendant that declares none is asked as its ancestor; a class that declares another and lists a
  Native Pascal interface is asked by it through that interface, by its ancestor's through the COM interfaces the
  ancestor lists; and Native Pascal interfaces alike (Supports, as and QueryInterface, a reference converted to its
  base and to IInterface). dcc64's output. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, System.SysUtils;

type
  ICom1 = interface(IUnknown)
    ['{88888888-2222-4333-8444-5555555555A1}']
    function One: Integer; stdcall;
  end;

  ICom2 = interface(ICom1)
    ['{88888888-2222-4333-8444-5555555555A2}']
    function Two: Integer; stdcall;
  end;

  ICom3 = interface(IUnknown)
    ['{88888888-2222-4333-8444-5555555555A3}']
    function Three: Integer; stdcall;
  end;

  IRunnable = interface(IUnknown)
    ['{00000126-0000-0000-C000-000000000046}']
    function GetRunningClass(out clsid: TGUID): HResult; stdcall;
    function Run(bindctx: Pointer): HResult; stdcall;
    function IsRunning: BOOL; stdcall;
    function LockRunning(fLock: BOOL; fLastUnlockCloses: BOOL): HResult; stdcall;
    function SetContainedObject(fContained: BOOL): HResult; stdcall;
  end;

  IPas = interface
    ['{88888888-2222-4333-8444-5555555555A5}']
    function Pas: Integer;
  end;

  IPas2 = interface
    ['{88888888-2222-4333-8444-5555555555A6}']
    function Pas2: Integer;
  end;

  IPas3 = interface(IPas)
    ['{88888888-2222-4333-8444-5555555555A7}']
    function Pas3: Integer;
  end;

  { A COM object that answers for itself: level 1 gives ICom1 alone, level 3 all four. }
  TFake = class(TInterfacedObject, ICom1, ICom2, ICom3, IRunnable)
    Level: Integer;
    constructor Create(ALevel: Integer);
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function One: Integer; stdcall;
    function Two: Integer; stdcall;
    function Three: Integer; stdcall;
    function GetRunningClass(out clsid: TGUID): HResult; stdcall;
    function Run(bindctx: Pointer): HResult; stdcall;
    function IsRunning: BOOL; stdcall;
    function LockRunning(fLock: BOOL; fLastUnlockCloses: BOOL): HResult; stdcall;
    function SetContainedObject(fContained: BOOL): HResult; stdcall;
  end;

  TFakeChild = class(TFake);

  { Its own QueryInterface for IPas, TFake's for the COM interfaces TFake lists. }
  TFakePas = class(TFake, IPas)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function Pas: Integer;
  end;

  { Native Pascal interfaces alike: Refuse refuses IPas2. }
  TPas = class(TInterfacedObject, IPas, IPas2, IPas3)
    Refuse: Boolean;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function Pas: Integer;
    function Pas2: Integer;
    function Pas3: Integer;
  end;

function OleRun(pUnknown: ICom1): HResult; stdcall; external 'ole32.dll' name 'OleRun';

function GuidName(const IID: TGUID): string;
begin
  if IsEqualGUID(IID, ICom1) then Result := 'ICom1'
  else if IsEqualGUID(IID, ICom2) then Result := 'ICom2'
  else if IsEqualGUID(IID, ICom3) then Result := 'ICom3'
  else if IsEqualGUID(IID, IRunnable) then Result := 'IRunnableObject'
  else if IsEqualGUID(IID, IPas) then Result := 'IPas'
  else if IsEqualGUID(IID, IPas2) then Result := 'IPas2'
  else if IsEqualGUID(IID, IPas3) then Result := 'IPas3'
  else if IsEqualGUID(IID, IInterface) then Result := 'IInterface'
  else Result := GUIDToString(IID);
end;

constructor TFake.Create(ALevel: Integer);
begin
  inherited Create;
  Level := ALevel;
end;

function TFake.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [query ', GuidName(IID));
  if (Level < 2) and IsEqualGUID(IID, ICom2) or (Level < 3) and (IsEqualGUID(IID, ICom3) or IsEqualGUID(IID, IRunnable)) then
  begin
    Pointer(Obj) := nil;
    Result := E_NOINTERFACE;
  end
  else
    Result := inherited QueryInterface(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TFake.One: Integer; begin Result := 1; end;
function TFake.Two: Integer; begin Result := 2; end;
function TFake.Three: Integer; begin Result := 3; end;

function TFake.GetRunningClass(out clsid: TGUID): HResult;
begin
  FillChar(clsid, SizeOf(clsid), 0);
  Result := 0;
end;

function TFake.Run(bindctx: Pointer): HResult;
begin
  Write(' [Run]');
  Result := 0;
end;

function TFake.IsRunning: BOOL; begin Result := False; end;
function TFake.LockRunning(fLock: BOOL; fLastUnlockCloses: BOOL): HResult; begin Result := 0; end;
function TFake.SetContainedObject(fContained: BOOL): HResult; begin Result := 0; end;

function TFakePas.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [pas query ', GuidName(IID));
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
  Write(' ', Result = 0, ']');
end;

function TFakePas.Pas: Integer; begin Result := 5; end;

function TPas.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [query ', GuidName(IID));
  if Refuse and IsEqualGUID(IID, IPas2) then
  begin
    Pointer(Obj) := nil;
    Result := E_NOINTERFACE;
  end
  else
    Result := inherited QueryInterface(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TPas.Pas: Integer; begin Result := 5; end;
function TPas.Pas2: Integer; begin Result := 6; end;
function TPas.Pas3: Integer; begin Result := 7; end;

procedure Fake(O: TFake);
var
  C: ICom1;
  D2: ICom2;
  D3: ICom3;
  U: IInterface;
begin
  WriteLn(O.ClassName, ' level ', O.Level);
  C := O;
  Write('Supports(C, ICom2)'); WriteLn(' = ', Supports(C, ICom2));
  Write('Supports(C, ICom2, D2)'); WriteLn(' = ', Supports(C, ICom2, D2), ' ', D2 <> nil);
  if D2 <> nil then WriteLn('  D2.Two ', D2.Two);
  Write('Supports(C, ICom3, D3)'); WriteLn(' = ', Supports(C, ICom3, D3), ' ', D3 <> nil);
  Write('Supports(C, IInterface, U)'); WriteLn(' = ', Supports(C, IInterface, U), ' ', U <> nil);
  Write('C.QueryInterface(ICom3, D3)'); WriteLn(' = ', C.QueryInterface(ICom3, D3) = 0, ' ', D3 <> nil);
  try
    Write('C as ICom2');
    D2 := C as ICom2;
    WriteLn(' gives ', D2.Two);
  except
    on E: Exception do WriteLn(' raises ', E.ClassName, ': ', E.Message);
  end;
  try
    Write('C as ICom3');
    D3 := C as ICom3;
    WriteLn(' gives ', D3.Three);
  except
    on E: Exception do WriteLn(' raises ', E.ClassName, ': ', E.Message);
  end;
  Write('OleRun(C)'); WriteLn(' = ', OleRun(C));
  U := C;
  Write('Supports(U from C, ICom3)'); WriteLn(' = ', Supports(U, ICom3));
  U := O;
  Write('Supports(U from O, ICom3)'); WriteLn(' = ', Supports(U, ICom3));
  U := nil;
  Write('Supports(O, ICom2, D2)'); WriteLn(' = ', Supports(O, ICom2, D2), ' ', D2 <> nil);
  Write('Supports(O, ICom3)'); WriteLn(' = ', Supports(O, ICom3));
  try
    Write('O as ICom3');
    D3 := O as ICom3;
    WriteLn(' gives ', D3.Three);
  except
    on E: Exception do WriteLn(' raises ', E.ClassName, ': ', E.Message);
  end;
  Write('O.GetInterface(ICom3, D3)'); WriteLn(' = ', O.GetInterface(ICom3, D3));
end;

procedure FakePas;
var
  O: TFakePas;
  P: IPas;
  C: ICom1;
  U: IInterface;
begin
  WriteLn('TFakePas level 1');
  O := TFakePas.Create(1);
  P := O;
  C := O;
  Write('Supports(P, ICom3)'); WriteLn(' = ', Supports(P, ICom3));
  Write('Supports(C, ICom3)'); WriteLn(' = ', Supports(C, ICom3));
  Write('Supports(C, IPas)'); WriteLn(' = ', Supports(C, IPas));
  U := P;
  Write('Supports(U from P, ICom3)'); WriteLn(' = ', Supports(U, ICom3));
  U := C;
  Write('Supports(U from C, ICom3)'); WriteLn(' = ', Supports(U, ICom3));
  U := O;
  Write('Supports(U from O, ICom3)'); WriteLn(' = ', Supports(U, ICom3));
  Write('OleRun(C)'); WriteLn(' = ', OleRun(C));
end;

procedure Pas(Refuse: Boolean);
var
  O: TPas;
  I: IPas;
  I2: IPas2;
  I3: IPas3;
  U: IInterface;
begin
  WriteLn('TPas refuse ', Refuse);
  O := TPas.Create;
  O.Refuse := Refuse;
  I := O;
  Write('Supports(I, IPas2, I2)'); WriteLn(' = ', Supports(I, IPas2, I2));
  Write('Supports(I, IPas2)'); WriteLn(' = ', Supports(I, IPas2));
  Write('I.QueryInterface(IPas2, I2)'); WriteLn(' = ', I.QueryInterface(IPas2, I2) = 0);
  try
    Write('I as IPas2');
    I2 := I as IPas2;
    WriteLn(' gives ', I2.Pas2);
  except
    on E: Exception do WriteLn(' raises ', E.ClassName);
  end;
  I3 := O;
  Write('Supports(I3, IPas2)'); WriteLn(' = ', Supports(I3, IPas2));
  I := I3;
  Write('Supports(I from I3, IPas2)'); WriteLn(' = ', Supports(I, IPas2));
  U := I;
  Write('Supports(U from I, IPas2)'); WriteLn(' = ', Supports(U, IPas2));
  U := O;
  Write('Supports(U from O, IPas2)'); WriteLn(' = ', Supports(U, IPas2));
  U := O as IInterface;
  Write('Supports(O as IInterface, IPas2)'); WriteLn(' = ', Supports(U, IPas2));
  Write('Supports(O, IPas2, I2)'); WriteLn(' = ', Supports(O, IPas2, I2));
  try
    Write('O as IPas2');
    I2 := O as IPas2;
    WriteLn(' gives ', I2.Pas2);
  except
    on E: Exception do WriteLn(' raises ', E.ClassName);
  end;
  Write('O.GetInterface(IPas2, I2)'); WriteLn(' = ', O.GetInterface(IPas2, I2));
end;

begin
  Fake(TFake.Create(1));
  Fake(TFake.Create(3));
  Fake(TFakeChild.Create(1));
  FakePas;
  Pas(True);
  Pas(False);
  WriteLn('done');
end.

(* Output:
TFake level 1
Supports(C, ICom2) =  [query ICom2 FALSE]FALSE
Supports(C, ICom2, D2) =  [query ICom2 FALSE]FALSE FALSE
Supports(C, ICom3, D3) =  [query ICom3 FALSE]FALSE FALSE
Supports(C, IInterface, U) =  [query IInterface TRUE]TRUE TRUE
C.QueryInterface(ICom3, D3) =  [query ICom3 FALSE]FALSE FALSE
C as ICom2 [query ICom2 FALSE] raises EIntfCastError: Interface not supported
C as ICom3 [query ICom3 FALSE] raises EIntfCastError: Interface not supported
OleRun(C) =  [query IRunnableObject FALSE]0
Supports(U from C, ICom3) =  [query ICom3 FALSE]FALSE
Supports(U from O, ICom3) = TRUE
Supports(O, ICom2, D2) = TRUE TRUE
Supports(O, ICom3) = TRUE
O as ICom3 gives 3
O.GetInterface(ICom3, D3) = TRUE
TFake level 3
Supports(C, ICom2) =  [query ICom2 TRUE]TRUE
Supports(C, ICom2, D2) =  [query ICom2 TRUE]TRUE TRUE
  D2.Two 2
Supports(C, ICom3, D3) =  [query ICom3 TRUE]TRUE TRUE
Supports(C, IInterface, U) =  [query IInterface TRUE]TRUE TRUE
C.QueryInterface(ICom3, D3) =  [query ICom3 TRUE]TRUE TRUE
C as ICom2 [query ICom2 TRUE] gives 2
C as ICom3 [query ICom3 TRUE] gives 3
OleRun(C) =  [query IRunnableObject TRUE] [Run]0
Supports(U from C, ICom3) =  [query ICom3 TRUE]TRUE
Supports(U from O, ICom3) = TRUE
Supports(O, ICom2, D2) = TRUE TRUE
Supports(O, ICom3) = TRUE
O as ICom3 gives 3
O.GetInterface(ICom3, D3) = TRUE
TFakeChild level 1
Supports(C, ICom2) =  [query ICom2 FALSE]FALSE
Supports(C, ICom2, D2) =  [query ICom2 FALSE]FALSE FALSE
Supports(C, ICom3, D3) =  [query ICom3 FALSE]FALSE FALSE
Supports(C, IInterface, U) =  [query IInterface TRUE]TRUE TRUE
C.QueryInterface(ICom3, D3) =  [query ICom3 FALSE]FALSE FALSE
C as ICom2 [query ICom2 FALSE] raises EIntfCastError: Interface not supported
C as ICom3 [query ICom3 FALSE] raises EIntfCastError: Interface not supported
OleRun(C) =  [query IRunnableObject FALSE]0
Supports(U from C, ICom3) =  [query ICom3 FALSE]FALSE
Supports(U from O, ICom3) = TRUE
Supports(O, ICom2, D2) = TRUE TRUE
Supports(O, ICom3) = TRUE
O as ICom3 gives 3
O.GetInterface(ICom3, D3) = TRUE
TFakePas level 1
Supports(P, ICom3) =  [pas query ICom3 TRUE]TRUE
Supports(C, ICom3) =  [query ICom3 FALSE]FALSE
Supports(C, IPas) =  [query IPas TRUE]TRUE
Supports(U from P, ICom3) =  [pas query ICom3 TRUE]TRUE
Supports(U from C, ICom3) =  [query ICom3 FALSE]FALSE
Supports(U from O, ICom3) = TRUE
OleRun(C) =  [query IRunnableObject FALSE]0
TPas refuse TRUE
Supports(I, IPas2, I2) =  [query IPas2 FALSE]FALSE
Supports(I, IPas2) =  [query IPas2 FALSE]FALSE
I.QueryInterface(IPas2, I2) =  [query IPas2 FALSE]FALSE
I as IPas2 [query IPas2 FALSE] raises EIntfCastError
Supports(I3, IPas2) =  [query IPas2 FALSE]FALSE
Supports(I from I3, IPas2) =  [query IPas2 FALSE]FALSE
Supports(U from I, IPas2) =  [query IPas2 FALSE]FALSE
Supports(U from O, IPas2) = TRUE
Supports(O as IInterface, IPas2) = TRUE
Supports(O, IPas2, I2) = TRUE
O as IPas2 gives 6
O.GetInterface(IPas2, I2) = TRUE
TPas refuse FALSE
Supports(I, IPas2, I2) =  [query IPas2 TRUE]TRUE
Supports(I, IPas2) =  [query IPas2 TRUE]TRUE
I.QueryInterface(IPas2, I2) =  [query IPas2 TRUE]TRUE
I as IPas2 [query IPas2 TRUE] gives 6
Supports(I3, IPas2) =  [query IPas2 TRUE]TRUE
Supports(I from I3, IPas2) =  [query IPas2 TRUE]TRUE
Supports(U from I, IPas2) =  [query IPas2 TRUE]TRUE
Supports(U from O, IPas2) = TRUE
Supports(O as IInterface, IPas2) = TRUE
Supports(O, IPas2, I2) = TRUE
O as IPas2 gives 6
O.GetInterface(IPas2, I2) = TRUE
done
*)

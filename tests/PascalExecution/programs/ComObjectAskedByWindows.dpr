program ComObjectAskedByWindows;

{ Windows' own QueryInterface of a program's COM object, as dcc64 37.0's table calls it (TO-DO-PAS "Native Pascal: Windows'
  QueryInterface of a Program's Object Asks the Class's Own as dcc64's"): OleRun, OleLockRunning and OleSetContainedObject
  ask the object for IRunnableObject through its table, which calls the class's own QueryInterface once: a class that does
  not list it refuses, one that lists it gives Windows the reference, counted once by its _AddRef, whose methods Windows
  then calls and which it releases; a TInterfacedObject answers by its own QueryInterface, its RefCount as before after
  each call. The routines take the object as a COM reference of the program's interface, which Windows reads as an
  IUnknown. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{88888888-2222-4333-8444-555555555541}']
    function Com: Integer; stdcall;
  end;

  IPas = interface
    ['{88888888-2222-4333-8444-555555555545}']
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

  TLogged = class(TObject, IInterface, ICom, IPas)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Pas: Integer;
  end;

  TRunner = class(TLogged, IRunnable)
    function GetRunningClass(out clsid: TGUID): HResult; stdcall;
    function Run(bindctx: Pointer): HResult; stdcall;
    function IsRunning: BOOL; stdcall;
    function LockRunning(fLock: BOOL; fLastUnlockCloses: BOOL): HResult; stdcall;
    function SetContainedObject(fContained: BOOL): HResult; stdcall;
  end;

  TComOnly = class(TObject, ICom)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
  end;

  TCounted = class(TInterfacedObject, ICom, IRunnable)
    function Com: Integer; stdcall;
    function GetRunningClass(out clsid: TGUID): HResult; stdcall;
    function Run(bindctx: Pointer): HResult; stdcall;
    function IsRunning: BOOL; stdcall;
    function LockRunning(fLock: BOOL; fLastUnlockCloses: BOOL): HResult; stdcall;
    function SetContainedObject(fContained: BOOL): HResult; stdcall;
  end;

function OleRun(pUnknown: ICom): HResult; stdcall; external 'ole32.dll' name 'OleRun';
function OleLockRunning(pUnknown: ICom; fLock, fLastUnlockCloses: BOOL): HResult; stdcall; external 'ole32.dll' name 'OleLockRunning';
function OleSetContainedObject(pUnknown: ICom; fContained: BOOL): HResult; stdcall; external 'ole32.dll' name 'OleSetContainedObject';

function GuidName(const IID: TGUID): string;
begin
  if IsEqualGUID(IID, ICom) then Result := 'ICom'
  else if IsEqualGUID(IID, IPas) then Result := 'IPas'
  else if IsEqualGUID(IID, IRunnable) then Result := 'IRunnableObject'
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

function TRunner.GetRunningClass(out clsid: TGUID): HResult;
begin
  WriteLn('  GetRunningClass');
  FillChar(clsid, SizeOf(clsid), 0);
  Result := 0;
end;

function TRunner.Run(bindctx: Pointer): HResult;
begin
  WriteLn('  Run ', bindctx = nil);
  Result := 0;
end;

function TRunner.IsRunning: BOOL;
begin
  WriteLn('  IsRunning');
  Result := False;
end;

function TRunner.LockRunning(fLock: BOOL; fLastUnlockCloses: BOOL): HResult;
begin
  WriteLn('  LockRunning ', fLock, ' ', fLastUnlockCloses);
  Result := 0;
end;

function TRunner.SetContainedObject(fContained: BOOL): HResult;
begin
  WriteLn('  SetContainedObject ', fContained);
  Result := 0;
end;

function TComOnly.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write('  only query ', GuidName(IID));
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
  WriteLn(' ', Result = 0);
end;

function TComOnly._AddRef: Integer;
begin
  Inc(Count);
  WriteLn('  only addref ', Count);
  Result := Count;
end;

function TComOnly._Release: Integer;
begin
  Dec(Count);
  WriteLn('  only release ', Count);
  Result := Count;
end;

function TComOnly.Com: Integer; begin Result := 11; end;

function TCounted.Com: Integer; begin Result := 21; end;

function TCounted.GetRunningClass(out clsid: TGUID): HResult;
begin
  WriteLn('  counted GetRunningClass');
  FillChar(clsid, SizeOf(clsid), 0);
  Result := 0;
end;

function TCounted.Run(bindctx: Pointer): HResult;
begin
  WriteLn('  counted Run, RefCount ', RefCount);
  Result := 0;
end;

function TCounted.IsRunning: BOOL;
begin
  WriteLn('  counted IsRunning');
  Result := False;
end;

function TCounted.LockRunning(fLock: BOOL; fLastUnlockCloses: BOOL): HResult;
begin
  WriteLn('  counted LockRunning ', fLock, ', RefCount ', RefCount);
  Result := 0;
end;

function TCounted.SetContainedObject(fContained: BOOL): HResult;
begin
  WriteLn('  counted SetContainedObject ', fContained);
  Result := 0;
end;

procedure Asked;
var
  L: TLogged;
  C: ICom;
  K: TComOnly;
  KC: ICom;
  R: TRunner;
  RC: ICom;
  T: TCounted;
  TC: ICom;
begin
  WriteLn('logged');
  L := TLogged.Create;
  C := L;
  WriteLn('OleRun ', OleRun(C));
  WriteLn('OleLockRunning ', OleLockRunning(C, True, False));
  WriteLn('only');
  K := TComOnly.Create;
  KC := K;
  WriteLn('OleRun ', OleRun(KC));
  WriteLn('runner');
  R := TRunner.Create;
  RC := R;
  WriteLn('OleRun ', OleRun(RC));
  WriteLn('OleLockRunning ', OleLockRunning(RC, True, False));
  WriteLn('OleSetContainedObject ', OleSetContainedObject(RC, True));
  WriteLn('count ', R.Count);
  WriteLn('counted');
  T := TCounted.Create;
  TC := T;
  WriteLn('RefCount ', T.RefCount);
  WriteLn('OleRun ', OleRun(TC));
  WriteLn('RefCount ', T.RefCount);
  WriteLn('OleLockRunning ', OleLockRunning(TC, True, False));
  WriteLn('RefCount ', T.RefCount);
  WriteLn('end');
end;

begin
  Asked;
  WriteLn('done');
end.

(* Output:
logged
  addref 1
OleRun   query IRunnableObject FALSE
0
OleLockRunning   query IRunnableObject FALSE
0
only
  only addref 1
OleRun   only query IRunnableObject FALSE
0
runner
  addref 1
OleRun   query IRunnableObject  addref 2
 TRUE
  Run TRUE
  release 1
0
OleLockRunning   query IRunnableObject  addref 2
 TRUE
  LockRunning TRUE FALSE
  release 1
0
OleSetContainedObject   query IRunnableObject  addref 2
 TRUE
  SetContainedObject TRUE
  release 1
0
count 1
counted
RefCount 1
OleRun   counted Run, RefCount 2
0
RefCount 1
OleLockRunning   counted LockRunning TRUE, RefCount 2
0
RefCount 1
end
  release 0
  only release 0
  release 0
done
*)

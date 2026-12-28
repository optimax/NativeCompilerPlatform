program ComUnknownAskedByWindows;

{ Windows' QueryInterface of a program's COM object for IUnknown, called as Windows calls it, through the first entry of the
  table a COM reference points to, asks the class's own QueryInterface, as dcc64 37.0's table does (TO-DO-PAS "Native
  Pascal: Windows' QueryInterface for IUnknown of a Program's Object Asks the Class's Own"): its GetInterface gives
  IInterface, counted once by the class's _AddRef, and Windows counts the pointer it gets by the same _AddRef and
  _Release; a class that lists only COM interfaces, whose GetInterface finds no IInterface, refuses; a TInterfacedObject
  answers by its own, its count as before; a class's QueryInterface that refuses IUnknown, that answers it by assigning
  itself to an IInterface or to a COM interface; and a table's own QueryInterface (ICom2.QueryInterface = Com2Query),
  whose pointer counts by the class's _AddRef and _Release, as IInterface's. Whether the pointer is nil, not which pointer
  it is (dcc64 gives IInterface's own, npas the COM table's that takes IInterface's methods). dcc64's output. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{88888888-2222-4333-8444-555555555571}']
    function Com: Integer; stdcall;
  end;

  ICom2 = interface(IUnknown)
    ['{88888888-2222-4333-8444-555555555572}']
    function Com2: Integer; stdcall;
  end;

  IPas = interface
    ['{88888888-2222-4333-8444-555555555575}']
    function Pas: Integer;
  end;

  TLogged = class(TObject, IInterface, ICom, ICom2, IPas)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Com2: Integer; stdcall;
    function Pas: Integer;
  end;

  TComOnly = class(TObject, ICom)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
  end;

  TCounted = class(TInterfacedObject, ICom, ICom2)
    function Com: Integer; stdcall;
    function Com2: Integer; stdcall;
    destructor Destroy; override;
  end;

  TRefuser = class(TLogged, ICom)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
  end;

  TDirect = class(TLogged, ICom)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
  end;

  TComAnswer = class(TLogged, ICom)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
  end;

  TPerTable = class(TLogged, ICom2)
    function ICom2.QueryInterface = Com2Query;
    function ICom2._AddRef = Com2AddRef;
    function ICom2._Release = Com2Release;
    function Com2Query(const IID: TGUID; out Obj): HResult; stdcall;
    function Com2AddRef: Integer; stdcall;
    function Com2Release: Integer; stdcall;
  end;

  TQueryFn = function(This: Pointer; IID: PGUID; Obj: PPointer): HResult; stdcall;
  TCountFn = function(This: Pointer): Integer; stdcall;

function RawQuery(This: Pointer; const IID: TGUID; Obj: PPointer): HResult;
begin
  Result := TQueryFn(PPointer(PPointer(This)^)^)(This, @IID, Obj);
end;

function RawAddRef(This: Pointer): Integer;
begin
  Result := TCountFn(PPointer(NativeUInt(PPointer(This)^) + SizeOf(Pointer))^)(This);
end;

function RawRelease(This: Pointer): Integer;
begin
  Result := TCountFn(PPointer(NativeUInt(PPointer(This)^) + 2 * SizeOf(Pointer))^)(This);
end;

function GuidName(const IID: TGUID): string;
begin
  if IsEqualGUID(IID, ICom) then Result := 'ICom'
  else if IsEqualGUID(IID, ICom2) then Result := 'ICom2'
  else if IsEqualGUID(IID, IPas) then Result := 'IPas'
  else if IsEqualGUID(IID, IInterface) then Result := 'IInterface'
  else Result := GUIDToString(IID);
end;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [query ', GuidName(IID));
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
  Write(' ', Result = 0, ']');
end;

function TLogged._AddRef: Integer;
begin
  Inc(Count);
  Write(' [addref ', Count, ']');
  Result := Count;
end;

function TLogged._Release: Integer;
begin
  Dec(Count);
  Write(' [release ', Count, ']');
  Result := Count;
end;

function TLogged.Com: Integer; begin Result := 1; end;
function TLogged.Com2: Integer; begin Result := 2; end;
function TLogged.Pas: Integer; begin Result := 4; end;

function TComOnly.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [only query ', GuidName(IID));
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
  Write(' ', Result = 0, ']');
end;

function TComOnly._AddRef: Integer;
begin
  Inc(Count);
  Write(' [only addref ', Count, ']');
  Result := Count;
end;

function TComOnly._Release: Integer;
begin
  Dec(Count);
  Write(' [only release ', Count, ']');
  Result := Count;
end;

function TComOnly.Com: Integer; begin Result := 11; end;

function TCounted.Com: Integer; begin Result := 21; end;
function TCounted.Com2: Integer; begin Result := 22; end;

destructor TCounted.Destroy;
begin
  Write(' [counted destroyed]');
  inherited;
end;

function TRefuser.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [refuser query ', GuidName(IID), ']');
  if IsEqualGUID(IID, IInterface) then
  begin
    Pointer(Obj) := nil;
    Result := E_NOINTERFACE;
  end
  else
    Result := inherited QueryInterface(IID, Obj);
end;

function TDirect.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [direct query ', GuidName(IID), ']');
  if IsEqualGUID(IID, IInterface) then
  begin
    IInterface(Obj) := Self;
    Result := S_OK;
  end
  else
    Result := inherited QueryInterface(IID, Obj);
end;

function TComAnswer.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [com answer query ', GuidName(IID), ']');
  if IsEqualGUID(IID, IInterface) then
  begin
    ICom(Obj) := Self;
    Result := S_OK;
  end
  else
    Result := inherited QueryInterface(IID, Obj);
end;

function TPerTable.Com2Query(const IID: TGUID; out Obj): HResult;
begin
  Write(' [com2 query ', GuidName(IID));
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
  Write(' ', Result = 0, ']');
end;

function TPerTable.Com2AddRef: Integer;
begin
  Write(' [com2 addref]');
  Result := 1;
end;

function TPerTable.Com2Release: Integer;
begin
  Write(' [com2 release]');
  Result := 1;
end;

procedure Ask(const Name: string; This: Pointer);
var
  P: Pointer;
  R: HResult;
begin
  Write(Name, ':');
  P := nil;
  R := RawQuery(This, IInterface, @P);
  Write(' = ', R, ' ', P <> nil);
  if P <> nil then
  begin
    Write(' addref'); RawAddRef(P);
    Write(' release'); RawRelease(P);
    Write(' release'); RawRelease(P);
  end;
  WriteLn;
end;

procedure Logged;
var
  L: TLogged;
  C: ICom;
  C2: ICom2;
begin
  WriteLn('TLogged');
  L := TLogged.Create;
  Write('C := L'); C := L; WriteLn;
  Write('C2 := L'); C2 := L; WriteLn;
  Ask('C', PPointer(@C)^);
  Ask('C2', PPointer(@C2)^);
  Write('nil'); C := nil; C2 := nil; WriteLn;
end;

procedure Only;
var
  K: TComOnly;
  C: ICom;
begin
  WriteLn('TComOnly');
  K := TComOnly.Create;
  Write('C := K'); C := K; WriteLn;
  Ask('C', PPointer(@C)^);
  Write('nil'); C := nil; WriteLn;
end;

procedure Counted;
var
  T: TCounted;
  C: ICom;
  C2: ICom2;
begin
  WriteLn('TCounted');
  T := TCounted.Create;
  C := T;
  C2 := T;
  WriteLn('RefCount ', T.RefCount);
  Ask('C', PPointer(@C)^);
  WriteLn('RefCount ', T.RefCount);
  Ask('C2', PPointer(@C2)^);
  WriteLn('RefCount ', T.RefCount);
  Write('nil'); C := nil; C2 := nil; WriteLn;
end;

procedure Others;
var
  R: TRefuser;
  D: TDirect;
  A: TComAnswer;
  T: TPerTable;
  C: ICom;
  C2: ICom2;
begin
  WriteLn('TRefuser');
  R := TRefuser.Create;
  Write('C := R'); C := R; WriteLn;
  Ask('C', PPointer(@C)^);
  Write('nil'); C := nil; WriteLn;
  WriteLn('TDirect');
  D := TDirect.Create;
  Write('C := D'); C := D; WriteLn;
  Ask('C', PPointer(@C)^);
  Write('nil'); C := nil; WriteLn;
  WriteLn('TComAnswer');
  A := TComAnswer.Create;
  Write('C := A'); C := A; WriteLn;
  Ask('C', PPointer(@C)^);
  Write('nil'); C := nil; WriteLn;
  WriteLn('TPerTable');
  T := TPerTable.Create;
  Write('C := T'); C := T; WriteLn;
  Write('C2 := T'); C2 := T; WriteLn;
  Ask('C', PPointer(@C)^);
  Ask('C2', PPointer(@C2)^);
  Write('nil'); C := nil; C2 := nil; WriteLn;
end;

begin
  Logged;
  Only;
  Counted;
  Others;
  WriteLn('done');
end.

(* Output:
TLogged
C := L [addref 1]
C2 := L [addref 2]
C: [query IInterface [addref 3] TRUE] = 0 TRUE addref [addref 4] release [release 3] release [release 2]
C2: [query IInterface [addref 3] TRUE] = 0 TRUE addref [addref 4] release [release 3] release [release 2]
nil [release 1] [release 0]
TComOnly
C := K [only addref 1]
C: [only query IInterface FALSE] = -2147467262 FALSE
nil [only release 0]
TCounted
RefCount 2
C: = 0 TRUE addref release release
RefCount 2
C2: = 0 TRUE addref release release
RefCount 2
nil [counted destroyed]
TRefuser
C := R [addref 1]
C: [refuser query IInterface] = -2147467262 FALSE
nil [release 0]
TDirect
C := D [addref 1]
C: [direct query IInterface] [addref 2] = 0 TRUE addref [addref 3] release [release 2] release [release 1]
nil [release 0]
TComAnswer
C := A [addref 1]
C: [com answer query IInterface] [addref 2] = 0 TRUE addref [addref 3] release [release 2] release [release 1]
nil [release 0]
TPerTable
C := T [addref 1]
C2 := T [com2 addref]
C: [query IInterface [addref 2] TRUE] = 0 TRUE addref [addref 3] release [release 2] release [release 1]
C2: [com2 query IInterface [addref 2] TRUE] = 0 TRUE addref [addref 3] release [release 2] release [release 1]
nil [release 0] [com2 release]
done
*)

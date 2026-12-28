program WithComReferenceCounts;

{ _AddRef and _Release called bare in a with statement over a COM reference, as dcc64 37.0 calls them (TO-DO-PAS "Native
  Pascal: _AddRef and _Release Called Bare in a with Over a COM Reference"): through the object's table, as called on the
  reference, the count they return its own: a program's object through its class's _AddRef and _Release, of a local, a
  COM descendant, a global and a class that lists COM interfaces alone, as functions and as statements, and a stream of
  Windows' own counted by Windows, as S._AddRef and S._Release count it. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, Winapi.ActiveX, System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{77777777-2222-4333-8444-555555555541}']
    function Com: Integer; stdcall;
  end;

  ICom2 = interface(ICom)
    ['{77777777-2222-4333-8444-555555555542}']
    function Com2: Integer; stdcall;
  end;

  TLogged = class(TObject, IInterface, ICom, ICom2)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Com2: Integer; stdcall;
  end;

  TComOnly = class(TObject, ICom)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
  end;

var
  GlobalCom: ICom;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  WriteLn('  query');
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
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
function TLogged.Com2: Integer; begin Result := 2; end;

function TComOnly.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  WriteLn('  only query');
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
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

procedure Bare;
var
  L: TLogged;
  C: ICom;
  C2: ICom2;
  S: IStream;
  N: Integer;
  K: TComOnly;
  KC: ICom;
begin
  WriteLn('bare');
  L := TLogged.Create;
  C := L;
  with C do
  begin
    WriteLn('with C _AddRef');
    N := _AddRef;
    WriteLn('  got ', N);
    WriteLn('with C _Release');
    N := _Release;
    WriteLn('  got ', N);
    WriteLn('  Com ', Com);
  end;
  C2 := L;
  with C2 do
  begin
    WriteLn('with C2 _AddRef ', _AddRef);
    WriteLn('with C2 _Release ', _Release);
  end;
  GlobalCom := L;
  with GlobalCom do
  begin
    WriteLn('with GlobalCom _AddRef ', _AddRef);
    WriteLn('with GlobalCom _Release ', _Release);
    WriteLn('statements');
    _AddRef;
    _Release;
  end;
  GlobalCom := nil;
  K := TComOnly.Create;
  KC := K;
  with KC do
  begin
    WriteLn('with KC _AddRef ', _AddRef);
    WriteLn('with KC _Release ', _Release);
  end;
  CreateStreamOnHGlobal(0, True, S);
  with S do
  begin
    WriteLn('with S _AddRef ', _AddRef);
    WriteLn('with S _AddRef ', _AddRef);
    WriteLn('with S _Release ', _Release);
    WriteLn('with S _Release ', _Release);
  end;
  WriteLn('S._AddRef ', S._AddRef);
  WriteLn('S._Release ', S._Release);
  WriteLn('end');
end;

begin
  Bare;
  WriteLn('done');
end.

(* Output:
bare
  addref 1
with C _AddRef
  addref 2
  got 2
with C _Release
  release 1
  got 1
  Com 1
  addref 2
with C2 _AddRef   addref 3
3
with C2 _Release   release 2
2
  addref 3
with GlobalCom _AddRef   addref 4
4
with GlobalCom _Release   release 3
3
statements
  addref 4
  release 3
  release 2
  only addref 1
with KC _AddRef   only addref 2
2
with KC _Release   only release 1
1
with S _AddRef 2
with S _AddRef 3
with S _Release 2
with S _Release 1
S._AddRef 2
S._Release 1
end
  only release 0
  release 1
  release 0
done
*)

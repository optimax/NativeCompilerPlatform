program ComReferenceSupports;

{ SysUtils' Supports of a COM reference, as dcc64 37.0 asks and counts it (TO-DO-PAS "Native Pascal: Supports of a COM
  Reference Asks Its Object's QueryInterface as dcc64's"): the reference given to Supports' const IInterface is the same
  pointer, not counted, whose QueryInterface, the class's own, is called once, for a COM interface (another, a descendant,
  its own, one not listed), a Native Pascal one (a descendant too, one not listed) and IInterface, the reference found
  counted once by it and the variable given released before the call; Supports without a variable releases what it found
  as it returns; nil gives False, asking nothing. A const, var or value parameter, a global, an object's field and a COM
  descendant are not counted for the question. A class that does not list IInterface (a Native Pascal interface its
  IInterface, or COM interfaces alone) is asked by its own QueryInterface too, refusing IInterface; a TInterfacedObject's
  RefCount and a stream of Windows' own beside them. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, Winapi.ActiveX, System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{44444444-2222-4333-8444-555555555501}']
    function Com: Integer; stdcall;
  end;

  ICom2 = interface(ICom)
    ['{44444444-2222-4333-8444-555555555502}']
    function Com2: Integer; stdcall;
  end;

  IOther = interface(IUnknown)
    ['{44444444-2222-4333-8444-555555555503}']
    function Other: Integer; stdcall;
  end;

  INotListed = interface(IUnknown)
    ['{44444444-2222-4333-8444-555555555504}']
    function NotListed: Integer; stdcall;
  end;

  IPas = interface
    ['{44444444-2222-4333-8444-555555555505}']
    function Pas: Integer;
  end;

  IPas2 = interface(IPas)
    ['{44444444-2222-4333-8444-555555555506}']
    function Pas2: Integer;
  end;

  IPasNotListed = interface
    ['{44444444-2222-4333-8444-555555555507}']
    function PasNotListed: Integer;
  end;

  TLogged = class(TObject, IInterface, ICom, ICom2, IOther, IPas, IPas2)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Com2: Integer; stdcall;
    function Other: Integer; stdcall;
    function Pas: Integer;
    function Pas2: Integer;
  end;

  TBare = class(TObject, ICom, IPas)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Pas: Integer;
  end;

  TComOnly = class(TObject, ICom, IOther)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Other: Integer; stdcall;
  end;

  TCounted = class(TInterfacedObject, ICom, IOther, IPas)
    function Com: Integer; stdcall;
    function Other: Integer; stdcall;
    function Pas: Integer;
  end;

  THolder = class
    Com: ICom;
  end;

var
  GlobalCom: ICom;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write('  query');
  if IsEqualGUID(IID, ICom) then Write(' ICom')
  else if IsEqualGUID(IID, ICom2) then Write(' ICom2')
  else if IsEqualGUID(IID, IOther) then Write(' IOther')
  else if IsEqualGUID(IID, INotListed) then Write(' INotListed')
  else if IsEqualGUID(IID, IPas) then Write(' IPas')
  else if IsEqualGUID(IID, IPas2) then Write(' IPas2')
  else if IsEqualGUID(IID, IPasNotListed) then Write(' IPasNotListed')
  else if IsEqualGUID(IID, IInterface) then Write(' IInterface')
  else Write(' other');
  if GetInterface(IID, Obj) then
    Result := 0
  else
    Result := E_NOINTERFACE;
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

function TLogged.Com: Integer;
begin
  Result := 1;
end;

function TLogged.Com2: Integer;
begin
  Result := 2;
end;

function TLogged.Other: Integer;
begin
  Result := 3;
end;

function TLogged.Pas: Integer;
begin
  Result := 4;
end;

function TLogged.Pas2: Integer;
begin
  Result := 5;
end;

function TBare.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write('  bare query');
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
  WriteLn(' ', Result = 0);
end;

function TBare._AddRef: Integer;
begin
  Inc(Count);
  WriteLn('  bare addref ', Count);
  Result := Count;
end;

function TBare._Release: Integer;
begin
  Dec(Count);
  WriteLn('  bare release ', Count);
  Result := Count;
end;

function TBare.Com: Integer;
begin
  Result := 11;
end;

function TBare.Pas: Integer;
begin
  Result := 14;
end;

function TComOnly.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write('  com only query');
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
  WriteLn(' ', Result = 0);
end;

function TComOnly._AddRef: Integer;
begin
  Inc(Count);
  WriteLn('  com only addref ', Count);
  Result := Count;
end;

function TComOnly._Release: Integer;
begin
  Dec(Count);
  WriteLn('  com only release ', Count);
  Result := Count;
end;

function TComOnly.Com: Integer;
begin
  Result := 31;
end;

function TComOnly.Other: Integer;
begin
  Result := 33;
end;

function TCounted.Com: Integer;
begin
  Result := 21;
end;

function TCounted.Other: Integer;
begin
  Result := 23;
end;

function TCounted.Pas: Integer;
begin
  Result := 24;
end;

procedure Local(L: TLogged);
var
  C: ICom;
  O: IOther;
  C2: ICom2;
  N: INotListed;
  P: IPas;
  P2: IPas2;
  PN: IPasNotListed;
  U: IInterface;
begin
  WriteLn('local');
  C := ICom(L);
  WriteLn(' other ', Supports(C, IOther, O));
  WriteLn(' other again ', Supports(C, IOther, O));
  WriteLn(' ', O.Other);
  O := nil;
  WriteLn(' com2 ', Supports(C, ICom2, C2));
  WriteLn(' ', C2.Com2);
  C2 := nil;
  WriteLn(' com itself ', Supports(C, ICom, C2));
  C2 := nil;
  WriteLn(' not listed ', Supports(C, INotListed, N), ' ', N = nil);
  WriteLn(' pas ', Supports(C, IPas, P));
  WriteLn(' ', P.Pas);
  P := nil;
  WriteLn(' pas2 ', Supports(C, IPas2, P2));
  WriteLn(' ', P2.Pas2);
  P2 := nil;
  WriteLn(' pas not listed ', Supports(C, IPasNotListed, PN), ' ', PN = nil);
  WriteLn(' unknown ', Supports(C, IInterface, U));
  WriteLn(' ', U <> nil);
  U := nil;
  WriteLn(' plain other ', Supports(C, IOther));
  WriteLn(' plain pas ', Supports(C, IPas));
  WriteLn(' plain not listed ', Supports(C, INotListed));
  WriteLn(' plain pas not listed ', Supports(C, IPasNotListed));
  if Supports(C, IPas2) then WriteLn(' in if');
  C := nil;
  WriteLn(' nil ', Supports(C, IOther, O), ' ', Supports(C, IPas));
  WriteLn('local end');
end;

procedure FromConst(const C: ICom);
var
  P: IPas;
begin
  WriteLn('from const');
  WriteLn(' ', Supports(C, IPas, P));
  P := nil;
  WriteLn(' ', Supports(C, IOther));
  WriteLn('from const end');
end;

procedure FromVar(var C: ICom);
var
  P: IPas;
begin
  WriteLn('from var');
  WriteLn(' ', Supports(C, IPas, P));
  P := nil;
  WriteLn(' ', Supports(C, IOther));
  WriteLn('from var end');
end;

procedure FromValue(C: ICom);
var
  P: IPas;
begin
  WriteLn('from value');
  WriteLn(' ', Supports(C, IPas, P));
  P := nil;
  WriteLn(' ', Supports(C, IOther));
  WriteLn('from value end');
end;

procedure Sources(L: TLogged);
var
  C: ICom;
  H: THolder;
  P: IPas;
  C2: ICom2;
begin
  WriteLn('sources');
  C := ICom(L);
  FromConst(C);
  FromVar(C);
  FromValue(C);
  GlobalCom := C;
  WriteLn(' global ', Supports(GlobalCom, IPas, P));
  P := nil;
  WriteLn(' global plain ', Supports(GlobalCom, IOther));
  GlobalCom := nil;
  H := THolder.Create;
  H.Com := C;
  WriteLn(' field ', Supports(H.Com, IPas, P));
  P := nil;
  WriteLn(' field plain ', Supports(H.Com, IOther));
  H.Com := nil;
  H.Free;
  C2 := ICom2(L);
  WriteLn(' descendant ', Supports(C2, IPas, P));
  P := nil;
  C2 := nil;
  C := nil;
  WriteLn('sources end');
end;

procedure Bare;
var
  B: TBare;
  C: ICom;
  P: IPas;
  U: IInterface;
begin
  WriteLn('bare');
  B := TBare.Create;
  C := B;
  WriteLn(' ', Supports(C, IPas, P));
  WriteLn(' ', P.Pas);
  P := nil;
  WriteLn(' ', Supports(C, IInterface, U), ' ', U = nil);
  WriteLn(' ', Supports(C, IPas));
  C := nil;
  WriteLn(' count ', B.Count);
  B.Free;
  WriteLn('bare end');
end;

procedure ComOnly;
var
  B: TComOnly;
  C: ICom;
  O: IOther;
begin
  WriteLn('com only');
  B := TComOnly.Create;
  C := B;
  WriteLn(' ', Supports(C, IOther, O));
  WriteLn(' ', O.Other);
  O := nil;
  WriteLn(' ', Supports(C, IPas));
  C := nil;
  WriteLn(' count ', B.Count);
  B.Free;
  WriteLn('com only end');
end;

procedure Counted;
var
  T: TCounted;
  C: ICom;
  O: IOther;
  P: IPas;
begin
  WriteLn('counted');
  T := TCounted.Create;
  C := T;
  WriteLn(' ', T.RefCount);
  WriteLn(' ', Supports(C, IOther, O), ' ', T.RefCount);
  O := nil;
  WriteLn(' ', Supports(C, IPas, P), ' ', T.RefCount);
  P := nil;
  WriteLn(' ', Supports(C, IOther), ' ', T.RefCount);
  C := nil;
  WriteLn('counted end');
end;

procedure Foreign;
var
  Stream: IStream;
  Persist: IPersistFile;
  P: IPas;
  U: IInterface;
begin
  WriteLn('foreign');
  if CreateStreamOnHGlobal(0, True, Stream) <> S_OK then WriteLn(' no stream');
  WriteLn(' ', Supports(Stream, IStream), ' ', Supports(Stream, IPersistFile, Persist), ' ', Persist = nil);
  WriteLn(' ', Supports(Stream, IPas, P), ' ', P = nil);
  WriteLn(' ', Supports(Stream, IInterface, U), ' ', U <> nil);
  U := nil;
  Stream := nil;
  WriteLn('foreign end');
end;

var
  L: TLogged;
begin
  L := TLogged.Create;
  Local(L);
  Sources(L);
  WriteLn('count ', L.Count);
  L.Free;
  Bare;
  ComOnly;
  Counted;
  Foreign;
  WriteLn('end');
end.

(* Output:
local
  addref 1
 other   query IOther  addref 2
 TRUE
TRUE
 other again   release 1
  query IOther  addref 2
 TRUE
TRUE
 3
  release 1
 com2   query ICom2  addref 2
 TRUE
TRUE
 2
  release 1
 com itself   query ICom  addref 2
 TRUE
TRUE
  release 1
 not listed   query INotListed FALSE
FALSE TRUE
 pas   query IPas  addref 2
 TRUE
TRUE
 4
  release 1
 pas2   query IPas2  addref 2
 TRUE
TRUE
 5
  release 1
 pas not listed   query IPasNotListed FALSE
FALSE TRUE
 unknown   query IInterface  addref 2
 TRUE
TRUE
 TRUE
  release 1
 plain other   query IOther  addref 2
 TRUE
  release 1
TRUE
 plain pas   query IPas  addref 2
 TRUE
  release 1
TRUE
 plain not listed   query INotListed FALSE
FALSE
 plain pas not listed   query IPasNotListed FALSE
FALSE
  query IPas2  addref 2
 TRUE
  release 1
 in if
  release 0
 nil FALSE FALSE
local end
sources
  addref 1
from const
   query IPas  addref 2
 TRUE
TRUE
  release 1
   query IOther  addref 2
 TRUE
  release 1
TRUE
from const end
from var
   query IPas  addref 2
 TRUE
TRUE
  release 1
   query IOther  addref 2
 TRUE
  release 1
TRUE
from var end
  addref 2
from value
   query IPas  addref 3
 TRUE
TRUE
  release 2
   query IOther  addref 3
 TRUE
  release 2
TRUE
from value end
  release 1
  addref 2
 global   query IPas  addref 3
 TRUE
TRUE
  release 2
 global plain   query IOther  addref 3
 TRUE
  release 2
TRUE
  release 1
  addref 2
 field   query IPas  addref 3
 TRUE
TRUE
  release 2
 field plain   query IOther  addref 3
 TRUE
  release 2
TRUE
  release 1
  addref 2
 descendant   query IPas  addref 3
 TRUE
TRUE
  release 2
  release 1
  release 0
sources end
count 0
bare
  bare addref 1
   bare query  bare addref 2
 TRUE
TRUE
 14
  bare release 1
   bare query FALSE
FALSE TRUE
   bare query  bare addref 2
 TRUE
  bare release 1
TRUE
  bare release 0
 count 0
bare end
com only
  com only addref 1
   com only query  com only addref 2
 TRUE
TRUE
 33
  com only release 1
   com only query FALSE
FALSE
  com only release 0
 count 0
com only end
counted
 1
 TRUE 2
 TRUE 2
 TRUE 1
counted end
foreign
 TRUE FALSE TRUE
 FALSE TRUE
 TRUE TRUE
foreign end
end
*)

program ComReferenceQueryInterface;

{ QueryInterface called on a COM reference, as dcc64 37.0 calls and counts it (TO-DO-PAS "Native Pascal: A COM
  Reference's Own QueryInterface Call"): the object's own QueryInterface is called once, for a COM interface (the
  reference's own, a descendant, an unrelated one, one the class does not list), a Native Pascal interface or IInterface,
  its HRESULT returned, the reference it gives counted once by it; the variable given is cleared first, the reference it
  held released before the call; a refusal gives E_NOINTERFACE and nil; the call's result may be discarded or compared;
  the reference called on is not counted for the call where it is a const or var parameter, a global, an object's field
  or a COM interface's descendant. A class with its own QueryInterface, _AddRef and _Release shows the calls, one that
  does not list IInterface too; a TInterfacedObject, and a stream of Windows' own, beside them. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, Winapi.ActiveX, System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{22222222-2222-4333-8444-5555555555B1}']
    function Com: Integer; stdcall;
  end;

  ICom2 = interface(ICom)
    ['{22222222-2222-4333-8444-5555555555B2}']
    function Com2: Integer; stdcall;
  end;

  IOther = interface(IUnknown)
    ['{22222222-2222-4333-8444-5555555555B3}']
    function Other: Integer; stdcall;
  end;

  INotListed = interface(IUnknown)
    ['{22222222-2222-4333-8444-5555555555B4}']
    function NotListed: Integer; stdcall;
  end;

  IPas = interface
    ['{22222222-2222-4333-8444-5555555555B5}']
    function Pas: Integer;
  end;

  TLogged = class(TObject, IInterface, ICom, ICom2, IOther, IPas)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Com2: Integer; stdcall;
    function Other: Integer; stdcall;
    function Pas: Integer;
  end;

  TBare = class(TObject, ICom, IPas)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Pas: Integer;
  end;

  TCounted = class(TInterfacedObject, ICom, ICom2, IPas)
    function Com: Integer; stdcall;
    function Com2: Integer; stdcall;
    function Pas: Integer;
  end;

  THolder = class
    Field: ICom;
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

function TCounted.Com: Integer;
begin
  Result := 21;
end;

function TCounted.Com2: Integer;
begin
  Result := 22;
end;

function TCounted.Pas: Integer;
begin
  Result := 24;
end;

procedure Own(L: TLogged);
var
  C: ICom;
  D: ICom2;
  R: HResult;
begin
  WriteLn('own');
  C := ICom(L);
  R := C.QueryInterface(ICom2, D);
  WriteLn(' ', R, ' ', D.Com2);
  WriteLn(' again');
  R := C.QueryInterface(ICom2, D);
  WriteLn(' ', R, ' ', D.Com2);
  D := nil;
  C := nil;
  WriteLn('own end');
end;

procedure Kinds(L: TLogged);
var
  C: ICom;
  O: IOther;
  P: IPas;
  U: IInterface;
  N: INotListed;
  B: ICom;
begin
  WriteLn('kinds');
  C := ICom(L);
  WriteLn(' ', C.QueryInterface(IOther, O), ' ', O.Other);
  WriteLn(' ', C.QueryInterface(IPas, P), ' ', P.Pas);
  WriteLn(' ', C.QueryInterface(IInterface, U), ' ', U <> nil);
  WriteLn(' ', C.QueryInterface(INotListed, N), ' ', N = nil);
  WriteLn(' ', C.QueryInterface(ICom, B), ' ', B.Com);
  WriteLn(' ', C.QueryInterface(IPas, P), ' ', P.Pas);
  O := nil;
  P := nil;
  U := nil;
  B := nil;
  C := nil;
  WriteLn('kinds end');
end;

procedure Discarded(L: TLogged);
var
  C: ICom;
  O: IOther;
begin
  WriteLn('discarded');
  C := ICom(L);
  C.QueryInterface(IOther, O);
  WriteLn(' ', O.Other);
  if C.QueryInterface(ICom2, O) = S_OK then WriteLn(' compared');
  O := nil;
  C := nil;
  WriteLn('discarded end');
end;

procedure FromConst(const C: ICom);
var
  O: IOther;
begin
  WriteLn('from const');
  WriteLn(' ', C.QueryInterface(IOther, O));
  O := nil;
  WriteLn('from const end');
end;

procedure FromVar(var C: ICom);
var
  O: IOther;
begin
  WriteLn('from var');
  WriteLn(' ', C.QueryInterface(IOther, O));
  O := nil;
  WriteLn('from var end');
end;

procedure Sources(L: TLogged);
var
  C: ICom;
  C2: ICom2;
  H: THolder;
  O: IOther;
begin
  WriteLn('sources');
  C := ICom(L);
  FromConst(C);
  FromVar(C);
  GlobalCom := C;
  WriteLn(' global ', GlobalCom.QueryInterface(IOther, O));
  O := nil;
  GlobalCom := nil;
  H := THolder.Create;
  H.Field := C;
  WriteLn(' field ', H.Field.QueryInterface(IOther, O));
  O := nil;
  H.Field := nil;
  H.Free;
  C2 := ICom2(L);
  WriteLn(' descendant ', C2.QueryInterface(IOther, O));
  O := nil;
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
  WriteLn(' ', C.QueryInterface(IPas, P), ' ', P.Pas);
  P := nil;
  WriteLn(' ', C.QueryInterface(IInterface, U));
  C := nil;
  WriteLn(' count ', B.Count);
  B.Free;
  WriteLn('bare end');
end;

procedure Counted;
var
  C: ICom;
  D: ICom2;
begin
  WriteLn('counted');
  C := TCounted.Create;
  WriteLn(' ', C.QueryInterface(ICom2, D), ' ', D.Com2);
  C := nil;
  WriteLn(' ', D.Com2);
  D := nil;
  WriteLn('counted end');
end;

procedure Foreign;
var
  Stream, Copy: IStream;
  Unknown: IUnknown;
  F: IPersistFile;
begin
  WriteLn('foreign');
  if CreateStreamOnHGlobal(0, True, Stream) <> S_OK then WriteLn(' no stream');
  WriteLn(' ', Stream.QueryInterface(IStream, Copy), ' ', Copy <> nil);
  WriteLn(' ', Stream.QueryInterface(IPersistFile, F), ' ', F = nil);
  WriteLn(' ', Stream.QueryInterface(IUnknown, Unknown), ' ', Unknown <> nil);
  Copy := nil;
  Unknown := nil;
  Stream := nil;
  WriteLn('foreign end');
end;

var
  L: TLogged;
begin
  L := TLogged.Create;
  Own(L);
  Kinds(L);
  Discarded(L);
  Sources(L);
  WriteLn('count ', L.Count);
  L.Free;
  Bare;
  Counted;
  Foreign;
  WriteLn('end');
end.
(* Output:
own
  addref 1
  query ICom2  addref 2
 TRUE
 0 2
 again
  release 1
  query ICom2  addref 2
 TRUE
 0 2
  release 1
  release 0
own end
kinds
  addref 1
   query IOther  addref 2
 TRUE
0 3
   query IPas  addref 3
 TRUE
0 4
   query IInterface  addref 4
 TRUE
0 TRUE
   query INotListed FALSE
-2147467262 TRUE
   query ICom  addref 5
 TRUE
0 1
   release 4
  query IPas  addref 5
 TRUE
0 4
  release 4
  release 3
  release 2
  release 1
  release 0
kinds end
discarded
  addref 1
  query IOther  addref 2
 TRUE
 3
  release 1
  query ICom2  addref 2
 TRUE
 compared
  release 1
  release 0
discarded end
sources
  addref 1
from const
   query IOther  addref 2
 TRUE
0
  release 1
from const end
from var
   query IOther  addref 2
 TRUE
0
  release 1
from var end
  addref 2
 global   query IOther  addref 3
 TRUE
0
  release 2
  release 1
  addref 2
 field   query IOther  addref 3
 TRUE
0
  release 2
  release 1
  addref 2
 descendant   query IOther  addref 3
 TRUE
0
  release 2
  release 1
  release 0
sources end
count 0
bare
  bare addref 1
   bare query  bare addref 2
 TRUE
0 14
  bare release 1
   bare query FALSE
-2147467262
  bare release 0
 count 0
bare end
counted
 0 22
 22
counted end
foreign
 0 TRUE
 -2147467262 TRUE
 0 TRUE
foreign end
end
*)

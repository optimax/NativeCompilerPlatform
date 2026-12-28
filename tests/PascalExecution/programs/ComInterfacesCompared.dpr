program ComInterfacesCompared;

{ Interfaces compared by = and <>, COM references among them, as dcc64 37.0 compares its pointers into the object (TO-DO-PAS
  "Native Pascal: A COM Reference Compared With Its IInterface as dcc64's"): one pointer per interface a class lists, after
  its ancestors', an interface that is an ancestor of another the class lists sharing the last such one's, IInterface too
  (here IInterface shares IPas's, ICom ICom2's). A COM reference converted to IInterface keeps its pointer (U := C, from a
  place or from a function's result), as does a conversion to a base; as and a class converted to an interface give the
  pointer of the nearest class that lists it, so that an interface a descendant lists again has a pointer of its own. An
  interface the class names in a method resolution clause shares no pointer (IPas2 below, IInterface then sharing IPas's).
  dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{66666666-2222-4333-8444-555555555541}']
    function Com: Integer; stdcall;
  end;

  ICom2 = interface(ICom)
    ['{66666666-2222-4333-8444-555555555542}']
    function Com2: Integer; stdcall;
  end;

  IOCom = interface(IUnknown)
    ['{66666666-2222-4333-8444-555555555543}']
    function OCom: Integer; stdcall;
  end;

  IPas = interface
    ['{66666666-2222-4333-8444-555555555545}']
    function Pas: Integer;
  end;

  IPas2 = interface(IPas)
    ['{66666666-2222-4333-8444-555555555546}']
    function Pas2: Integer;
  end;

  TCompared = class(TObject, IInterface, ICom, ICom2, IOCom, IPas)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Com2: Integer; stdcall;
    function OCom: Integer; stdcall;
    function Pas: Integer;
  end;

  TListed = class(TInterfacedObject, IPas)
    function Pas: Integer;
  end;

  TListedAgain = class(TListed, IPas);

  TShared = class(TInterfacedObject, IPas, IPas2)
    function Pas: Integer;
    function Pas2: Integer;
  end;

  TResolved = class(TInterfacedObject, IInterface, IPas, IPas2)
    function IPas2.Pas = OtherPas;
    function Pas: Integer;
    function OtherPas: Integer;
    function Pas2: Integer;
  end;

function TResolved.Pas: Integer;
begin
  Result := 8;
end;

function TResolved.OtherPas: Integer;
begin
  Result := 9;
end;

function TResolved.Pas2: Integer;
begin
  Result := 10;
end;

function TCompared.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
end;

function TCompared._AddRef: Integer;
begin
  Result := -1;
end;

function TCompared._Release: Integer;
begin
  Result := -1;
end;

function TCompared.Com: Integer;
begin
  Result := 1;
end;

function TCompared.Com2: Integer;
begin
  Result := 2;
end;

function TCompared.OCom: Integer;
begin
  Result := 3;
end;

function TCompared.Pas: Integer;
begin
  Result := 4;
end;

function TListed.Pas: Integer;
begin
  Result := 5;
end;

function TShared.Pas: Integer;
begin
  Result := 6;
end;

function TShared.Pas2: Integer;
begin
  Result := 7;
end;

function MakeCom(L: TCompared): ICom;
begin
  Result := L;
end;

function MakeOCom(L: TCompared): IOCom;
begin
  Result := L;
end;

var
  GlobalUnk: IInterface;

procedure Compare(L: TCompared);
var
  C: ICom;
  C2: ICom2;
  O: IOCom;
  P: IPas;
  U, U2, U3, U4, U5, U6, U7: IInterface;
begin
  C := L;
  C2 := L;
  O := L;
  P := L;
  U := C;
  WriteLn('U = C ', U = C);
  WriteLn('U = C2 ', U = C2);
  U3 := C2;
  WriteLn('U3 = C ', U3 = C);
  WriteLn('U = O ', U = O);
  WriteLn('U = (C as IInterface) ', U = (C as IInterface));
  WriteLn('U = P ', U = P);
  U2 := C as IInterface;
  WriteLn('U2 = P ', U2 = P);
  U4 := O;
  WriteLn('U4 = O ', U4 = O, ' ', U4 <> O);
  WriteLn('U4 = U ', U4 = U);
  WriteLn('C = C2 ', C = C2);
  WriteLn('IInterface(P) = U2 ', IInterface(P) = U2);
  WriteLn('(L as IInterface) = U2 ', (L as IInterface) = U2);
  WriteLn('U5 = C ', U5 = C, ' ', U5 = U, ' ', U5 <> U);
  U6 := MakeCom(L);
  WriteLn('U6 = C ', U6 = C, ' ', U6 = U, ' ', U6 = P);
  U7 := MakeOCom(L);
  WriteLn('U7 = O ', U7 = O, ' ', U7 = U4, ' ', U7 = U);
  WriteLn('(O as IInterface) = U2 ', (O as IInterface) = U2);
  WriteLn('(P as ICom) = C ', (P as ICom) = C);
  WriteLn('(P as IOCom) = O ', (P as IOCom) = O);
  GlobalUnk := O;
  WriteLn('GlobalUnk = O ', GlobalUnk = O, ' ', GlobalUnk = U4, ' ', GlobalUnk = C);
  GlobalUnk := nil;
end;

procedure Listed;
var
  X: TListedAgain;
  P1, P2: IPas;
  U1, U2: IInterface;
begin
  X := TListedAgain.Create;
  P1 := IPas(TListed(X));
  P2 := IPas(X);
  WriteLn('listed again ', P1 = P2, ' ', (X as IPas) = P2, ' ', (X as IPas) = P1);
  U1 := P1;
  U2 := P2;
  WriteLn('listed again U ', U1 = U2, ' ', U1 = P1, ' ', (X as IInterface) = U1);
  P1 := nil;
  P2 := nil;
  U1 := nil;
  U2 := nil;
end;

procedure Shared;
var
  S: TShared;
  P: IPas;
  P2: IPas2;
  U: IInterface;
begin
  S := TShared.Create;
  P := S;
  P2 := S;
  U := S;
  WriteLn('shared ', P = P2, ' ', IPas(P2) = P, ' ', U = P, ' ', (P as IInterface) = U);
  P := nil;
  P2 := nil;
  U := nil;
end;

procedure Resolved;
var
  R: TResolved;
  P: IPas;
  P2: IPas2;
  U: IInterface;
begin
  R := TResolved.Create;
  P := R;
  P2 := R;
  U := R;
  WriteLn('resolved ', P = P2, ' ', IPas(P2) = P, ' ', U = P, ' ', IInterface(P2) = U, ' ', (P2 as IInterface) = U, ' ', P.Pas, ' ', IPas(P2).Pas);
  P := nil;
  P2 := nil;
  U := nil;
end;

var
  L: TCompared;
begin
  L := TCompared.Create;
  Compare(L);
  L.Free;
  Listed;
  Shared;
  Resolved;
  WriteLn('end');
end.

(* Output:
U = C TRUE
U = C2 TRUE
U3 = C TRUE
U = O FALSE
U = (C as IInterface) FALSE
U = P FALSE
U2 = P TRUE
U4 = O TRUE FALSE
U4 = U FALSE
C = C2 TRUE
IInterface(P) = U2 TRUE
(L as IInterface) = U2 TRUE
U5 = C FALSE FALSE TRUE
U6 = C TRUE TRUE FALSE
U7 = O TRUE TRUE FALSE
(O as IInterface) = U2 TRUE
(P as ICom) = C TRUE
(P as IOCom) = O TRUE
GlobalUnk = O TRUE TRUE FALSE
listed again FALSE TRUE FALSE
listed again U FALSE TRUE FALSE
shared TRUE TRUE FALSE TRUE
resolved FALSE FALSE TRUE FALSE TRUE 8 9
end
*)

program InterfaceReceiverCounts;

{ An interface's method called through a global or an object's field, counted as dcc64 37.0 counts it (TO-DO-PAS "Native
  Pascal: An Interface's Method Called Through a Global or a Field Counted as dcc64's"): the reference the method is
  called on is read where it is and not counted for the call, a COM interface's and a Native Pascal one's alike, whether
  it is a global, a global record's field, a global array's element, a typecast of a global, an object's field, a class
  property that reads a field, Self's field in a method or a var parameter, whether the call's result is used or not, a
  property's reader too, also where the method replaces what holds the reference (the object's count reaching 0 inside
  the call). A class with its own _AddRef and _Release shows the counts. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{22222222-2222-4333-8444-5555555555A1}']
    function Com: Integer; stdcall;
  end;

  IPas = interface
    ['{22222222-2222-4333-8444-5555555555A2}']
    function Pas: Integer;
    function Touch: Integer;
    function Drop: Integer;
    property Value: Integer read Pas;
  end;

  TLogged = class(TObject, IInterface, ICom, IPas)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Pas: Integer;
    function Touch: Integer;
    function Drop: Integer;
  end;

  THolder = class
    F: ICom;
    P: IPas;
    procedure Run;
    property Held: IPas read P;
  end;

  TRec = record
    C: ICom;
    P: IPas;
  end;

var
  Touched: Integer;
  G: ICom;
  GP: IPas;
  GR: TRec;
  GA: array[0..1] of IPas;
  GC: array[0..1] of ICom;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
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

function TLogged.Com: Integer;
begin
  Result := 1;
end;

function TLogged.Pas: Integer;
begin
  Result := 4;
end;

function TLogged.Touch: Integer;
begin
  Inc(Touched);
  GR.P := GR.P;
  Result := Touched;
end;

function TLogged.Drop: Integer;
begin
  WriteLn('  drop');
  GP := nil;
  Result := Count;
end;

procedure THolder.Run;
begin
  WriteLn(' self field ', F.Com, ' ', P.Touch, ' ', P.Value);
end;

procedure Globals(L: TLogged);
begin
  WriteLn('globals');
  G := ICom(L);
  GP := L;
  WriteLn(' com ', G.Com);
  G.Com;
  WriteLn(' touch ', GP.Touch);
  GP.Touch;
  WriteLn(' value ', GP.Value);
  WriteLn(' cast ', ICom(G).Com, ' ', IPas(GP).Pas);
  GR.C := ICom(L);
  GR.P := L;
  WriteLn(' record ', GR.C.Com, ' ', GR.P.Touch);
  GA[1] := L;
  GC[0] := ICom(L);
  WriteLn(' element ', GA[1].Touch, ' ', GC[0].Com);
  GR.C := nil;
  GR.P := nil;
  GA[1] := nil;
  GC[0] := nil;
  WriteLn(' drop ', GP.Drop);
  G := nil;
  WriteLn('globals end');
end;

procedure Fields(L: TLogged);
var
  H: THolder;
begin
  WriteLn('fields');
  H := THolder.Create;
  H.F := ICom(L);
  H.P := L;
  WriteLn(' com ', H.F.Com);
  H.F.Com;
  WriteLn(' touch ', H.P.Touch);
  H.P.Touch;
  WriteLn(' value ', H.P.Value);
  WriteLn(' property ', H.Held.Pas);
  H.Run;
  H.F := nil;
  H.P := nil;
  H.Free;
  WriteLn('fields end');
end;

procedure Vars(var C: ICom; var P: IPas);
begin
  WriteLn('vars');
  WriteLn(' ', C.Com, ' ', P.Touch, ' ', P.Value);
  C.Com;
  WriteLn('vars end');
end;

procedure Locals(L: TLogged);
var
  C: ICom;
  P: IPas;
begin
  WriteLn('locals');
  C := ICom(L);
  P := L;
  WriteLn(' ', C.Com, ' ', P.Touch);
  Vars(C, P);
  C := nil;
  P := nil;
  WriteLn('locals end');
end;

var
  L: TLogged;
begin
  L := TLogged.Create;
  Globals(L);
  Fields(L);
  Locals(L);
  WriteLn('count ', L.Count);
  L.Free;
  WriteLn('end');
end.
(* Output:
globals
  addref 1
  addref 2
 com 1
 touch 1
 value 4
 cast 1 4
  addref 3
  addref 4
 record 1   addref 5
  release 4
3
  addref 5
  addref 6
 element   addref 7
  release 6
4 1
  release 5
  release 4
  release 3
  release 2
 drop   drop
  release 1
1
  release 0
globals end
fields
  addref 1
  addref 2
 com 1
 touch 5
 value 4
 property 4
 self field 1 7 4
  release 1
  release 0
fields end
locals
  addref 1
  addref 2
 1 8
vars
 1 9 4
vars end
  release 1
  release 0
locals end
count 0
end
*)

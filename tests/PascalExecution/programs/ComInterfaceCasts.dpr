program ComInterfaceCasts;

{ An IInterface cast to a COM interface (ICom(U)), as dcc64 37.0 casts it (TO-DO-PAS "Native Pascal: A COM Interface Cast of an
  IInterface Given to an External Routine"): the pointer the reference holds, not counted, given to an external routine's
  const COM interface parameter (Windows' OleRun, which asks the object's QueryInterface for its own interface), from a local
  and from a global, and assigned to a COM variable, counted once by the store; and a COM method's const COM interface
  parameter given a global or a local, not counted for the call, a value one counted inside the method. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, Winapi.ActiveX, System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{77777777-2222-4333-8444-555555555541}']
    function Com: Integer; stdcall;
  end;

  IOCom = interface(IUnknown)
    ['{77777777-2222-4333-8444-555555555543}']
    function OCom: Integer; stdcall;
  end;

  IHolder = interface(IUnknown)
    ['{77777777-2222-4333-8444-555555555544}']
    function Take(const C: ICom): Integer; stdcall;
    function TakeValue(C: ICom): Integer; stdcall;
  end;

  TLogged = class(TObject, IInterface, ICom, IOCom)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function OCom: Integer; stdcall;
  end;

  THolder = class(TInterfacedObject, IHolder)
    function Take(const C: ICom): Integer; stdcall;
    function TakeValue(C: ICom): Integer; stdcall;
  end;

function OleRunCom(const unk: ICom): HResult; stdcall; external 'ole32.dll' name 'OleRun';

var
  GlobalCom: ICom;
  GlobalUnk: IInterface;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if IsEqualGUID(IID, ICom) then Write('  query ICom')
  else if IsEqualGUID(IID, IOCom) then Write('  query IOCom')
  else if IsEqualGUID(IID, IInterface) then Write('  query IInterface')
  else Write('  query other');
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

function TLogged.Com: Integer;
begin
  Result := 1;
end;

function TLogged.OCom: Integer;
begin
  Result := 3;
end;

function THolder.Take(const C: ICom): Integer;
begin
  WriteLn('  take ', C.Com);
  Result := 0;
end;

function THolder.TakeValue(C: ICom): Integer;
begin
  WriteLn('  take value ', C.Com);
  Result := 0;
end;

procedure Cast(L: TLogged);
var
  C, C2: ICom;
  U: IInterface;
begin
  WriteLn('cast');
  C := L;
  U := C;
  WriteLn(' olerun ', OleRunCom(ICom(U)) = S_OK);
  WriteLn(' olerun global');
  GlobalUnk := C;
  WriteLn(' ', OleRunCom(ICom(GlobalUnk)) = S_OK);
  GlobalUnk := nil;
  WriteLn(' assigned');
  C2 := ICom(U);
  WriteLn(' ', C2.Com, ' ', C2 = C);
  C2 := nil;
  U := nil;
  C := nil;
  WriteLn('cast end');
end;

procedure Holder(L: TLogged);
var
  H: IHolder;
  C: ICom;
begin
  WriteLn('holder');
  H := THolder.Create;
  C := L;
  GlobalCom := C;
  WriteLn(' const global');
  H.Take(GlobalCom);
  WriteLn(' const local');
  H.Take(C);
  WriteLn(' value global');
  H.TakeValue(GlobalCom);
  GlobalCom := nil;
  C := nil;
  H := nil;
  WriteLn('holder end');
end;

var
  L: TLogged;
begin
  CoInitialize(nil);
  L := TLogged.Create;
  Cast(L);
  WriteLn('count ', L.Count);
  Holder(L);
  WriteLn('count ', L.Count);
  L.Free;
  WriteLn('end');
end.

(* Output:
cast
  addref 1
  addref 2
 olerun   query other FALSE
TRUE
 olerun global
  addref 3
   query other FALSE
TRUE
  release 2
 assigned
  addref 3
 1 TRUE
  release 2
  release 1
  release 0
cast end
count 0
holder
  addref 1
  addref 2
 const global
  take 1
 const local
  take 1
 value global
  addref 3
  take value 1
  release 2
  release 1
  release 0
holder end
count 0
end
*)

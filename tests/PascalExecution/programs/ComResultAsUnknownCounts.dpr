program ComResultAsUnknownCounts;

{ A function's COM interface result given to an IInterface, counted as dcc64 37.0 counts it (TO-DO-PAS "Native Pascal:
  A Function's COM Result Counted as dcc64's"): a local IInterface takes the result itself, counted once by what Result
  is given (U := MakeCom(L), a descendant's, Exit's, nil, in a loop, an as cast's), where npas had kept it in a hidden
  local to the routine's end besides; a global's and a field's, and a const parameter's, go through a hidden local kept
  to the routine's end, as dcc64's; a COM object of Windows' (a stream) is wrapped. Each IInterface is nil before it is
  assigned: one that holds another object releases it after the call in npas, inside the function in dcc64 (the
  Language Reference's section 16, item 40). A class with its own QueryInterface, _AddRef and _Release shows the calls.
  Written for these checks; dcc64's output. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, Winapi.ActiveX, System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{5A3E1C20-7B4D-4E61-9F08-2C6D3B1A4E71}']
    function Com: Integer; stdcall;
  end;

  ICom2 = interface(ICom)
    ['{5A3E1C20-7B4D-4E61-9F08-2C6D3B1A4E72}']
    function Com2: Integer; stdcall;
  end;

  TLogged = class(TObject, IInterface, ICom, ICom2)
    Name: string;
    Count: Integer;
    constructor Create(const AName: string);
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Com2: Integer; stdcall;
  end;

  THolder = class
    Unk: IInterface;
  end;

var
  GlobalUnk: IInterface;

constructor TLogged.Create(const AName: string);
begin
  Name := AName;
end;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
  WriteLn('  ', Name, ' query ', Result = 0);
end;

function TLogged._AddRef: Integer;
begin
  Inc(Count);
  WriteLn('  ', Name, ' addref ', Count);
  Result := Count;
end;

function TLogged._Release: Integer;
begin
  Dec(Count);
  WriteLn('  ', Name, ' release ', Count);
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

function MakeCom(L: TLogged): ICom;
begin
  WriteLn('  make');
  Result := L;
  WriteLn('  made');
end;

function MakeCom2(L: TLogged): ICom2;
begin
  Result := L;
end;

function MakeNil: ICom;
begin
  Result := nil;
end;

function MakeExit(L: TLogged; Early: Boolean): ICom;
begin
  Result := L;
  if Early then Exit;
  Result := nil;
end;

function MakeTwice(L, M: TLogged): ICom;
begin
  Result := L;
  Result := M;
end;

function MakeStream: IStream;
begin
  if CreateStreamOnHGlobal(0, True, Result) <> S_OK then WriteLn(' no stream');
end;

procedure TakeConst(const U: IInterface);
begin
  WriteLn('  take const ', U <> nil);
end;

procedure Locals(L, M: TLogged);
var
  C: ICom;
  U: IInterface;
  I: Integer;
begin
  WriteLn('locals');
  U := MakeCom(L);
  WriteLn(' u ', U <> nil, ' ', L.Count);
  U := nil;
  WriteLn(' descendant');
  U := MakeCom2(M);
  WriteLn(' ', M.Count);
  U := nil;
  WriteLn(' nil');
  U := MakeNil;
  WriteLn(' ', U = nil);
  WriteLn(' exit');
  U := MakeExit(M, True);
  U := nil;
  WriteLn(' twice');
  U := MakeTwice(L, M);
  U := nil;
  WriteLn(' loop');
  for I := 1 to 2 do
  begin
    U := MakeCom(L);
    U := nil;
  end;
  WriteLn(' as');
  C := MakeCom(L);
  U := C as ICom2;
  WriteLn(' ', L.Count);
  U := nil;
  WriteLn(' variable');
  U := C;
  WriteLn(' ', L.Count);
  U := nil;
  C := nil;
  WriteLn('locals end');
end;

procedure Others(L, M: TLogged);
var
  H: THolder;
begin
  WriteLn('others');
  WriteLn(' global');
  GlobalUnk := MakeCom(M);
  GlobalUnk := nil;
  WriteLn(' field');
  H := THolder.Create;
  H.Unk := MakeCom(L);
  H.Unk := nil;
  H.Free;
  WriteLn(' const');
  TakeConst(MakeCom(M));
  WriteLn('others end');
end;

procedure Foreign;
var
  S: IStream;
  U: IInterface;
begin
  WriteLn('foreign');
  S := MakeStream;
  U := MakeStream;
  WriteLn(' ', S <> nil, ' ', U <> nil, ' ', Supports(U, IStream));
  U := nil;
  S := nil;
  WriteLn('foreign end');
end;

var
  L, M: TLogged;
begin
  L := TLogged.Create('l');
  M := TLogged.Create('m');
  Locals(L, M);
  WriteLn('counts ', L.Count, ' ', M.Count);
  Others(L, M);
  WriteLn('counts ', L.Count, ' ', M.Count);
  Foreign;
  L.Free;
  M.Free;
  WriteLn('end');
end.

(* Output:
locals
  make
  l addref 1
  made
 u TRUE 1
  l release 0
 descendant
  m addref 1
 1
  m release 0
 nil
 TRUE
 exit
  m addref 1
  m release 0
 twice
  l addref 1
  m addref 1
  l release 0
  m release 0
 loop
  make
  l addref 1
  made
  l release 0
  make
  l addref 1
  made
  l release 0
 as
  make
  l addref 1
  made
  l addref 2
  l query TRUE
 2
  l release 1
 variable
  l addref 2
 2
  l release 1
  l release 0
locals end
counts 0 0
others
 global
  make
  m addref 1
  made
  m addref 2
  m release 1
 field
  make
  l addref 1
  made
  l addref 2
  l release 1
 const
  make
  m addref 2
  made
  take const TRUE
others end
  m release 1
  l release 0
  m release 0
counts 0 0
foreign
 TRUE TRUE TRUE
foreign end
end
*)

program InterfaceIntegers;

{ An interface cast to or from an 8-byte integer or a pointer (TO-DO-PAS "Native Pascal: An Interface Cast to or From an
  8-Byte Integer"), as dcc64 37.0 casts it: NativeInt(I), NativeUInt(I), Int64(I), UInt64(I) and Pointer(I) without a
  reference of their own, IFoo(N) and IFoo(P) a reference counted where it is stored, and IFoo(N) := I a place that
  counts the interface it holds, a round trip keeping the object's count; a Native Pascal interface (its object's address
  in Native Pascal), a COM interface the program implements and Windows' IStream (its pointer). }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, Winapi.ActiveX;

type
  IFoo = interface
    ['{6C1E8A20-4B7D-4E35-9C1A-2F0B5D7E9A11}']
    function Name: string;
  end;

  IBar = interface
    function Code: Integer;
  end;

  TFoo = class(TInterfacedObject, IFoo, IBar)
    destructor Destroy; override;
    function Name: string;
    function Code: Integer;
  end;

  IComFoo = interface(IUnknown)
    ['{2B7F1C64-0D3E-4A59-8F21-6C4D9B0E7A35}']
    function Value: Integer; stdcall;
  end;

  TComFoo = class(TInterfacedObject, IComFoo)
    destructor Destroy; override;
    function Value: Integer; stdcall;
  end;

destructor TFoo.Destroy;
begin
  WriteLn('TFoo destroyed');
  inherited;
end;

function TFoo.Name: string;
begin
  Result := 'foo';
end;

function TFoo.Code: Integer;
begin
  Result := 7;
end;

destructor TComFoo.Destroy;
begin
  WriteLn('TComFoo destroyed');
  inherited;
end;

function TComFoo.Value: Integer;
begin
  Result := 42;
end;

function MakeCom(O: TComFoo): IComFoo;
begin
  Result := O;
end;

procedure CheckMade(O: TComFoo; N: NativeInt);
begin
  WriteLn('made ', NativeInt(MakeCom(O)) = N);
end;

procedure Pascal;
var
  O: TFoo;
  I, J: IFoo;
  B: IBar;
  N, M: NativeInt;
  U: UInt64;
  K: Int64;
  P: Pointer;
begin
  O := TFoo.Create;
  I := O;
  WriteLn('count ', O.RefCount);
  N := NativeInt(I);
  WriteLn('after NativeInt ', O.RefCount, ' ', N <> 0);
  J := IFoo(N);
  WriteLn('after IFoo(N) ', O.RefCount, ' ', J.Name, ' ', J = I);
  J := nil;
  WriteLn(IFoo(N).Name, ' ', O.RefCount);
  M := 0;
  IFoo(M) := I;
  WriteLn('after IFoo(M) := I ', O.RefCount, ' ', M = N);
  IFoo(M) := I;
  WriteLn('again ', O.RefCount, ' ', M = N);
  IFoo(M) := nil;
  WriteLn('after IFoo(M) := nil ', O.RefCount, ' ', M);
  U := UInt64(I);
  K := Int64(I);
  WriteLn(NativeInt(U) = N, ' ', K = N, ' ', NativeUInt(I) = NativeUInt(N));
  B := O;
  WriteLn(IBar(NativeInt(B)).Code, ' ', O.RefCount);
  P := Pointer(I);
  WriteLn(NativeInt(P) = N, ' ', IFoo(P).Name, ' ', O.RefCount);
  P := nil;
  IFoo(P) := I;
  WriteLn('after IFoo(P) := I ', O.RefCount, ' ', NativeInt(P) = N);
  IFoo(P) := nil;
  I := nil;
  M := 0;
  WriteLn(NativeInt(I), ' ', IFoo(M) = nil, ' ', Pointer(I) = nil);
  WriteLn('count ', O.RefCount);
  M := 0;
  IFoo(M) := O;
  B := nil;
  WriteLn('held by M ', O.RefCount);
  IFoo(M) := nil;
  WriteLn('end of Pascal');
end;

procedure Com;
var
  O: TComFoo;
  C, D: IComFoo;
  N, M: NativeInt;
  P: Pointer;
begin
  O := TComFoo.Create;
  C := O;
  WriteLn('count ', O.RefCount);
  N := NativeInt(C);
  WriteLn('after NativeInt ', O.RefCount, ' ', N <> 0);
  D := IComFoo(N);
  WriteLn('after IComFoo(N) ', O.RefCount, ' ', D.Value, ' ', D = C);
  D := nil;
  WriteLn(IComFoo(N).Value, ' ', O.RefCount);
  M := 0;
  IComFoo(M) := C;
  WriteLn('after IComFoo(M) := C ', O.RefCount, ' ', M = N);
  IComFoo(M) := nil;
  WriteLn('after IComFoo(M) := nil ', O.RefCount, ' ', M);
  P := Pointer(C);
  WriteLn(NativeInt(P) = N, ' ', IComFoo(P).Value, ' ', O.RefCount);
  CheckMade(O, N);
  WriteLn('count ', O.RefCount);
  C := nil;
  WriteLn('end of Com');
end;

procedure Stream;
var
  S: IStream;
  N, M: NativeInt;
  Written, Read: Longint;
  B: Byte;
  Position: UInt64;
begin
  if CreateStreamOnHGlobal(0, True, S) <> S_OK then Exit;
  N := NativeInt(S);
  B := 7;
  IStream(N).Write(@B, 1, @Written);
  WriteLn('written ', Written);
  M := 0;
  IStream(M) := S;
  WriteLn('same ', M = N);
  S := nil;
  B := 9;
  IStream(M).Write(@B, 1, @Written);
  IStream(M).Seek(0, STREAM_SEEK_SET, Position);
  B := 0;
  IStream(M).Read(@B, 1, @Read);
  WriteLn('read ', Read, ' ', B);
  S := IStream(M);
  IStream(M) := nil;
  S.Read(@B, 1, @Read);
  WriteLn('read ', Read, ' ', B, ' ', M);
end;

begin
  Pascal;
  Com;
  Stream;
end.

(* Output:
count 1
after NativeInt 1 TRUE
after IFoo(N) 2 foo TRUE
foo 1
after IFoo(M) := I 2 TRUE
again 2 TRUE
after IFoo(M) := nil 1 0
TRUE TRUE TRUE
7 2
TRUE foo 2
after IFoo(P) := I 3 TRUE
0 TRUE TRUE
count 1
held by M 1
TFoo destroyed
end of Pascal
count 1
after NativeInt 1 TRUE
after IComFoo(N) 2 42 TRUE
42 1
after IComFoo(M) := C 2 TRUE
after IComFoo(M) := nil 1 0
TRUE 42 1
made TRUE
count 1
TComFoo destroyed
end of Com
written 1
same TRUE
read 1 7
read 1 9 0
*)

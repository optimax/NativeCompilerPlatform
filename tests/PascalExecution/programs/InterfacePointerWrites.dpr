program InterfacePointerWrites;
{ Writing through Pointer(I) and NativeInt(I) casts on COM and Native Pascal interface variables and fields without
  releasing the old reference or retaining the new one, as dcc64 37.0 compiles Pointer(I) := nil and Pointer(I) := P. }
uses
  System.SysUtils;

type
  IComVal = interface
    ['{A1B2C3D4-1111-2222-3333-444455556666}']
    function Value: Integer; stdcall;
  end;

  IPasVal = interface
    ['{B2C3D4E5-2222-3333-4444-555566667777}']
    function Value: Integer;
  end;

  TItem = class(TInterfacedObject, IComVal, IPasVal)
  public
    FVal: Integer;
    constructor Create(V: Integer);
    destructor Destroy; override;
    function Value: Integer; stdcall;
    function IPasVal.Value = PasValue;
    function PasValue: Integer;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;

  THolder = class
  public
    FCom: IComVal;
    FPas: IPasVal;
    procedure ClearFields;
  end;

constructor TItem.Create(V: Integer);
begin
  inherited Create;
  FVal := V;
  WriteLn('Create ', FVal);
end;

destructor TItem.Destroy;
begin
  WriteLn('Destroy ', FVal);
  inherited;
end;

function TItem.Value: Integer; stdcall;
begin
  Result := FVal;
end;

function TItem.PasValue: Integer;
begin
  Result := FVal + 100;
end;

function TItem._AddRef: Integer; stdcall;
begin
  Result := inherited _AddRef;
  WriteLn('AddRef ', FVal, ' -> ', Result);
end;

function TItem._Release: Integer; stdcall;
begin
  Result := inherited _Release;
  WriteLn('Release ', FVal, ' -> ', Result);
end;

procedure THolder.ClearFields;
begin
  if (FCom <> nil) and (FCom._Release = 0) then
    Pointer(FCom) := nil;
  if (FPas <> nil) and (FPas._Release = 0) then
    Pointer(FPas) := nil;
end;

procedure ClearPointer(var P: Pointer);
begin
  P := nil;
end;

procedure TestCom;
var
  A, B: IComVal;
  P: Pointer;
  N: NativeInt;
begin
  WriteLn('--- Com ---');
  A := TItem.Create(1);
  if A._Release = 0 then
    Pointer(A) := nil;
  WriteLn('A nil=', A = nil);

  B := TItem.Create(2);
  P := Pointer(B);
  Pointer(A) := P;
  WriteLn('A.Value=', A.Value);
  NativeInt(A) := 0;
  WriteLn('A nil=', A = nil);

  N := NativeInt(B);
  NativeInt(A) := N;
  WriteLn('A.Value=', A.Value);
  ClearPointer(Pointer(A));
  WriteLn('A nil=', A = nil);
  B := nil;
end;

procedure TestPas;
var
  A, B: IPasVal;
  P: Pointer;
begin
  WriteLn('--- Pas ---');
  A := TItem.Create(3);
  if A._Release = 0 then
    Pointer(A) := nil;
  WriteLn('Pas A nil=', A = nil);

  B := TItem.Create(4);
  P := Pointer(B);
  Pointer(A) := P;
  WriteLn('Pas A.Value=', A.Value);
  NativeInt(A) := 0;
  WriteLn('Pas A nil=', A = nil);
  B := nil;
end;

procedure TestFields;
var
  H: THolder;
begin
  WriteLn('--- Fields ---');
  H := THolder.Create;
  try
    H.FCom := TItem.Create(5);
    H.FPas := TItem.Create(6);
    H.ClearFields;
    WriteLn('FCom nil=', H.FCom = nil, ' FPas nil=', H.FPas = nil);
  finally
    H.Free;
  end;
end;

begin
  TestCom;
  TestPas;
  TestFields;
end.

(* Output:
--- Com ---
Create 1
AddRef 1 -> 1
Destroy 1
Release 1 -> 0
A nil=TRUE
Create 2
AddRef 2 -> 1
A.Value=2
A nil=TRUE
A.Value=2
A nil=TRUE
Destroy 2
Release 2 -> 0
--- Pas ---
Create 3
AddRef 3 -> 1
Destroy 3
Release 3 -> 0
Pas A nil=TRUE
Create 4
AddRef 4 -> 1
Pas A.Value=104
Pas A nil=TRUE
Destroy 4
Release 4 -> 0
--- Fields ---
Create 5
AddRef 5 -> 1
Create 6
AddRef 6 -> 1
Destroy 5
Release 5 -> 0
Destroy 6
Release 6 -> 0
FCom nil=TRUE FPas nil=TRUE
*)

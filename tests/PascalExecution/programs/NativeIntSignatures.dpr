program NativeIntSignatures;

{ NativeInt as Int64 and NativeUInt as UInt64 in signatures, as dcc64 37.0 takes them on Win64 (TO-DO-PAS "Native
  Pascal: NativeInt as Int64 in Signatures", its probes): an implementation's heading after forward, in a unit's
  implementation (NativeIntSignaturesUnit) and a class's method naming one where its declaration names the other, its
  parameters (value, var, out, an open array's and a dynamic array's elements) and result taken as the declaration's; an
  override of a virtual method and a property's reader and writer naming the other; a class's method implementing an
  interface's method of the other (value, var, out, an open array, a result, a virtual method, a method resolution
  clause), through a thunk that converts them. A routine of one given to a procedural type of the other is refused
  (NP0001, the refusals of tests\PascalExecution). The output at the end is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses NativeIntSignaturesUnit;

type
  IFoo = interface
    ['{5C9A2D1E-3B4F-4A6B-9C7D-8E9F0A1B2C3D}']
    function Twice(X: Int64): Int64;
    procedure Change(var X: UInt64);
    function Sum(const A: array of Int64): Int64;
    procedure Take(out X: Int64);
    function Virt(X: UInt64): UInt64;
    function Resolved(X: Int64): Int64;
  end;

  TFooBase = class(TInterfacedObject)
    function Virt(X: NativeUInt): NativeUInt; virtual;
  end;

  TFoo = class(TFooBase, IFoo)
  private
    FValue: Int64;
    function GetValue: NativeInt;
    procedure SetValue(V: NativeInt);
    function GetItem(I: Int64): NativeInt;
  public
    procedure M(X: Int64);
    function Twice(X: NativeInt): NativeInt;
    procedure Change(var X: NativeUInt);
    function Sum(const A: array of NativeInt): NativeInt;
    procedure Take(out X: NativeInt);
    function Virt(X: NativeUInt): NativeUInt; override;
    function IFoo.Resolved = Other;
    function Other(X: NativeInt): NativeInt;
    property Value: Int64 read GetValue write SetValue;
    property Items[I: NativeInt]: Int64 read GetItem;
  end;

  TShape = class
    function Area(W, H: NativeInt): NativeInt; virtual; abstract;
    procedure Show(N: Int64); virtual;
  end;

  TRect = class(TShape)
    function Area(W, H: Int64): Int64; override;
    procedure Show(N: NativeInt); override;
  end;

  TRec = record
    procedure Put(X: Int64);
    function Get: NativeInt;
  end;

  TInt64s = TArray<Int64>;

procedure Fwd(X: Int64; var Y: Int64); forward;
function FwdF(X: NativeUInt): UInt64; forward;
function Count(const A: TArray<NativeInt>): NativeInt; forward;

procedure Fwd(X: NativeInt; var Y: NativeInt);
begin
  Y := X * 2;
end;

function FwdF(X: UInt64): NativeUInt;
begin
  Result := X + 3;
end;

function Count(const A: TInt64s): Int64;
begin
  Result := Length(A) + A[0];
end;

function TFooBase.Virt(X: NativeUInt): NativeUInt;
begin
  Result := X + 1;
end;

procedure TFoo.M(X: NativeInt);
begin
  WriteLn('TFoo.M ', X);
end;

function TFoo.Twice(X: NativeInt): NativeInt;
begin
  Result := X * 2;
end;

procedure TFoo.Change(var X: NativeUInt);
begin
  X := X + 100;
end;

function TFoo.Sum(const A: array of NativeInt): NativeInt;
var
  X: NativeInt;
begin
  Result := 0;
  for X in A do Result := Result + X;
end;

procedure TFoo.Take(out X: NativeInt);
begin
  X := 77;
end;

function TFoo.Virt(X: NativeUInt): NativeUInt;
begin
  Result := inherited Virt(X) * 2;
end;

function TFoo.Other(X: NativeInt): NativeInt;
begin
  Result := -X;
end;

function TFoo.GetValue: NativeInt;
begin
  Result := FValue;
end;

procedure TFoo.SetValue(V: NativeInt);
begin
  FValue := V;
end;

function TFoo.GetItem(I: Int64): NativeInt;
begin
  Result := I * 3;
end;

procedure TShape.Show(N: Int64);
begin
  WriteLn('TShape.Show ', N);
end;

function TRect.Area(W, H: Int64): Int64;
begin
  Result := W * H;
end;

procedure TRect.Show(N: NativeInt);
begin
  inherited Show(N + 1);
  WriteLn('TRect.Show ', N);
end;

procedure TRec.Put(X: NativeInt);
begin
  WriteLn('TRec.Put ', X);
end;

function TRec.Get: Int64;
begin
  Result := 5;
end;

var
  F: TFoo;
  I: IFoo;
  S: TShape;
  R: TRec;
  C: TCounter;
  Y, Taken: Int64;
  U: UInt64;
  NU: NativeUInt;
begin
  Fwd(21, Y);
  WriteLn(Y, ' ', FwdF(4), ' ', Count([40, 2]));
  NU := 7;
  WriteLn(UnitAdd(41, NU), ' ', NU);
  UnitOpen([1, 2, 3]);
  C := TCounter.Create;
  C.Add(5);
  C.Add(6);
  WriteLn(C.Count);
  C.Free;
  F := TFoo.Create;
  F.M(11);
  F.Value := 12;
  WriteLn(F.Value, ' ', F.Items[5]);
  I := F;
  WriteLn(I.Twice(13));
  U := 1;
  I.Change(U);
  WriteLn(U);
  WriteLn(I.Sum([1, 2, 3, 4]));
  I.Take(Taken);
  WriteLn(Taken);
  WriteLn(I.Virt(10), ' ', F.Virt(10));
  WriteLn(I.Resolved(8));
  I := nil;
  S := TRect.Create;
  WriteLn(S.Area(6, 7));
  S.Show(9);
  S.Free;
  R.Put(3);
  WriteLn(R.Get);
end.

(* Output:
42 7 42
42 8
1 2 3 
11
TFoo.M 11
12 15
26
101
10
77
22 22
-8
42
TShape.Show 10
TRect.Show 9
TRec.Put 3
5
*)

(* Libraries: NativeIntSignaturesUnit *)

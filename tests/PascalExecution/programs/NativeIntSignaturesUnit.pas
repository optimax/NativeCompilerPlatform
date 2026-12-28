unit NativeIntSignaturesUnit;

{ The unit of tests\PascalExecution's NativeIntSignatures: its interface declares Int64 and NativeUInt where its
  implementation names NativeInt and UInt64, one type each to dcc64 37.0 on Win64. }

interface

type
  TCounter = class
  private
    FCount: Int64;
  public
    procedure Add(N: Int64);
    function Count: NativeInt;
  end;

function UnitAdd(A: Int64; var B: NativeUInt): Int64;
procedure UnitOpen(const A: array of Int64);

implementation

procedure TCounter.Add(N: NativeInt);
begin
  FCount := FCount + N;
end;

function TCounter.Count: Int64;
begin
  Result := FCount;
end;

function UnitAdd(A: NativeInt; var B: UInt64): NativeInt;
begin
  B := B + 1;
  Result := A + 1;
end;

procedure UnitOpen(const A: array of NativeInt);
var
  X: NativeInt;
begin
  for X in A do Write(X, ' ');
  WriteLn;
end;

end.

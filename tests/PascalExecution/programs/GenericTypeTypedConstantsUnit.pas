unit GenericTypeTypedConstantsUnit;
{ The generic types of GenericTypeTypedConstants that declare typed constants directly: a generic record and a generic class
  with read-only SizeOf(T) constants and writable (J+) constants, used by the unit and by the program alike (built from
  source and against its .nlib). Written for these checks. }

interface

type
  TPt = record
    X, Y: Integer;
  end;

  TUnitBox<T> = record
    V: T;
    const
      TS: Integer = SizeOf(T) * 4;
      TR: TPt = (X: SizeOf(T); Y: SizeOf(T) * 2 + 1);
    {$J+}
    const
      Counter: Integer = 30;
    {$J-}
    function Bump: Integer;
  end;

  TUnitCls<T> = class
  public
    const
      TS: Integer = SizeOf(T) * 5;
    {$J+}
    const
      Counter: Integer = 40;
    {$J-}
    function VirtualBump: Integer; virtual;
    class function StaticRead: Integer; static;
  end;

function UnitBumpBox: Integer;
function UnitBumpCls: Integer;

implementation

function TUnitBox<T>.Bump: Integer;
begin
  Inc(Counter, SizeOf(T));
  Result := Counter * 100 + TS;
end;

function TUnitCls<T>.VirtualBump: Integer;
begin
  Inc(Counter, SizeOf(T));
  Result := Counter * 100 + TS;
end;

class function TUnitCls<T>.StaticRead: Integer;
begin
  Result := Counter * 100 + TS;
end;

function UnitBumpBox: Integer;
var
  B: TUnitBox<Integer>;
begin
  Result := B.Bump;
end;

function UnitBumpCls: Integer;
var
  C: TUnitCls<Word>;
begin
  C := TUnitCls<Word>.Create;
  try
    Result := C.VirtualBump;
  finally
    C.Free;
  end;
end;

end.

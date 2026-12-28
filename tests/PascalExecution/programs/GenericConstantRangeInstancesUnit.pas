unit GenericConstantRangeInstancesUnit;
{ Generic instances of the anonymous subranges of integer constants made in the unit's code, for
  GenericConstantRangeInstances: TBox<T>'s and TRec<T>'s class variables one for the three subranges, with the program's. }

interface

type
  TBox<T> = class
    class var Count: Integer;
    class procedure Hit(X: T);
  end;

  TRec<T> = record
    class var Count: Integer;
  end;

  TUtil = class
    class procedure One<T>(X: T);
    class procedure Elem<T>(const A: array of T);
  end;

procedure UnitMakes;

implementation

class procedure TBox<T>.Hit(X: T);
var
  V: Int64;
begin
  Inc(Count);
  V := 0;
  Move(X, V, SizeOf(T));
  Write(' ', SizeOf(T), ':', V, '#', Count);
end;

class procedure TUtil.One<T>(X: T);
begin
  TBox<T>.Hit(X);
  Inc(TRec<T>.Count);
  Write('/', TRec<T>.Count);
end;

class procedure TUtil.Elem<T>(const A: array of T);
begin
  TBox<T>.Hit(A[0]);
  Inc(TRec<T>.Count);
  Write('/', TRec<T>.Count);
end;

procedure UnitMakes;
begin
  Write('unit:');
  TUtil.One(70000);
  TUtil.One(5);
  TUtil.Elem([300]);
  WriteLn;
end;

end.

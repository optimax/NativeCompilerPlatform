unit GenericBodyArrayInstancesUnit;
{ Generic routines and a generic class whose bodies name TJar<array of T>, for GenericBodyArrayInstances, and the unit's
  calls of them, each at Byte: each place's array of T a type of its own, whose instance is its own where no TArray<Byte>
  is, two places in one body two. }

interface

type
  TJar<T> = class
    class var Count: Integer;
    class procedure Bump;
  end;

  TUtil = class
    class procedure Once<T>;
    class procedure Twice<T>;
    class procedure Value<T>(const X: T);
    class procedure Pass<T>;
    class procedure Make<T>(const A: T);
  end;

  TGen<T> = class
    class procedure Run;
    class procedure Call;
  end;

procedure UnitCalls;

implementation

class procedure TJar<T>.Bump;
begin
  Inc(Count);
  Write(' ', Count);
end;

class procedure TUtil.Once<T>;
begin
  TJar<array of T>.Bump;
end;

class procedure TUtil.Twice<T>;
begin
  TJar<array of T>.Bump;
  TJar<array of T>.Bump;
end;

class procedure TUtil.Value<T>(const X: T);
begin
  TJar<array of T>.Bump;
  Inc(TJar<array of T>.Count);
  Write('/', TJar<array of T>.Count);
end;

class procedure TUtil.Pass<T>;
var
  A: array of T;
begin
  Make(A);
end;

class procedure TUtil.Make<T>(const A: T);
begin
  TJar<T>.Bump;
end;

class procedure TGen<T>.Run;
begin
  TJar<array of T>.Bump;
end;

class procedure TGen<T>.Call;
begin
  TUtil.Once<T>;
end;

procedure UnitCalls;
begin
  Write('unit:');
  TUtil.Once<Byte>;
  TUtil.Once<Byte>;
  TUtil.Twice<Byte>;
  TUtil.Value<Byte>(1);
  TGen<Byte>.Run;
  TGen<Byte>.Call;
  WriteLn;
end;

end.

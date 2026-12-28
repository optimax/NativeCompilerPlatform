unit GenericInstanceKeptOnceUnit;
{ Generic routines and a generic class whose bodies name TJar<array of T>, for GenericInstanceKeptOnce, and the unit's calls
  of them at Integer and Word, which its program makes too, each module its copy of each instance with its own TJar where
  the program names TJar<TArray<Integer>>, and its own anonymous arrays' at Word. }

interface

type
  TJar<T> = class
    class var Count: Integer;
    class procedure Bump(const Tag: string);
  end;

  TUtil = class
    class procedure Once<T>;
    class function Counted<T>(const X: T): Integer;
  end;

  TGen<T> = class
    class procedure Run;
  end;

procedure UnitCalls;

implementation

class procedure TJar<T>.Bump(const Tag: string);
begin
  Inc(Count);
  Write(' ', Tag, Count);
end;

class procedure TUtil.Once<T>;
begin
  TJar<array of T>.Bump('o');
end;

class function TUtil.Counted<T>(const X: T): Integer;
begin
  TJar<array of T>.Bump('c');
  Result := TJar<array of T>.Count;
end;

class procedure TGen<T>.Run;
begin
  TJar<array of T>.Bump('g');
end;

procedure UnitCalls;
begin
  Write('unit:');
  TUtil.Once<Integer>;
  TUtil.Once<Integer>;
  TGen<Integer>.Run;
  Write(' =', TUtil.Counted(1));
  TUtil.Once<Word>;
  TGen<Word>.Run;
  Write(' =', TUtil.Counted<Word>(1));
  WriteLn;
end;

end.

unit GenericUnitArrayInstancesUnit;
{ Generic instances of anonymous dynamic arrays and TArray<X> made in the unit's code, for GenericUnitArrayInstances: the
  unit's array of Single, made first, and its TJar<TArray<Single>> one instance; its TJar<TArray<Double>>; its array of Byte
  and TJar<TArray<Byte>> one; its Make(UTW) of a TArray<Word>, which the program names too; its Make(UC) of its own array of
  Cardinal; its interface's TIntJar, TJar<array of Integer>. }

interface

type
  TJar<T> = class
    class var Count: Integer;
  end;

  TMaker = class
    class procedure Make<T>(const A: T);
  end;

  TIntJar = TJar<array of Integer>;

procedure UnitMakes;

implementation

var
  UTW: TArray<Word>;
  UC: array of Cardinal;

class procedure TMaker.Make<T>(const A: T);
begin
  Inc(TJar<T>.Count);
  Write(' ', TJar<T>.Count);
end;

procedure UnitMakes;
begin
  Write('unit:');
  Inc(TJar<array of Single>.Count);
  Write(' ', TJar<TArray<Single>>.Count);
  Inc(TJar<TArray<Double>>.Count);
  Write(' ', TJar<TArray<Double>>.Count);
  Inc(TJar<array of Byte>.Count);
  Inc(TJar<TArray<Byte>>.Count);
  Write(' ', TJar<TArray<Byte>>.Count);
  TMaker.Make(UTW);
  TMaker.Make(UC);
  Inc(TIntJar.Count);
  Write(' ', TIntJar.Count);
  WriteLn;
end;

end.

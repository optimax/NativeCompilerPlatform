unit GenericModuleInstancesUnit;
{ Generic instances made in the unit's code, for GenericModuleInstances: each of a type of the unit's own whose text is a type
  of the program's too, or of a type the unit's call makes by inference, apart from the program's; of the unit's TCount, and of
  the constant subrange 0..127, one with the program's. }

interface

type
  TJar<T> = class
    class var Count: Integer;
  end;

  TMaker = class
    class procedure Make<T>(const A: T);
    class procedure Elem<T>(const A: array of T);
  end;

  TCount = type Integer;

  TBin<T> = record
    F: array of T;
  end;

var
  IQ: ^Integer;
  ISA: array[0..1] of Integer;

procedure UnitMakes;

implementation

type
  TRec = record
    A: Integer;
  end;
  TLocal = type Integer;

var
  UA: array of Single;
  UQ: ^Integer;
  US: array[0..1] of Integer;
  UBin: TBin<TLocal>;

class procedure TMaker.Make<T>(const A: T);
begin
  Inc(TJar<T>.Count);
  Write(' ', TJar<T>.Count);
end;

class procedure TMaker.Elem<T>(const A: array of T);
begin
  Inc(TJar<T>.Count);
  Write(' ', TJar<T>.Count);
end;

procedure UnitMakes;
begin
  Write('unit:');
  TMaker.Make(UA);
  TMaker.Make(UQ);
  TMaker.Make(US);
  TMaker.Make(IQ);
  TMaker.Make(ISA);
  TMaker.Make([1, 2]);
  TMaker.Elem([5]);
  TMaker.Make(UBin.F);
  Inc(TJar<TCount>.Count);
  Inc(TJar<TRec>.Count);
  Inc(TJar<TLocal>.Count);
  WriteLn(' ', TJar<TCount>.ClassName, '=', TJar<TCount>.Count, ' ', TJar<TRec>.ClassName, '=', TJar<TRec>.Count, ' ',
    TJar<TLocal>.ClassName, '=', TJar<TLocal>.Count);
end;

end.

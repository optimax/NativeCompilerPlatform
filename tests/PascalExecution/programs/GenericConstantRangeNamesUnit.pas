unit GenericConstantRangeNamesUnit;
{ A unit's instances of the anonymous subranges of integer constants, named as the program's (GenericConstantRangeNames). }

interface

uses
  System.TypInfo;

type
  TJar<T> = class
    class var Count: Integer;
    class procedure Hit(X: T);
  end;

  TUnitUtil = class
    class procedure One<T>(X: T);
    class procedure Two<T, U>(X: T; Y: U);
  end;

procedure UnitNames;

implementation

class procedure TJar<T>.Hit(X: T);
begin
  Inc(Count);
  Write(' ', ClassName, ' ', PTypeInfo(TypeInfo(T))^.Name, ' ', SizeOf(T), '#', Count);
end;

class procedure TUnitUtil.One<T>(X: T);
begin
  TJar<T>.Hit(X);
  WriteLn(' ', PTypeInfo(TypeInfo(TJar<T>))^.Name);
end;

class procedure TUnitUtil.Two<T, U>(X: T; Y: U);
begin
  WriteLn(' ', PTypeInfo(TypeInfo(T))^.Name, ' ', PTypeInfo(TypeInfo(U))^.Name);
end;

procedure UnitNames;
begin
  Write('unit:');
  TUnitUtil.One(5);
  Write('unit:');
  TUnitUtil.One(70000);
  Write('unit:');
  TUnitUtil.Two(300, 5);
end;

end.

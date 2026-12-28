unit GenericArrayNamesUnit;
{ A generic class, and its instance of an anonymous array written in the unit's code, for GenericArrayNames. }

interface

type
  TJar<T> = class
    class var Count: Integer;
  end;

function UnitJarName: string;

implementation

function UnitJarName: string;
begin
  Result := TJar<array of Single>.ClassName;
end;

end.

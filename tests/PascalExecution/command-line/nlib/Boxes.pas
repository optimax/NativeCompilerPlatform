unit Boxes;
{ A unit with a generic type, which a program that uses Boxes.nlib instantiates from the generic's body in its view (TO-DO-PAS
  "Native Pascal: Exported Generics as Templates"). }

interface

type
  TBox<T> = class
    Value: T;
    function Get: T;
  end;

implementation

function TBox<T>.Get: T;
begin
  Result := Value;
end;

end.

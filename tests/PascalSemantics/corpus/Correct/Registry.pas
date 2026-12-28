unit Registry;
{ Names, for the program Correct: its implementation uses Geometry, whose interface uses it, which Delphi allows, since
  each needs only the other's interface. Written for these checks. }

interface

function Describe(Value: Integer): string;
procedure Register(const Name: string);

var
  Names: array of string;

implementation

uses
  Geometry;

function Describe(Value: Integer): string;
begin
  if Value = 0 then
    Result := 'zero'
  else
    Result := 'some';
end;

procedure Register(const Name: string);
begin
  SetLength(Names, Length(Names) + 1);
  Names[High(Names)] := Name;
  Geometry.Origin.X := Length(Names);
end;

end.

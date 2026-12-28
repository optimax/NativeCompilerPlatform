unit EnumerationArraysUnit;

{ The unit of EnumerationArrays.dpr: an enumeration, its dynamic array type and a record holding one, a routine returning
  such an array, one growing a var one, one of an open array of the enumeration, and a global of the array type, which the
  program uses from the unit's source and from its .nlib. }

interface

type
  TShade = (shLight, shMedium, shDark);
  TShades = array of TShade;

  TPalette = record
    Shades: TShades;
    Name: string;
  end;

var
  Kept: TShades;

function Shades(Count: Integer): TShades;
procedure Darken(var A: TShades);
function ShadeText(const A: array of TShade): string;

implementation

function Shades(Count: Integer): TShades;
var
  I: Integer;
begin
  SetLength(Result, Count);
  for I := 0 to Count - 1 do
    Result[I] := TShade(I mod 3);
end;

procedure Darken(var A: TShades);
var
  I: Integer;
begin
  SetLength(A, Length(A) + 1);
  for I := 0 to High(A) do
    A[I] := shDark;
end;

function ShadeText(const A: array of TShade): string;
const
  Names: array[TShade] of string = ('light', 'medium', 'dark');
var
  S: TShade;
begin
  Result := '';
  for S in A do
    Result := Result + Names[S] + ' ';
end;

end.

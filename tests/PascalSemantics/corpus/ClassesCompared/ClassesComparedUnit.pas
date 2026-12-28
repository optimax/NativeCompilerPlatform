unit ClassesComparedUnit;

interface

uses
  System.Classes;

type
  TUnitClass = class end;

function Check(A: TUnitClass; L: TList; S: TStrings): Boolean;

implementation

function Check(A: TUnitClass; L: TList; S: TStrings): Boolean;
begin
  Result := (TObject(A) = L) or (L <> nil) or (TObject(L) = S);
end;

end.

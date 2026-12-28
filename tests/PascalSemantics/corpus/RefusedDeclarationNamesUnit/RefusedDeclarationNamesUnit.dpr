unit RefusedDeclarationNamesUnit;

{ A routine and a class declared in a unit's interface after their names were reported undeclared (E2004), as dcc64
  37.0 numbers and names them (TO-DO-PAS "Native Pascal: E2065 for a Class or Routine Not Declared After E2004"): the
  routine '.1', the class ':2', the implementation taking a number after them. Written for these checks. }

interface

const
  K1 = LostIntf;

procedure LostIntf(A: Integer);

const
  K2 = LostC;

type
  LostC = class
    procedure M;
  end;

implementation

procedure LostIntf(A: Integer);
begin
end;

procedure LostC.M;
begin
end;

const
  K3 = LostImpl;

procedure LostImpl; forward;

end.

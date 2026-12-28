unit PrecompiledRoutineNamesUnit;

// A unit compiled from its source with the program: its routines are named 'Procedure' in dcc64 37.0's messages, where it
// names a unit's from its .dcu by the unit and their names (npas's from an .nlib).

interface

procedure UP;
procedure UP1(N: Integer);

type
  TU = class
    procedure M;
    class procedure CM;
  end;

implementation

procedure UP;
begin
end;

procedure UP1(N: Integer);
begin
end;

procedure TU.M;
begin
end;

class procedure TU.CM;
begin
end;

end.

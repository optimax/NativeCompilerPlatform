unit UnitInterfaceInitialization;

{ An initialization among a unit's interface declarations, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Unit's
  Sections After initialization and finalization Read as dcc64"): E2050, its statements bound in their place,
  "Statement expected" and "'END' expected" at the implementation after their semicolon, and the implementation read on.
  Written for these checks. }

interface

var
  I: Integer;

initialization
  I := Missing1;

implementation

procedure P;
begin
  I := Missing2;
end;

end.

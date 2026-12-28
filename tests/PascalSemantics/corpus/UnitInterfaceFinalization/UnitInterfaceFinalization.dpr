unit UnitInterfaceFinalization;

{ A finalization among a unit's interface declarations, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Unit's
  Sections After initialization and finalization Read as dcc64"): "Declaration expected", its statements bound in their
  place, "Statement expected" at the implementation after their semicolon, and the implementation read on. Written for
  these checks. }

interface

var
  I: Integer;

finalization
  I := Missing1;

implementation

procedure P;
begin
  I := Missing2;
end;

end.

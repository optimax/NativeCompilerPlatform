unit ForVariableScopesUnit;

{ The globals ForVariableScopes loops over, of another unit there (E1019), and this unit's own loops over them: W1019 in a
  routine and in the finalization section, nothing in the initialization section. }

interface

var
  UI: Integer;
  UC: Char;
  UB: Boolean;
  UD: Double;

{$J+}
const
  UT: Integer = 0;
{$J-}

threadvar
  UV: Integer;

procedure Loops;

implementation

var
  Hidden: Integer;

procedure Loops;
begin
  for UI := 1 to 2 do ;
  for Hidden := 1 to 2 do ;
  for UC in 'ab' do ;
end;

initialization
  for UI := 1 to 2 do ;
  for Hidden := 1 to 2 do ;
finalization
  for UI := 1 to 2 do ;
  for Hidden in [1, 2] do ;
end.

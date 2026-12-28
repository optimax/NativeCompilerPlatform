function DwmCompositionEnabled: Boolean;
var
  Enabled: BOOL;
begin
  Enabled := False;
  Result := Succeeded(DwmIsCompositionEnabled(Enabled)) and Enabled;
end;

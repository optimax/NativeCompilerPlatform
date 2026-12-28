program NestedTypeUsedUnitNames;
{$APPTYPE CONSOLE}
// dcc64 37.0's E2124 for an enclosing type's instance member named bare in a nested type's method, and its way with a
// name that the unit's code named bare before as a used unit's, which the method then finds instead (TO-DO-PAS "Compile
// VCL: The VCL's Errors in npas's Binding", StyleServices in Vcl.StdCtrls' TScrollBarStyleHook.TScrollWindow): Other,
// named before, found; Services, never named so, and Later, named so only after the method, E2124; Later found in a
// method after that; a name named only qualified, or in a with statement, E2124.
uses NestedTypeUsedUnitNamesUnit;
type
  TScroll = class(THook)
  public type
    TWin = class
      procedure Paint;
      procedure Paint2;
    end;
  end;

procedure Before;
var
  H: THook;
begin
  WriteLn(Other);
  WriteLn(NestedTypeUsedUnitNamesUnit.Services);
  H := nil;
  with H do WriteLn(Later);
end;

procedure TScroll.TWin.Paint;
begin
  WriteLn(Other);
  WriteLn(Services);
  WriteLn(Later);
end;

procedure After;
begin
  WriteLn(Later);
end;

procedure TScroll.TWin.Paint2;
begin
  WriteLn(Later);
  WriteLn(Services);
end;

begin
end.

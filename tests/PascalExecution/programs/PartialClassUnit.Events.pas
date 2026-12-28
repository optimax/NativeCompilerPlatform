partial unit PartialClassUnit;

interface

type
  TWidget = partial class
  public
    function RunHooks: string;
  end;

implementation

partial procedure TWidget.OnCreated;
begin
  WriteLn('hook:OnCreated:' + FDesignerTag);
end;

class procedure TWidget.OnStaticHook;
begin
  WriteLn('hook:OnStatic');
end;

function TWidget.RunHooks: string;
begin
  OnCreated;
  OnUnused(BumpSideEffect);
  TWidget.OnStaticHook;
  Result := Describe;
end;

initialization
  WriteLn('init:part3');

finalization
  WriteLn('fin:part3');

end.

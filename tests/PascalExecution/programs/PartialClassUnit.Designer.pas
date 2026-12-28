partial unit PartialClassUnit;

interface

type
  [TagAttr('part2')]
  TWidget = partial class(TBaseWidget, IBeta)
  strict private
    FDesignerTag: string;
    procedure InitializeParts;
  public
    function GetBeta: Integer;
    partial procedure OnCreated;
  end;

  TBox<T> = partial class
  private
    FItem: T;
  public
    function Item: T;
  end;

implementation

procedure TWidget.InitializeParts;
begin
  FDesignerTag := 'designed';
  FBaseValue := FBaseValue * 2;
end;

function TWidget.GetBeta: Integer;
begin
  Result := FBaseValue + 2;
end;

function TBox<T>.Item: T;
begin
  Result := FItem;
end;

initialization
  WriteLn('init:part2');

finalization
  WriteLn('fin:part2');

end.

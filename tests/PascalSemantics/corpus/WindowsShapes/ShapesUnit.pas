unit ShapesUnit;
{ The unit WindowsShapes.dpr uses: a class with a private field and a private class constructor named as TObject's
  constructor, a class with a protected field, a class whose property a descendant redeclares, resource strings. }

interface

type
  TCanvas = class
  private
    State: Integer;
    class constructor Create;
  public
    Pen: Integer;
  end;

  TThread = class
  protected
    Terminated: Boolean;
  end;

  TControl = class
  private
    FHeight: Integer;
    procedure SetHeight(Value: Integer);
  public
    property Height: Integer read FHeight write SetHeight;
    property Width: Integer write SetHeight;
  end;

resourcestring
  SYes = 'Yes';

implementation

class constructor TCanvas.Create;
begin
end;

procedure TControl.SetHeight(Value: Integer);
begin
  FHeight := Value;
end;

end.

unit HiddenVirtualUnit;

// A class whose private virtual method another unit's class does not see, and whose public one it does (the corpus's
// HiddenVirtualMethods). Written for these checks.

interface

type
  TUA = class
  private
    procedure Hidden; virtual;
  public
    procedure Seen; virtual;
  end;

implementation

procedure TUA.Hidden;
begin
end;

procedure TUA.Seen;
begin
  Hidden;
end;

end.

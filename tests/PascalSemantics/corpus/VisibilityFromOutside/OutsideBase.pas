unit OutsideBase;

{ A class with members of each visibility, which VisibilityFromOutside uses from another unit (TO-DO-PAS "Native Pascal:
  E2003 and E2362 for Private and Protected Members Used From Outside"). Written for these checks. }

interface

type
  TBase = class
  private
    FPrivate: Integer;
    procedure PrivM;
  strict private
    FStrict: Integer;
  protected
    FProtected: Integer;
    procedure Hidden;
    class procedure ClassHidden;
  strict protected
    FStrictProtected: Integer;
    class procedure ClassStrict;
  public
    Visible: Integer;
  end;

implementation

procedure TBase.PrivM;
begin
end;

procedure TBase.Hidden;
begin
end;

class procedure TBase.ClassHidden;
begin
end;

class procedure TBase.ClassStrict;
begin
end;

end.

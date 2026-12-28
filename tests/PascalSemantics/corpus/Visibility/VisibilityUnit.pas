unit VisibilityUnit;

{ A class with a member of each visibility, and a neighbour class in its unit (TO-DO-PAS "Native Pascal: Classes").
  Without errors, so that dcc64 37.0 compiles the program after it (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's
  Errors"): VisibilityInUnit gives the neighbour's E2361 and E2362. }

interface

type
  TBase = class
  private
    FPrivate: Integer;
  strict private
    FStrict: Integer;
  protected
    FProtected: Integer;
    procedure Hidden;
  strict protected
    FStrictProtected: Integer;
  public
    Visible: Integer;
    procedure UseOwn;
  end;

  TNeighbour = class
    procedure Touch(B: TBase);
  end;

implementation

procedure TBase.Hidden;
begin
end;

procedure TBase.UseOwn;
begin
  FPrivate := 1;
  FStrict := 2;
  FProtected := 3;
  FStrictProtected := 4;
end;

procedure TNeighbour.Touch(B: TBase);
begin
  B.FPrivate := 1;
  B.FProtected := 3;
end;

end.

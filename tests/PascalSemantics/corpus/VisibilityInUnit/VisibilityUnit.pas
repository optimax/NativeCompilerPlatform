unit VisibilityUnit;

{ A class with a member of each visibility, and a neighbour class in its unit (TO-DO-PAS "Native Pascal: Classes"). }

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
  B.FStrict := 2; { E2361 }
  B.FProtected := 3;
  B.FStrictProtected := 4; { E2362 }
end;

end.

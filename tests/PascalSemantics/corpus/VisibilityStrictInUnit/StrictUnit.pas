unit StrictUnit;

{ Strict members used in their class's unit, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2003 and E2362 for
  Private and Protected Members Used From Outside"): one the code cannot reach, named bare or in a with statement, is
  undeclared (E2003, once in a routine), after a dot E2361 or E2362; a strict protected one after a value, outside its
  class's methods, through the method's own class alone. dcc64's lines. Written for these checks. }

interface

type
  TBase = class
  private
    FPrivate: Integer;
  strict private
    FStrict: Integer;
  protected
    FProtected: Integer;
  strict protected
    FStrictProtected: Integer;
    class procedure ClassStrict;
  public
    procedure UseOwn(Other: TBase);
  end;

  TDerived = class(TBase)
    procedure Use(Other: TBase; D: TDerived);
  end;

  TNeighbour = class
    procedure Touch(B: TBase);
  end;

implementation

class procedure TBase.ClassStrict;
begin
end;

procedure TBase.UseOwn(Other: TBase);
begin
  Other.FStrict := 1;
  Other.FStrictProtected := 1;
end;

procedure TDerived.Use(Other: TBase; D: TDerived);
begin
  FStrict := 1;
  FStrictProtected := 1;
  Self.FStrict := 1;
  Other.FStrictProtected := 1;
  D.FStrictProtected := 1;
  with Other do FStrict := 2;
  with Other do FStrictProtected := 2;
  TBase.ClassStrict;
  Other.FPrivate := 1;
  Other.FProtected := 1;
end;

procedure TNeighbour.Touch(B: TBase);
begin
  with B do FStrict := 1;
  with B do FStrictProtected := 1;
  TBase.ClassStrict;
end;

var
  B: TBase;

initialization
  with B do FStrict := 1;
  B.FStrictProtected := 1;
end.

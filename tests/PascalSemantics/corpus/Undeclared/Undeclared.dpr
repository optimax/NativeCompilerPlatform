program Undeclared;
{ E2003, names that no scope declares (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"): a variable, a routine, a
  type, a record's and a class's member, a property's accessor (E2168), an ancestor's method, a label, and Result in a procedure.
  Written for these checks. }

type
  TPoint = record
    X, Y: Integer;
  end;

  TShape = class
  private
    FName: string;
  public
    procedure Draw; virtual;
    property Name: string read FName write SetName;
  end;

  TCircle = class(TShape)
  public
    procedure Draw; override;
  end;

procedure TShape.Draw;
begin
  WriteLn(FName);
end;

procedure TCircle.Draw;
begin
  inherited Draw;
  inherited Paint;
end;

procedure Show;
begin
  Result := 1;
end;

var
  P: TPoint;
  Count: Integer;
  Missing: TUnknown;

label
  Done;

begin
  Count := Countt + 1;
  P.X := 1;
  P.Z := 2;
  Undefined(Count);
  goto Finish;
Done:
  WriteLn(Count);
end.

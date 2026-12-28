program Visibility;

{ Members used where Delphi lets them be seen and where it does not, as dcc64 37.0 reports them (TO-DO-PAS "Native
  Pascal: Classes", "Native Pascal: E2003 and E2362 for Private and Protected Members Used From Outside"): a private one
  outside its class's unit E2361 after a dot, undeclared named bare (E2003); a protected one in descendants' methods,
  after a value through a class declared where it is used alone (the protected hack), E2362 through TBase. }

uses
  VisibilityUnit;

type
  TDerived = class(TBase)
    procedure Use(Other: TBase);
  end;

  THack = class(TBase);

procedure TDerived.Use(Other: TBase);
begin
  FProtected := 1;
  FStrictProtected := 2;
  Hidden;
  inherited Hidden;
  FPrivate := 3; { E2003 }
  Other.FProtected := 4; { E2362 }
end;

var
  B: TBase;

begin
  B := TBase.Create;
  B.Visible := 1;
  B.FPrivate := 2; { E2361 }
  B.FProtected := 3; { E2362 }
  THack(B).FProtected := 4;
  B.Hidden; { E2362 }
end.

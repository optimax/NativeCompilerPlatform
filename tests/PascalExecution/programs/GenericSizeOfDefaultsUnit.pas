unit GenericSizeOfDefaultsUnit;

{ A unit's generic class whose method's defaults are SizeOf of its type parameter and its true constant of it, called in
  the unit and by GenericSizeOfDefaults, from the unit's source and from its .nlib (TO-DO-PAS "Native Pascal: A Parameter's
  Default of SizeOf(T) in a Generic Type, as dcc64?"). }

interface

type
  TUnitBox<T> = class
    const RS = SizeOf(T) + 1;
    procedure Run(X: Integer = SizeOf(T); Y: Integer = RS);
    procedure Inner;
  end;

procedure UnitCall;

implementation

procedure TUnitBox<T>.Run(X: Integer; Y: Integer);
begin
  WriteLn('unit Run: ', X, ' ', Y);
end;

procedure TUnitBox<T>.Inner;
begin
  Run;
end;

procedure UnitCall;
var
  B: TUnitBox<Double>;
begin
  B := TUnitBox<Double>.Create;
  B.Run;
  B.Inner;
  B.Free;
end;

end.

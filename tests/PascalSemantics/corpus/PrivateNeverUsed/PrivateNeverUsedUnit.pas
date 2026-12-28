unit PrivateNeverUsedUnit;

// A used unit's private members, H2219 at its end where its own code does not use them (the corpus's PrivateNeverUsed).
// Written for these checks.

interface

type
  TU = class
  private
    FUsed: Integer;
    FUnused: Integer;
    procedure Unused;
  public
    procedure Run;
  end;

implementation

type
  TImpl = class
  private
    FImpl: Integer;
    procedure Seen;
  end;

procedure TU.Unused;
begin
end;

procedure TU.Run;
begin
  FUsed := 1;
end;

procedure TImpl.Seen;
begin
end;

procedure UseImpl(I: TImpl);
begin
  I.Seen;
end;

end.

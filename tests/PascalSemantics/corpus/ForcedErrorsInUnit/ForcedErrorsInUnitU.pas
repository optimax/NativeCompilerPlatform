unit ForcedErrorsInUnitU;

interface

type
  TC = class
    procedure M;
  end;
  TR = record
    F: FieldLongUnitName.TMissing;
    G: Integer;
  end;

procedure Q;
procedure R;

var
  W1: AFourthLongUnitName.TMissing;
  I1: Integer;
  W2: Nope.TMissing;
const
  C1 = 1;

var
  W3: Nope.TMissing;
type
  TT = Integer;

var
  W4: Nope.TMissing;
  I4;
  L4: Integer;
  W5: Nope.TMissing;
  1..2;
  L5: Integer;

implementation

procedure TC.M;
begin
end;

procedure TNope.M;
var
  I: Integer;
begin
  I := 'a';
  Self := nil;
end;

function TNope.F(X: Integer): Integer;
begin
  Result := 'b';
  X := 'c';
end;

procedure Q;
var
  V: ForcedErrorsInUnitU.TMissing;
  W: Nope.TMissing;
begin
  V := 1;
end;

procedure R;
begin
  L4 := 'x';
  L5 := 'y';
end;

end.

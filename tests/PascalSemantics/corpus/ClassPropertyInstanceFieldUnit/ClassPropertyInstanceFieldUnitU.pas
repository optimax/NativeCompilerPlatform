unit ClassPropertyInstanceFieldUnitU;

interface

type
  TU = class
  private
    FI: Integer;
  public
    class property U1: Integer read FI write FI;
    class procedure M;
    procedure N;
  end;

implementation

class procedure TU.M;
var I: Integer;
begin
  I := U1;
  U1 := I;
  I := TU.U1;
end;

procedure TU.N;
var I: Integer;
begin
  I := U1;
  U1 := I;
end;

procedure P(U: TU);
var I: Integer;
begin
  I := TU.U1;
  I := U.U1;
end;

end.

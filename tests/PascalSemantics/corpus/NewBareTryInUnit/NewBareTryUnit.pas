unit NewBareTryUnit;

interface

type
  TA = class procedure M; virtual; end;
  TB = class(TA) procedure M; override; end;

procedure A;

implementation

var
  I: Integer; P: PInteger;

procedure TA.M; begin end;

procedure TB.M;
begin
  New;
  inherited;
  I := 'x';
end;

procedure A;
begin
  New;
  try
    I := 1;
  finally
  end;
end;

procedure B;
begin
  I := 'b';
end;

end.

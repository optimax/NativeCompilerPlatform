unit TypeParameterValuesUnit;

interface

type
  TUnitBox<T> = class
    procedure Test;
  end;
  TUnitCls<T: class> = class
    procedure Test;
  end;

implementation

procedure TUnitBox<T>.Test;
var
  L: T;
begin
  L := 0;
  if L = nil then;
end;

procedure TUnitCls<T>.Test;
var
  L: T;
  P: Pointer;
begin
  L := P;
  L := 'a';
end;

end.

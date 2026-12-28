unit F2063InitializationWarned;

{ A unit of F2063Initialization with a warning alone. }

interface

const
  OkC = 1;

implementation

procedure Q;
var
  I: Integer;
begin
  I := 300000000000;
  WriteLn(I);
end;

end.

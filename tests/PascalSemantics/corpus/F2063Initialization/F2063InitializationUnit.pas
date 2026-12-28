unit F2063InitializationUnit;

{ The unit of F2063Initialization with errors. }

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

initialization
  WriteLn(MissingInit);

end.

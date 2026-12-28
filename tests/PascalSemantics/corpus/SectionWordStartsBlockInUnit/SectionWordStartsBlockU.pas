unit SectionWordStartsBlockU;

interface

procedure Q;
procedure R;

implementation

procedure Q;
var
  J: Integer;
finalization
  J := 'f';
  R;
end;

procedure R;
var
  J: Integer;
initialization
  J := 'e';
  WriteLn(Missing);
end.

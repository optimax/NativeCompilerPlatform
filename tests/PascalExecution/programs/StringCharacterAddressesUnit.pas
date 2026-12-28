unit StringCharacterAddressesUnit;
{ A unit's routine and initialization that write through @S[1] (StringCharacterAddresses). }

interface

procedure UnitWrite;

implementation

var
  U, UT: string;

procedure UnitWrite;
var
  P: PChar;
  S, T: string;
begin
  S := 'unit';
  T := S;
  P := @S[1];
  P^ := 'U';
  WriteLn(' unit routine ', S, ' ', T);
  WriteLn(' unit global ', U, ' ', UT);
end;

initialization
  U := 'init';
  UT := U;
  PChar(@U[1])^ := 'I';
end.

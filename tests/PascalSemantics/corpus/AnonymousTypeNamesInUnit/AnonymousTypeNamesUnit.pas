unit AnonymousTypeNamesUnit;

{ The unit of AnonymousTypeNames: its implementation takes a number among its types of no name of their own, as dcc64
  37.0 numbers them, and a routine's heading none. }

interface

var
  UE1: (ua1, ub1);
  UR1: record X: Integer; end;

procedure Check;

var
  UE2: (ua2, ub2);

implementation

var
  UE3: (ua3, ub3);
  J: Integer;

procedure Check;
begin
end;

initialization
  J := UE1;
  J := UR1;
  J := UE2;
  J := UE3;
end.

unit FlowUnitA;

interface

var
  IntfRead: Integer;
  IntfTwice: Integer;

procedure Touch;

implementation

var
  ImplTwice: Integer;
  ImplByRoutine: Integer;
  ImplCallRead: Integer;
  ImplFinal: Integer;
  ImplUnusedA: Integer;
  ImplOnlyFinal: Integer;
  ImplUnusedB: string;

procedure Touch;
begin
  ImplByRoutine := 1;
  WriteLn(ImplCallRead);
end;

initialization
  WriteLn(IntfRead);
  IntfTwice := 1;
  IntfTwice := 2;
  ImplTwice := 1;
  ImplTwice := 2;
  Touch;
  WriteLn(ImplByRoutine);
  ImplCallRead := 5;
  Touch;
  ImplFinal := 3;
finalization
  WriteLn(ImplFinal, ImplOnlyFinal);
end.

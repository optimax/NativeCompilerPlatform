unit F2063InterfaceCycleA;

{ The first unit of F2063InterfaceCycle. }

interface

uses
  F2063InterfaceCycleB;

const
  OkC = 1;

implementation

procedure QA;
begin
  WriteLn(MissingA);
end;

end.

unit HelperNearA;

{ A helper of a unit that uses another helper's unit, which it is nearer than (HelpersNearest.dpr). }

interface

uses HelperNearBase, HelperNearB;

type
  HA = class helper for TFoo procedure Go; procedure Extra; end;

procedure CallA(F: TFoo);

implementation

procedure HA.Go; begin WriteLn('A.Go'); end;
procedure HA.Extra; begin WriteLn('A.Extra'); end;

procedure CallA(F: TFoo); begin Write('A: '); F.Go; end;

end.

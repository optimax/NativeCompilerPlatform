unit HelperNearB;

{ A helper (HelpersNearest.dpr). }

interface

uses HelperNearBase;

type
  HB = class helper for TFoo procedure Go; end;

implementation

procedure HB.Go; begin WriteLn('B.Go'); end;

end.

unit HelperNearBase;

{ A class and its helper, the farthest helper of the units that use this one (HelpersNearest.dpr). }

interface

type
  TFoo = class end;
  HBase = class helper for TFoo procedure Go; end;

procedure CallBase(F: TFoo);

implementation

procedure HBase.Go; begin WriteLn('Base.Go'); end;

procedure CallBase(F: TFoo); begin Write('Base: '); F.Go; end;

end.

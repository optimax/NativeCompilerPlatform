unit HelperNearF;

{ The last unit of a uses clause nearest (HelpersNearest.dpr). }

interface

uses HelperNearBase, HelperNearB, HelperNearA;

procedure CallF(F: TFoo);

implementation

procedure CallF(F: TFoo); begin Write('F: '); F.Go; end;

end.

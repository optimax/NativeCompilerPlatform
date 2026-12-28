unit HelperNearD;

{ The implementation's uses clause nearer than the interface's (HelpersNearest.dpr). }

interface

uses HelperNearBase, HelperNearA;

procedure CallD(F: TFoo);

implementation

uses HelperNearB;

procedure CallD(F: TFoo); begin Write('D: '); F.Go; end;

end.

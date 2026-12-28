unit HelperNearC;

{ The implementation's uses clause nearer than the interface's (HelpersNearest.dpr). }

interface

uses HelperNearBase, HelperNearB;

procedure CallC(F: TFoo);

implementation

uses HelperNearA;

procedure CallC(F: TFoo); begin Write('C: '); F.Go; end;

end.

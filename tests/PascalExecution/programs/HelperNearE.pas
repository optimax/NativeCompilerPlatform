unit HelperNearE;

{ The last unit of a uses clause nearest, though the one before it uses it (HelpersNearest.dpr). }

interface

uses HelperNearBase, HelperNearA, HelperNearB;

procedure CallE(F: TFoo);

implementation

procedure CallE(F: TFoo); begin Write('E: '); F.Go; end;

end.

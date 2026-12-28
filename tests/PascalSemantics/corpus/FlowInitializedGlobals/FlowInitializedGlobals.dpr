program FlowInitializedGlobals;

{ A global declared with a value is not followed by the data flow, as dcc64 37.0 follows none: in the main block no
  H2077 of one assigned and never read, of an Integer, a Cardinal, a Pointer, a Double, a Boolean and an enumeration,
  nor of one assigned after it is read, nor of one whose value only an assignment that nothing reads reads; one
  declared without a value and an inline variable declared with one followed as before; a unit's implementation's
  globals likewise in its initialization (FlowInitializedGlobalsUnit). (TO-DO-PAS "Native Pascal: No H2077 for a Global
  Variable Assigned in the Main Block, as dcc64", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

uses
  FlowInitializedGlobalsUnit;

type
  TShade = (shLight, shDark);

var
  Seed: Cardinal = 4242;
  G: Integer = 5;
  H: Integer = 6;
  P: Pointer = nil;
  D: Double = 1.5;
  B: Boolean = True;
  E: TShade = shLight;
  Copied: Integer = 1;
  N, M: Integer;

begin
  Seed := 1;
  G := 7;
  WriteLn(H);
  H := 8;
  P := @N;
  D := 2.5;
  B := False;
  E := shDark;
  M := Copied;
  Copied := 2;
  N := 3;
  var X: Integer := 5;
  X := 6;
  UnitGo;
end.

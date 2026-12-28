program DeprecatedSymbols;

{$APPTYPE CONSOLE}

// Symbols declared deprecated (with and without a message), platform, experimental or library, named in another unit and
// in their own, as dcc64 37.0 warns of them (TO-DO-PAS "Native Pascal: W1000 for a Deprecated Symbol"): W1000 with the
// declaration's message, W1001, W1002 and W1003, several on one symbol in that order whatever the declaration's. A type's
// name in a declaration twice; a routine's, a method's, a constant's, a typed constant's, a variable's and a field's name
// once; a property's accessor where the property is declared, the property's uses nothing. The unit's own routine leaves
// out its own warnings in its body. dcc64's lines. Written for these checks.

uses
  DeprecatedUnit;

var
  A: TOld;
  B: TOldMsg;
  C: TC;
  I: Integer;
  RR: TRec;
begin
  C := TC.Create;
  C.M;
  C.M2;
  I := C.P;
  I := C.P2;
  I := K;
  I := K2;
  I := KT;
  I := V;
  I := V2;
  R;
  R2;
  I := RF;
  RP;
  RE;
  RA;
  RR.X := 1;
  I := RR.X;
  I := I + W + X + Y;
  I := I + Z;
  A := 1;
  B := 2;
  WriteLn(A + B + I);
end.

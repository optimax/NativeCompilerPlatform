program VariantBesideReferences;
{ A Variant or an OleVariant beside a value dcc64 37.0 converts no Variant to in an operation, at dcc64's lines (TO-DO-PAS
  "Aster: is Beside and as dcc64 Reads It", its probes): an object of a class E2015 whatever the operator; a pointer, a
  class reference or a class's name, a set or a static array, in + or a comparison, E2008 after W1058 naming the
  Variant's type and 'ShortString' where the Variant is the left operand, E2015 beside any other operator; a character
  pointer E2015 beside an operator but + and the comparisons; an old-style object E2008 after W1058 where the Variant is
  the left operand of a comparison; a dynamic array, an interface and an enumeration a Variant's operands. Each
  statement in its own routine, as dcc64 warns of each. }

{$APPTYPE CONSOLE}

type
  TFoo = class end;
  TFooClass = class of TFoo;
  TRec = record X: Integer; end;
  TSet = set of Byte;
  TE = (eA, eB);
  TObj = object X: Integer; end;

var
  V: Variant; OV: OleVariant; B: Boolean; O: TObject; R: TFooClass; P: Pointer; PI: PInteger; I: IInterface; RR: TRec;
  S: TSet; A: array[0..1] of Integer; D: array of Integer; E: TE; PC: PChar; PA: PAnsiChar; CA: array[0..1] of Char;
  AA: array[0..1] of AnsiChar; OB: TObj; T: TClass;

procedure A1; begin V := V + P; end;
procedure A2; begin B := V = P; end;
procedure A3; begin B := V <> P; end;
procedure A4; begin V := V - P; end;
procedure A5; begin V := V * P; end;
procedure A6; begin V := P * V; end;
procedure A7; begin B := P < V; end;
procedure A8; begin V := V + PI; end;
procedure A9; begin V := PI + V; end;
procedure A10; begin V := V + O; end;
procedure A11; begin B := V = S; end;
procedure A12; begin V := V + S; end;
procedure A13; begin V := V * S; end;
procedure A14; begin V := S - V; end;
procedure A15; begin B := V = A; end;
procedure A16; begin V := V + A; end;
procedure A17; begin B := V = D; end;
procedure A18; begin V := V + D; end;
procedure A19; begin V := D + V; end;
procedure A20; begin V := V - R; end;
procedure A21; begin V := R - V; end;
procedure A22; begin V := V div R; end;
procedure A23; begin B := R <> V; end;
procedure A24; begin B := V >= R; end;
procedure A25; begin V := V xor R; end;
procedure A26; begin V := not TFoo; end;
procedure A27; begin V := -R; end;
procedure A28; begin B := TFoo <> V; end;
procedure A29; begin B := V <> TFoo; end;
procedure A30; begin V := TFoo - V; end;
procedure A31; begin V := V shl TFoo; end;
procedure A32; begin V := E + V; end;
procedure A33; begin B := V = I; end;
procedure A34; begin V := V + I; end;
procedure A35; begin B := P > V; end;
procedure A36; begin V := V and P; end;
procedure A37; begin B := V in S; end;
procedure A38; begin V := V / R; end;
procedure A39; begin V := R mod V; end;
procedure B1; begin V := V - PC; end;
procedure B2; begin V := V * CA; end;
procedure B3; begin V := PA and V; end;
procedure B4; begin B := V = nil; end;
procedure B5; begin V := OV + P; end;
procedure B6; begin B := OV = R; end;
procedure B7; begin B := V = OB; end;
procedure B8; begin V := V - AA; end;
procedure B9; begin B := T = V; end;
procedure B10; begin B := V = T; end;
procedure B11; begin V := V + O; end;
procedure B12; begin B := O <> V; end;
procedure B13; begin V := O * V; end;
procedure B14; begin V := V / P; end;
procedure B15; begin B := S = V; end;
procedure B16; begin V := S + V; end;
procedure B17; begin V := OV - S; end;

begin
end.

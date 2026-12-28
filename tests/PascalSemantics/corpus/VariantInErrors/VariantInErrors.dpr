program VariantInErrors;

{ in of a Variant or an OleVariant, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: in of a Variant as dcc64's
  E2015"): in a bracketed list of constants or of a reference no name reads, in a set's variable of integers or of an
  enumeration, in the empty set, in a condition, under not and beside and, E2015. }

{$APPTYPE CONSOLE}

type
  TRI = reference to function: Integer;
  PRI = ^TRI;
  TColor = (Red, Green, Blue);
  TColors = set of TColor;
  TBytes = set of Byte;
var
  V: Variant;
  OV: OleVariant;
  PR: PRI;
  B: Boolean;
  S: TBytes;
  C: TColors;
  I: Integer;
begin
  B := V in [1, 2];
  B := V in [PR^];
  B := OV in [1];
  B := V in S;
  B := V in C;
  B := V in [];
  B := V in [Red];
  if V in [1] then;
  B := not (V in [1]);
  B := (V in [1]) and B;
  WriteLn(B);
end.

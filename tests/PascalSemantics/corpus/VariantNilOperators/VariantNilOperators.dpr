program VariantNilOperators;

{ A Variant or an OleVariant beside nil, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: W1058 Before E2008 of a
  Variant Compared With nil"): beside + or a comparison E2008, after W1058 naming the variant's type ('Variant' for an
  alias, a distinct type's own name) and 'ShortString' where the variant is the left operand; beside another operator
  E2015, on either side; nil assigned to a Variant E2010. }

{$APPTYPE CONSOLE}

type
  TV = Variant;
  TV2 = type Variant;
  TR = record V: Variant; end;

var
  V: Variant;
  OV: OleVariant;
  A: TV;
  A2: TV2;
  R: TR;
  B: Boolean;
  X: Variant;

function F: Variant;
begin
  Result := 1;
end;

begin
  B := V = nil;
  B := V <> nil;
  B := nil = V;
  B := OV = nil;
  B := V < nil;
  if V = nil then;
  B := V + nil = 1;
  B := (V = nil) and B;
  B := A = nil;
  B := A2 = nil;
  B := R.V = nil;
  B := F = nil;
  B := V >= nil;
  X := V + nil;
  X := OV + nil;
  B := OV <= nil;
  B := nil <> V;
  X := nil + V;
  X := V * nil;
  X := V - nil;
  X := V and nil;
  X := V div nil;
  X := V / nil;
  X := V shl nil;
  X := V xor nil;
  X := OV * nil;
  X := nil * V;
  X := nil mod V;
  X := nil or V;
  V := nil;
  WriteLn(B);
end.

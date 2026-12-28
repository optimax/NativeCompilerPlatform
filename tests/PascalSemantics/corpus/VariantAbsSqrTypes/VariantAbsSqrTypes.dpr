program VariantAbsSqrTypes;

{ Abs and Sqr of a variant, as dcc64 37.0 types them (TO-DO-PAS "Native Pascal: Abs and Sqr of a Variant as Variants"):
  an Extended of the variant's value as a Double, which E2010 and E2014 name 'Double', an OleVariant's too; a Variant, an
  Extended and a Double take it. }

{$APPTYPE CONSOLE}

var
  V: Variant; O: OleVariant; I: Integer; S: string; D: Double; E: Extended; W: Variant;
begin
  D := Abs(V);
  E := Sqr(O);
  W := Abs(O);
  I := Abs(V);
  S := Sqr(V);
  I := Sqr(O) + 1;
  Abs(V);
  Sqr(O);
end.

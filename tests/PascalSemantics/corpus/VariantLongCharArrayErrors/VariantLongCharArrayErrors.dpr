program VariantLongCharArrayErrors;
{ A Variant beside an array of more than 255 AnsiChars, as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: A Variant
  Beside a Character Pointer Lowered, as dcc64", its probes): the Variant would be converted to a short string, which the
  array does not fit, E2008 in +, the comparisons and Concat, after W1058 'Variant' to 'ShortString' where the Variant
  comes first; an array of 255 AnsiChars, a PAnsiChar and an open array of AnsiChar beside it converted (W1058), no
  error, nor the long array joined on to the AnsiString a Variant and a PAnsiChar make in Concat. }

{$APPTYPE CONSOLE}

uses
  System.Variants;

type
  TLong = array[0..255] of AnsiChar;
  TFits = array[1..255] of AnsiChar;

procedure Opened(const V: Variant; const AA: array of AnsiChar);
var
  S: AnsiString;
begin
  S := V + AA;
  S := Concat(AA, V);
end;

var
  V: Variant;
  L: TLong;
  F: TFits;
  PA: PAnsiChar;
  S: AnsiString;
  B: Boolean;
begin
  S := V + L;
  S := L + V;
  B := V = L;
  B := L <> V;
  B := V < L;
  S := Concat(V, L);
  S := Concat(L, V);
  S := Concat(V, PA, L);
  S := V + F;
  S := F + V;
  B := V = F;
  S := Concat(V, F);
  S := V + PA;
  B := PA = V;
end.

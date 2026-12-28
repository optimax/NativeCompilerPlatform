program OpenCharsMixedErrors;
{ Open arrays of characters beside each other, a Variant and in Concat, as dcc64 37.0 warns of them and refuses them
  (TO-DO-PAS "Native Pascal: What Section 16, Item 6 Still Lists of Open Arrays of Characters, as dcc64", its probes): an
  open array of Char compared with one of AnsiChar, either first, no diagnostic, joined E2008; a Variant or an OleVariant
  beside an open array of AnsiChar in + or a comparison W1058 naming the variant's type and 'ShortString', either first,
  beside an open array of Char E2008, after that W1058 where the variant is first; Concat of an open array of characters
  and a character pointer E2015, nil E2015, an array of characters of the other size or of other bounds E2008, a short
  string, a character or a character constant beside an open array of Char E2008, a real E2008; of an open array of
  AnsiChar and a Char the short join's W1058 'string' to 'ShortString'. }

{$APPTYPE CONSOLE}

uses
  System.Variants;

procedure Mixed(const A, A2: array of Char; const AA, AA2: array of AnsiChar; const V: Variant);
var
  OV: OleVariant;
  B: Boolean;
  S: string;
  AnS: AnsiString;
  PC: PChar;
  PA: PAnsiChar;
  CA: array[0..2] of Char;
  C1: array[1..2] of Char;
  SS: ShortString;
  AC: AnsiChar;
  WC: Char;
begin
  OV := V;
  PC := nil;
  PA := nil;
  CA[0] := 'a';
  C1[1] := 'b';
  SS := '';
  AC := 'c';
  WC := 'd';
  B := A = AA;
  B := AA < A;
  S := A + AA;
  S := AA + A;
  B := AA = V;
  B := V <> AA;
  AnS := V + AA;
  AnS := AA + V;
  B := OV >= AA;
  AnS := AA + OV;
  B := V = A;
  B := A = V;
  S := V + A;
  S := A + V;
  S := Concat(PC, A);
  S := Concat(A, PC);
  S := Concat(PA, AA);
  S := Concat(AA, PA);
  S := Concat(A, A2);
  S := Concat(A, AA);
  S := Concat(AA, A);
  S := Concat(A, CA);
  S := Concat(CA, A);
  S := Concat(A, C1);
  S := Concat(A, SS);
  S := Concat(A, AC);
  S := Concat(A, WC);
  S := Concat(WC, A);
  S := Concat(A, 'x');
  S := Concat('x', A);
  S := Concat(A, nil);
  S := Concat(A, 1.5);
  S := Concat(AA, WC);
  S := Concat(WC, AA);
  S := Concat(AA, AA2);
  WriteLn(B, S, AnS);
end;

begin
  Mixed(['a'], ['b'], ['c'], ['d'], 'e');
end.

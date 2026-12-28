program VariantNarrowerRealAmbiguity;

{ Overloads of a Variant and a real whose arguments each take one by a real that loses values and the other by a Variant,
  as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: Overloads of a Variant and a Narrower Real"): a real that loses
  values ranks after a Variant, so of (Variant, Single) and (Single, Variant) two Doubles, two Singles, an Extended and a
  Currency are E2251, a Double and a Single, a Single and a Double each takes its own; of (Variant, Double) and
  (Currency, Variant) a Currency and a Double E2251; of a Single's and a Variant's overloads a record nothing converts
  E2250. }

{$APPTYPE CONSOLE}

type
  TPlain = record
    X: Integer;
  end;

procedure Crossed(const X: Variant; Y: Single); overload; begin end;
procedure Crossed(X: Single; const Y: Variant); overload; begin end;
procedure Lossy(const X: Variant; Y: Double); overload; begin end;
procedure Lossy(X: Currency; const Y: Variant); overload; begin end;
procedure Single1(const X: Variant); overload; begin end;
procedure Single1(X: Single); overload; begin end;

var
  S: Single;
  D: Double;
  E: Extended;
  C: Currency;
  P: TPlain;
begin
  S := 1;
  D := 2;
  E := 3;
  C := 4;
  Crossed(D, D);
  Crossed(S, S);
  Crossed(E, C);
  Crossed(D, S);
  Crossed(S, D);
  Lossy(C, D);
  Single1(P);
end.

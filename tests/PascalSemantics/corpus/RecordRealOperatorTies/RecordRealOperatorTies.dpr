program RecordRealOperatorTies;

{ A record's class operators Implicit to reals and integers that rank alike for a real, as dcc64 37.0 reports them
  (TO-DO-PAS "Native Pascal: A Record's Implicit Operators to Single and Extended Given to a Double"): a Currency or a
  Comp beside another real for a Currency or a Comp, Currency beside Comp for any real, and Int64 beside UInt64 for a
  Currency or a Comp, E2010; Abs and Sqr of one E2008, the real functions E2250, a typecast E2089. }

{$APPTYPE CONSOLE}

type
  TSC = record
    class operator Implicit(const A: TSC): Single;
    class operator Implicit(const A: TSC): Currency;
  end;
  TEK = record
    class operator Implicit(const A: TEK): Extended;
    class operator Implicit(const A: TEK): Comp;
  end;
  TCK = record
    class operator Implicit(const A: TCK): Currency;
    class operator Implicit(const A: TCK): Comp;
  end;
  TSEK = record
    class operator Implicit(const A: TSEK): Single;
    class operator Implicit(const A: TSEK): Comp;
    class operator Implicit(const A: TSEK): Extended;
  end;
  TR48C = record
    class operator Implicit(const A: TR48C): Real48;
    class operator Implicit(const A: TR48C): Currency;
  end;
  TQL = record
    class operator Implicit(const A: TQL): UInt64;
    class operator Implicit(const A: TQL): Int64;
  end;

class operator TSC.Implicit(const A: TSC): Single; begin Result := 1.5; end;
class operator TSC.Implicit(const A: TSC): Currency; begin Result := 4.5; end;
class operator TEK.Implicit(const A: TEK): Extended; begin Result := 2.5; end;
class operator TEK.Implicit(const A: TEK): Comp; begin Result := 5; end;
class operator TCK.Implicit(const A: TCK): Currency; begin Result := 4.5; end;
class operator TCK.Implicit(const A: TCK): Comp; begin Result := 5; end;
class operator TSEK.Implicit(const A: TSEK): Single; begin Result := 1.5; end;
class operator TSEK.Implicit(const A: TSEK): Comp; begin Result := 5; end;
class operator TSEK.Implicit(const A: TSEK): Extended; begin Result := 2.5; end;
class operator TR48C.Implicit(const A: TR48C): Real48; begin Result := 6.5; end;
class operator TR48C.Implicit(const A: TR48C): Currency; begin Result := 4.5; end;
class operator TQL.Implicit(const A: TQL): UInt64; begin Result := 10; end;
class operator TQL.Implicit(const A: TQL): Int64; begin Result := 8; end;

var
  S: Single; D: Double; E: Extended; C: Currency; K: Comp;
  sc: TSC; ek: TEK; ck: TCK; sek: TSEK; r48c: TR48C; ql: TQL;
begin
  K := sc;
  C := ek;
  S := ck;
  D := ck;
  E := ck;
  C := sek;
  K := r48c;
  C := ql;
  K := ql;
  D := Abs(ck);
  D := Sqr(ck);
  D := Sqrt(ck);
  D := Frac(ck);
  D := Double(ck);
  C := Currency(sek);
  WriteLn(S, D, E, C, K);
end.

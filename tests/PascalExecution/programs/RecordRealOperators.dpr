program RecordRealOperators;

{ A record's class operators Implicit to reals and integers, given to a real, as dcc64 37.0 chooses among them (TO-DO-PAS
  "Native Pascal: A Record's Implicit Operators to Single and Extended Given to a Double"): to a Single, a Real48, a
  Double or an Extended the type itself, then a smaller one of those four (the largest first: Extended is larger than
  Double), then an integer of 4 bytes at most, then a larger one of the four (the largest first), then a Currency or a
  Comp, then an Int64; to a Currency an integer of 4 bytes at most, then the other reals, the largest first, then an Int64;
  to a Comp an Int64, then an integer of 4 bytes at most, then the other reals. Assignments, Abs, Sqr, Sqrt, Int and Frac,
  arguments and typecasts alike. Each operator's result tells it: Single 1.5, Extended 2.5, Double 3.5, Currency 4.5,
  Comp 5, Real48 6.5, Integer 7, Int64 8, Cardinal 9. }

{$APPTYPE CONSOLE}

type
  TSE = record
    class operator Implicit(const A: TSE): Single;
    class operator Implicit(const A: TSE): Extended;
  end;
  TES = record
    class operator Implicit(const A: TES): Extended;
    class operator Implicit(const A: TES): Single;
  end;
  TSD = record
    class operator Implicit(const A: TSD): Single;
    class operator Implicit(const A: TSD): Double;
  end;
  TDE = record
    class operator Implicit(const A: TDE): Double;
    class operator Implicit(const A: TDE): Extended;
  end;
  TSDE = record
    class operator Implicit(const A: TSDE): Single;
    class operator Implicit(const A: TSDE): Double;
    class operator Implicit(const A: TSDE): Extended;
  end;
  TR48S = record
    class operator Implicit(const A: TR48S): Real48;
    class operator Implicit(const A: TR48S): Single;
  end;
  TR48E = record
    class operator Implicit(const A: TR48E): Real48;
    class operator Implicit(const A: TR48E): Extended;
  end;
  TSC = record
    class operator Implicit(const A: TSC): Single;
    class operator Implicit(const A: TSC): Currency;
  end;
  TEK = record
    class operator Implicit(const A: TEK): Extended;
    class operator Implicit(const A: TEK): Comp;
  end;
  TSI = record
    class operator Implicit(const A: TSI): Single;
    class operator Implicit(const A: TSI): Integer;
  end;
  TDI = record
    class operator Implicit(const A: TDI): Double;
    class operator Implicit(const A: TDI): Integer;
  end;
  TEI = record
    class operator Implicit(const A: TEI): Extended;
    class operator Implicit(const A: TEI): Integer;
  end;
  TIC = record
    class operator Implicit(const A: TIC): Integer;
    class operator Implicit(const A: TIC): Currency;
  end;
  TSL = record
    class operator Implicit(const A: TSL): Single;
    class operator Implicit(const A: TSL): Int64;
  end;
  TEL = record
    class operator Implicit(const A: TEL): Extended;
    class operator Implicit(const A: TEL): Int64;
  end;
  TCL = record
    class operator Implicit(const A: TCL): Currency;
    class operator Implicit(const A: TCL): Int64;
  end;
  TIL = record
    class operator Implicit(const A: TIL): Integer;
    class operator Implicit(const A: TIL): Int64;
  end;
  TUL = record
    class operator Implicit(const A: TUL): Cardinal;
    class operator Implicit(const A: TUL): Int64;
  end;

class operator TSE.Implicit(const A: TSE): Single; begin Result := 1.5; end;
class operator TSE.Implicit(const A: TSE): Extended; begin Result := 2.5; end;
class operator TES.Implicit(const A: TES): Extended; begin Result := 2.5; end;
class operator TES.Implicit(const A: TES): Single; begin Result := 1.5; end;
class operator TSD.Implicit(const A: TSD): Single; begin Result := 1.5; end;
class operator TSD.Implicit(const A: TSD): Double; begin Result := 3.5; end;
class operator TDE.Implicit(const A: TDE): Double; begin Result := 3.5; end;
class operator TDE.Implicit(const A: TDE): Extended; begin Result := 2.5; end;
class operator TSDE.Implicit(const A: TSDE): Single; begin Result := 1.5; end;
class operator TSDE.Implicit(const A: TSDE): Double; begin Result := 3.5; end;
class operator TSDE.Implicit(const A: TSDE): Extended; begin Result := 2.5; end;
class operator TR48S.Implicit(const A: TR48S): Real48; begin Result := 6.5; end;
class operator TR48S.Implicit(const A: TR48S): Single; begin Result := 1.5; end;
class operator TR48E.Implicit(const A: TR48E): Real48; begin Result := 6.5; end;
class operator TR48E.Implicit(const A: TR48E): Extended; begin Result := 2.5; end;
class operator TSC.Implicit(const A: TSC): Single; begin Result := 1.5; end;
class operator TSC.Implicit(const A: TSC): Currency; begin Result := 4.5; end;
class operator TEK.Implicit(const A: TEK): Extended; begin Result := 2.5; end;
class operator TEK.Implicit(const A: TEK): Comp; begin Result := 5; end;
class operator TSI.Implicit(const A: TSI): Single; begin Result := 1.5; end;
class operator TSI.Implicit(const A: TSI): Integer; begin Result := 7; end;
class operator TDI.Implicit(const A: TDI): Double; begin Result := 3.5; end;
class operator TDI.Implicit(const A: TDI): Integer; begin Result := 7; end;
class operator TEI.Implicit(const A: TEI): Extended; begin Result := 2.5; end;
class operator TEI.Implicit(const A: TEI): Integer; begin Result := 7; end;
class operator TIC.Implicit(const A: TIC): Integer; begin Result := 7; end;
class operator TIC.Implicit(const A: TIC): Currency; begin Result := 4.5; end;
class operator TSL.Implicit(const A: TSL): Single; begin Result := 1.5; end;
class operator TSL.Implicit(const A: TSL): Int64; begin Result := 8; end;
class operator TEL.Implicit(const A: TEL): Extended; begin Result := 2.5; end;
class operator TEL.Implicit(const A: TEL): Int64; begin Result := 8; end;
class operator TCL.Implicit(const A: TCL): Currency; begin Result := 4.5; end;
class operator TCL.Implicit(const A: TCL): Int64; begin Result := 8; end;
class operator TIL.Implicit(const A: TIL): Integer; begin Result := 7; end;
class operator TIL.Implicit(const A: TIL): Int64; begin Result := 8; end;
class operator TUL.Implicit(const A: TUL): Cardinal; begin Result := 9; end;
class operator TUL.Implicit(const A: TUL): Int64; begin Result := 8; end;

procedure GiveDouble(X: Double); begin WriteLn('Double argument ', X:0:1); end;
procedure GiveSingle(X: Single); begin WriteLn('Single argument ', X:0:1); end;
procedure GiveExtended(const X: Extended); begin WriteLn('Extended argument ', X:0:1); end;

var
  S: Single; D: Double; E: Extended; C: Currency; K: Comp; R: Real; R6: Real48;
  se: TSE; es: TES; sd: TSD; de: TDE; sde: TSDE; r48s: TR48S; r48e: TR48E; sc: TSC; ek: TEK;
  si: TSI; di: TDI; ei: TEI; ic: TIC; sl: TSL; el: TEL; cl: TCL; il: TIL; ul: TUL;
begin
  D := se; WriteLn('Single, Extended to Double ', D:0:1);
  R := se; WriteLn('Single, Extended to Real ', R:0:1);
  D := es; WriteLn('Extended, Single to Double ', D:0:1);
  S := se; WriteLn('Single, Extended to Single ', S:0:1);
  E := se; WriteLn('Single, Extended to Extended ', E:0:1);
  C := se; WriteLn('Single, Extended to Currency ', C:0:1);
  K := se; WriteLn('Single, Extended to Comp ', K:0:1);
  E := sd; WriteLn('Single, Double to Extended ', E:0:1);
  C := sd; WriteLn('Single, Double to Currency ', C:0:1);
  S := de; WriteLn('Double, Extended to Single ', S:0:1);
  C := de; WriteLn('Double, Extended to Currency ', C:0:1);
  S := sde; WriteLn('Single, Double, Extended to Single ', S:0:1);
  D := sde; WriteLn('Single, Double, Extended to Double ', D:0:1);
  C := sde; WriteLn('Single, Double, Extended to Currency ', C:0:1);
  D := r48s; WriteLn('Real48, Single to Double ', D:0:1);
  D := r48e; WriteLn('Real48, Extended to Double ', D:0:1);
  S := r48e; WriteLn('Real48, Extended to Single ', S:0:1);
  D := sc; WriteLn('Single, Currency to Double ', D:0:1);
  S := ek; WriteLn('Extended, Comp to Single ', S:0:1);
  C := si; WriteLn('Single, Integer to Currency ', C:0:1);
  E := si; WriteLn('Single, Integer to Extended ', E:0:1);
  S := di; WriteLn('Double, Integer to Single ', S:0:1);
  D := ei; WriteLn('Extended, Integer to Double ', D:0:1);
  D := ic; WriteLn('Integer, Currency to Double ', D:0:1);
  R6 := ic; WriteLn('Integer, Currency to Real48 ', R6:0:1);
  K := ic; WriteLn('Integer, Currency to Comp ', K:0:1);
  D := sl; WriteLn('Single, Int64 to Double ', D:0:1);
  C := sl; WriteLn('Single, Int64 to Currency ', C:0:1);
  K := sl; WriteLn('Single, Int64 to Comp ', K:0:1);
  D := el; WriteLn('Extended, Int64 to Double ', D:0:1);
  D := cl; WriteLn('Currency, Int64 to Double ', D:0:1);
  K := cl; WriteLn('Currency, Int64 to Comp ', K:0:1);
  K := il; WriteLn('Integer, Int64 to Comp ', K:0:1);
  C := il; WriteLn('Integer, Int64 to Currency ', C:0:1);
  K := ul; WriteLn('Cardinal, Int64 to Comp ', K:0:1);
  C := ul; WriteLn('Cardinal, Int64 to Currency ', C:0:1);
  WriteLn('Abs of Single, Extended ', Abs(se):0:1);
  WriteLn('Sqr of Single, Extended ', Sqr(se):0:2);
  WriteLn('Sqrt of Single, Extended ', Sqrt(se):0:4);
  WriteLn('Int of Single, Extended ', Int(se):0:1);
  WriteLn('Frac of Single, Extended ', Frac(se):0:1);
  WriteLn('Abs of Double, Extended ', Abs(de):0:1);
  WriteLn('Sqrt of Double, Extended ', Sqrt(de):0:4);
  WriteLn('Abs of Single, Currency ', Abs(sc):0:1);
  WriteLn('Sqrt of Single, Currency ', Sqrt(sc):0:4);
  WriteLn('Abs of Single, Double, Extended ', Abs(sde):0:1);
  GiveDouble(se);
  GiveSingle(se);
  GiveExtended(se);
  GiveSingle(de);
  GiveExtended(sd);
  GiveDouble(sc);
  WriteLn('Double(se) ', Double(se):0:1);
  WriteLn('Single(se) ', Single(se):0:1);
  WriteLn('Currency(se) ', Currency(se):0:1);
  WriteLn('Single(de) ', Single(de):0:1);
end.

(* Output:
Single, Extended to Double 1.5
Single, Extended to Real 1.5
Extended, Single to Double 1.5
Single, Extended to Single 1.5
Single, Extended to Extended 2.5
Single, Extended to Currency 2.5
Single, Extended to Comp 2.0
Single, Double to Extended 3.5
Single, Double to Currency 3.5
Double, Extended to Single 2.5
Double, Extended to Currency 2.5
Single, Double, Extended to Single 1.5
Single, Double, Extended to Double 3.5
Single, Double, Extended to Currency 2.5
Real48, Single to Double 6.5
Real48, Extended to Double 6.5
Real48, Extended to Single 2.5
Single, Currency to Double 1.5
Extended, Comp to Single 2.5
Single, Integer to Currency 7.0
Single, Integer to Extended 1.5
Double, Integer to Single 7.0
Extended, Integer to Double 7.0
Integer, Currency to Double 7.0
Integer, Currency to Real48 7.0
Integer, Currency to Comp 7.0
Single, Int64 to Double 1.5
Single, Int64 to Currency 1.5
Single, Int64 to Comp 8.0
Extended, Int64 to Double 2.5
Currency, Int64 to Double 4.5
Currency, Int64 to Comp 8.0
Integer, Int64 to Comp 8.0
Integer, Int64 to Currency 7.0
Cardinal, Int64 to Comp 8.0
Cardinal, Int64 to Currency 9.0
Abs of Single, Extended 1.5
Sqr of Single, Extended 2.25
Sqrt of Single, Extended 1.2247
Int of Single, Extended 1.0
Frac of Single, Extended 0.5
Abs of Double, Extended 3.5
Sqrt of Double, Extended 1.8708
Abs of Single, Currency 1.5
Sqrt of Single, Currency 1.2247
Abs of Single, Double, Extended 3.5
Double argument 1.5
Single argument 1.5
Extended argument 2.5
Single argument 2.5
Extended argument 3.5
Double argument 1.5
Double(se) 1.5
Single(se) 1.5
Currency(se) 2.5
Single(de) 2.5
*)

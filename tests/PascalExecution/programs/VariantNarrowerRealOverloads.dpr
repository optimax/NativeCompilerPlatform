program VariantNarrowerRealOverloads;

{ Overloads of a Variant and a real, as dcc64 37.0 chooses between them (TO-DO-PAS "Native Pascal: Overloads of a Variant
  and a Narrower Real"): a real the real overload would lose values of takes the Variant one (one of Single, Real48,
  Double and Extended given to a smaller one, an Extended to a Double too, any given to a Currency or a Comp, a Currency or
  a Comp given to another real, a real constant to anything but an Extended); a real widened, an integer of 4 bytes at
  most and an integer constant the real one. So do a record's class operators Implicit from a Variant and from a real,
  and a real that loses values ranks after a record's operator that takes it as it is, and a real widened before one
  that loses values (a Single given to a Real48 before a Currency or a Comp). }

{$APPTYPE CONSOLE}

type
  TRD = record
    X: Double;
    class operator Implicit(const A: Double): TRD;
  end;
  TRVS = record
    X: Integer;
    class operator Implicit(const A: Variant): TRVS;
    class operator Implicit(const A: Single): TRVS;
  end;
  TRVE = record
    X: Integer;
    class operator Implicit(const A: Variant): TRVE;
    class operator Implicit(const A: Extended): TRVE;
  end;

class operator TRD.Implicit(const A: Double): TRD; begin Result.X := A; end;
class operator TRVS.Implicit(const A: Variant): TRVS; begin Result.X := 1; end;
class operator TRVS.Implicit(const A: Single): TRVS; begin Result.X := 2; end;
class operator TRVE.Implicit(const A: Variant): TRVE; begin Result.X := 1; end;
class operator TRVE.Implicit(const A: Extended): TRVE; begin Result.X := 3; end;

procedure GiveSingle(const X: Variant); overload; begin Write(' Variant'); end;
procedure GiveSingle(X: Single); overload; begin Write(' Single'); end;
procedure GiveReal48(const X: Variant); overload; begin Write(' Variant'); end;
procedure GiveReal48(X: Real48); overload; begin Write(' Real48'); end;
procedure GiveDouble(const X: Variant); overload; begin Write(' Variant'); end;
procedure GiveDouble(X: Double); overload; begin Write(' Double'); end;
procedure GiveExtended(const X: Variant); overload; begin Write(' Variant'); end;
procedure GiveExtended(X: Extended); overload; begin Write(' Extended'); end;
procedure GiveCurrency(const X: Variant); overload; begin Write(' Variant'); end;
procedure GiveCurrency(X: Currency); overload; begin Write(' Currency'); end;
procedure GiveComp(const X: Variant); overload; begin Write(' Variant'); end;
procedure GiveComp(X: Comp); overload; begin Write(' Comp'); end;
procedure GiveReal48OrCurrency(X: Real48); overload; begin Write(' Real48'); end;
procedure GiveReal48OrCurrency(X: Currency); overload; begin Write(' Currency'); end;
procedure GiveReal48OrComp(X: Real48); overload; begin Write(' Real48'); end;
procedure GiveReal48OrComp(X: Comp); overload; begin Write(' Comp'); end;
procedure GiveSingleOrRecord(X: Single); overload; begin Write(' Single'); end;
procedure GiveSingleOrRecord(const X: TRD); overload; begin Write(' TRD'); end;
procedure GiveThree(const X: Variant); overload; begin Write(' Variant'); end;
procedure GiveThree(X: Single); overload; begin Write(' Single'); end;
procedure GiveThree(X: Integer); overload; begin Write(' Integer'); end;
procedure GivePair(const X: Variant; Y: Integer); overload; begin Write(' Variant, Integer'); end;
procedure GivePair(X: Single; Y: Byte); overload; begin Write(' Single, Byte'); end;
procedure GiveCrossed(const X: Variant; Y: Single); overload; begin Write(' Variant, Single'); end;
procedure GiveCrossed(X: Single; Y: Variant); overload; begin Write(' Single, Variant'); end;

var
  S: Single;
  R6: Real48;
  D: Double;
  E: Extended;
  C: Currency;
  K: Comp;
  I: Integer;
  W: Cardinal;
  B: Byte;
  rvs: TRVS;
  rve: TRVE;
begin
  S := 1; R6 := 2; D := 3; E := 4; C := 5; K := 6; I := 7; W := 8; B := 9;
  Write('Single:');
  GiveSingle(S); GiveReal48(S); GiveDouble(S); GiveExtended(S); GiveCurrency(S); GiveComp(S);
  WriteLn;
  Write('Real48:');
  GiveSingle(R6); GiveReal48(R6); GiveDouble(R6); GiveExtended(R6); GiveCurrency(R6); GiveComp(R6);
  WriteLn;
  Write('Double:');
  GiveSingle(D); GiveReal48(D); GiveDouble(D); GiveExtended(D); GiveCurrency(D); GiveComp(D);
  WriteLn;
  Write('Extended:');
  GiveSingle(E); GiveReal48(E); GiveDouble(E); GiveExtended(E); GiveCurrency(E); GiveComp(E);
  WriteLn;
  Write('Currency:');
  GiveSingle(C); GiveReal48(C); GiveDouble(C); GiveExtended(C); GiveCurrency(C); GiveComp(C);
  WriteLn;
  Write('Comp:');
  GiveSingle(K); GiveReal48(K); GiveDouble(K); GiveExtended(K); GiveCurrency(K); GiveComp(K);
  WriteLn;
  Write('Integer:');
  GiveSingle(I); GiveReal48(I); GiveDouble(I); GiveExtended(I); GiveCurrency(I); GiveComp(I);
  WriteLn;
  Write('Cardinal:');
  GiveSingle(W); GiveReal48(W); GiveDouble(W); GiveExtended(W); GiveCurrency(W); GiveComp(W);
  WriteLn;
  Write('Byte:');
  GiveSingle(B); GiveReal48(B); GiveDouble(B); GiveExtended(B); GiveCurrency(B); GiveComp(B);
  WriteLn;
  Write('1.5:');
  GiveSingle(1.5); GiveReal48(1.5); GiveDouble(1.5); GiveExtended(1.5); GiveCurrency(1.5); GiveComp(1.5);
  WriteLn;
  Write('5:');
  GiveSingle(5); GiveReal48(5); GiveDouble(5); GiveExtended(5); GiveCurrency(5); GiveComp(5);
  WriteLn;
  Write('1e100:');
  GiveSingle(1e100); GiveReal48(1e100); GiveDouble(1e100); GiveExtended(1e100); GiveCurrency(1e100); GiveComp(1e100);
  WriteLn;
  Write('3000000000:');
  GiveSingle(3000000000); GiveReal48(3000000000); GiveDouble(3000000000); GiveExtended(3000000000); GiveCurrency(3000000000); GiveComp(3000000000);
  WriteLn;
  Write('Pi:');
  GiveSingle(Pi); GiveReal48(Pi); GiveDouble(Pi); GiveExtended(Pi); GiveCurrency(Pi); GiveComp(Pi);
  WriteLn;
  Write('Single to Real48 or Currency, to Real48 or Comp:'); GiveReal48OrCurrency(S); GiveReal48OrComp(S); WriteLn;
  Write('Single or an operator from Double:'); GiveSingleOrRecord(D); GiveSingleOrRecord(E); GiveSingleOrRecord(S); GiveSingleOrRecord(C); WriteLn;
  Write('Variant, Single or Integer:'); GiveThree(D); GiveThree(S); GiveThree(I); GiveThree(E); GiveThree(C); WriteLn;
  Write('Two parameters:'); GivePair(D, I); GivePair(D, B); GivePair(S, B); GiveCrossed(D, S); WriteLn;
  Write('Operators from Variant and Single:'); rvs := D; Write(' ', rvs.X); rvs := S; Write(' ', rvs.X); rvs := E; Write(' ', rvs.X); rvs := I; Write(' ', rvs.X); WriteLn;
  Write('Operators from Variant and Extended:'); rve := D; Write(' ', rve.X); rve := C; Write(' ', rve.X); rve := S; Write(' ', rve.X); WriteLn;
end.

(* Output:
Single: Single Real48 Double Extended Variant Variant
Real48: Variant Real48 Double Extended Variant Variant
Double: Variant Variant Double Extended Variant Variant
Extended: Variant Variant Variant Extended Variant Variant
Currency: Variant Variant Variant Variant Currency Variant
Comp: Variant Variant Variant Variant Variant Comp
Integer: Single Real48 Double Extended Currency Comp
Cardinal: Single Real48 Double Extended Currency Comp
Byte: Single Real48 Double Extended Currency Comp
1.5: Variant Variant Variant Extended Variant Variant
5: Single Real48 Double Extended Currency Comp
1e100: Variant Variant Variant Extended Variant Variant
3000000000: Single Real48 Double Extended Currency Comp
Pi: Variant Variant Variant Extended Variant Variant
Single to Real48 or Currency, to Real48 or Comp: Real48 Real48
Single or an operator from Double: TRD Single Single Single
Variant, Single or Integer: Variant Single Integer Variant Variant
Two parameters: Variant, Integer Variant, Integer Single, Byte Variant, Single
Operators from Variant and Single: 1 2 1 2
Operators from Variant and Extended: 3 1 3
*)

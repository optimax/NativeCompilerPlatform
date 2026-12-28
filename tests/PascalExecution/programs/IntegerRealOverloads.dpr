program IntegerRealOverloads;

{ An integer or a real given to overloads of two reals, as dcc64 37.0 chooses between them (TO-DO-PAS "Native Pascal:
  An Integer Given to Single and Double Overloads"): an integer of 4 bytes at most, and an integer constant, takes
  the smallest of Single, Real48, Double and Extended, as a real widened does (a Single given to overloads of Real48
  and Double takes the Real48); an Int64, a UInt64, a Currency, a Comp, a Variant and a real narrowed, which lose
  values, take the largest; an Int64 a Comp, which it loses no values to; a real constant an Extended, else the
  largest. The calls dcc64 reports E2251 for are left out (the corpus' RealLossyOverloadAmbiguity has them). }

{$APPTYPE CONSOLE}

procedure GiveSingleDouble(X: Single); overload; begin Write(' Single'); end;
procedure GiveSingleDouble(X: Double); overload; begin Write(' Double'); end;
procedure GiveSingleReal48(X: Single); overload; begin Write(' Single'); end;
procedure GiveSingleReal48(X: Real48); overload; begin Write(' Real48'); end;
procedure GiveReal48Double(X: Real48); overload; begin Write(' Real48'); end;
procedure GiveReal48Double(X: Double); overload; begin Write(' Double'); end;
procedure GiveDoubleExtended(X: Double); overload; begin Write(' Double'); end;
procedure GiveDoubleExtended(X: Extended); overload; begin Write(' Extended'); end;
procedure GiveSingleExtended(X: Single); overload; begin Write(' Single'); end;
procedure GiveSingleExtended(X: Extended); overload; begin Write(' Extended'); end;
procedure GiveReal48Extended(X: Real48); overload; begin Write(' Real48'); end;
procedure GiveReal48Extended(X: Extended); overload; begin Write(' Extended'); end;
procedure GiveSingleComp(X: Single); overload; begin Write(' Single'); end;
procedure GiveSingleComp(X: Comp); overload; begin Write(' Comp'); end;
procedure GiveDoubleComp(X: Double); overload; begin Write(' Double'); end;
procedure GiveDoubleComp(X: Comp); overload; begin Write(' Comp'); end;

var
  vShortInt: ShortInt;
  vByte: Byte;
  vSmallInt: SmallInt;
  vWord: Word;
  vInteger: Integer;
  vCardinal: Cardinal;
  vInt64: Int64;
  vUInt64: UInt64;
  vSingle: Single;
  vReal48: Real48;
  vDouble: Double;
  vExtended: Extended;
  vCurrency: Currency;
  vComp: Comp;
  vVariant: Variant;
begin
  vShortInt := 1;
  vByte := 1;
  vSmallInt := 1;
  vWord := 1;
  vInteger := 1;
  vCardinal := 1;
  vInt64 := 1;
  vUInt64 := 1;
  vSingle := 1;
  vReal48 := 1;
  vDouble := 1;
  vExtended := 1;
  vCurrency := 1;
  vComp := 1;
  vVariant := 1;
  Write('vShortInt:');
  GiveSingleDouble(vShortInt);
  GiveSingleReal48(vShortInt);
  GiveReal48Double(vShortInt);
  GiveDoubleExtended(vShortInt);
  GiveSingleExtended(vShortInt);
  GiveReal48Extended(vShortInt);
  Write(' -');
  Write(' -');
  WriteLn;
  Write('vByte:');
  GiveSingleDouble(vByte);
  GiveSingleReal48(vByte);
  GiveReal48Double(vByte);
  GiveDoubleExtended(vByte);
  GiveSingleExtended(vByte);
  GiveReal48Extended(vByte);
  Write(' -');
  Write(' -');
  WriteLn;
  Write('vSmallInt:');
  GiveSingleDouble(vSmallInt);
  GiveSingleReal48(vSmallInt);
  GiveReal48Double(vSmallInt);
  GiveDoubleExtended(vSmallInt);
  GiveSingleExtended(vSmallInt);
  GiveReal48Extended(vSmallInt);
  Write(' -');
  Write(' -');
  WriteLn;
  Write('vWord:');
  GiveSingleDouble(vWord);
  GiveSingleReal48(vWord);
  GiveReal48Double(vWord);
  GiveDoubleExtended(vWord);
  GiveSingleExtended(vWord);
  GiveReal48Extended(vWord);
  Write(' -');
  Write(' -');
  WriteLn;
  Write('vInteger:');
  GiveSingleDouble(vInteger);
  GiveSingleReal48(vInteger);
  GiveReal48Double(vInteger);
  GiveDoubleExtended(vInteger);
  GiveSingleExtended(vInteger);
  GiveReal48Extended(vInteger);
  Write(' -');
  Write(' -');
  WriteLn;
  Write('vCardinal:');
  GiveSingleDouble(vCardinal);
  GiveSingleReal48(vCardinal);
  GiveReal48Double(vCardinal);
  GiveDoubleExtended(vCardinal);
  GiveSingleExtended(vCardinal);
  GiveReal48Extended(vCardinal);
  Write(' -');
  Write(' -');
  WriteLn;
  Write('vInt64:');
  GiveSingleDouble(vInt64);
  GiveSingleReal48(vInt64);
  GiveReal48Double(vInt64);
  GiveDoubleExtended(vInt64);
  GiveSingleExtended(vInt64);
  GiveReal48Extended(vInt64);
  GiveSingleComp(vInt64);
  GiveDoubleComp(vInt64);
  WriteLn;
  Write('vUInt64:');
  GiveSingleDouble(vUInt64);
  GiveSingleReal48(vUInt64);
  GiveReal48Double(vUInt64);
  GiveDoubleExtended(vUInt64);
  GiveSingleExtended(vUInt64);
  GiveReal48Extended(vUInt64);
  GiveSingleComp(vUInt64);
  GiveDoubleComp(vUInt64);
  WriteLn;
  Write('vSingle:');
  GiveSingleDouble(vSingle);
  GiveSingleReal48(vSingle);
  GiveReal48Double(vSingle);
  GiveDoubleExtended(vSingle);
  GiveSingleExtended(vSingle);
  GiveReal48Extended(vSingle);
  GiveSingleComp(vSingle);
  GiveDoubleComp(vSingle);
  WriteLn;
  Write('vReal48:');
  GiveSingleDouble(vReal48);
  GiveSingleReal48(vReal48);
  GiveReal48Double(vReal48);
  GiveDoubleExtended(vReal48);
  GiveSingleExtended(vReal48);
  GiveReal48Extended(vReal48);
  Write(' -');
  GiveDoubleComp(vReal48);
  WriteLn;
  Write('vDouble:');
  GiveSingleDouble(vDouble);
  GiveSingleReal48(vDouble);
  GiveReal48Double(vDouble);
  GiveDoubleExtended(vDouble);
  GiveSingleExtended(vDouble);
  GiveReal48Extended(vDouble);
  Write(' -');
  GiveDoubleComp(vDouble);
  WriteLn;
  Write('vExtended:');
  GiveSingleDouble(vExtended);
  GiveSingleReal48(vExtended);
  GiveReal48Double(vExtended);
  GiveDoubleExtended(vExtended);
  GiveSingleExtended(vExtended);
  GiveReal48Extended(vExtended);
  Write(' -');
  Write(' -');
  WriteLn;
  Write('vCurrency:');
  GiveSingleDouble(vCurrency);
  GiveSingleReal48(vCurrency);
  GiveReal48Double(vCurrency);
  GiveDoubleExtended(vCurrency);
  GiveSingleExtended(vCurrency);
  GiveReal48Extended(vCurrency);
  Write(' -');
  Write(' -');
  WriteLn;
  Write('vComp:');
  GiveSingleDouble(vComp);
  GiveSingleReal48(vComp);
  GiveReal48Double(vComp);
  GiveDoubleExtended(vComp);
  GiveSingleExtended(vComp);
  GiveReal48Extended(vComp);
  GiveSingleComp(vComp);
  GiveDoubleComp(vComp);
  WriteLn;
  Write('vVariant:');
  GiveSingleDouble(vVariant);
  GiveSingleReal48(vVariant);
  GiveReal48Double(vVariant);
  GiveDoubleExtended(vVariant);
  GiveSingleExtended(vVariant);
  GiveReal48Extended(vVariant);
  Write(' -');
  Write(' -');
  WriteLn;
  Write('5:');
  GiveSingleDouble(5);
  GiveSingleReal48(5);
  GiveReal48Double(5);
  GiveDoubleExtended(5);
  GiveSingleExtended(5);
  GiveReal48Extended(5);
  Write(' -');
  Write(' -');
  WriteLn;
  Write('100000:');
  GiveSingleDouble(100000);
  GiveSingleReal48(100000);
  GiveReal48Double(100000);
  GiveDoubleExtended(100000);
  GiveSingleExtended(100000);
  GiveReal48Extended(100000);
  Write(' -');
  Write(' -');
  WriteLn;
  Write('Byte(5):');
  GiveSingleDouble(Byte(5));
  GiveSingleReal48(Byte(5));
  GiveReal48Double(Byte(5));
  GiveDoubleExtended(Byte(5));
  GiveSingleExtended(Byte(5));
  GiveReal48Extended(Byte(5));
  Write(' -');
  Write(' -');
  WriteLn;
  Write('5000000000:');
  GiveSingleDouble(5000000000);
  GiveSingleReal48(5000000000);
  GiveReal48Double(5000000000);
  GiveDoubleExtended(5000000000);
  GiveSingleExtended(5000000000);
  GiveReal48Extended(5000000000);
  GiveSingleComp(5000000000);
  GiveDoubleComp(5000000000);
  WriteLn;
  Write('1.5:');
  GiveSingleDouble(1.5);
  GiveSingleReal48(1.5);
  GiveReal48Double(1.5);
  GiveDoubleExtended(1.5);
  GiveSingleExtended(1.5);
  GiveReal48Extended(1.5);
  Write(' -');
  Write(' -');
  WriteLn;
end.

(* Output:
vShortInt: Single Single Real48 Double Single Real48 - -
vByte: Single Single Real48 Double Single Real48 - -
vSmallInt: Single Single Real48 Double Single Real48 - -
vWord: Single Single Real48 Double Single Real48 - -
vInteger: Single Single Real48 Double Single Real48 - -
vCardinal: Single Single Real48 Double Single Real48 - -
vInt64: Double Real48 Double Extended Extended Extended Comp Comp
vUInt64: Double Real48 Double Extended Extended Extended Comp Comp
vSingle: Single Single Real48 Double Single Real48 Single Double
vReal48: Double Real48 Real48 Double Extended Real48 - Double
vDouble: Double Real48 Double Double Extended Extended - Double
vExtended: Double Real48 Double Extended Extended Extended - -
vCurrency: Double Real48 Double Extended Extended Extended - -
vComp: Double Real48 Double Extended Extended Extended Comp Comp
vVariant: Double Real48 Double Extended Extended Extended - -
5: Single Single Real48 Double Single Real48 - -
100000: Single Single Real48 Double Single Real48 - -
Byte(5): Single Single Real48 Double Single Real48 - -
5000000000: Double Real48 Double Extended Extended Extended Comp Comp
1.5: Double Real48 Double Extended Extended Extended - -
*)

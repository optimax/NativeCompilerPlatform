program OperatorRankingErrors;
{ Records' class operators Implicit among overloads where dcc64 37.0 ranks neither (E2251), Ord of a record that no
  operator converts to a ShortInt (E2008), and integer constants beyond an operator's parameter (W1012), at dcc64's lines
  (TO-DO-PAS "Native Pascal: Operators Ranked Beside Standard Conversions"). }

{$APPTYPE CONSOLE}

type
  TDoubleExtended = record class operator Implicit(A: TDoubleExtended): Double; class operator Implicit(A: TDoubleExtended): Extended; end;
  TSingleCurrency = record class operator Implicit(A: TSingleCurrency): Single; class operator Implicit(A: TSingleCurrency): Currency; end;
  TCharAnsiChar = record class operator Implicit(A: TCharAnsiChar): Char; class operator Implicit(A: TCharAnsiChar): AnsiChar; end;
  TIntegerVariant = record class operator Implicit(A: TIntegerVariant): Integer; class operator Implicit(A: TIntegerVariant): Variant; end;
  TRawAnsi = record class operator Implicit(A: TRawAnsi): RawByteString; class operator Implicit(A: TRawAnsi): AnsiString; end;
  TPCharShort = record class operator Implicit(A: TPCharShort): PChar; class operator Implicit(A: TPCharShort): ShortString; end;
  TIntegerChar = record class operator Implicit(A: TIntegerChar): Integer; class operator Implicit(A: TIntegerChar): Char; end;
  TToChar = record class operator Implicit(A: TToChar): Char; end;
  TToBoolean = record class operator Implicit(A: TToBoolean): Boolean; end;
  TToDouble = record class operator Implicit(A: TToDouble): Double; end;
  TToString = record class operator Implicit(A: TToString): string; end;
  TFromCardinal = record class operator Implicit(X: Cardinal): TFromCardinal; end;
  TFromByte = record class operator Implicit(X: Byte): TFromByte; end;

class operator TDoubleExtended.Implicit(A: TDoubleExtended): Double; begin Result := 1; end;
class operator TDoubleExtended.Implicit(A: TDoubleExtended): Extended; begin Result := 2; end;
class operator TSingleCurrency.Implicit(A: TSingleCurrency): Single; begin Result := 1; end;
class operator TSingleCurrency.Implicit(A: TSingleCurrency): Currency; begin Result := 2; end;
class operator TCharAnsiChar.Implicit(A: TCharAnsiChar): Char; begin Result := 'c'; end;
class operator TCharAnsiChar.Implicit(A: TCharAnsiChar): AnsiChar; begin Result := 'a'; end;
class operator TIntegerVariant.Implicit(A: TIntegerVariant): Integer; begin Result := 1; end;
class operator TIntegerVariant.Implicit(A: TIntegerVariant): Variant; begin Result := 2; end;
class operator TRawAnsi.Implicit(A: TRawAnsi): RawByteString; begin Result := 'r'; end;
class operator TRawAnsi.Implicit(A: TRawAnsi): AnsiString; begin Result := 'a'; end;
class operator TPCharShort.Implicit(A: TPCharShort): PChar; begin Result := nil; end;
class operator TPCharShort.Implicit(A: TPCharShort): ShortString; begin Result := 's'; end;
class operator TIntegerChar.Implicit(A: TIntegerChar): Integer; begin Result := 1; end;
class operator TIntegerChar.Implicit(A: TIntegerChar): Char; begin Result := 'c'; end;
class operator TToChar.Implicit(A: TToChar): Char; begin Result := 'c'; end;
class operator TToBoolean.Implicit(A: TToBoolean): Boolean; begin Result := True; end;
class operator TToDouble.Implicit(A: TToDouble): Double; begin Result := 1; end;
class operator TToString.Implicit(A: TToString): string; begin Result := 's'; end;
class operator TFromCardinal.Implicit(X: Cardinal): TFromCardinal; begin end;
class operator TFromByte.Implicit(X: Byte): TFromByte; begin end;

procedure DoubleExtended(X: Double); overload; begin end;
procedure DoubleExtended(X: Extended); overload; begin end;
procedure SingleCurrency(X: Single); overload; begin end;
procedure SingleCurrency(X: Currency); overload; begin end;
procedure CharAnsiChar(X: Char); overload; begin end;
procedure CharAnsiChar(X: AnsiChar); overload; begin end;
procedure IntegerVariant(X: Integer); overload; begin end;
procedure IntegerVariant(X: Variant); overload; begin end;
procedure RawAnsi(X: RawByteString); overload; begin end;
procedure RawAnsi(X: AnsiString); overload; begin end;
procedure PCharShort(X: PChar); overload; begin end;
procedure PCharShort(X: ShortString); overload; begin end;
procedure IntegerChar(X: Integer); overload; begin end;
procedure IntegerChar(X: Char); overload; begin end;
procedure TakeCardinal(R: TFromCardinal); begin end;
procedure TakeByte(R: TFromByte); begin end;

var
  RC: TFromCardinal;
  RB: TFromByte;
begin
  DoubleExtended(Default(TDoubleExtended));
  SingleCurrency(Default(TSingleCurrency));
  CharAnsiChar(Default(TCharAnsiChar));
  IntegerVariant(Default(TIntegerVariant));
  RawAnsi(Default(TRawAnsi));
  PCharShort(Default(TPCharShort));
  IntegerChar(Default(TIntegerChar));
  WriteLn(Ord(Default(TToChar)));
  WriteLn(Ord(Default(TToBoolean)));
  WriteLn(Ord(Default(TToDouble)));
  WriteLn(Ord(Default(TToString)));
  RC := -1;
  RC := 4294967295;
  RC := 4294967296;
  TakeCardinal(-2);
  TakeCardinal(7);
  RB := 256;
  RB := 255;
  TakeByte(-1);
end.

program VariantNarrowerIntegerOverloads;

{ Overloads of a Variant and an integer, a real or a string, as dcc64 37.0 chooses between them (TO-DO-PAS "Native
  Pascal: Overloads of a Variant and a Narrower Integer or String"): a conversion that loses values ranks after a
  Variant, so the Variant overload takes an integer the integer overload would not hold (Integer to Byte, Word or
  Cardinal, ShortInt to Cardinal, Int64 to Integer or UInt64; but a signed integer of 4 bytes at most to a UInt64
  is held), an Int64 or a UInt64 given to a real but a Comp, a string, a WideString or a Char given to a byte
  string or a short string, and a byte string given to a short string; the other overload takes the rest (an integer
  of 4 bytes at most to any real, an AnsiChar to a short string). Of overloads of a string and a Char, a Variant takes
  the string one, a Variant converting to no character. }

{$APPTYPE CONSOLE}

procedure GiveShortInt(const X: Variant); overload; begin Write(' V'); end;
procedure GiveShortInt(X: ShortInt); overload; begin Write(' ShortInt'); end;
procedure GiveByte(const X: Variant); overload; begin Write(' V'); end;
procedure GiveByte(X: Byte); overload; begin Write(' Byte'); end;
procedure GiveSmallInt(const X: Variant); overload; begin Write(' V'); end;
procedure GiveSmallInt(X: SmallInt); overload; begin Write(' SmallInt'); end;
procedure GiveWord(const X: Variant); overload; begin Write(' V'); end;
procedure GiveWord(X: Word); overload; begin Write(' Word'); end;
procedure GiveInteger(const X: Variant); overload; begin Write(' V'); end;
procedure GiveInteger(X: Integer); overload; begin Write(' Integer'); end;
procedure GiveCardinal(const X: Variant); overload; begin Write(' V'); end;
procedure GiveCardinal(X: Cardinal); overload; begin Write(' Cardinal'); end;
procedure GiveInt64(const X: Variant); overload; begin Write(' V'); end;
procedure GiveInt64(X: Int64); overload; begin Write(' Int64'); end;
procedure GiveUInt64(const X: Variant); overload; begin Write(' V'); end;
procedure GiveUInt64(X: UInt64); overload; begin Write(' UInt64'); end;
procedure GiveSingle(const X: Variant); overload; begin Write(' V'); end;
procedure GiveSingle(X: Single); overload; begin Write(' Single'); end;
procedure GiveReal48(const X: Variant); overload; begin Write(' V'); end;
procedure GiveReal48(X: Real48); overload; begin Write(' Real48'); end;
procedure GiveDouble(const X: Variant); overload; begin Write(' V'); end;
procedure GiveDouble(X: Double); overload; begin Write(' Double'); end;
procedure GiveExtended(const X: Variant); overload; begin Write(' V'); end;
procedure GiveExtended(X: Extended); overload; begin Write(' Extended'); end;
procedure GiveCurrency(const X: Variant); overload; begin Write(' V'); end;
procedure GiveCurrency(X: Currency); overload; begin Write(' Currency'); end;
procedure GiveComp(const X: Variant); overload; begin Write(' V'); end;
procedure GiveComp(X: Comp); overload; begin Write(' Comp'); end;
procedure GiveStr(const X: Variant); overload; begin Write(' V'); end;
procedure GiveStr(X: string); overload; begin Write(' string'); end;
procedure GiveWideString(const X: Variant); overload; begin Write(' V'); end;
procedure GiveWideString(X: WideString); overload; begin Write(' WideString'); end;
procedure GiveAnsiString(const X: Variant); overload; begin Write(' V'); end;
procedure GiveAnsiString(X: AnsiString); overload; begin Write(' AnsiString'); end;
procedure GiveUTF8String(const X: Variant); overload; begin Write(' V'); end;
procedure GiveUTF8String(X: UTF8String); overload; begin Write(' UTF8String'); end;
procedure GiveRawByteString(const X: Variant); overload; begin Write(' V'); end;
procedure GiveRawByteString(X: RawByteString); overload; begin Write(' RawByteString'); end;
procedure GiveShortString(const X: Variant); overload; begin Write(' V'); end;
procedure GiveShortString(X: ShortString); overload; begin Write(' ShortString'); end;
procedure GiveStrOrChar(const X: string); overload; begin Write(' string'); end;
procedure GiveStrOrChar(X: Char); overload; begin Write(' Char'); end;

var
  vShortInt: ShortInt;
  vByte: Byte;
  vSmallInt: SmallInt;
  vWord: Word;
  vInteger: Integer;
  vCardinal: Cardinal;
  vInt64: Int64;
  vUInt64: UInt64;
  vStr: string;
  vWideString: WideString;
  vAnsiString: AnsiString;
  vUTF8String: UTF8String;
  vRawByteString: RawByteString;
  vShortString: ShortString;
  vChar: Char;
  vAnsiChar: AnsiChar;
  V: Variant;
begin
  vShortInt := 1;
  vByte := 1;
  vSmallInt := 1;
  vWord := 1;
  vInteger := 1;
  vCardinal := 1;
  vInt64 := 1;
  vUInt64 := 1;
  vStr := 'a';
  vWideString := 'a';
  vAnsiString := 'a';
  vUTF8String := 'a';
  vRawByteString := 'a';
  vShortString := 'a';
  vChar := 'a';
  vAnsiChar := 'a';
  V := 'x';
  Write('ShortInt:');
  GiveShortInt(vShortInt); GiveByte(vShortInt); GiveSmallInt(vShortInt); GiveWord(vShortInt); GiveInteger(vShortInt); GiveCardinal(vShortInt); GiveInt64(vShortInt);
  GiveUInt64(vShortInt); GiveSingle(vShortInt); GiveReal48(vShortInt); GiveDouble(vShortInt); GiveExtended(vShortInt); GiveCurrency(vShortInt); GiveComp(vShortInt);
  WriteLn;
  Write('Byte:');
  GiveShortInt(vByte); GiveByte(vByte); GiveSmallInt(vByte); GiveWord(vByte); GiveInteger(vByte); GiveCardinal(vByte); GiveInt64(vByte);
  GiveUInt64(vByte); GiveSingle(vByte); GiveReal48(vByte); GiveDouble(vByte); GiveExtended(vByte); GiveCurrency(vByte); GiveComp(vByte);
  WriteLn;
  Write('SmallInt:');
  GiveShortInt(vSmallInt); GiveByte(vSmallInt); GiveSmallInt(vSmallInt); GiveWord(vSmallInt); GiveInteger(vSmallInt); GiveCardinal(vSmallInt); GiveInt64(vSmallInt);
  GiveUInt64(vSmallInt); GiveSingle(vSmallInt); GiveReal48(vSmallInt); GiveDouble(vSmallInt); GiveExtended(vSmallInt); GiveCurrency(vSmallInt); GiveComp(vSmallInt);
  WriteLn;
  Write('Word:');
  GiveShortInt(vWord); GiveByte(vWord); GiveSmallInt(vWord); GiveWord(vWord); GiveInteger(vWord); GiveCardinal(vWord); GiveInt64(vWord);
  GiveUInt64(vWord); GiveSingle(vWord); GiveReal48(vWord); GiveDouble(vWord); GiveExtended(vWord); GiveCurrency(vWord); GiveComp(vWord);
  WriteLn;
  Write('Integer:');
  GiveShortInt(vInteger); GiveByte(vInteger); GiveSmallInt(vInteger); GiveWord(vInteger); GiveInteger(vInteger); GiveCardinal(vInteger); GiveInt64(vInteger);
  GiveUInt64(vInteger); GiveSingle(vInteger); GiveReal48(vInteger); GiveDouble(vInteger); GiveExtended(vInteger); GiveCurrency(vInteger); GiveComp(vInteger);
  WriteLn;
  Write('Cardinal:');
  GiveShortInt(vCardinal); GiveByte(vCardinal); GiveSmallInt(vCardinal); GiveWord(vCardinal); GiveInteger(vCardinal); GiveCardinal(vCardinal); GiveInt64(vCardinal);
  GiveUInt64(vCardinal); GiveSingle(vCardinal); GiveReal48(vCardinal); GiveDouble(vCardinal); GiveExtended(vCardinal); GiveCurrency(vCardinal); GiveComp(vCardinal);
  WriteLn;
  Write('Int64:');
  GiveShortInt(vInt64); GiveByte(vInt64); GiveSmallInt(vInt64); GiveWord(vInt64); GiveInteger(vInt64); GiveCardinal(vInt64); GiveInt64(vInt64);
  GiveUInt64(vInt64); GiveSingle(vInt64); GiveReal48(vInt64); GiveDouble(vInt64); GiveExtended(vInt64); GiveCurrency(vInt64); GiveComp(vInt64);
  WriteLn;
  Write('UInt64:');
  GiveShortInt(vUInt64); GiveByte(vUInt64); GiveSmallInt(vUInt64); GiveWord(vUInt64); GiveInteger(vUInt64); GiveCardinal(vUInt64); GiveInt64(vUInt64);
  GiveUInt64(vUInt64); GiveSingle(vUInt64); GiveReal48(vUInt64); GiveDouble(vUInt64); GiveExtended(vUInt64); GiveCurrency(vUInt64); GiveComp(vUInt64);
  WriteLn;
  Write('string:');
  GiveStr(vStr); GiveWideString(vStr); GiveAnsiString(vStr); GiveUTF8String(vStr); GiveRawByteString(vStr); GiveShortString(vStr);
  WriteLn;
  Write('WideString:');
  GiveStr(vWideString); GiveWideString(vWideString); GiveAnsiString(vWideString); GiveUTF8String(vWideString); GiveRawByteString(vWideString); GiveShortString(vWideString);
  WriteLn;
  Write('AnsiString:');
  GiveStr(vAnsiString); GiveWideString(vAnsiString); GiveAnsiString(vAnsiString); GiveUTF8String(vAnsiString); GiveRawByteString(vAnsiString); GiveShortString(vAnsiString);
  WriteLn;
  Write('UTF8String:');
  GiveStr(vUTF8String); GiveWideString(vUTF8String); GiveAnsiString(vUTF8String); GiveUTF8String(vUTF8String); GiveRawByteString(vUTF8String); GiveShortString(vUTF8String);
  WriteLn;
  Write('RawByteString:');
  GiveStr(vRawByteString); GiveWideString(vRawByteString); GiveAnsiString(vRawByteString); GiveUTF8String(vRawByteString); GiveRawByteString(vRawByteString); GiveShortString(vRawByteString);
  WriteLn;
  Write('ShortString:');
  GiveStr(vShortString); GiveWideString(vShortString); GiveAnsiString(vShortString); GiveUTF8String(vShortString); GiveRawByteString(vShortString); GiveShortString(vShortString);
  WriteLn;
  Write('Char:');
  GiveStr(vChar); GiveWideString(vChar); GiveAnsiString(vChar); GiveUTF8String(vChar); GiveRawByteString(vChar); GiveShortString(vChar);
  WriteLn;
  Write('AnsiChar:');
  GiveStr(vAnsiChar); GiveWideString(vAnsiChar); GiveAnsiString(vAnsiChar); GiveUTF8String(vAnsiChar); GiveRawByteString(vAnsiChar); GiveShortString(vAnsiChar);
  WriteLn;
  Write('Variant:');
  GiveStrOrChar(V);
  WriteLn;
end.

(* Output:
ShortInt: ShortInt V SmallInt V Integer V Int64 UInt64 Single Real48 Double Extended Currency Comp
Byte: V Byte SmallInt Word Integer Cardinal Int64 UInt64 Single Real48 Double Extended Currency Comp
SmallInt: V V SmallInt V Integer V Int64 UInt64 Single Real48 Double Extended Currency Comp
Word: V V V Word Integer Cardinal Int64 UInt64 Single Real48 Double Extended Currency Comp
Integer: V V V V Integer V Int64 UInt64 Single Real48 Double Extended Currency Comp
Cardinal: V V V V V Cardinal Int64 UInt64 Single Real48 Double Extended Currency Comp
Int64: V V V V V V Int64 V V V V V V Comp
UInt64: V V V V V V V UInt64 V V V V V Comp
string: string WideString V V V V
WideString: string WideString V V V V
AnsiString: string WideString AnsiString UTF8String RawByteString V
UTF8String: string WideString AnsiString UTF8String RawByteString V
RawByteString: string WideString AnsiString UTF8String RawByteString V
ShortString: string WideString AnsiString UTF8String RawByteString ShortString
Char: string WideString V V V V
AnsiChar: string WideString AnsiString UTF8String RawByteString ShortString
Variant: string
*)

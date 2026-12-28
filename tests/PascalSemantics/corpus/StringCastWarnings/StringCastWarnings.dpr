program StringCastWarnings;
{ W1057 and W1058 of assignments, arguments, joins and comparisons between the string types, characters,
  character pointers and arrays, and variants, at dcc64 37.0's lines (TO-DO-PAS "Native Pascal: Warnings W1057 and
  W1058"): one statement for each warning dcc64 gives and each kind of statement, each in a procedure of its own,
  from a probe of each pair of these types; a Variant beside a character pointer or an array of AnsiChar converted
  to a ShortString. }

{$APPTYPE CONSOLE}

type
  TA1251 = type AnsiString(1251);
  TS10 = string[10];
  TCharArray = array[0..3] of Char;
  TAnsiArray = array[0..3] of AnsiChar;


var
  V_string: string;
  V_AnsiString: AnsiString;
  V_UTF8String: UTF8String;
  V_RawByteString: RawByteString;
  V_ShortString: ShortString;
  V_WideString: WideString;
  V_TA1251: TA1251;
  V_TS10: TS10;
  V_Char: Char;
  V_AnsiChar: AnsiChar;
  V_PChar: PChar;
  V_PAnsiChar: PAnsiChar;
  V_Variant: Variant;
  V_TCharArray: TCharArray;
  V_TAnsiArray: TAnsiArray;
  B: Boolean;
  N: Integer;

procedure P1; begin V_string := V_AnsiString; end;
procedure P2; begin V_string := V_UTF8String; end;
procedure P3; begin V_string := V_RawByteString; end;
procedure P4; begin V_string := V_ShortString; end;
procedure P5; begin V_string := V_TA1251; end;
procedure P6; begin V_string := V_TS10; end;
procedure P7; begin V_string := V_AnsiChar; end;
procedure P8; begin V_string := V_PAnsiChar; end;
procedure P9; begin V_AnsiString := V_string; end;
procedure P10; begin V_AnsiString := V_UTF8String; end;
procedure P11; begin V_AnsiString := V_WideString; end;
procedure P12; begin V_AnsiString := V_TA1251; end;
procedure P13; begin V_AnsiString := V_Char; end;
procedure P14; begin V_AnsiString := V_PChar; end;
procedure P15; begin V_AnsiString := V_Variant; end;
procedure P16; begin V_UTF8String := V_string; end;
procedure P17; begin V_UTF8String := V_AnsiString; end;
procedure P18; begin V_UTF8String := V_WideString; end;
procedure P19; begin V_UTF8String := V_TA1251; end;
procedure P20; begin V_UTF8String := V_Char; end;
procedure P21; begin V_UTF8String := V_PChar; end;
procedure P22; begin V_UTF8String := V_Variant; end;
procedure P23; begin V_RawByteString := V_string; end;
procedure P24; begin V_RawByteString := V_WideString; end;
procedure P25; begin V_RawByteString := V_Char; end;
procedure P26; begin V_RawByteString := V_PChar; end;
procedure P27; begin V_RawByteString := V_Variant; end;
procedure P28; begin V_ShortString := V_string; end;
procedure P29; begin V_ShortString := V_WideString; end;
procedure P30; begin V_ShortString := V_Variant; end;
procedure P31; begin V_WideString := V_AnsiString; end;
procedure P32; begin V_WideString := V_UTF8String; end;
procedure P33; begin V_WideString := V_RawByteString; end;
procedure P34; begin V_WideString := V_ShortString; end;
procedure P35; begin V_WideString := V_TA1251; end;
procedure P36; begin V_WideString := V_TS10; end;
procedure P37; begin V_WideString := V_AnsiChar; end;
procedure P38; begin V_WideString := V_PAnsiChar; end;
procedure P39; begin V_TA1251 := V_string; end;
procedure P40; begin V_TA1251 := V_AnsiString; end;
procedure P41; begin V_TA1251 := V_UTF8String; end;
procedure P42; begin V_TA1251 := V_WideString; end;
procedure P43; begin V_TA1251 := V_Char; end;
procedure P44; begin V_TA1251 := V_PChar; end;
procedure P45; begin V_TA1251 := V_Variant; end;
procedure P46; begin V_TA1251 := 'caf' + #$E9; end;
procedure P47; begin B := V_string = V_AnsiString; end;
procedure P48; begin B := V_string = V_UTF8String; end;
procedure P49; begin B := V_string = V_RawByteString; end;
procedure P50; begin B := V_string = V_ShortString; end;
procedure P51; begin B := V_string = V_TA1251; end;
procedure P52; begin B := V_string = V_TS10; end;
procedure P53; begin B := V_string = V_AnsiChar; end;
procedure P54; begin B := V_string = V_PAnsiChar; end;
procedure P55; begin B := V_AnsiString = V_UTF8String; end;
procedure P56; begin B := V_AnsiString = V_WideString; end;
procedure P57; begin B := V_AnsiString = V_TA1251; end;
procedure P58; begin B := V_AnsiString = V_TCharArray; end;
procedure P59; begin B := V_UTF8String = V_WideString; end;
procedure P60; begin B := V_UTF8String = V_TA1251; end;
procedure P61; begin B := V_UTF8String = V_TCharArray; end;
procedure P62; begin B := V_RawByteString = V_WideString; end;
procedure P63; begin B := V_ShortString = V_WideString; end;
procedure P64; begin B := V_WideString = V_TA1251; end;
procedure P65; begin B := V_WideString = V_TS10; end;
procedure P66; begin B := V_WideString = V_AnsiChar; end;
procedure P67; begin B := V_WideString = V_PAnsiChar; end;
procedure P68; begin B := V_TA1251 = V_TCharArray; end;
procedure P69; begin B := V_TA1251 = 'caf' + #$E9; end;
procedure P70; begin B := V_Char = V_PAnsiChar; end;
procedure P71; begin B := V_PChar = V_Variant; end;
procedure P72; begin N := Length(V_Variant + V_PChar); end;
procedure P73; begin N := Length(V_PAnsiChar + V_Variant); end;
procedure P74; begin B := V_PAnsiChar < V_Variant; end;
procedure P75; begin B := V_Variant = V_TAnsiArray; end;
procedure P76; begin N := Length(V_TAnsiArray + V_Variant); end;

begin
end.

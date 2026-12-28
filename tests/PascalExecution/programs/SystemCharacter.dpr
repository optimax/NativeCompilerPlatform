program SystemCharacter;
{ System.Character (TO-DO-PAS "Native Pascal: The Run-Time Library", its fourth part): TCharHelper's classifications
  (letters of every kind, digits and other numbers, case, white space, punctuation, symbols, controls, separators); a
  character of each of Unicode's thirty categories, in Delphi's order of TUnicodeCategory; case mapped one character to
  one as Windows maps it, as dcc64 37.0 does (ß, final sigma and the title case digraph kept: TO-DO-PAS "Native Pascal:
  TCharHelper's ToUpper and ToLower of Every Character, as dcc64's"); numeric values of fractions, Roman numerals and
  other scripts' digits; surrogates, pairs and the code points of UTF-32; EArgumentOutOfRangeException beyond Unicode;
  IsInArray, IsDefined, ToUCS4Char and the routines of the helper's names, deprecated. A character the ANSI code page
  holds, an AnsiChar literal whose helper member dcc64 37.0 refuses (E2671), is Char(C) for TCharHelper. The class
  functions take a UCS4Char or a string's character by its index from 0, as dcc64 37.0's (TO-DO-PAS "Native Pascal:
  TCharHelper's Class Functions of a String and a UCS4Char, and Winapi.ShlObj's DEVICE_SCALE_FACTOR, as Delphi's"). }
uses
  SysUtils, Character;

var
  S: string;
  C: Char;
  Len: Integer;

begin
  WriteLn('a'.IsLetter, ' ', 'Ж'.IsLetter, ' ', '中'.IsLetter, ' ', '5'.IsLetter, ' ', '5'.IsDigit, ' ', '٣'.IsDigit, ' ', Char('½').IsDigit, ' ', Char('½').IsNumber, ' ', 'Ⅻ'.IsNumber, ' ', 'x'.IsLetterOrDigit, ' ', '_'.IsLetterOrDigit);
  WriteLn('A'.IsUpper, ' ', 'a'.IsUpper, ' ', 'ǅ'.IsUpper, ' ', 'ǅ'.IsLower, ' ', Char('ß').IsLower, ' ', ' '.IsWhiteSpace, ' ', Char.IsWhiteSpace(UCS4Char(9)), ' ', Char.IsWhiteSpace(UCS4Char($A0)), ' ', Char.IsWhiteSpace(UCS4Char($2028)), ' ', Char.IsWhiteSpace(UCS4Char($200B)), ' ', 'x'.IsWhiteSpace);
  WriteLn('!'.IsPunctuation, ' ', Char('¿').IsPunctuation, ' ', Char('«').IsPunctuation, ' ', '$'.IsSymbol, ' ', '+'.IsSymbol, ' ', Char('©').IsSymbol, ' ', '^'.IsSymbol, ' ', Char.IsControl(UCS4Char(7)), ' ', Char.IsSeparator(UCS4Char($3000)), ' ', Char.IsSeparator(UCS4Char(9)));
  S := #0#$AD#$0378#$E000#$D800 + 'aʰ中ǅA' + #$0903#$20DD#$0301 + '7Ⅻ½_-)»«!(€^+©' + #$2028#$2029' ';
  for C in S do
    Write(Ord(C.GetUnicodeCategory), ' ');
  WriteLn(Length(S));
  WriteLn('a'.ToUpper, Char('É').ToLower, 'σ'.ToUpper, 'Σ'.ToLower, 'ς'.ToUpper, Char('ß').ToUpper, 'ǆ'.ToUpper, 'ǅ'.ToLower, '1'.ToUpper, 'ā'.ToLower, 'Ā'.ToLower, ' ', ToUpper('ж'), ToLower('Ж'));
  WriteLn('7'.GetNumericValue:0:0, ' ', 'x'.GetNumericValue:0:0, ' ', Char('½').GetNumericValue:0:2, ' ', Char('¾').GetNumericValue:0:2, ' ', 'Ⅻ'.GetNumericValue:0:0, ' ', '٣'.GetNumericValue:0:0, ' ', '௰'.GetNumericValue:0:0, ' ', Char.GetNumericValue('⑤', 0):0:0);
  S := Char.ConvertFromUtf32($1F600) + 'a' + Char.ConvertFromUtf32($10000) + Char.ConvertFromUtf32($41);
  WriteLn(Length(S), ' ', Char.ConvertToUtf32(S, 0, Len), ' ', Len, ' ', Char.ConvertToUtf32(S, 2), ' ', Char.ConvertToUtf32(S, 3), ' ', Char.ConvertToUtf32(S[4], S[5]), ' ', Char.IsSurrogatePair(S, 0), ' ', Char.IsSurrogatePair(S, 1), ' ', S[1].IsHighSurrogate, ' ', S[2].IsLowSurrogate, ' ', S[2].IsSurrogate, ' ', S[3].IsSurrogate, ' ', Char.GetUnicodeCategory(S, 0) = TUnicodeCategory.ucOtherSymbol);
  try
    Char.ConvertFromUtf32($110000);
  except
    on E: EArgumentOutOfRangeException do
      WriteLn(E.ClassName);
  end;
  WriteLn('q'.IsInArray(['a', 'q']), ' ', 'z'.IsInArray(['a', 'q']), ' ', Char('é').IsDefined, ' ', Char(#$0378).IsDefined, ' ', Char.ToUpper('x') + 'y', ' ', 'A'.ToUCS4Char, ' ', IsLetter('é'), ' ', IsDigit('x'), ' ', IsWhiteSpace(#$2003), ' ', GetUnicodeCategory('€') = TUnicodeCategory.ucCurrencySymbol);
end.

(* Output:
TRUE TRUE TRUE FALSE TRUE TRUE FALSE TRUE TRUE TRUE FALSE
TRUE FALSE FALSE FALSE TRUE TRUE TRUE TRUE TRUE FALSE FALSE
TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE FALSE
0 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20 21 22 23 24 25 26 27 28 29 30
AéΣσςßǄǅ1āā Жж
7 -1 0.50 0.75 12 3 10 5
6 128512 2 97 65536 65536 TRUE FALSE TRUE TRUE TRUE FALSE TRUE
EArgumentOutOfRangeException
TRUE FALSE TRUE FALSE Xy 65 TRUE FALSE TRUE TRUE
*)

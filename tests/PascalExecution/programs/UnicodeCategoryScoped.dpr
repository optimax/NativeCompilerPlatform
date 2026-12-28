program UnicodeCategoryScoped;
{ System.Character's TUnicodeCategory is scoped, as dcc64 37.0's (TO-DO-PAS "Native Pascal: TUnicodeCategory's Members
  Named With Their Type, as dcc64"): its members named through the type in comparisons, sets, a case statement, a for
  loop, an array's index and a typed constant, their names and ordinals, GetEnumValue of a member's name after the
  type's name and a dot; a program's own names of the members' are its own, the type's members hiding none of them. The
  output is dcc64's. }
uses
  System.SysUtils, System.TypInfo, System.Character;

const
  ucControl = 'the program''s own ucControl';
  Symbols: set of TUnicodeCategory = [TUnicodeCategory.ucMathSymbol, TUnicodeCategory.ucCurrencySymbol,
    TUnicodeCategory.ucModifierSymbol, TUnicodeCategory.ucOtherSymbol];
  Short: array[TUnicodeCategory.ucUppercaseLetter..TUnicodeCategory.ucUppercaseLetter] of string = ('Lu');

var
  ucOtherSymbol: Integer;

function Kind(C: Char): string;
begin
  case C.GetUnicodeCategory of
    TUnicodeCategory.ucUppercaseLetter, TUnicodeCategory.ucLowercaseLetter, TUnicodeCategory.ucTitlecaseLetter:
      Result := 'cased letter';
    TUnicodeCategory.ucDecimalNumber:
      Result := 'digit';
    TUnicodeCategory.ucSpaceSeparator..TUnicodeCategory.ucSpaceSeparator:
      Result := 'space';
  else
    if C.GetUnicodeCategory in Symbols then
      Result := 'symbol'
    else
      Result := 'other';
  end;
end;

var
  Category: TUnicodeCategory;
  Count: Integer;
  Text: string;
begin
  ucOtherSymbol := 7;
  WriteLn(ucControl, ' ', ucOtherSymbol);
  WriteLn(Kind('A'), ', ', Kind('7'), ', ', Kind(' '), ', ', Kind('+'), ', ', Kind('$'), ', ', Kind(','));
  WriteLn(Ord(TUnicodeCategory.ucControl), ' ', Ord(TUnicodeCategory.ucOtherSymbol), ' ', Ord(High(TUnicodeCategory)), ' ', Ord(Low(TUnicodeCategory)));
  WriteLn(GetEnumName(TypeInfo(TUnicodeCategory), Ord(TUnicodeCategory.ucOtherSymbol)), ' ', GetEnumValue(TypeInfo(TUnicodeCategory), 'ucMathSymbol'), ' ', GetEnumValue(TypeInfo(TUnicodeCategory), 'TUnicodeCategory.ucMathSymbol'));
  WriteLn('+'.GetUnicodeCategory = TUnicodeCategory.ucMathSymbol, ' ', Char.GetUnicodeCategory('a', 0) <> TUnicodeCategory.ucUppercaseLetter, ' ', Short[TUnicodeCategory.ucUppercaseLetter]);
  Count := 0;
  Text := '';
  for Category := TUnicodeCategory.ucCurrencySymbol to High(TUnicodeCategory) do
  begin
    Inc(Count);
    Text := Text + ' ' + GetEnumName(TypeInfo(TUnicodeCategory), Ord(Category));
  end;
  WriteLn(Count, Text);
  Count := 0;
  for Category in Symbols do
    Inc(Count);
  WriteLn(Count, ' ', TUnicodeCategory.ucOtherSymbol in Symbols, ' ', TUnicodeCategory.ucControl in Symbols);
end.

(* Output:
the program's own ucControl 7
cased letter, digit, space, symbol, symbol, other
0 26 29 0
ucOtherSymbol 25 25
TRUE TRUE Lu
7 ucCurrencySymbol ucModifierSymbol ucMathSymbol ucOtherSymbol ucLineSeparator ucParagraphSeparator ucSpaceSeparator
4 TRUE FALSE
*)

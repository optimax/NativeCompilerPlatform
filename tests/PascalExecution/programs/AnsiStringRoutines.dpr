program AnsiStringRoutines;
{ System.AnsiStrings (TO-DO-PAS "Native Pascal: System.Contnrs and System.AnsiStrings"): its routines of AnsiString
  beside SysUtils' and StrUtils' of string under the same names (each call taking the one of its argument's type, a
  literal SysUtils'), case of the ASCII letters and of every letter of the ANSI code page (1252 here, a byte outside
  ASCII shown as its number), comparisons, searches and replacements, trimming and quoting, Format, FmtStr, FormatBuf,
  StrFmt and StrLFmt, IntToStr's string as an AnsiString, and the routines of PAnsiChar; and string constants as a
  PAnsiChar and a PChar, cast (PAnsiChar('%d'), of a named constant too) and as typed constants, global and local:
  the bytes of the code page and the characters, ending with #0. StrLen of AnsiChars is named by its unit, since
  SysUtils' deprecated StrLen of a PAnsiChar beside it makes the call ambiguous, E2251, as in dcc64 37.0. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.StrUtils, System.AnsiStrings;

const
  Named = 'named';
  Greeting: PAnsiChar = 'Gr' + #$FC + 'n';
  WideGreeting: PChar = 'wide';
  Greetings: array[0..1] of PAnsiChar = ('one', 'two');

function Bytes(const S: AnsiString): string;
var
  I: Integer;
begin
  Result := '';
  for I := 1 to Length(S) do
    if Ord(S[I]) < 128 then
      Result := Result + Char(Ord(S[I]))
    else
      Result := Result + '<' + IntToStr(Ord(S[I])) + '>';
end;

function Sign(Value: Integer): Integer;
begin
  if Value < 0 then
    Result := -1
  else if Value > 0 then
    Result := 1
  else
    Result := 0;
end;

procedure Cases;
var
  A: AnsiString;
  S: string;
begin
  A := 'Caf' + AnsiChar(#$E9) + ' Na' + AnsiChar(#$EF) + 've';
  WriteLn('UpperCase ', Bytes(UpperCase(A)), ', LowerCase ', Bytes(LowerCase(A)));
  WriteLn('AnsiUpperCase ', Bytes(AnsiUpperCase(A)), ', AnsiLowerCase ', Bytes(AnsiLowerCase(A)));
  S := 'x' + #$3A9;
  WriteLn('of a string: ', Ord(AnsiUpperCase(S)[2]), ', of an AnsiString: ', Ord(AnsiUpperCase(AnsiString(S))[2]),
    ', of a literal: ', AnsiUpperCase('lit'), ' ', Ord(AnsiUpperCase('lit' + #$3A9)[4]));
end;

procedure Comparisons;
var
  A, B, C: AnsiString;
begin
  A := 'apple';
  B := 'Banana';
  C := 'APPLE';
  WriteLn('CompareStr ', Sign(CompareStr(A, B)), ' ', Sign(CompareStr(A, C)), ' ', CompareStr(A, A), ', CompareText ',
    Sign(CompareText(A, B)), ' ', CompareText(A, C), ', SameStr ', SameStr(A, C), ', SameText ', SameText(A, C));
  B := 'app';
  WriteLn('of a prefix: CompareStr ', Sign(CompareStr(B, A)), ' ', Sign(CompareStr(A, B)), ', CompareText ',
    Sign(CompareText(B, C)), ', AnsiCompareStr ', Sign(AnsiCompareStr(B, A)));
  WriteLn('AnsiCompareStr ', Sign(AnsiCompareStr(A, B)), ' ', Sign(AnsiCompareStr(A, C)), ', AnsiCompareText ',
    Sign(AnsiCompareText(A, B)), ' ', AnsiCompareText(A, C), ', AnsiSameStr ', AnsiSameStr(A, C), ', AnsiSameText ',
    AnsiSameText(A, C));
  A := AnsiChar(#$E9) + 't' + AnsiChar(#$E9);
  B := AnsiChar(#$C9) + 'T' + AnsiChar(#$C9);
  WriteLn('outside ASCII: CompareText ', CompareText(A, B) <> 0, ', AnsiCompareText ', AnsiCompareText(A, B),
    ', AnsiSameText ', AnsiSameText(A, B), ', AnsiCompareStr e-acute and f ', Sign(AnsiCompareStr(AnsiChar(#$E9), 'f')),
    ', CompareStr ', Sign(CompareStr(AnsiChar(#$E9), 'f')));
end;

{ S as an AnsiString: a literal alone or beside an AnsiString would take SysUtils' routine of strings, as a character
  literal beside one does, weighing as a Char (so the quotes are AnsiChar(...)). }
function A_(const S: AnsiString): AnsiString;
begin
  Result := S;
end;

procedure Searches;
var
  A: AnsiString;
begin
  A := 'The cat sat on the Cat mat';
  WriteLn('AnsiPos ', AnsiPos(A_('cat'), A), ' ', AnsiPos(A_('dog'), A), ' ', AnsiPos(A_('Cat'), A), ' ', AnsiPos(A, A_('cat')));
  WriteLn('StringReplace ', StringReplace(A, A_('cat'), A_('dog'), []), ' / ',
    StringReplace(A, A_('cat'), A_('dog'), [rfReplaceAll]), ' / ', StringReplace(A, A_('cat'), A_('dog'), [rfReplaceAll, rfIgnoreCase]));
  WriteLn('AnsiReplaceStr ', AnsiReplaceStr(A, A_('at'), A_('og')), ' / AnsiReplaceText ', AnsiReplaceText(A, A_('THE'), A_('a')));
  WriteLn('Contains ', AnsiContainsStr(A, A_('Cat')), ' ', AnsiContainsStr(A, A_('CAT')), ' ', AnsiContainsText(A, A_('CAT')), ' ',
    AnsiContainsText(A, A_('dog')), ', Starts ', AnsiStartsStr(A_('The'), A), ' ', AnsiStartsStr(A_('the'), A), ' ',
    AnsiStartsText(A_('the'), A), ', Ends ', AnsiEndsStr(A_('mat'), A), ' ', AnsiEndsStr(A_('MAT'), A), ' ', AnsiEndsText(A_('MAT'), A));
  A := 'Caf' + AnsiChar(#$E9);
  WriteLn('outside ASCII: ', AnsiContainsText(A, 'CAF' + AnsiChar(#$C9)), ' ', AnsiEndsText(AnsiChar(#$C9), A), ' ',
    Bytes(AnsiReplaceText(A, AnsiChar(#$C9), A_('e'))), ' ', AnsiStartsText(A_('caf') + AnsiChar(#$C9), A));
end;

procedure TrimmingAndQuoting;
var
  A: AnsiString;
begin
  A := #9'  padded '#13#10;
  WriteLn('Trim [', Trim(A), '] TrimLeft [', Bytes(StringReplace(TrimLeft(A), A_(#13#10), A_('|'), [])), '] TrimRight [',
    Bytes(StringReplace(TrimRight(A), A_(#9), A_('|'), [])), '] of blanks [', Trim(A_('  ')), ']');
  A := 'it''s';
  WriteLn('QuotedStr ', QuotedStr(A), ', AnsiQuotedStr ', AnsiQuotedStr(A_('say "hi"'), AnsiChar('"')), ', AnsiDequotedStr ',
    AnsiDequotedStr(QuotedStr(A), AnsiChar('''')), ' ', AnsiDequotedStr(A_('"a""b"'), AnsiChar('"')), ' ', AnsiDequotedStr(A_('plain'), AnsiChar('"')), ' ',
    AnsiDequotedStr(A_('"open'), AnsiChar('"')), ' ', AnsiDequotedStr(A_('*a**b*'), AnsiChar('*')));
end;

procedure Formatting;
var
  A, B: AnsiString;
  S: string;
  Buffer: array[0..31] of AnsiChar;
  P: PAnsiChar;
  Count: Cardinal;
begin
  A := 'ansi';
  S := 'wide';
  B := Format(AnsiString('%s and %s: %d, %x, %.2f, %5s|%-5s|'), [A, S, 42, 255, 3.14159, 'r', 'l']);
  WriteLn('Format ', B);
  FmtStr(B, '%3d%%', [7]);
  WriteLn('FmtStr ', B);
  B := '[%s=%d]';
  Count := FormatBuf(Buffer, SizeOf(Buffer), B[1], Length(B), ['k', 12]);
  Buffer[Count] := #0;
  P := Buffer;
  WriteLn('FormatBuf ', Count, ' ', StrPas(Buffer));
  Count := FormatBuf(Buffer, 4, B[1], Length(B), ['k', 12]);
  WriteLn('  into 4 bytes: ', Count);
  WriteLn('StrFmt ', StrFmt(P, PAnsiChar('%d-%s'), [5, 'x']), ', StrLFmt ', StrLFmt(P, 6, PAnsiChar('%s'), ['truncated']));
  A := IntToStr(-1234);
  WriteLn('IntToStr ', A, ' ', Length(A), ' ', StringCodePage(A));
end;

{ S's bytes as a PAnsiChar: a literal's live as long as the program. A literal itself, which is a PChar's as well as a
  PAnsiChar's, would make the call ambiguous between SysUtils' routine and this unit's. }
function Z(const S: AnsiString): PAnsiChar;
begin
  Result := PAnsiChar(S);
end;

procedure NullTerminated;
var
  Buffer: array[0..63] of AnsiChar;
  Other: array[0..15] of AnsiChar;
  B, O, P: PAnsiChar;
begin
  B := Buffer;
  O := Other;
  StrCopy(B, Z('Hello'));
  WriteLn('StrLen ', System.AnsiStrings.StrLen(B), ', StrEnd ', StrEnd(B) - B, ', StrPas ', StrPas(B));
  StrCat(B, Z(', World'));
  WriteLn('StrCat ', B, ', StrLCat ', StrLCat(B, Z('!!!!'), 14));
  P := StrECopy(O, Z('ab'));
  StrECopy(P, Z('cd'));
  WriteLn('StrECopy ', O, ', StrLCopy ', StrLCopy(O, Z('abcdef'), 3), ', StrPCopy ', StrPCopy(O, 'pc'),
    ', StrPLCopy ', StrPLCopy(O, 'limited', 4));
  StrCopy(B, Z('abcdef'));
  StrMove(@B[2], B, 4);
  WriteLn('StrMove overlapping forward ', B);
  StrCopy(B, Z('abcdef'));
  StrMove(B, @B[2], 4);
  WriteLn('StrMove overlapping back ', B);
  WriteLn('StrComp ', Sign(StrComp(Z('abc'), Z('abd'))), ' ', StrComp(Z('abc'), Z('abc')), ' ',
    Sign(StrComp(Z('abc'), Z('ab'))), ' ', Sign(StrComp(Z('a'), Z('B'))), ', StrIComp ', StrIComp(Z('abc'), Z('ABC')), ' ',
    Sign(StrIComp(Z('a'), Z('B'))), ', StrLComp ', StrLComp(Z('abcX'), Z('abcY'), 3), ' ',
    Sign(StrLComp(Z('abcX'), Z('abcY'), 4)), ', StrLIComp ', StrLIComp(Z('ABcX'), Z('abCY'), 3));
  StrCopy(B, Z('a.b.c'));
  WriteLn('StrScan ', StrScan(B, '.') - B, ' ', StrScan(B, 'z') = nil, ' ', StrScan(B, #0) - B, ', StrRScan ',
    StrRScan(B, '.') - B, ' ', StrRScan(B, 'z') = nil, ', StrPos ', StrPos(B, Z('b.c')) - B, ' ', StrPos(B, Z('x')) = nil,
    ' ', StrPos(B, Z('')) = nil);
  StrCopy(B, Z('Mixed Case'));
  WriteLn('StrUpper ', StrUpper(B), ', StrLower ', StrLower(B));
  StrCopy(B, Z('caf'));
  Buffer[3] := #$E9;
  Buffer[4] := #0;
  WriteLn('StrUpper outside ASCII ', Bytes(StrUpper(B)), ', AnsiStrUpper ', Bytes(AnsiStrUpper(B)), ', AnsiStrLower ',
    Bytes(AnsiStrLower(B)));
  WriteLn('AnsiStrComp ', Sign(AnsiStrComp(Z('apple'), Z('Banana'))), ' ', Sign(StrComp(Z('apple'), Z('Banana'))),
    ', AnsiStrIComp ', AnsiStrIComp(Z('apple'), Z('APPLE')), ', AnsiStrLComp ', AnsiStrLComp(Z('abcX'), Z('abcY'), 3), ' ',
    Sign(AnsiStrLComp(Z('abcX'), Z('abcY'), 4)), ', AnsiStrLIComp ', AnsiStrLIComp(Z('ABCx'), Z('abcy'), 3));
end;

procedure Literals;
const
  Local: PAnsiChar = 'local';
var
  P: PAnsiChar;
begin
  P := PAnsiChar('cast');
  WriteLn('cast ', System.AnsiStrings.StrLen(P), ' ', P,
    ', of a named constant ', System.AnsiStrings.StrLen(PAnsiChar(Named)), ' ', PAnsiChar(Named),
    ', as a PChar ', System.SysUtils.StrLen(PChar('wide cast')));
  WriteLn('typed constants ', System.AnsiStrings.StrLen(Greeting), ' ', Bytes(StrPas(Greeting)), ' ',
    System.SysUtils.StrLen(WideGreeting), ' ', WideGreeting, ' ', Greetings[1], ' ', System.AnsiStrings.StrLen(Local), ' ', Local);
end;

begin
  Cases;
  Comparisons;
  Searches;
  TrimmingAndQuoting;
  Formatting;
  NullTerminated;
  Literals;
end.

(* Output:
UpperCase CAF<233> NA<239>VE, LowerCase caf<233> na<239>ve
AnsiUpperCase CAF<201> NA<207>VE, AnsiLowerCase caf<233> na<239>ve
of a string: 937, of an AnsiString: 79, of a literal: LIT 937
CompareStr 1 1 0, CompareText -1 0, SameStr FALSE, SameText TRUE
of a prefix: CompareStr -1 1, CompareText -1, AnsiCompareStr -1
AnsiCompareStr 1 -1, AnsiCompareText 1 0, AnsiSameStr FALSE, AnsiSameText TRUE
outside ASCII: CompareText TRUE, AnsiCompareText 0, AnsiSameText TRUE, AnsiCompareStr e-acute and f -1, CompareStr 1
AnsiPos 5 0 20 0
StringReplace The dog sat on the Cat mat / The dog sat on the Cat mat / The dog sat on the dog mat
AnsiReplaceStr The cog sog on the Cog mog / AnsiReplaceText a cat sat on a Cat mat
Contains TRUE FALSE TRUE FALSE, Starts TRUE FALSE TRUE, Ends TRUE FALSE TRUE
outside ASCII: TRUE TRUE Cafe TRUE
Trim [padded] TrimLeft [padded |] TrimRight [|  padded] of blanks []
QuotedStr 'it''s', AnsiQuotedStr "say ""hi""", AnsiDequotedStr it's a"b plain "open a*b
Format ansi and wide: 42, FF, 3.14,     r|l    |
FmtStr   7%
FormatBuf 6 [k=12]
  into 4 bytes: 4
StrFmt 5-x, StrLFmt trunca
IntToStr -1234 5 1252
StrLen 5, StrEnd 5, StrPas Hello
StrCat Hello, World, StrLCat Hello, World!!
StrECopy abcd, StrLCopy abc, StrPCopy pc, StrPLCopy limi
StrMove overlapping forward ababcd
StrMove overlapping back cdefef
StrComp -1 0 1 1, StrIComp 0 -1, StrLComp 0 -1, StrLIComp 0
StrScan 1 TRUE 5, StrRScan 3 TRUE, StrPos 2 TRUE TRUE
StrUpper MIXED CASE, StrLower mixed case
StrUpper outside ASCII CAF<233>, AnsiStrUpper CAF<201>, AnsiStrLower caf<233>
AnsiStrComp -1 1, AnsiStrIComp 0, AnsiStrLComp 0 -1, AnsiStrLIComp 0
cast 4 cast, of a named constant 5 named, as a PChar 9
typed constants 4 Gr<252>n 4 wide two 5 local
*)

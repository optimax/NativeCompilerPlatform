program JSONEscapesCodePages;
{ System.JSON's escapes and System's code page constants as dcc64 37.0's (TO-DO-PAS "Native Pascal: A UTF-8 Text File's
  Characters Beyond the BMP, ToJSON's Escapes and System's Code Page Constants, as dcc64"): ToJSON writes a character
  below 32 (but \b, \t, \n, \f and \r) and one above 127, a surrogate alone or in a pair too, as a \u escape with upper-case
  hexadecimal digits; ToString, Format and ToJSON([]) write them as they are, ToJSON of EncodeBelow32 or EncodeAbove127
  escapes only those; DEL, '/' and '''' as they are; names as strings. System declares CP_ACP (0), CP_UTF7 (65000) and
  CP_UTF8 (65001) in its interface, constants as literals are; AssignFile without a code page, or of CP_ACP, gives a
  file DefaultSystemCodePage (GetTextCodePage). The output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.JSON;

function Hex(const S: string): string;
var
  I: Integer;
begin
  Result := IntToStr(Length(S)) + ':';
  for I := 1 to Length(S) do
    if (Ord(S[I]) >= 32) and (Ord(S[I]) < 127) then
      Result := Result + S[I]
    else
      Result := Result + '<' + IntToHex(Ord(S[I]), 4) + '>';
end;

procedure Show(const Name, S: string);
var
  V: TJSONString;
begin
  V := TJSONString.Create(S);
  try
    WriteLn(Name, ' ToJSON ', Hex(V.ToJSON));
    WriteLn(Name, ' ToString ', Hex(V.ToString));
    WriteLn(Name, ' []: ', Hex(V.ToJSON([])));
    WriteLn(Name, ' [Below32]: ', Hex(V.ToJSON([TJSONAncestor.TJSONOutputOption.EncodeBelow32])));
    WriteLn(Name, ' [Above127]: ', Hex(V.ToJSON([TJSONAncestor.TJSONOutputOption.EncodeAbove127])));
    WriteLn(Name, ' Format ', Hex(V.Format));
  finally
    V.Free;
  end;
end;

procedure P(X: Word); overload;
begin
  WriteLn('Word ', X);
end;

procedure P(X: Integer); overload;
begin
  WriteLn('Integer ', X);
end;

procedure P(X: Cardinal); overload;
begin
  WriteLn('Cardinal ', X);
end;

procedure P(X: Int64); overload;
begin
  WriteLn('Int64 ', X);
end;

procedure Q(X: ShortInt); overload;
begin
  WriteLn('ShortInt ', X);
end;

procedure Q(X: Byte); overload;
begin
  WriteLn('Byte ', X);
end;

procedure Q(X: Word); overload;
begin
  WriteLn('Word ', X);
end;

const
  NextPage = CP_UTF8 + 1;
  BeforeACP = CP_ACP - 1;
  TwiceUTF7 = CP_UTF7 * 2;

type
  TPages = CP_ACP..CP_UTF8;

var
  I: Integer;
  S: string;
  O: TJSONObject;
  A: TJSONArray;
  V: TJSONValue;
  W: Word;
  F: TextFile;
begin
  Show('e-acute', #$00E9);
  Show('80', #$0080);
  Show('9F', #$009F);
  Show('A0', #$00A0);
  Show('FF', #$00FF);
  Show('100', #$0100);
  Show('euro', #$20AC);
  Show('ABCD', #$ABCD);
  Show('FEFF', #$FEFF);
  Show('FFFF', #$FFFF);
  Show('lone high', #$D83D);
  Show('lone low', #$DE00);
  Show('pair', #$D83D#$DE00);
  Show('reversed pair', #$DE00#$D83D);
  Show('high then a', #$D800'a');
  Show('7F', #$007F);
  Show('slash quote backslash apostrophe', '/"\''<>&');
  S := '';
  for I := 0 to 31 do
    S := S + Char(I);
  Show('controls', S);
  Show('nul in middle', 'a'#0'b');
  O := TJSONObject.Create;
  try
    O.AddPair(#$00E9#$D83D#$DE00#1, TJSONString.Create('x'#$00FC#$001F));
    O.AddPair('n', TJSONNumber.Create(1));
    A := TJSONArray.Create;
    A.Add(#$20AC);
    A.Add(#$0007);
    O.AddPair('a', A);
    WriteLn('object ToJSON ', Hex(O.ToJSON));
    WriteLn('object ToString ', Hex(O.ToString));
    WriteLn('object Format ', Hex(O.Format(2)));
  finally
    O.Free;
  end;
  V := TJSONObject.ParseJSONValue('{"k' + '\' + 'u00e9":"' + '\' + 'u00fc' + '\' + 'ud83d' + '\' + 'ude00' + '\' + 'u001f"}');
  try
    WriteLn('parsed escapes ToJSON ', Hex(V.ToJSON));
    WriteLn('parsed escapes ToString ', Hex(V.ToString));
  finally
    V.Free;
  end;
  V := TJSONObject.ParseJSONValue('["'#$00E9#$D83D#$DE00'"]');
  try
    WriteLn('parsed characters ToJSON ', Hex(V.ToJSON));
    WriteLn('parsed characters ToString ', Hex(V.ToString));
  finally
    V.Free;
  end;
  WriteLn('CP_ACP ', CP_ACP, ', CP_UTF7 ', CP_UTF7, ', CP_UTF8 ', CP_UTF8, ', System.CP_UTF8 ', System.CP_UTF8);
  WriteLn(NextPage, ' ', BeforeACP, ' ', TwiceUTF7);
  WriteLn(SizeOf(CP_ACP), ' ', SizeOf(CP_UTF7), ' ', SizeOf(CP_UTF8), ' ', SizeOf(TPages), ' ', Low(TPages), ' ',
    High(TPages));
  P(CP_ACP);
  P(CP_UTF7);
  P(CP_UTF8);
  Q(CP_ACP);
  Q(CP_UTF7 - 64999);
  for W in [0, 65000, 65001, 1252] do
    case W of
      CP_ACP: WriteLn(W, ' CP_ACP');
      CP_UTF7: WriteLn(W, ' CP_UTF7');
      CP_UTF8: WriteLn(W, ' CP_UTF8');
    else
      WriteLn(W, ' another');
    end;
  AssignFile(F, 'unused.txt');
  WriteLn('AssignFile: ', GetTextCodePage(F) = CP_ACP, ' ', GetTextCodePage(F) = DefaultSystemCodePage);
  SetTextCodePage(F, CP_UTF8);
  WriteLn('SetTextCodePage: ', GetTextCodePage(F));
  SetTextCodePage(F, CP_UTF7);
  WriteLn('SetTextCodePage: ', GetTextCodePage(F));
  SetTextCodePage(F, CP_ACP);
  WriteLn('SetTextCodePage: ', GetTextCodePage(F));
  AssignFile(F, 'unused.txt', CP_ACP);
  WriteLn('AssignFile of CP_ACP: ', GetTextCodePage(F) = DefaultSystemCodePage);
  AssignFile(F, 'unused.txt', 1251);
  WriteLn('AssignFile of 1251: ', GetTextCodePage(F));
  SetMultiByteConversionCodePage(1250);
  AssignFile(F, 'unused.txt');
  WriteLn('AssignFile after SetMultiByteConversionCodePage(1250): ', GetTextCodePage(F));
end.

(* Output:
e-acute ToJSON 8:"\u00E9"
e-acute ToString 3:"<00E9>"
e-acute []: 3:"<00E9>"
e-acute [Below32]: 3:"<00E9>"
e-acute [Above127]: 8:"\u00E9"
e-acute Format 3:"<00E9>"
80 ToJSON 8:"\u0080"
80 ToString 3:"<0080>"
80 []: 3:"<0080>"
80 [Below32]: 3:"<0080>"
80 [Above127]: 8:"\u0080"
80 Format 3:"<0080>"
9F ToJSON 8:"\u009F"
9F ToString 3:"<009F>"
9F []: 3:"<009F>"
9F [Below32]: 3:"<009F>"
9F [Above127]: 8:"\u009F"
9F Format 3:"<009F>"
A0 ToJSON 8:"\u00A0"
A0 ToString 3:"<00A0>"
A0 []: 3:"<00A0>"
A0 [Below32]: 3:"<00A0>"
A0 [Above127]: 8:"\u00A0"
A0 Format 3:"<00A0>"
FF ToJSON 8:"\u00FF"
FF ToString 3:"<00FF>"
FF []: 3:"<00FF>"
FF [Below32]: 3:"<00FF>"
FF [Above127]: 8:"\u00FF"
FF Format 3:"<00FF>"
100 ToJSON 8:"\u0100"
100 ToString 3:"<0100>"
100 []: 3:"<0100>"
100 [Below32]: 3:"<0100>"
100 [Above127]: 8:"\u0100"
100 Format 3:"<0100>"
euro ToJSON 8:"\u20AC"
euro ToString 3:"<20AC>"
euro []: 3:"<20AC>"
euro [Below32]: 3:"<20AC>"
euro [Above127]: 8:"\u20AC"
euro Format 3:"<20AC>"
ABCD ToJSON 8:"\uABCD"
ABCD ToString 3:"<ABCD>"
ABCD []: 3:"<ABCD>"
ABCD [Below32]: 3:"<ABCD>"
ABCD [Above127]: 8:"\uABCD"
ABCD Format 3:"<ABCD>"
FEFF ToJSON 8:"\uFEFF"
FEFF ToString 3:"<FEFF>"
FEFF []: 3:"<FEFF>"
FEFF [Below32]: 3:"<FEFF>"
FEFF [Above127]: 8:"\uFEFF"
FEFF Format 3:"<FEFF>"
FFFF ToJSON 8:"\uFFFF"
FFFF ToString 3:"<FFFF>"
FFFF []: 3:"<FFFF>"
FFFF [Below32]: 3:"<FFFF>"
FFFF [Above127]: 8:"\uFFFF"
FFFF Format 3:"<FFFF>"
lone high ToJSON 8:"\uD83D"
lone high ToString 3:"<D83D>"
lone high []: 3:"<D83D>"
lone high [Below32]: 3:"<D83D>"
lone high [Above127]: 8:"\uD83D"
lone high Format 3:"<D83D>"
lone low ToJSON 8:"\uDE00"
lone low ToString 3:"<DE00>"
lone low []: 3:"<DE00>"
lone low [Below32]: 3:"<DE00>"
lone low [Above127]: 8:"\uDE00"
lone low Format 3:"<DE00>"
pair ToJSON 14:"\uD83D\uDE00"
pair ToString 4:"<D83D><DE00>"
pair []: 4:"<D83D><DE00>"
pair [Below32]: 4:"<D83D><DE00>"
pair [Above127]: 14:"\uD83D\uDE00"
pair Format 4:"<D83D><DE00>"
reversed pair ToJSON 14:"\uDE00\uD83D"
reversed pair ToString 4:"<DE00><D83D>"
reversed pair []: 4:"<DE00><D83D>"
reversed pair [Below32]: 4:"<DE00><D83D>"
reversed pair [Above127]: 14:"\uDE00\uD83D"
reversed pair Format 4:"<DE00><D83D>"
high then a ToJSON 9:"\uD800a"
high then a ToString 4:"<D800>a"
high then a []: 4:"<D800>a"
high then a [Below32]: 4:"<D800>a"
high then a [Above127]: 9:"\uD800a"
high then a Format 4:"<D800>a"
7F ToJSON 3:"<007F>"
7F ToString 3:"<007F>"
7F []: 3:"<007F>"
7F [Below32]: 3:"<007F>"
7F [Above127]: 3:"<007F>"
7F Format 3:"<007F>"
slash quote backslash apostrophe ToJSON 11:"/\"\\'<>&"
slash quote backslash apostrophe ToString 11:"/\"\\'<>&"
slash quote backslash apostrophe []: 11:"/\"\\'<>&"
slash quote backslash apostrophe [Below32]: 11:"/\"\\'<>&"
slash quote backslash apostrophe [Above127]: 11:"/\"\\'<>&"
slash quote backslash apostrophe Format 11:"/\"\\'<>&"
controls ToJSON 174:"\u0000\u0001\u0002\u0003\u0004\u0005\u0006\u0007\b\t\n\u000B\f\r\u000E\u000F\u0010\u0011\u0012\u0013\u0014\u0015\u0016\u0017\u0018\u0019\u001A\u001B\u001C\u001D\u001E\u001F"
controls ToString 39:"<0000><0001><0002><0003><0004><0005><0006><0007>\b\t\n<000B>\f\r<000E><000F><0010><0011><0012><0013><0014><0015><0016><0017><0018><0019><001A><001B><001C><001D><001E><001F>"
controls []: 39:"<0000><0001><0002><0003><0004><0005><0006><0007>\b\t\n<000B>\f\r<000E><000F><0010><0011><0012><0013><0014><0015><0016><0017><0018><0019><001A><001B><001C><001D><001E><001F>"
controls [Below32]: 174:"\u0000\u0001\u0002\u0003\u0004\u0005\u0006\u0007\b\t\n\u000B\f\r\u000E\u000F\u0010\u0011\u0012\u0013\u0014\u0015\u0016\u0017\u0018\u0019\u001A\u001B\u001C\u001D\u001E\u001F"
controls [Above127]: 39:"<0000><0001><0002><0003><0004><0005><0006><0007>\b\t\n<000B>\f\r<000E><000F><0010><0011><0012><0013><0014><0015><0016><0017><0018><0019><001A><001B><001C><001D><001E><001F>"
controls Format 39:"<0000><0001><0002><0003><0004><0005><0006><0007>\b\t\n<000B>\f\r<000E><000F><0010><0011><0012><0013><0014><0015><0016><0017><0018><0019><001A><001B><001C><001D><001E><001F>"
nul in middle ToJSON 10:"a\u0000b"
nul in middle ToString 5:"a<0000>b"
nul in middle []: 5:"a<0000>b"
nul in middle [Below32]: 10:"a\u0000b"
nul in middle [Above127]: 5:"a<0000>b"
nul in middle Format 5:"a<0000>b"
object ToJSON 74:{"\u00E9\uD83D\uDE00\u0001":"x\u00FC\u001F","n":1,"a":["\u20AC","\u0007"]}
object ToString 34:{"<00E9><D83D><DE00><0001>":"x<00FC><001F>","n":1,"a":["<20AC>","<0007>"]}
object Format 67:{<000D><000A>  "<00E9><D83D><DE00><0001>": "x<00FC><001F>",<000D><000A>  "n": 1,<000D><000A>  "a": [<000D><000A>    "<20AC>",<000D><000A>    "<0007>"<000D><000A>  ]<000D><000A>}
parsed escapes ToJSON 38:{"k\u00E9":"\u00FC\uD83D\uDE00\u001F"}
parsed escapes ToString 13:{"k<00E9>":"<00FC><D83D><DE00><001F>"}
parsed characters ToJSON 22:["\u00E9\uD83D\uDE00"]
parsed characters ToString 7:["<00E9><D83D><DE00>"]
CP_ACP 0, CP_UTF7 65000, CP_UTF8 65001, System.CP_UTF8 65001
65002 -1 130000
1 2 2 2 0 65001
Word 0
Word 65000
Word 65001
ShortInt 0
ShortInt 1
0 CP_ACP
65000 CP_UTF7
65001 CP_UTF8
1252 another
AssignFile: FALSE TRUE
SetTextCodePage: 65001
SetTextCodePage: 65000
SetTextCodePage: 0
AssignFile of CP_ACP: TRUE
AssignFile of 1251: 1251
AssignFile after SetMultiByteConversionCodePage(1250): 1250
*)

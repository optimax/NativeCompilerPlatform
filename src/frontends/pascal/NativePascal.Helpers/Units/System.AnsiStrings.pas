unit System.AnsiStrings;

{ Delphi's System.AnsiStrings, as far as Native Pascal has it (TO-DO-PAS "Native Pascal: System.Contnrs and
  System.AnsiStrings"): SysUtils' and StrUtils' string routines of AnsiString, under their names, each overloading
  theirs, and the routines of PAnsiChar, strings of bytes ended by #0. An AnsiString is in Windows' ANSI code page
  (CP_ACP): the routines that read its bytes as letters of that code page (AnsiUpperCase, AnsiLowerCase, the Ansi
  comparisons, the replacements and searches without case, Format) convert it to a string and back in it, as Delphi's
  read the bytes in it; those of the bytes alone (UpperCase and LowerCase of the ASCII letters, CompareStr, Trim,
  QuotedStr, the PAnsiChar routines but the Ansi ones) read the bytes. As Delphi's unit, it declares no IntToStr: an
  AnsiString takes SysUtils' string, converted.
  Written for Native Pascal: nothing in it is copied from Delphi's or Free Pascal's run-time libraries. }

interface

uses
  System.SysUtils;

{ UpperCase and LowerCase change the ASCII letters alone, AnsiUpperCase and AnsiLowerCase every letter of the code page. }
function UpperCase(const S: AnsiString): AnsiString; overload;
function LowerCase(const S: AnsiString): AnsiString; overload;
function AnsiUpperCase(const S: AnsiString): AnsiString; overload;
function AnsiLowerCase(const S: AnsiString): AnsiString; overload;

{ CompareStr compares the bytes, CompareText the bytes with the ASCII letters' case ignored: the first difference, or
  the lengths'. The Ansi ones compare the strings' characters as SysUtils' do. }
function CompareStr(const S1, S2: AnsiString): Integer; overload;
function CompareText(const S1, S2: AnsiString): Integer; overload;
function SameStr(const S1, S2: AnsiString): Boolean; overload;
function SameText(const S1, S2: AnsiString): Boolean; overload;
function AnsiCompareStr(const S1, S2: AnsiString): Integer; overload;
function AnsiCompareText(const S1, S2: AnsiString): Integer; overload;
function AnsiSameStr(const S1, S2: AnsiString): Boolean; overload;
function AnsiSameText(const S1, S2: AnsiString): Boolean; overload;

{ Searches and replacements: the Str ones with case, the Text ones without, as SysUtils' and StrUtils'. }
function AnsiPos(const Substr, S: AnsiString): Integer; overload;
function StringReplace(const S, OldPattern, NewPattern: AnsiString; Flags: TReplaceFlags): AnsiString; overload;
function AnsiReplaceStr(const AText, AFromText, AToText: AnsiString): AnsiString; overload;
function AnsiReplaceText(const AText, AFromText, AToText: AnsiString): AnsiString; overload;
function AnsiContainsStr(const AText, ASubText: AnsiString): Boolean; overload;
function AnsiContainsText(const AText, ASubText: AnsiString): Boolean; overload;
function AnsiStartsStr(const ASubText, AText: AnsiString): Boolean; overload;
function AnsiStartsText(const ASubText, AText: AnsiString): Boolean; overload;
function AnsiEndsStr(const ASubText, AText: AnsiString): Boolean; overload;
function AnsiEndsText(const ASubText, AText: AnsiString): Boolean; overload;

{ Trim removes the bytes up to the space's from both ends, TrimLeft from the start, TrimRight from the end. QuotedStr
  and AnsiQuotedStr put a quote at each end and double each inside; AnsiDequotedStr undoes it, or gives S as it is. }
function Trim(const S: AnsiString): AnsiString; overload;
function TrimLeft(const S: AnsiString): AnsiString; overload;
function TrimRight(const S: AnsiString): AnsiString; overload;
function QuotedStr(const S: AnsiString): AnsiString; overload;
function AnsiQuotedStr(const S: AnsiString; Quote: AnsiChar): AnsiString; overload;
function AnsiDequotedStr(const S: AnsiString; AQuote: AnsiChar): AnsiString; overload;

{ Format and FmtStr as SysUtils' Format; FormatBuf formats FmtLen bytes at Fmt into at most BufLen bytes at Buffer,
  giving how many it wrote; StrFmt and StrLFmt (at most MaxBufLen bytes) into Buffer with a #0 after them. }
function Format(const Fmt: AnsiString; const Args: array of const): AnsiString; overload;
procedure FmtStr(var Result: AnsiString; const Fmt: AnsiString; const Args: array of const); overload;
function FormatBuf(var Buffer; BufLen: Cardinal; const Fmt; FmtLen: Cardinal; const Args: array of const): Cardinal;
function StrFmt(Buffer, Fmt: PAnsiChar; const Args: array of const): PAnsiChar; overload;
function StrLFmt(Buffer: PAnsiChar; MaxBufLen: Cardinal; Fmt: PAnsiChar; const Args: array of const): PAnsiChar;

{ The routines of PAnsiChar, as SysUtils' of PChar: lengths, copies (StrMove's overlapping ones too), joins,
  comparisons of the bytes (with the ASCII letters' case ignored in the I ones, of MaxLen bytes at most in the L ones),
  searches, case of the ASCII letters, and an AnsiString of the bytes. AnsiStrComp, AnsiStrIComp, AnsiStrLComp and
  AnsiStrLIComp compare as AnsiCompareStr and AnsiCompareText; AnsiStrUpper and AnsiStrLower change every letter. }
function StrLen(const Str: PAnsiChar): Cardinal; overload;
function StrEnd(const Str: PAnsiChar): PAnsiChar; overload;
function StrMove(Dest: PAnsiChar; const Source: PAnsiChar; Count: Cardinal): PAnsiChar; overload;
function StrCopy(Dest: PAnsiChar; const Source: PAnsiChar): PAnsiChar; overload;
function StrECopy(Dest: PAnsiChar; const Source: PAnsiChar): PAnsiChar; overload;
function StrLCopy(Dest: PAnsiChar; const Source: PAnsiChar; MaxLen: Cardinal): PAnsiChar; overload;
function StrPCopy(Dest: PAnsiChar; const Source: AnsiString): PAnsiChar; overload;
function StrPLCopy(Dest: PAnsiChar; const Source: AnsiString; MaxLen: Cardinal): PAnsiChar; overload;
function StrCat(Dest: PAnsiChar; const Source: PAnsiChar): PAnsiChar; overload;
function StrLCat(Dest: PAnsiChar; const Source: PAnsiChar; MaxLen: Cardinal): PAnsiChar; overload;
function StrComp(const Str1, Str2: PAnsiChar): Integer; overload;
function StrIComp(const Str1, Str2: PAnsiChar): Integer; overload;
function StrLComp(const Str1, Str2: PAnsiChar; MaxLen: Cardinal): Integer; overload;
function StrLIComp(const Str1, Str2: PAnsiChar; MaxLen: Cardinal): Integer; overload;
function StrScan(const Str: PAnsiChar; Chr: AnsiChar): PAnsiChar; overload;
function StrRScan(const Str: PAnsiChar; Chr: AnsiChar): PAnsiChar; overload;
function StrPos(const Str1, Str2: PAnsiChar): PAnsiChar; overload;
function StrUpper(Str: PAnsiChar): PAnsiChar; overload;
function StrLower(Str: PAnsiChar): PAnsiChar; overload;
function StrPas(const Str: PAnsiChar): AnsiString; overload;
function AnsiStrComp(S1, S2: PAnsiChar): Integer;
function AnsiStrIComp(S1, S2: PAnsiChar): Integer;
function AnsiStrLComp(S1, S2: PAnsiChar; MaxLen: Cardinal): Integer;
function AnsiStrLIComp(S1, S2: PAnsiChar; MaxLen: Cardinal): Integer; overload;
function AnsiStrUpper(Str: PAnsiChar): PAnsiChar;
function AnsiStrLower(Str: PAnsiChar): PAnsiChar;

implementation

uses
  System.StrUtils;

function UpperCase(const S: AnsiString): AnsiString;
var
  I: Integer;
begin
  Result := S;
  for I := 1 to Length(Result) do
    if Result[I] in ['a'..'z'] then
      Result[I] := AnsiChar(Ord(Result[I]) - 32);
end;

function LowerCase(const S: AnsiString): AnsiString;
var
  I: Integer;
begin
  Result := S;
  for I := 1 to Length(Result) do
    if Result[I] in ['A'..'Z'] then
      Result[I] := AnsiChar(Ord(Result[I]) + 32);
end;

function AnsiUpperCase(const S: AnsiString): AnsiString;
begin
  Result := AnsiString(System.SysUtils.AnsiUpperCase(string(S)));
end;

function AnsiLowerCase(const S: AnsiString): AnsiString;
begin
  Result := AnsiString(System.SysUtils.AnsiLowerCase(string(S)));
end;

function CompareStr(const S1, S2: AnsiString): Integer;
var
  I, Count: Integer;
begin
  Count := Length(S1);
  if Length(S2) < Count then
    Count := Length(S2);
  for I := 1 to Count do
    if S1[I] <> S2[I] then
      Exit(Ord(S1[I]) - Ord(S2[I]));
  Result := Length(S1) - Length(S2);
end;

function CompareText(const S1, S2: AnsiString): Integer;
begin
  Result := CompareStr(UpperCase(S1), UpperCase(S2));
end;

function SameStr(const S1, S2: AnsiString): Boolean;
begin
  Result := CompareStr(S1, S2) = 0;
end;

function SameText(const S1, S2: AnsiString): Boolean;
begin
  Result := CompareText(S1, S2) = 0;
end;

function AnsiCompareStr(const S1, S2: AnsiString): Integer;
begin
  Result := System.SysUtils.AnsiCompareStr(string(S1), string(S2));
end;

function AnsiCompareText(const S1, S2: AnsiString): Integer;
begin
  Result := System.SysUtils.AnsiCompareText(string(S1), string(S2));
end;

function AnsiSameStr(const S1, S2: AnsiString): Boolean;
begin
  Result := AnsiCompareStr(S1, S2) = 0;
end;

function AnsiSameText(const S1, S2: AnsiString): Boolean;
begin
  Result := AnsiCompareText(S1, S2) = 0;
end;

function AnsiPos(const Substr, S: AnsiString): Integer;
begin
  Result := Pos(Substr, S);
end;

function StringReplace(const S, OldPattern, NewPattern: AnsiString; Flags: TReplaceFlags): AnsiString;
begin
  Result := AnsiString(System.SysUtils.StringReplace(string(S), string(OldPattern), string(NewPattern), Flags));
end;

function AnsiReplaceStr(const AText, AFromText, AToText: AnsiString): AnsiString;
begin
  Result := AnsiString(System.StrUtils.AnsiReplaceStr(string(AText), string(AFromText), string(AToText)));
end;

function AnsiReplaceText(const AText, AFromText, AToText: AnsiString): AnsiString;
begin
  Result := AnsiString(System.StrUtils.AnsiReplaceText(string(AText), string(AFromText), string(AToText)));
end;

function AnsiContainsStr(const AText, ASubText: AnsiString): Boolean;
begin
  Result := System.StrUtils.AnsiContainsStr(string(AText), string(ASubText));
end;

function AnsiContainsText(const AText, ASubText: AnsiString): Boolean;
begin
  Result := System.StrUtils.AnsiContainsText(string(AText), string(ASubText));
end;

function AnsiStartsStr(const ASubText, AText: AnsiString): Boolean;
begin
  Result := System.StrUtils.AnsiStartsStr(string(ASubText), string(AText));
end;

function AnsiStartsText(const ASubText, AText: AnsiString): Boolean;
begin
  Result := System.StrUtils.AnsiStartsText(string(ASubText), string(AText));
end;

function AnsiEndsStr(const ASubText, AText: AnsiString): Boolean;
begin
  Result := System.StrUtils.AnsiEndsStr(string(ASubText), string(AText));
end;

{ False for an empty ASubText, where System.StrUtils' AnsiEndsText of strings is True, as dcc64 37.0's. }
function AnsiEndsText(const ASubText, AText: AnsiString): Boolean;
begin
  Result := (ASubText <> '') and System.StrUtils.AnsiEndsText(string(ASubText), string(AText));
end;

function Trim(const S: AnsiString): AnsiString;
var
  First, Last: Integer;
begin
  First := 1;
  Last := Length(S);
  while (First <= Last) and (S[First] <= ' ') do
    Inc(First);
  while (Last >= First) and (S[Last] <= ' ') do
    Dec(Last);
  Result := Copy(S, First, Last - First + 1);
end;

function TrimLeft(const S: AnsiString): AnsiString;
var
  First: Integer;
begin
  First := 1;
  while (First <= Length(S)) and (S[First] <= ' ') do
    Inc(First);
  Result := Copy(S, First, Length(S) - First + 1);
end;

function TrimRight(const S: AnsiString): AnsiString;
var
  Last: Integer;
begin
  Last := Length(S);
  while (Last >= 1) and (S[Last] <= ' ') do
    Dec(Last);
  Result := Copy(S, 1, Last);
end;

function QuotedStr(const S: AnsiString): AnsiString;
begin
  // The quote an AnsiChar, so that the call takes this unit's routine, not SysUtils'.
  Result := AnsiQuotedStr(S, AnsiChar(''''));
end;

function AnsiQuotedStr(const S: AnsiString; Quote: AnsiChar): AnsiString;
var
  I: Integer;
begin
  Result := Quote;
  for I := 1 to Length(S) do
  begin
    Result := Result + S[I];
    if S[I] = Quote then
      Result := Result + Quote;
  end;
  Result := Result + Quote;
end;

function AnsiDequotedStr(const S: AnsiString; AQuote: AnsiChar): AnsiString;
var
  Quote: string;
begin
  // The quote as the code page's character, as S's are converted.
  Quote := string(AnsiString(AQuote));
  Result := AnsiString(System.SysUtils.AnsiDequotedStr(string(S), Quote[1]));
end;

function Format(const Fmt: AnsiString; const Args: array of const): AnsiString;
begin
  Result := AnsiString(System.SysUtils.Format(string(Fmt), Args));
end;

procedure FmtStr(var Result: AnsiString; const Fmt: AnsiString; const Args: array of const);
begin
  Result := Format(Fmt, Args);
end;

function FormatBuf(var Buffer; BufLen: Cardinal; const Fmt; FmtLen: Cardinal; const Args: array of const): Cardinal;
var
  Pattern, Text: AnsiString;
begin
  SetString(Pattern, PAnsiChar(@Fmt), FmtLen);
  Text := Format(Pattern, Args);
  Result := Length(Text);
  if Result > BufLen then
    Result := BufLen;
  if Result > 0 then
    Move(Text[1], Buffer, Result);
end;

function StrFmt(Buffer, Fmt: PAnsiChar; const Args: array of const): PAnsiChar;
begin
  Buffer[FormatBuf(Buffer^, MaxInt, Fmt^, System.AnsiStrings.StrLen(Fmt), Args)] := #0;
  Result := Buffer;
end;

function StrLFmt(Buffer: PAnsiChar; MaxBufLen: Cardinal; Fmt: PAnsiChar; const Args: array of const): PAnsiChar;
begin
  Buffer[FormatBuf(Buffer^, MaxBufLen, Fmt^, System.AnsiStrings.StrLen(Fmt), Args)] := #0;
  Result := Buffer;
end;

function StrLen(const Str: PAnsiChar): Cardinal;
begin
  Result := 0;
  while Str[Result] <> #0 do
    Inc(Result);
end;

function StrEnd(const Str: PAnsiChar): PAnsiChar;
begin
  Result := @Str[System.AnsiStrings.StrLen(Str)];
end;

function StrMove(Dest: PAnsiChar; const Source: PAnsiChar; Count: Cardinal): PAnsiChar;
var
  I: Integer;
begin
  // Backwards where Dest is after Source, so that an overlap is copied before it is written over.
  if NativeUInt(Dest) > NativeUInt(Source) then
    for I := Integer(Count) - 1 downto 0 do
      Dest[I] := Source[I]
  else
    for I := 0 to Integer(Count) - 1 do
      Dest[I] := Source[I];
  Result := Dest;
end;

function StrCopy(Dest: PAnsiChar; const Source: PAnsiChar): PAnsiChar;
begin
  Result := StrMove(Dest, Source, System.AnsiStrings.StrLen(Source) + 1);
end;

function StrECopy(Dest: PAnsiChar; const Source: PAnsiChar): PAnsiChar;
var
  Count: Cardinal;
begin
  Count := System.AnsiStrings.StrLen(Source);
  StrMove(Dest, Source, Count + 1);
  Result := @Dest[Count];
end;

function StrLCopy(Dest: PAnsiChar; const Source: PAnsiChar; MaxLen: Cardinal): PAnsiChar;
var
  Count: Cardinal;
begin
  Count := 0;
  while (Count < MaxLen) and (Source[Count] <> #0) do
    Inc(Count);
  StrMove(Dest, Source, Count);
  Dest[Count] := #0;
  Result := Dest;
end;

function StrPCopy(Dest: PAnsiChar; const Source: AnsiString): PAnsiChar;
begin
  Result := StrLCopy(Dest, PAnsiChar(Source), Length(Source));
end;

function StrPLCopy(Dest: PAnsiChar; const Source: AnsiString; MaxLen: Cardinal): PAnsiChar;
begin
  Result := StrLCopy(Dest, PAnsiChar(Source), MaxLen);
end;

function StrCat(Dest: PAnsiChar; const Source: PAnsiChar): PAnsiChar;
begin
  StrCopy(StrEnd(Dest), Source);
  Result := Dest;
end;

function StrLCat(Dest: PAnsiChar; const Source: PAnsiChar; MaxLen: Cardinal): PAnsiChar;
var
  Count: Cardinal;
begin
  Count := System.AnsiStrings.StrLen(Dest);
  if Count < MaxLen then
    StrLCopy(@Dest[Count], Source, MaxLen - Count);
  Result := Dest;
end;

{ The bytes of Str1 and Str2 compared up to MaxLen of them, with the ASCII letters' case ignored where NoCase. }
function CompareBytes(const Str1, Str2: PAnsiChar; MaxLen: Cardinal; NoCase: Boolean): Integer;
var
  I: Cardinal;
  A, B: AnsiChar;
begin
  I := 0;
  while I < MaxLen do
  begin
    A := Str1[I];
    B := Str2[I];
    if NoCase then
    begin
      if A in ['a'..'z'] then
        A := AnsiChar(Ord(A) - 32);
      if B in ['a'..'z'] then
        B := AnsiChar(Ord(B) - 32);
    end;
    if (A <> B) or (A = #0) then
      Exit(Ord(A) - Ord(B));
    Inc(I);
  end;
  Result := 0;
end;

function StrComp(const Str1, Str2: PAnsiChar): Integer;
begin
  Result := CompareBytes(Str1, Str2, High(Cardinal), False);
end;

function StrIComp(const Str1, Str2: PAnsiChar): Integer;
begin
  Result := CompareBytes(Str1, Str2, High(Cardinal), True);
end;

function StrLComp(const Str1, Str2: PAnsiChar; MaxLen: Cardinal): Integer;
begin
  Result := CompareBytes(Str1, Str2, MaxLen, False);
end;

function StrLIComp(const Str1, Str2: PAnsiChar; MaxLen: Cardinal): Integer;
begin
  Result := CompareBytes(Str1, Str2, MaxLen, True);
end;

function StrScan(const Str: PAnsiChar; Chr: AnsiChar): PAnsiChar;
var
  I: Integer;
begin
  I := 0;
  while Str[I] <> Chr do
  begin
    if Str[I] = #0 then
      Exit(nil);
    Inc(I);
  end;
  Result := @Str[I];
end;

function StrRScan(const Str: PAnsiChar; Chr: AnsiChar): PAnsiChar;
var
  I: Integer;
begin
  Result := nil;
  I := 0;
  repeat
    if Str[I] = Chr then
      Result := @Str[I];
    if Str[I] = #0 then
      Break;
    Inc(I);
  until False;
end;

function StrPos(const Str1, Str2: PAnsiChar): PAnsiChar;
var
  I, J: Integer;
begin
  Result := nil;
  if (Str1 = nil) or (Str2 = nil) or (Str2[0] = #0) then
    Exit;
  I := 0;
  while Str1[I] <> #0 do
  begin
    J := 0;
    while (Str2[J] <> #0) and (Str1[I + J] = Str2[J]) do
      Inc(J);
    if Str2[J] = #0 then
      Exit(@Str1[I]);
    Inc(I);
  end;
end;

function StrUpper(Str: PAnsiChar): PAnsiChar;
var
  I: Integer;
begin
  I := 0;
  while Str[I] <> #0 do
  begin
    if Str[I] in ['a'..'z'] then
      Str[I] := AnsiChar(Ord(Str[I]) - 32);
    Inc(I);
  end;
  Result := Str;
end;

function StrLower(Str: PAnsiChar): PAnsiChar;
var
  I: Integer;
begin
  I := 0;
  while Str[I] <> #0 do
  begin
    if Str[I] in ['A'..'Z'] then
      Str[I] := AnsiChar(Ord(Str[I]) + 32);
    Inc(I);
  end;
  Result := Str;
end;

function StrPas(const Str: PAnsiChar): AnsiString;
begin
  Result := Str;
end;

{ The first MaxLen bytes of Str, or all of them up to its #0. }
function Prefix(Str: PAnsiChar; MaxLen: Cardinal): AnsiString;
var
  Count: Cardinal;
begin
  Count := 0;
  while (Count < MaxLen) and (Str[Count] <> #0) do
    Inc(Count);
  SetString(Result, Str, Count);
end;

function AnsiStrComp(S1, S2: PAnsiChar): Integer;
begin
  Result := AnsiCompareStr(StrPas(S1), StrPas(S2));
end;

function AnsiStrIComp(S1, S2: PAnsiChar): Integer;
begin
  Result := AnsiCompareText(StrPas(S1), StrPas(S2));
end;

function AnsiStrLComp(S1, S2: PAnsiChar; MaxLen: Cardinal): Integer;
begin
  Result := AnsiCompareStr(Prefix(S1, MaxLen), Prefix(S2, MaxLen));
end;

function AnsiStrLIComp(S1, S2: PAnsiChar; MaxLen: Cardinal): Integer;
begin
  Result := AnsiCompareText(Prefix(S1, MaxLen), Prefix(S2, MaxLen));
end;

{ Str's bytes replaced by Text's, as long as Str's: a letter's case in a single-byte code page keeps its length. }
procedure Overwrite(Str: PAnsiChar; const Text: AnsiString);
var
  I: Integer;
begin
  for I := 0 to Length(Text) - 1 do
    if Str[I] <> #0 then
      Str[I] := Text[I + 1];
end;

function AnsiStrUpper(Str: PAnsiChar): PAnsiChar;
begin
  Overwrite(Str, AnsiUpperCase(StrPas(Str)));
  Result := Str;
end;

function AnsiStrLower(Str: PAnsiChar): PAnsiChar;
begin
  Overwrite(Str, AnsiLowerCase(StrPas(Str)));
  Result := Str;
end;

end.

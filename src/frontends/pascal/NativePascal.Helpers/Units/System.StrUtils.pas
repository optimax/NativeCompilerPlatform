unit System.StrUtils;

{ Delphi's System.StrUtils, as far as Native Pascal has it (TO-DO-PAS "Native Pascal: The Run-Time Library", its fourth
  part): a string's left, right and middle parts; whether it contains, starts or ends with another, with or without
  case; replacing, reversing, repeating and stuffing; PosEx; a string's index among others and whether it is one of
  them; SplitString; IfThen of strings; and SearchBuf. The Ansi routines are those without Ansi: strings are UTF-16, and the
  comparisons without case those of SysUtils' AnsiSameText and AnsiUpperCase. As dcc64 37.0's, an empty ASubText starts
  and ends every string (StartsStr, EndsStr) but for AnsiEndsStr, which it ends none, and is in none (ContainsStr).
  Written for Native Pascal: nothing in it is copied from Delphi's or Free Pascal's run-time libraries. }

interface

uses
  System.SysUtils, System.Types;

{ The first ACount characters, the last ACount, and ACount from AStart: as many as there are. }
function LeftStr(const AText: string; const ACount: Integer): string;
function RightStr(const AText: string; const ACount: Integer): string;
function MidStr(const AText: string; const AStart, ACount: Integer): string;
function AnsiLeftStr(const AText: string; const ACount: Integer): string;
function AnsiRightStr(const AText: string; const ACount: Integer): string;
function AnsiMidStr(const AText: string; const AStart, ACount: Integer): string;

{ Whether AText contains ASubText, starts with it and ends with it: the Str ones with case, the Text ones without. }
function ContainsStr(const AText, ASubText: string): Boolean;
function ContainsText(const AText, ASubText: string): Boolean;
function StartsStr(const ASubText, AText: string): Boolean;
function StartsText(const ASubText, AText: string): Boolean;
function EndsStr(const ASubText, AText: string): Boolean;
function EndsText(const ASubText, AText: string): Boolean;
function AnsiContainsStr(const AText, ASubText: string): Boolean; overload;
function AnsiContainsText(const AText, ASubText: string): Boolean; overload;
function AnsiStartsStr(const ASubText, AText: string): Boolean; overload;
function AnsiStartsText(const ASubText, AText: string): Boolean; overload;
function AnsiEndsStr(const ASubText, AText: string): Boolean; overload;
function AnsiEndsText(const ASubText, AText: string): Boolean; overload;

{ AText with every AFromText replaced by AToText: ReplaceStr with case, ReplaceText without. }
function ReplaceStr(const AText, AFromText, AToText: string): string;
function ReplaceText(const AText, AFromText, AToText: string): string;
function AnsiReplaceStr(const AText, AFromText, AToText: string): string; overload;
function AnsiReplaceText(const AText, AFromText, AToText: string): string; overload;

{ AText's characters in reverse order; AText ACount times; AText with ALength characters from AStart replaced by
  ASubText. }
function ReverseString(const AText: string): string;
function AnsiReverseString(const AText: string): string;
function DupeString(const AText: string; ACount: Integer): string;
function StuffString(const AText: string; AStart, ALength: Cardinal; const ASubText: string): string;

{ The position of SubStr in S from Offset on, 0 where it is not there or Offset is not in S. }
function PosEx(const SubStr, S: string; Offset: Integer = 1): Integer;

{ The index of AText among AValues, -1 where it is not one of them; whether it is one: with case, and without. }
function IndexStr(const AText: string; const AValues: array of string): Integer;
function IndexText(const AText: string; const AValues: array of string): Integer;
function MatchStr(const AText: string; const AValues: array of string): Boolean;
function MatchText(const AText: string; const AValues: array of string): Boolean;
function AnsiIndexStr(const AText: string; const AValues: array of string): Integer;
function AnsiIndexText(const AText: string; const AValues: array of string): Integer;
function AnsiMatchStr(const AText: string; const AValues: array of string): Boolean;
function AnsiMatchText(const AText: string; const AValues: array of string): Boolean;

{ S's parts between any of Delimiters' characters, an empty one between two that are next to each other; none of an
  empty S. }
function SplitString(const S, Delimiters: string): TStringDynArray;

{ ATrue where AValue is True, else AFalse. }
function IfThen(AValue: Boolean; const ATrue: string; AFalse: string = ''): string; overload;

type
  { How SearchBuf searches: forward, with case, for a whole word (the enumeration's name is Delphi's, as Delphi spells it). }
  TStringSeachOption = (soDown, soMatchCase, soWholeWord);
  TStringSearchOptions = set of TStringSeachOption;

{ The first place of SearchString in Buf's BufLen characters, nil where it is not there or is empty, as Delphi 13's
  (TO-DO-PAS "Compile VCL: The Run-Time Library's Names the VCL Uses That npas's Units Lack", from dcc64 37.0's
  probes). With soDown it searches forward from the selection's end (SelStart + SelLength) to the last place where the
  string fits in BufLen characters; without, backward from the place where a string ending at SelStart starts (none
  beyond BufLen) to the buffer's start. Without soMatchCase characters are compared in their upper case, as AnsiUpperCase
  gives it. With soWholeWord a place counts where a word starts there (at the buffer's start, or after a character that
  is no letter or decimal digit, System.Character's IsLetterOrDigit, at a letter or a digit; forward, the place after
  the last one too, and backward, the buffer's start, whatever is there) and the string ends one (at BufLen or later, or
  before a character that is no letter or digit). The characters compared are read where the place gives them, past
  BufLen too, as Delphi's reads them. }
function SearchBuf(Buf: PChar; BufLen: Integer; SelStart, SelLength: Integer; SearchString: String;
  Options: TStringSearchOptions = [soDown]): PChar; overload;

implementation

uses
  System.Character;

const
  LOCALE_INVARIANT = $007F;
  LCMAP_UPPERCASE = $200;

{$IFDEF POSIX}
function LCMapStringW(Locale, Flags: Cardinal; Source: PChar; SourceCount: Integer; Dest: PChar; DestCount: Integer): Integer;
var
  I: Integer;
  C: Char;
begin
  if SourceCount < 0 then
  begin
    SourceCount := 0;
    while PChar(NativeUInt(Source) + NativeUInt(SourceCount) * 2)^ <> #0 do Inc(SourceCount);
  end;
  if (Dest <> nil) and (DestCount > 0) then
  begin
    for I := 0 to SourceCount - 1 do
    begin
      if I >= DestCount then Break;
      C := PChar(NativeUInt(Source) + NativeUInt(I) * 2)^;
      if ((Flags and LCMAP_UPPERCASE) <> 0) and (C >= 'a') and (C <= 'z') then
        C := Char(Ord(C) - 32);
      PChar(NativeUInt(Dest) + NativeUInt(I) * 2)^ := C;
    end;
  end;
  Result := SourceCount;
end;
{$ELSE}
function LCMapStringW(Locale, Flags: Cardinal; Source: PChar; SourceCount: Integer; Dest: PChar; DestCount: Integer): Integer;
  stdcall; external 'kernel32.dll' name 'LCMapStringW';
{$ENDIF}

function LeftStr(const AText: string; const ACount: Integer): string;
begin
  Result := Copy(AText, 1, ACount);
end;

function RightStr(const AText: string; const ACount: Integer): string;
begin
  if ACount <= 0 then
    Result := ''
  else if ACount >= Length(AText) then
    Result := AText
  else
    Result := Copy(AText, Length(AText) - ACount + 1, ACount);
end;

function MidStr(const AText: string; const AStart, ACount: Integer): string;
begin
  Result := Copy(AText, AStart, ACount);
end;

function AnsiLeftStr(const AText: string; const ACount: Integer): string;
begin
  Result := LeftStr(AText, ACount);
end;

function AnsiRightStr(const AText: string; const ACount: Integer): string;
begin
  Result := RightStr(AText, ACount);
end;

function AnsiMidStr(const AText: string; const AStart, ACount: Integer): string;
begin
  Result := MidStr(AText, AStart, ACount);
end;

function ContainsStr(const AText, ASubText: string): Boolean;
begin
  Result := Pos(ASubText, AText) > 0;
end;

function ContainsText(const AText, ASubText: string): Boolean;
begin
  Result := Pos(AnsiUpperCase(ASubText), AnsiUpperCase(AText)) > 0;
end;

function StartsStr(const ASubText, AText: string): Boolean;
begin
  Result := Copy(AText, 1, Length(ASubText)) = ASubText;
end;

function StartsText(const ASubText, AText: string): Boolean;
begin
  Result := (Length(ASubText) <= Length(AText)) and AnsiSameText(Copy(AText, 1, Length(ASubText)), ASubText);
end;

{ Whether AText ends with ASubText: True for an empty ASubText, as StartsStr is, and as dcc64 37.0's EndsStr and EndsText
  are (TO-DO-PAS "Native Pascal: MathStrUtils' Expected Output Beside dcc64's"). }
function EndsStr(const ASubText, AText: string): Boolean;
begin
  Result := (Length(ASubText) <= Length(AText))
    and (Copy(AText, Length(AText) - Length(ASubText) + 1, Length(ASubText)) = ASubText);
end;

function EndsText(const ASubText, AText: string): Boolean;
begin
  Result := (Length(ASubText) <= Length(AText))
    and AnsiSameText(Copy(AText, Length(AText) - Length(ASubText) + 1, Length(ASubText)), ASubText);
end;

function AnsiContainsStr(const AText, ASubText: string): Boolean;
begin
  Result := ContainsStr(AText, ASubText);
end;

function AnsiContainsText(const AText, ASubText: string): Boolean;
begin
  Result := ContainsText(AText, ASubText);
end;

function AnsiStartsStr(const ASubText, AText: string): Boolean;
begin
  Result := StartsStr(ASubText, AText);
end;

function AnsiStartsText(const ASubText, AText: string): Boolean;
begin
  Result := StartsText(ASubText, AText);
end;

{ False for an empty ASubText, where EndsStr, AnsiEndsText and the Starts functions are True, as dcc64 37.0's. }
function AnsiEndsStr(const ASubText, AText: string): Boolean;
begin
  Result := (ASubText <> '') and EndsStr(ASubText, AText);
end;

function AnsiEndsText(const ASubText, AText: string): Boolean;
begin
  Result := EndsText(ASubText, AText);
end;

function ReplaceStr(const AText, AFromText, AToText: string): string;
begin
  Result := StringReplace(AText, AFromText, AToText, [rfReplaceAll]);
end;

function ReplaceText(const AText, AFromText, AToText: string): string;
begin
  Result := StringReplace(AText, AFromText, AToText, [rfReplaceAll, rfIgnoreCase]);
end;

function AnsiReplaceStr(const AText, AFromText, AToText: string): string;
begin
  Result := ReplaceStr(AText, AFromText, AToText);
end;

function AnsiReplaceText(const AText, AFromText, AToText: string): string;
begin
  Result := ReplaceText(AText, AFromText, AToText);
end;

function ReverseString(const AText: string): string;
var
  I, N: Integer;
begin
  N := Length(AText);
  SetLength(Result, N);
  for I := 1 to N do
    Result[I] := AText[N - I + 1];
end;

function AnsiReverseString(const AText: string): string;
begin
  Result := ReverseString(AText);
end;

function DupeString(const AText: string; ACount: Integer): string;
var
  I: Integer;
begin
  Result := '';
  for I := 1 to ACount do
    Result := Result + AText;
end;

function StuffString(const AText: string; AStart, ALength: Cardinal; const ASubText: string): string;
begin
  Result := Copy(AText, 1, Integer(AStart) - 1) + ASubText + Copy(AText, Integer(AStart + ALength), MaxInt);
end;

function PosEx(const SubStr, S: string; Offset: Integer): Integer;
begin
  Result := Pos(SubStr, S, Offset);
end;

function IndexStr(const AText: string; const AValues: array of string): Integer;
var
  I: Integer;
begin
  for I := 0 to High(AValues) do
    if AValues[I] = AText then
      Exit(I);
  Result := -1;
end;

function IndexText(const AText: string; const AValues: array of string): Integer;
var
  I: Integer;
begin
  for I := 0 to High(AValues) do
    if AnsiSameText(AValues[I], AText) then
      Exit(I);
  Result := -1;
end;

function MatchStr(const AText: string; const AValues: array of string): Boolean;
begin
  Result := IndexStr(AText, AValues) <> -1;
end;

function MatchText(const AText: string; const AValues: array of string): Boolean;
begin
  Result := IndexText(AText, AValues) <> -1;
end;

function AnsiIndexStr(const AText: string; const AValues: array of string): Integer;
begin
  Result := IndexStr(AText, AValues);
end;

function AnsiIndexText(const AText: string; const AValues: array of string): Integer;
begin
  Result := IndexText(AText, AValues);
end;

function AnsiMatchStr(const AText: string; const AValues: array of string): Boolean;
begin
  Result := MatchStr(AText, AValues);
end;

function AnsiMatchText(const AText: string; const AValues: array of string): Boolean;
begin
  Result := MatchText(AText, AValues);
end;

function SplitString(const S, Delimiters: string): TStringDynArray;
var
  I, Count, Start: Integer;
begin
  if S = '' then
    Exit(nil);
  Count := 1;
  for I := 1 to Length(S) do
    if Pos(S[I], Delimiters) > 0 then
      Inc(Count);
  SetLength(Result, Count);
  Count := 0;
  Start := 1;
  for I := 1 to Length(S) do
    if Pos(S[I], Delimiters) > 0 then
    begin
      Result[Count] := Copy(S, Start, I - Start);
      Inc(Count);
      Start := I + 1;
    end;
  Result[Count] := Copy(S, Start, MaxInt);
end;

function IfThen(AValue: Boolean; const ATrue: string; AFalse: string): string;
begin
  if AValue then Result := ATrue else Result := AFalse;
end;

{ A character in its upper case, as AnsiUpperCase maps it, for SearchBuf's comparisons without case. }
function SearchUpper(C: Char): Char;
begin
  if Ord(C) < $80 then
  begin
    if (C >= 'a') and (C <= 'z') then
      Result := Char(Ord(C) - 32)
    else
      Result := C;
  end
  else if LCMapStringW(LOCALE_INVARIANT, LCMAP_UPPERCASE, @C, 1, @Result, 1) <> 1 then
    Result := C;
end;

function SearchBuf(Buf: PChar; BufLen: Integer; SelStart, SelLength: Integer; SearchString: String;
  Options: TStringSearchOptions): PChar;
var
  Count, Place, Last, Step, I: Integer;
  Whole, Fits: Boolean;
  Wanted: string;
  C: Char;
begin
  Result := nil;
  Count := Length(SearchString);
  if (Count = 0) or (BufLen <= 0) then
    Exit;
  Whole := soWholeWord in Options;
  if soDown in Options then
  begin
    Place := SelStart + SelLength;
    Last := BufLen - Count;
    if (Place < 0) or (Place > Last) then
      Exit;
    if Whole then
      Inc(Last);
    Step := 1;
  end
  else
  begin
    Place := SelStart - Count + 1;
    if (Place < 0) or (Place > BufLen) then
      Exit;
    Last := 0;
    Step := -1;
  end;
  Wanted := SearchString;
  if not (soMatchCase in Options) then
    for I := 1 to Count do
      Wanted[I] := SearchUpper(Wanted[I]);
  while True do
  begin
    Fits := True;
    if Whole then
    begin
      if Step = 1 then
        Fits := ((Place = 0) or not Buf[Place - 1].IsLetterOrDigit) and ((Place = Last) or Buf[Place].IsLetterOrDigit)
      else
        Fits := (Place = 0) or (not Buf[Place - 1].IsLetterOrDigit and Buf[Place].IsLetterOrDigit);
    end;
    if Fits then
    begin
      I := 0;
      while Fits and (I < Count) do
      begin
        C := Buf[Place + I];
        if not (soMatchCase in Options) then
          C := SearchUpper(C);
        Fits := C = Wanted[I + 1];
        Inc(I);
      end;
      if Fits and Whole then
        Fits := (Place + Count >= BufLen) or not Buf[Place + Count].IsLetterOrDigit;
      if Fits then
        Exit(@Buf[Place]);
    end;
    if Place = Last then
      Break;
    Inc(Place, Step);
  end;
end;

end.

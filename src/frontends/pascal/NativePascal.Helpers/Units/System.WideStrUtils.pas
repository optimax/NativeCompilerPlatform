unit System.WideStrUtils;

{ Delphi's System.WideStrUtils, as far as the VCL uses it (TO-DO-PAS "Compile VCL: System.MaskUtils and
  System.WideStrUtils"): its routines of strings of WideChar that end with #0 (PWideChar), of which Vcl.Dialogs calls
  WStrPLCopy. A PWideChar is a PChar, so each is System.SysUtils' routine of PChar of its name without the W, as
  Delphi's are, dcc64 37.0's output showed: WStrLen the count of characters, WStrEnd the address of the #0, WStrMove
  Count characters copied, overlapping or not, WStrCopy, WStrLCopy (at most MaxLen characters), WStrPCopy and WStrPLCopy
  (a WideString's characters, at most MaxLen) copies with a #0, WStrCat a string appended, each giving Dest; WStrComp
  the difference of the first characters that differ, WStrScan the first of a character (#0's the end), WStrPos the
  first of a string (nil for none and for an empty one); WStrAlloc a buffer of Size characters, WStrBufSize that Size,
  WStrNew a copy in one (nil for nil), WStrDispose a buffer freed. Not provided, since the VCL does not use them: the
  unit's UTF-8 routines and encodings (UTF8LowerCase, UTF8UpperCase, AnsiToUtf8Ex, Utf8ToAnsiEx, TEncodeType,
  DetectUTF8Encoding, IsUTF8String, HasExtendCharacter, HasUTF8BOM, the streams' conversions, sUTF8BOMString,
  IsUTF8LeadByte, IsUTF8TrailByte, UTF8CharSize, UTF8CharLength), its WideString routines (WideLastChar,
  WideQuotedStr, WideExtractQuotedStr, WideDequotedStr, WideAdjustLineBreaks, WideStringReplace, WideReplaceStr,
  WideReplaceText, LoadWideStr, LoadResWideString) and InOpSet, InOpArray and CharSet. Written for Native Pascal:
  nothing in it is copied from Delphi's run-time library. }

interface

function WStrAlloc(Size: Cardinal): PWideChar;
function WStrBufSize(const Str: PWideChar): Cardinal;
function WStrMove(Dest: PWideChar; const Source: PWideChar; Count: Cardinal): PWideChar;
function WStrNew(const Str: PWideChar): PWideChar;
procedure WStrDispose(Str: PWideChar);

function WStrLen(const Str: PWideChar): Cardinal;

function WStrEnd(const Str: PWideChar): PWideChar;
function WStrCat(Dest: PWideChar; const Source: PWideChar): PWideChar;
function WStrCopy(Dest: PWideChar; const Source: PWideChar): PWideChar;
function WStrLCopy(Dest: PWideChar; const Source: PWideChar; MaxLen: Cardinal): PWideChar;

function WStrPCopy(Dest: PWideChar; const Source: WideString): PWideChar;

function WStrPLCopy(Dest: PWideChar; const Source: WideString; MaxLen: Cardinal): PWideChar;
function WStrScan(Str: PWideChar; Chr: WideChar): PWideChar;

function WStrComp(const Str1, Str2: PWideChar): Integer;
function WStrPos(const Str1, Str2: PWideChar): PWideChar;

implementation

uses
  System.SysUtils;

function WStrAlloc(Size: Cardinal): PWideChar;
begin
  Result := StrAlloc(Size);
end;

function WStrBufSize(const Str: PWideChar): Cardinal;
begin
  Result := StrBufSize(Str);
end;

function WStrMove(Dest: PWideChar; const Source: PWideChar; Count: Cardinal): PWideChar;
begin
  Result := StrMove(Dest, Source, Count);
end;

function WStrNew(const Str: PWideChar): PWideChar;
begin
  Result := StrNew(Str);
end;

procedure WStrDispose(Str: PWideChar);
begin
  StrDispose(Str);
end;

function WStrLen(const Str: PWideChar): Cardinal;
begin
  Result := StrLen(Str);
end;

function WStrEnd(const Str: PWideChar): PWideChar;
begin
  Result := StrEnd(Str);
end;

function WStrCat(Dest: PWideChar; const Source: PWideChar): PWideChar;
begin
  Result := StrCat(Dest, Source);
end;

function WStrCopy(Dest: PWideChar; const Source: PWideChar): PWideChar;
begin
  Result := StrCopy(Dest, Source);
end;

function WStrLCopy(Dest: PWideChar; const Source: PWideChar; MaxLen: Cardinal): PWideChar;
begin
  Result := StrLCopy(Dest, Source, MaxLen);
end;

function WStrPCopy(Dest: PWideChar; const Source: WideString): PWideChar;
begin
  Result := StrPCopy(Dest, Source);
end;

function WStrPLCopy(Dest: PWideChar; const Source: WideString; MaxLen: Cardinal): PWideChar;
begin
  Result := StrPLCopy(Dest, Source, MaxLen);
end;

function WStrScan(Str: PWideChar; Chr: WideChar): PWideChar;
begin
  Result := StrScan(Str, Chr);
end;

function WStrComp(const Str1, Str2: PWideChar): Integer;
begin
  Result := StrComp(Str1, Str2);
end;

function WStrPos(const Str1, Str2: PWideChar): PWideChar;
begin
  Result := StrPos(Str1, Str2);
end;

end.

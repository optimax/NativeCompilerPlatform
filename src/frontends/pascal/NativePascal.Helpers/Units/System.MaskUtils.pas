unit System.MaskUtils;

{ Delphi's System.MaskUtils (TO-DO-PAS "Compile VCL: System.MaskUtils and System.WideStrUtils"): the edit masks that
  Vcl.Mask's TMaskEdit edits its text with. A mask is its characters, then up to two fields after MaskFieldSeparator:
  whether the literals are saved with the text (MaskNoSave, '0', says not) and the blank shown for a character not yet
  typed (DefaultBlank otherwise); the fields are found among the mask's last four characters only. In the mask, ! says
  that optional characters are blanks at the start rather than the end, > and < that the characters after them are upper
  or lower case (<> neither), \ that the character after it is a literal; L, A, C and 0 are a letter, a letter or digit,
  any character and a digit to be typed, l, a, c, 9 and # the same optional (# a digit or a sign); : and / are the
  time's and the date's separators of FormatSettings; any other character is a literal. The routines classify a mask's
  characters, turn the offsets of a mask's characters into those of its text and back, and format a value with a mask:
  MaskDoFormatText fills the mask's places with the value's characters in order (from the end where ! is), its extra
  characters kept; PadInputLiterals takes a text that holds the mask's literals and puts each part between them in its
  place, cut or padded with the blank. What they do is what Delphi's do, Delphi's quirks included, as dcc64 37.0's
  output showed it for every mask of up to seven characters of a mask's kinds and for twenty thousand longer ones.
  Written for Native Pascal from the unit's interface and that output: nothing in it is copied from Delphi's run-time
  library. }

interface

const
  mDirReverse = '!';
  mDirUpperCase = '>';
  mDirLowerCase = '<';
  mDirLiteral = '\';

  mMskAlpha = 'L';
  mMskAlphaOpt = 'l';
  mMskAlphaNum = 'A';
  mMskAlphaNumOpt = 'a';
  mMskAscii = 'C';
  mMskAsciiOpt = 'c';
  mMskNumeric = '0';
  mMskNumericOpt = '9';
  mMskNumSymOpt = '#';

  mMskTimeSeparator = ':';
  mMskDateSeparator = '/';

type
  TMaskCharType = (mcNone, mcLiteral, mcIntlLiteral, mcDirective, mcMask, mcMaskOpt, mcFieldSeparator, mcField);
  TMaskDirective = (mdReverseDir, mdUpperCase, mdLowerCase, mdLiteralChar);
  TMaskDirectives = set of TMaskDirective;
  TMaskedText = type string;
  TEditMask = type string;

function FormatMaskText(const EditMask: string; const Value: string): string;
function MaskGetMaskSave(const EditMask: string): Boolean;
function MaskGetMaskBlank(const EditMask: string): Char;
function MaskGetFldSeparator(const EditMask: string): Integer;
function PadInputLiterals(const EditMask: String; const Value: string; Blank: Char): string;
function MaskOffsetToOffset(const EditMask: String; MaskOffset: Integer): Integer;
function MaskOffsetToWideOffset(const EditMask: String; MaskOffset: Integer): Integer;
function IsLiteralChar(const EditMask: string; Offset: Integer): Boolean;
function MaskGetCharType(const EditMask: string; MaskOffset: Integer): TMaskCharType;
function MaskGetCurrentDirectives(const EditMask: string; MaskOffset: Integer): TMaskDirectives;
function MaskIntlLiteralToChar(IChar: Char): Char;
function OffsetToMaskOffset(const EditMask: string; Offset: Integer): Integer;
function MaskDoFormatText(const EditMask: string; const Value: string; Blank: Char): string;

var
  DefaultBlank: Char = '_';
  MaskFieldSeparator: Char = ';';
  MaskNoSave: Char = '0';

implementation

uses
  System.SysUtils;

{ A mask's character at Index, from 1; #0 outside it. }
function CharAt(const EditMask: string; Index: Integer): Char;
begin
  if (Index >= 1) and (Index <= Length(EditMask)) then
    Result := EditMask[Index]
  else
    Result := #0;
end;

{ Whether the character at Index follows a backslash that does not itself follow one: a literal, whatever it is. }
function IsEscaped(const EditMask: string; Index: Integer): Boolean;
begin
  Result := (CharAt(EditMask, Index - 1) = mDirLiteral) and (CharAt(EditMask, Index - 2) <> mDirLiteral);
end;

{ Whether the character at Index separates the fields: MaskFieldSeparator, not escaped. }
function IsSeparator(const EditMask: string; Index: Integer): Boolean;
begin
  Result := (CharAt(EditMask, Index) = MaskFieldSeparator) and not IsEscaped(EditMask, Index);
end;

{ The first of the fields' separators: the first among the mask's last four characters, in a mask of four or more. }
function MaskGetFldSeparator(const EditMask: string): Integer;
var
  Last, I: Integer;
begin
  Last := Length(EditMask);
  if Last >= 4 then
    for I := Last - 3 to Last do
      if IsSeparator(EditMask, I) then
        Exit(I);
  Result := -1;
end;

{ Whether the text keeps the mask's literals: not where the character after the separator before the last one of the
  last four characters (after the last one where there is only one) is MaskNoSave. }
function MaskGetMaskSave(const EditMask: string): Boolean;
var
  Last, I, Previous, Latest, Field: Integer;
begin
  Result := True;
  Last := Length(EditMask);
  if Last < 4 then
    Exit;
  Previous := 0;
  Latest := 0;
  for I := Last - 3 to Last do
    if IsSeparator(EditMask, I) then
    begin
      Previous := Latest;
      Latest := I;
    end;
  if Latest = 0 then
    Exit;
  if Previous > 0 then
    Field := Previous
  else
    Field := Latest;
  if (Field < Last) and (EditMask[Field + 1] = MaskNoSave) then
    Result := False;
end;

{ The last character where a separator is before it and another one or two characters before that; DefaultBlank
  otherwise. }
function MaskGetMaskBlank(const EditMask: string): Char;
var
  Last: Integer;
begin
  Last := Length(EditMask);
  if (Last >= 4) and IsSeparator(EditMask, Last - 1) and (IsSeparator(EditMask, Last - 2) or IsSeparator(EditMask, Last - 3)) then
    Result := EditMask[Last]
  else
    Result := DefaultBlank;
end;

{ What the character at MaskOffset is. Among the last four characters, a separator and a character after a separator
  (not after a backslash) are the fields'; elsewhere such a character is what it is. }
function MaskGetCharType(const EditMask: string; MaskOffset: Integer): TMaskCharType;
var
  Last: Integer;
  C: Char;
begin
  Last := Length(EditMask);
  if MaskOffset > Last then
    Exit(mcNone);
  C := CharAt(EditMask, MaskOffset);
  if (Last >= 4) and (MaskOffset >= Last - 3) then
  begin
    if (C = MaskFieldSeparator) and not IsEscaped(EditMask, MaskOffset) then
      Exit(mcFieldSeparator);
    if (CharAt(EditMask, MaskOffset - 1) = MaskFieldSeparator) and (CharAt(EditMask, MaskOffset - 2) <> mDirLiteral) then
      Exit(mcField);
  end;
  if IsEscaped(EditMask, MaskOffset) then
    Exit(mcLiteral);
  case C of
    mDirReverse, mDirUpperCase, mDirLowerCase, mDirLiteral:
      Result := mcDirective;
    mMskAlpha, mMskAlphaNum, mMskAscii, mMskNumeric:
      Result := mcMask;
    mMskAlphaOpt, mMskAlphaNumOpt, mMskAsciiOpt, mMskNumericOpt, mMskNumSymOpt:
      Result := mcMaskOpt;
    mMskTimeSeparator, mMskDateSeparator:
      Result := mcIntlLiteral;
  else
    Result := mcLiteral;
  end;
end;

{ The directives in force at MaskOffset: mdReverseDir where the mask holds a ! anywhere; the case that the > and < before
  MaskOffset leave, escaped or not, a > right after a < ending both; mdLiteralChar where the character is a literal. }
function MaskGetCurrentDirectives(const EditMask: string; MaskOffset: Integer): TMaskDirectives;
var
  I, Last: Integer;
  Upper, Lower: Boolean;
begin
  Result := [];
  if Pos(mDirReverse, EditMask) > 0 then
    Include(Result, mdReverseDir);
  Upper := False;
  Lower := False;
  Last := MaskOffset - 1;
  if Last > Length(EditMask) then
    Last := Length(EditMask);
  for I := 1 to Last do
    if EditMask[I] = mDirUpperCase then
    begin
      Upper := CharAt(EditMask, I - 1) <> mDirLowerCase;
      Lower := False;
    end
    else if EditMask[I] = mDirLowerCase then
    begin
      Upper := False;
      Lower := True;
    end;
  if Upper then
    Include(Result, mdUpperCase);
  if Lower then
    Include(Result, mdLowerCase);
  if MaskGetCharType(EditMask, MaskOffset) = mcLiteral then
    Include(Result, mdLiteralChar);
end;

function MaskIntlLiteralToChar(IChar: Char): Char;
begin
  case IChar of
    mMskTimeSeparator:
      Result := FormatSettings.TimeSeparator;
    mMskDateSeparator:
      Result := FormatSettings.DateSeparator;
  else
    Result := IChar;
  end;
end;

{ The count of the text's characters up to MaskOffset: the mask's characters that are no directives and no fields'. }
function MaskOffsetToOffset(const EditMask: String; MaskOffset: Integer): Integer;
var
  I: Integer;
begin
  Result := 0;
  for I := 1 to MaskOffset do
    if not (MaskGetCharType(EditMask, I) in [mcDirective, mcFieldSeparator, mcField]) then
      Inc(Result);
end;

function MaskOffsetToWideOffset(const EditMask: String; MaskOffset: Integer): Integer;
begin
  Result := MaskOffsetToOffset(EditMask, MaskOffset);
end;

{ The mask's character of the text's character Offset, from 0: counted among the mask's characters that are no
  directives, the fields' too, as Delphi's counts them; the mask's last character for the offset after the text's last
  one, -1 beyond it. }
function OffsetToMaskOffset(const EditMask: string; Offset: Integer): Integer;
var
  I, Count: Integer;
begin
  if Offset > MaskOffsetToOffset(EditMask, Length(EditMask)) then
    Exit(-1);
  Count := 0;
  for I := 1 to Length(EditMask) do
    if MaskGetCharType(EditMask, I) <> mcDirective then
    begin
      if Count >= Offset then
        Exit(I);
      Inc(Count);
    end;
  Result := Length(EditMask);
end;

function IsLiteralChar(const EditMask: string; Offset: Integer): Boolean;
var
  MaskOffset: Integer;
begin
  MaskOffset := OffsetToMaskOffset(EditMask, Offset);
  Result := (MaskOffset >= 1) and (MaskGetCharType(EditMask, MaskOffset) in [mcLiteral, mcIntlLiteral]);
end;

function MaskDoFormatText(const EditMask: string; const Value: string; Blank: Char): string;
var
  I, Next: Integer;
begin
  Result := '';
  if Pos(mDirReverse, EditMask) > 0 then
  begin
    // From the end: the value's last characters in the mask's last places, those left over before them.
    Next := Length(Value);
    for I := Length(EditMask) downto 1 do
      case MaskGetCharType(EditMask, I) of
        mcLiteral, mcIntlLiteral:
          Result := MaskIntlLiteralToChar(EditMask[I]) + Result;
        mcMask, mcMaskOpt:
          if Next >= 1 then
          begin
            Result := Value[Next] + Result;
            Dec(Next);
          end
          else
            Result := Blank + Result;
      end;
    Result := Copy(Value, 1, Next) + Result;
  end
  else
  begin
    Next := 1;
    for I := 1 to Length(EditMask) do
      case MaskGetCharType(EditMask, I) of
        mcLiteral, mcIntlLiteral:
          Result := Result + MaskIntlLiteralToChar(EditMask[I]);
        mcMask, mcMaskOpt:
          if Next <= Length(Value) then
          begin
            Result := Result + Value[Next];
            Inc(Next);
          end
          else
            Result := Result + Blank;
      end;
    Result := Result + Copy(Value, Next, MaxInt);
  end;
end;

{ Count places of a part of the text: its first characters and blanks after them, or, where Reverse, its last characters
  and blanks before them. }
function FitPart(const Part: string; Count: Integer; Blank: Char; Reverse: Boolean): string;
begin
  if Reverse then
  begin
    if Length(Part) > Count then
      Result := Copy(Part, Length(Part) - Count + 1, Count)
    else
      Result := StringOfChar(Blank, Count - Length(Part)) + Part;
  end
  else if Length(Part) > Count then
    Result := Copy(Part, 1, Count)
  else
    Result := Part + StringOfChar(Blank, Count - Length(Part));
end;

{ The index of Ch in Value from Start, 0 where it is not there. }
function FindFrom(Ch: Char; const Value: string; Start: Integer): Integer;
var
  I: Integer;
begin
  for I := Start to Length(Value) do
    if Value[I] = Ch then
      Exit(I);
  Result := 0;
end;

{ The text cut into parts at the mask's literals, each literal found in it from where the last one was (or the text's
  end where it is not there), each part in the places before its literal, the rest in the places after the last. A
  space in a place where IsLiteralChar says the text holds no literal is a blank, as Delphi's has it, a literal space
  after the fields included. }
function PadInputLiterals(const EditMask: String; const Value: string; Blank: Char): string;
var
  I, Places, Next, Found, Offset: Integer;
  Reverse: Boolean;
  Literal: Char;
  Part: string;
begin
  Reverse := Pos(mDirReverse, EditMask) > 0;
  Result := '';
  Places := 0;
  Next := 1;
  for I := 1 to Length(EditMask) do
    case MaskGetCharType(EditMask, I) of
      mcMask, mcMaskOpt:
        Inc(Places);
      mcLiteral, mcIntlLiteral:
        begin
          Literal := MaskIntlLiteralToChar(EditMask[I]);
          Found := FindFrom(Literal, Value, Next);
          if Found > 0 then
          begin
            Part := Copy(Value, Next, Found - Next);
            Next := Found + 1;
          end
          else
          begin
            Part := Copy(Value, Next, MaxInt);
            Next := Length(Value) + 1;
          end;
          Result := Result + FitPart(Part, Places, Blank, Reverse) + Literal;
          Places := 0;
        end;
    end;
  Result := Result + FitPart(Copy(Value, Next, MaxInt), Places, Blank, Reverse);
  for Offset := 0 to Length(Result) - 1 do
    if (Result[Offset + 1] = ' ') and not IsLiteralChar(EditMask, Offset) then
      Result[Offset + 1] := Blank;
end;

function FormatMaskText(const EditMask: string; const Value: string): string;
begin
  if MaskGetMaskSave(EditMask) then
    Result := PadInputLiterals(EditMask, Value, ' ')
  else
    Result := MaskDoFormatText(EditMask, Value, ' ');
end;

end.

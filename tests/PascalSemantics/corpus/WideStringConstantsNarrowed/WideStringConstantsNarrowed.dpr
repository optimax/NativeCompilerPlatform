program WideStringConstantsNarrowed;

{ A UTF-16 constant narrowed to a string of bytes, warned of as dcc64 37.0 warns (TO-DO-PAS "Native Pascal: W1058 and
  W1062 for a Wide Character Constant Given to an AnsiString or a ShortString"): given to an AnsiString, a RawByteString
  or an AnsiString(N), W1058 naming the constant's type and the string's, then W1062, where a character above #$FF has no
  byte in the string's code page; given to a short string, W1062 twice; beside one in + or a comparison, W1062 alone,
  twice beside a short string. Nothing for a UTF8String, nor for characters of #$FF or below or that the code page holds
  (#$20AC of 1252, #$0410 of 1251, #$2591 of 437). }

{$APPTYPE CONSOLE}

type
  TShort = string[20];
  T1251 = type AnsiString(1251);
  T437 = type AnsiString(437);
  TMyAnsi = AnsiString;
  TMyDistinct = type AnsiString;
  TRec = record
    F: AnsiString;
  end;

const
  KC = #300;
  KS = 'a' + #300;
  KE = #$20AC;
  TS: AnsiString = #300;
  TSS: ShortString = #300;

procedure TakeAnsi(const S: AnsiString);
begin
end;

procedure TakeShort(S: ShortString);
begin
end;

procedure TakeDefault(const S: AnsiString = #300);
begin
end;

function GetAnsi: AnsiString;
begin
  Result := #300;
end;

function GetShort: ShortString;
begin
  Exit(#300);
end;

var
  S: AnsiString;
  Initialized: AnsiString = 'b' + #301;
  SS: ShortString;
  T: TShort;
  R: RawByteString;
  U8: UTF8String;
  W: WideString;
  U: string;
  S1251: T1251;
  S437: T437;
  MA: TMyAnsi;
  MD: TMyDistinct;
  Rec: TRec;
  B: Boolean;
begin
  S := #300;
  S := 'a' + #300;
  S := KC;
  S := KS;
  S := 'abc' + #300 + 'def' + #301;
  S := #$0410;
  S := WideString(#300);
  S := string(#300);
  SS := #300;
  SS := KS;
  T := #300;
  R := #300;
  S1251 := #300;
  S437 := #$20AC;
  MA := #300;
  MD := #300;
  Rec.F := #300;
  TakeAnsi(#300);
  TakeShort(#300);
  S := S + #300;
  S := #300 + S;
  S := S + 'a' + #300;
  B := S = #300;
  B := #300 < S;
  SS := SS + #300;
  B := SS = #300;
  Writeln(S + #300);
  S := KE;
  S := #200;
  S := #$80;
  S := 'abc';
  SS := KE;
  U8 := #300;
  U8 := U8 + #300;
  W := #300;
  U := #300;
  S1251 := #$0410;
  S437 := #$2591;
  Writeln(S, Initialized, SS, T, R, U8, W, U, S1251, S437, MA, MD, Rec.F, B, TS, TSS, GetAnsi, GetShort);
  TakeDefault;
end.

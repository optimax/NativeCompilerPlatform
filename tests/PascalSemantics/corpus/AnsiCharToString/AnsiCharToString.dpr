program AnsiCharToString;

{ An AnsiChar that is no constant given to a string, as dcc64 37.0 warns of its conversion (TO-DO-PAS "Native Pascal:
  W1057 for an AnsiChar Variable Given to a string"): W1057 'AnsiChar' to 'string' or 'WideString', assigned, passed,
  as a function's result, a typed constant's value or an element of an array of AnsiChar; nothing to a byte string or
  a short string, nor for an AnsiChar constant. }

{$APPTYPE CONSOLE}

type
  TAnsiLetter = AnsiChar;

const
  KA: AnsiChar = 'k';
  KB = AnsiChar(#200);

procedure TakeS(const X: string); begin end;
procedure TakeW(X: WideString); begin end;
procedure TakeA(const X: AnsiString); begin end;

function GetS(X: AnsiChar): string;
begin
  Result := X;
end;

function GetW(X: AnsiChar): WideString;
begin
  Exit(X);
end;

var
  S: string;
  W: WideString;
  A: AnsiString;
  U8: UTF8String;
  SS: ShortString;
  AC: AnsiChar;
  AL: TAnsiLetter;
  AA: array[1..3] of AnsiChar;
begin
  AC := 'a';
  AL := 'b';
  AA[1] := 'c';
  S := AC;
  W := AC;
  A := AC;
  U8 := AC;
  SS := AC;
  S := AL;
  S := KA;
  S := KB;
  S := AA[1];
  TakeS(AC);
  TakeW(AC);
  TakeA(AC);
  S := GetS(AC) + GetW(AC);
  S :=
    AC;
  TakeS(
    AC);
end.

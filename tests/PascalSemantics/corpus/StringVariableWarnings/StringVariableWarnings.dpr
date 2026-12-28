program StringVariableWarnings;

{ A string variable given to a string of another type, as dcc64 37.0 warns of its conversion (TO-DO-PAS "Native Pascal:
  W1057 and W1058 for String Variables"): UTF-16 text (a string, a WideString) to a byte string W1058, to a UTF8String
  W1057, to a short string W1058 naming 'ShortString'; bytes (a byte string, a short string) to a string or a WideString
  W1057; a byte string to one of another code page W1057 to 'string', then from 'string' to it (W1058, or W1057 to a
  UTF8String); nothing to or from a RawByteString, between byte strings and short strings, nor between a string and a
  WideString. Copy's result as the string it gives (Copy of a string to a short string W1058, of a short string to a
  string W1057); a function's result and an argument as an assignment. Each at the value. }

{$APPTYPE CONSOLE}

type
  TA1251 = type AnsiString(1251);
  TS5 = string[5];

procedure TakeA(const X: AnsiString); begin end;
procedure TakeSS(X: ShortString); begin end;

function GetA(const X: string): AnsiString;
begin
  Result := X;
end;

var
  S: string;
  A: AnsiString;
  A51: TA1251;
  U8: UTF8String;
  R: RawByteString;
  SS: ShortString;
  S5: TS5;
  W: WideString;
begin
  S := A;
  S := A51;
  S := U8;
  S := R;
  S := SS;
  S := S5;
  S := W;
  A := S;
  A := A51;
  A := U8;
  A := R;
  A := SS;
  A := S5;
  A := W;
  A51 := S;
  A51 := A;
  A51 := U8;
  A51 := R;
  A51 := SS;
  A51 := S5;
  A51 := W;
  U8 := S;
  U8 := A;
  U8 := A51;
  U8 := R;
  U8 := SS;
  U8 := S5;
  U8 := W;
  R := S;
  R := A;
  R := A51;
  R := U8;
  R := SS;
  R := S5;
  R := W;
  SS := S;
  SS := A;
  SS := A51;
  SS := U8;
  SS := R;
  SS := S5;
  SS := W;
  S5 := S;
  S5 := A;
  S5 := A51;
  S5 := U8;
  S5 := R;
  S5 := SS;
  S5 := W;
  W := S;
  W := A;
  W := A51;
  W := U8;
  W := R;
  W := SS;
  W := S5;
  SS := Copy(S, 1, 2);
  S := Copy(SS, 1, 2);
  SS := Copy(SS, 1, 2);
  A := Copy(S, 1, 2);
  S := Copy(A, 1, 2);
  A := Copy(A51, 1, 2);
  TakeA(S);
  TakeSS(W);
  S := GetA(S);
  A :=
    S;
end.

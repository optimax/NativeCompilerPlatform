program StrTextWarnings;

{ The text Str makes given to its string variable, as dcc64 37.0 warns of its conversion (TO-DO-PAS "Native Pascal: W1057
  for Str Into a string or a WideString, and the Errors After Str of a Width and Precision"): a short string, whatever
  the value's type and with a width or a precision written or not, given to a string or a WideString W1057 'ShortString';
  an AnsiString given to a byte string of another code page W1057 'AnsiString' to 'string', then W1058 'string' to it
  (W1057 to a UTF8String), which the flood control leaves out after an error; nothing to an AnsiString, a RawByteString
  or a short string. At the token after the call where that is on a later line. After Str of a type parameter's value with a precision written (E2008), dcc64 reports
  nothing more in the routine, the next routine's diagnostics still reported. }

{$APPTYPE CONSOLE}

type
  TA1251 = type AnsiString(1251);
  TS5 = string[5];

  TGen<T> = class
    procedure Precision(X: T);
    procedure Width(X: T);
  end;

procedure CodePages;
var
  I: Integer;
  A51: TA1251;
  U8: UTF8String;
begin
  I := 1;
  Str(I, A51);
  Str(I, U8);
end;

procedure TGen<T>.Precision(X: T);
var
  S: string;
  A: AnsiString;
  I: Integer;
begin
  A := S;
  Str(X:5:2, S);
  I := 'a';
  A := S;
end;

procedure TGen<T>.Width(X: T);
var
  S: string;
  I: Integer;
begin
  Str(X:5, S);
  I := 'b';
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
  I: Integer;
  I64: Int64;
  D: Double;
  Cu: Currency;
  G: Integer;
begin
  I := 1;
  I64 := 2;
  D := 3;
  Cu := 4;
  Str(I, S);
  Str(I, A);
  Str(I, A51);
  Str(I, U8);
  Str(I, R);
  Str(I, SS);
  Str(I, S5);
  Str(I, W);
  Str(I64, S);
  Str(D:5:2, S);
  Str(Cu, W);
  Str(5, S);
  Str(1.5, A51);
  Str(I:5, U8);
  Str(D:8:3, A);
  Str(I,
    S);
  Str(I, S)
    ;
  G := 'e';
end.

program SysUtilsFormat;
{ SysUtils' conversions between numbers and text, Format and its array of const, and its routines of strings and file
  names (TO-DO-PAS "Native Pascal: The Run-Time Library"): Format's specifiers of each type with an index, a width, a
  precision, * and %%, and its EConvertErrors; FloatToStr and FloatToStrF in each format, rounding, and other format
  settings; StrToInt with hexadecimal digits and the edges of Integer and Int64, StrToFloat, StrToBool and their Try
  and Def forms; IntToHex, UIntToStr, BoolToStr; Trim, CompareStr, CompareText, QuotedStr, AnsiDequotedStr,
  StringReplace; the parts of file names; Exception.CreateFmt; an array of const of each kind of value, forwarded to
  another routine, and empty. The output is dcc64 37.0's (TO-DO-PAS "Native Pascal: Format's Invalid Specifier and
  StrToInt of Spaced Text as dcc64's"): Format's text ends without an error where a specifier is cut short by the
  format's end or its type is neither a letter nor a number, and StrToInt refuses spaces after the number. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  TShape = class
  end;

procedure Kinds(const Args: array of const);
var
  I: Integer;
  Line: string;
begin
  Line := IntToStr(Length(Args)) + ':';
  for I := 0 to High(Args) do
    case Args[I].VType of
      vtInteger: Line := Line + ' int ' + IntToStr(Args[I].VInteger);
      vtInt64: Line := Line + ' int64 ' + IntToStr(Args[I].VInt64^);
      vtBoolean: Line := Line + ' bool ' + BoolToStr(Args[I].VBoolean, True);
      vtChar: Line := Line + ' char ' + string(AnsiString(Args[I].VChar));
      vtWideChar: Line := Line + ' widechar ' + Args[I].VWideChar;
      vtExtended: Line := Line + ' real ' + FloatToStr(Args[I].VExtended^);
      vtUnicodeString: Line := Line + ' string ' + string(Args[I].VUnicodeString);
      vtAnsiString: Line := Line + ' ansistring ' + string(AnsiString(Args[I].VAnsiString));
      vtString: Line := Line + ' shortstring ' + string(Args[I].VString^);
      vtPChar: Line := Line + ' pchar ' + string(AnsiString(Args[I].VPChar));
      vtPWideChar: Line := Line + ' pwidechar ' + string(Args[I].VPWideChar);
      vtObject: Line := Line + ' object ' + Args[I].VObject.ClassName;
      vtClass: Line := Line + ' class ' + Args[I].VClass.ClassName;
      vtPointer: Line := Line + ' pointer ' + BoolToStr(Args[I].VPointer = nil, True);
    else
      Line := Line + ' ?';
    end;
  WriteLn(Line);
end;

procedure Forwarded(const Args: array of const);
begin
  Kinds(Args);
end;

procedure Fails(const Fmt: string; const Args: array of const);
begin
  try
    WriteLn(Format(Fmt, Args));
  except
    on E: EConvertError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end;

procedure NotInteger(const S: string);
begin
  try
    WriteLn(StrToInt(S));
  except
    on E: EConvertError do
      WriteLn(E.Message);
  end;
end;

var
  S: string;
  A: AnsiString;
  Short: ShortString;
  Big: Cardinal;
  Large: Int64;
  Shape: TShape;
  WideText: string;
  NarrowText: AnsiString;
  Wide: PWideChar;
  Narrow: PAnsiChar;
  Settings: TFormatSettings;
  N: Integer;
  X: Double;
  B: Boolean;
begin
  { An array of const of each kind of value, forwarded, and empty. }
  S := 'text';
  A := 'bytes';
  Short := 'short';
  Big := 4000000000;
  Shape := TShape.Create;
  WideText := 'wide';
  NarrowText := 'narrow';
  Wide := PWideChar(WideText);
  Narrow := PAnsiChar(NarrowText);
  Kinds([7, -8, Big, Int64(-9), True, 'c', AnsiChar('d'), 2.5, S, S + '!', A, Short, Wide, Narrow, Shape, TShape, nil]);
  Forwarded([42, 'forwarded']);
  Kinds([]);
  Shape.Free;

  { Format's specifiers. }
  WriteLn(Format('[%d] [%5d] [%-5d] [%.4d] [%d]', [42, 42, 42, -42, Int64(-9000000000)]));
  WriteLn(Format('[%u] [%u] [%x] [%x] [%.4x] [%x]', [Big, -1, 255, -1, 10, Int64(-1)]));
  WriteLn(Format('[%s] [%10s] [%-10s] [%.3s] [%s] [%s]', ['abc', 'right', 'left', 'precision', 'z', Short]));
  WriteLn(Format('[%f] [%.3f] [%8.2f] [%.0f]', [3.14159, 2.0006, -3.14159, 2.5]));
  WriteLn(Format('[%e] [%.3e] [%e]', [1234.5, -0.000123456, 0.0]));
  WriteLn(Format('[%g] [%g] [%.3g]', [0.5, 123456.789, 2.0 / 3]));
  WriteLn(Format('[%n] [%.0n] [%n]', [1234567.891, 999.5, -1234.5]));
  WriteLn(Format('[%m] [%m] [%.0m]', [12.5, -1234.5, 7.0]));
  WriteLn(Format('%1:s %0:s %s, %2:d%%', ['world', 'hello', 100]));
  WriteLn(Format('[%*d] [%-*d] [%.*f]', [6, 7, 4, 8, 2, 1.23456]));
  WriteLn(Format('[%p]', [nil]));
  WriteLn(Format('no specifiers', []));
  Fails('%d', ['text']);
  Fails('%s', [1]);
  Fails('%f', [1]);
  Fails('%d %d', [1]);
  Fails('%y', [1]);
  Fails('%', [1]);
  Fails('abc%', []);
  Fails('[%d] [%5', [1]);
  Fails('a%!b %d', [1]);
  Fails('a%--5d', [7]);
  Fails('a%*!', []);
  Fails('a%:d', [7]);

  { FloatToStr and FloatToStrF. }
  WriteLn(FloatToStr(0), ' ', FloatToStr(1.5), ' ', FloatToStr(-123.456), ' ', FloatToStr(100), ' ', FloatToStr(1 / 3));
  WriteLn(FloatToStr(1E15), ' ', FloatToStr(1E16), ' ', FloatToStr(0.0001), ' ', FloatToStr(0.00001), ' ', FloatToStr(-1.5E-10));
  WriteLn(FloatToStr(123456789012345678), ' ', FloatToStr(0.1 + 0.2), ' ', FloatToStr(9.9999999999999999));
  WriteLn(FloatToStrF(1234.5678, ffGeneral, 6, 0), ' ', FloatToStrF(1234.5678, ffGeneral, 3, 2), ' ', FloatToStrF(0.5, ffFixed, 15, 0));
  WriteLn(FloatToStrF(1234.5678, ffExponent, 4, 2), ' ', FloatToStrF(-0.5, ffExponent, 3, 0), ' ', FloatToStrF(99.96, ffFixed, 15, 1));
  WriteLn(FloatToStrF(1234567.5, ffNumber, 15, 1), ' ', FloatToStrF(0.005, ffFixed, 15, 2));
  Settings := TFormatSettings.Create;
  Settings.DecimalSeparator := ',';
  Settings.ThousandSeparator := '.';
  Settings.CurrencyString := 'EUR';
  Settings.CurrencyFormat := 3;
  Settings.NegCurrFormat := 8;
  WriteLn(FloatToStr(2.75, Settings), ' ', Format('%n %m %m', [1234567.25, 1234.5, -2.0], Settings), ' ', StrToFloat('1,5', Settings):0:2);
  WriteLn(TFormatSettings.Invariant.DecimalSeparator, ' ', Ord(TFormatSettings.Invariant.CurrencyString[1]));

  { The conversions of text to numbers. }
  WriteLn(StrToInt('123'), ' ', StrToInt(' -45'), ' ', StrToInt('+6'), ' ', StrToInt('$FF'), ' ', StrToInt('0x1f'), ' ', StrToInt('$FFFFFFFF'));
  WriteLn(StrToInt('2147483647'), ' ', StrToInt('-2147483648'), ' ', StrToInt64('9223372036854775807'), ' ', StrToInt64('-9223372036854775808'));
  NotInteger('2147483648');
  NotInteger('12a');
  NotInteger('');
  NotInteger('-');
  NotInteger('$');
  NotInteger(' -45 ');
  NotInteger('45'#9);
  WriteLn(StrToIntDef('x', -1), ' ', StrToIntDef('17', -1), ' ', StrToInt64Def('99999999999', 0));
  WriteLn(TryStrToInt('31', N), ' ', N, ' ', TryStrToInt('3 1', N), ' ', TryStrToInt64('-77', Large), ' ', Large);
  WriteLn(StrToFloat('3.14'):0:2, ' ', StrToFloat(' -2.5E3 ') :0:1, ' ', StrToFloat('.5'):0:1, ' ', StrToFloat('7.'):0:1, ' ', StrToFloat('1e-2'):0:2);
  WriteLn(StrToFloat('3.14') = 3.14, ' ', StrToFloat('0.1') = 0.1, ' ', StrToFloat('123456.789') = 123456.789, ' ', StrToFloat('2.5E-3') = 0.0025);
  WriteLn(TryStrToFloat('2.5', X), ' ', X:0:1, ' ', TryStrToFloat('2.5.1', X), ' ', TryStrToFloat('E5', X), ' ', TryStrToFloat('1E400', X), ' ', StrToFloatDef('?', -1):0:1);
  try
    StrToFloat('abc');
  except
    on E: EConvertError do
      WriteLn(E.Message);
  end;
  WriteLn(BoolToStr(True), ' ', BoolToStr(False), ' ', BoolToStr(True, True), ' ', BoolToStr(False, True));
  WriteLn(StrToBool('true'), ' ', StrToBool('FALSE'), ' ', StrToBool('-1'), ' ', StrToBool('0'), ' ', StrToBool('5'), ' ', TryStrToBool('maybe', B));
  WriteLn(IntToHex(255, 4), ' ', IntToHex(-2, 1), ' ', IntToHex(Int64(-2), 1), ' ', IntToHex(Int64($123456789), 12), ' ', UIntToStr(Big));

  { Strings. }
  WriteLn('[', TrimLeft('  a b  '), '] [', TrimRight('  a b  '), '] [', Trim(#9' a '#13#10), ']');
  WriteLn(CompareStr('abc', 'abd') < 0, ' ', CompareStr('b', 'a') > 0, ' ', CompareStr('ab', 'abc') < 0, ' ', CompareStr('x', 'x') = 0, ' ', CompareStr('a', 'B') > 0);
  WriteLn(CompareText('ABC', 'abc') = 0, ' ', CompareText('a', 'B') < 0, ' ', SameText('Hello', 'HELLO'), ' ', SameStr('Hello', 'HELLO'));
  WriteLn(QuotedStr('it''s'), ' ', AnsiQuotedStr('say "hi"', '"'), ' ', AnsiDequotedStr('''it''''s''', ''''), ' ', AnsiDequotedStr('plain', ''''), ' ', AnsiDequotedStr('''open', ''''));
  WriteLn(StringReplace('a-b-c', '-', '+', []), ' ', StringReplace('a-b-c', '-', '+', [rfReplaceAll]), ' ', StringReplace('Cat cat CAT', 'cat', 'dog', [rfReplaceAll, rfIgnoreCase]), ' ', StringReplace('abc', '', 'x', [rfReplaceAll]));

  { File names. }
  S := 'C:\dir\sub\file.name.txt';
  WriteLn(ExtractFilePath(S), ' | ', ExtractFileDir(S), ' | ', ExtractFileName(S), ' | ', ExtractFileExt(S), ' | ', ChangeFileExt(S, '.bak'), ' | ', ExtractFileDrive(S));
  WriteLn(ExtractFileDir('C:\file'), ' | ', ExtractFileExt('C:\dir.x\file'), ' | ', ChangeFileExt('noext', '.pas'), ' | ', ExtractFileName('C:name'), ' | ', ExtractFileDrive('\\server\share\dir\f'), ' | [', ExtractFileDrive('relative\f'), ']');
  WriteLn(IncludeTrailingPathDelimiter('C:\dir'), ' | ', IncludeTrailingPathDelimiter('C:\dir\'), ' | ', ExcludeTrailingPathDelimiter('C:\dir\'), ' | ', LastDelimiter('.\', 'a\b.c'), ' | ', IsPathDelimiter('a\', 2), ' | ', PathDelim, DriveDelim, PathSep);

  { Exception.CreateFmt. }
  try
    raise EArgumentException.CreateFmt('%s is out of range: %d', ['Index', 12]);
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
17: int 7 int -8 int -294967296 int64 -9 bool True widechar c char d real 2.5 string text string text! ansistring bytes shortstring short pwidechar wide pchar narrow object TShape class TShape pointer True
2: int 42 string forwarded
0:
[42] [   42] [42   ] [-0042] [-9000000000]
[4000000000] [4294967295] [FF] [FFFFFFFF] [000A] [FFFFFFFFFFFFFFFF]
[abc] [     right] [left      ] [pre] [z] [short]
[3.14] [2.001] [   -3.14] [3]
[1.23450000000000E+003] [-1.23E-004] [0.00000000000000E+000]
[0.5] [123456.789] [0.667]
[1,234,567.89] [1,000] [-1,234.50]
[$12.50] [($1,234.50)] [$7]
hello world hello, 100%
[     7] [8   ] [1.23]
[0000000000000000]
no specifiers
EConvertError: Format '%d' invalid or incompatible with argument
EConvertError: Format '%s' invalid or incompatible with argument
EConvertError: Format '%f' invalid or incompatible with argument
EConvertError: No argument for format '%d %d'
EConvertError: Format '%y' invalid or incompatible with argument

abc
[1] [
a
a
a
a7
0 1.5 -123.456 100 0.333333333333333
1E15 1E16 0.0001 1E-5 -1.5E-10
1.23456789012346E17 0.3 10
1234.57 1.23E03 1
1.235E+03 -5.00E-1 100.0
1,234,567.5 0.01
2,75 1.234.567,25 1.234,50 EUR -2,00 EUR 1.50
. 164
123 -45 6 255 31 -1
2147483647 -2147483648 9223372036854775807 -9223372036854775808
'2147483648' is not a valid integer value
'12a' is not a valid integer value
'' is not a valid integer value
'-' is not a valid integer value
'$' is not a valid integer value
' -45 ' is not a valid integer value
'45	' is not a valid integer value
-1 17 99999999999
TRUE 31 FALSE TRUE -77
3.14 -2500.0 0.5 7.0 0.01
TRUE TRUE TRUE TRUE
TRUE 2.5 FALSE FALSE FALSE -1.0
'abc' is not a valid floating point value
-1 0 True False
TRUE FALSE TRUE FALSE TRUE FALSE
00FF FFFFFFFE FFFFFFFFFFFFFFFE 000123456789 4000000000
[a b  ] [  a b] [a]
TRUE TRUE TRUE TRUE TRUE
TRUE TRUE TRUE FALSE
'it''s' "say ""hi""" it's plain 'open
a+b-c a+b+c dog dog dog abc
C:\dir\sub\ | C:\dir\sub | file.name.txt | .txt | C:\dir\sub\file.name.bak | C:
C:\ |  | noext.pas | name | \\server\share | []
C:\dir\ | C:\dir\ | C:\dir | 4 | TRUE | \:;
EArgumentException: Index is out of range: 12
*)

program TryStrToFloatFailures;
{ TryStrToFloat, TryStrToCurr, StrToFloat, StrToFloatDef, StrToCurr and StrToCurrDef of texts that fail and of INF and
  NAN (TO-DO-PAS "Native Pascal: TryStrToFloat and TryStrToCurr on Failure, and INF and NaN, as dcc64's"), as dcc64
  37.0's program runs it: a Try that fails leaves its variable as it was, but an Extended's is the infinity of the
  value's sign beyond a Double's range, and a Single's fails beyond a Single's too; INF, +INF, -INF and NAN in any case
  are reals, spaces before them only; a number may have spaces (not tabs) around it; StrToCurr reads an exponent of no
  digits as 0 and takes neither INF nor NAN. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

const
  Texts: array[0..61] of string = ('', ' ', 'abc', '1E400', '-1E400', '1E-400', '1.5x', '1e', '.5', '5.', '1,5',
    'INF', '-INF', '+INF', 'NAN', '-NAN', 'Inf', 'inf', 'NaN', 'nan', ' INF ', 'INFINITY', 'Infinity', 'IN', 'NA',
    '1E308', '1.7976931348623157E308', '1.8E308', '3.5E38', '3.5E39', '-3.5E39', '1E-50', '922337203685477.5807',
    '922337203685477.5808', ' 1.5', '1.5 ', ' 1.5 ', #9'1.5', '1.5'#9, ' INF', 'INF ', '+NAN', 'NAN ', '1E+', '1e5x',
    ' 1e5', '-', '+', '.', 'E5', '-.5', '+.5e1', '1.5e+3', '12345678901234567890123', '0.000000000000000000000000001',
    '1E-', '1.5E', '1EE', '1E2E', '- 1', '1E19', '-922337203685477.5808');
  Singles: array[0..9] of string = ('3.4028234E38', '3.4028235E38', '3.40282356E38', '3.4028236E38', '-3.4028236E38',
    '1E-45', '1E-46', '1.4E-45', '7E-46', '0.7E-45');

var
  I: Integer;
  D: Double;
  E: Extended;
  S: Single;
  C: Currency;
  OK: Boolean;
  FS: TFormatSettings;

begin
  for I := Low(Texts) to High(Texts) do
  begin
    D := 7;
    OK := TryStrToFloat(Texts[I], D);
    Write('[', Texts[I], '] D ', OK, ' ', FloatToStr(D));
    E := 7;
    OK := TryStrToFloat(Texts[I], E);
    Write(' | E ', OK, ' ', FloatToStr(E));
    S := 7;
    OK := TryStrToFloat(Texts[I], S);
    Write(' | S ', OK, ' ', FloatToStr(S));
    C := 7;
    OK := TryStrToCurr(Texts[I], C);
    Write(' | C ', OK, ' ', CurrToStr(C));
    Write(' | Def ', FloatToStr(StrToFloatDef(Texts[I], 9)));
    Write(' | CDef ', CurrToStr(StrToCurrDef(Texts[I], 9)));
    try
      Write(' | StrToFloat ', FloatToStr(StrToFloat(Texts[I])));
    except
      on X: Exception do
        Write(' | StrToFloat ', X.ClassName, ': ', X.Message);
    end;
    try
      Write(' | StrToCurr ', CurrToStr(StrToCurr(Texts[I])));
    except
      on X: Exception do
        Write(' | StrToCurr ', X.ClassName, ': ', X.Message);
    end;
    WriteLn;
  end;
  for I := Low(Singles) to High(Singles) do
  begin
    S := 7;
    OK := TryStrToFloat(Singles[I], S);
    WriteLn('[', Singles[I], '] S ', OK, ' ', FloatToStr(S));
  end;
  FS := TFormatSettings.Create;
  FS.DecimalSeparator := ',';
  D := 7;
  WriteLn(TryStrToFloat('1,5', D, FS), ' ', FloatToStr(D));
  D := 7;
  WriteLn(TryStrToFloat('1.5', D, FS), ' ', FloatToStr(D));
  D := 7;
  WriteLn(TryStrToFloat('INF', D, FS), ' ', FloatToStr(D));
  D := 7;
  WriteLn(TryStrToFloat('1E400', D, FS), ' ', FloatToStr(D));
  E := 7;
  WriteLn(TryStrToFloat('1E400', E, FS), ' ', FloatToStr(E));
  E := 7;
  WriteLn(TryStrToFloat('NaN', E, FS), ' ', FloatToStr(E));
  S := 7;
  WriteLn(TryStrToFloat('2,5', S, FS), ' ', FloatToStr(S));
  S := 7;
  WriteLn(TryStrToFloat('2.5', S, FS), ' ', FloatToStr(S));
  C := 7;
  WriteLn(TryStrToCurr('1,5', C, FS), ' ', CurrToStr(C));
  C := 7;
  WriteLn(TryStrToCurr('x', C, FS), ' ', CurrToStr(C));
  WriteLn(FloatToStr(StrToFloat('-inf', FS)));
  WriteLn(FloatToStr(StrToFloatDef('x', 4, FS)));
  WriteLn(FloatToStr(StrToFloatDef('INF', 4, FS)));
  WriteLn(CurrToStr(StrToCurrDef('x', 3, FS)));
end.

(* Output:
[] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '' is not a valid floating point value
[ ] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: ' ' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: ' ' is not a valid floating point value
[abc] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: 'abc' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: 'abc' is not a valid floating point value
[1E400] D FALSE 7 | E FALSE INF | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '1E400' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '1E400' is not a valid floating point value
[-1E400] D FALSE 7 | E FALSE -INF | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '-1E400' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '-1E400' is not a valid floating point value
[1E-400] D TRUE 0 | E TRUE 0 | S TRUE 0 | C TRUE 0 | Def 0 | CDef 0 | StrToFloat 0 | StrToCurr 0
[1.5x] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '1.5x' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '1.5x' is not a valid floating point value
[1e] D FALSE 7 | E FALSE 7 | S FALSE 7 | C TRUE 1 | Def 9 | CDef 1 | StrToFloat  | StrToFloat EConvertError: '1e' is not a valid floating point value | StrToCurr 1
[.5] D TRUE 0.5 | E TRUE 0.5 | S TRUE 0.5 | C TRUE 0.5 | Def 0.5 | CDef 0.5 | StrToFloat 0.5 | StrToCurr 0.5
[5.] D TRUE 5 | E TRUE 5 | S TRUE 5 | C TRUE 5 | Def 5 | CDef 5 | StrToFloat 5 | StrToCurr 5
[1,5] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '1,5' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '1,5' is not a valid floating point value
[INF] D TRUE INF | E TRUE INF | S TRUE INF | C FALSE 7 | Def INF | CDef 9 | StrToFloat INF | StrToCurr  | StrToCurr EConvertError: 'INF' is not a valid floating point value
[-INF] D TRUE -INF | E TRUE -INF | S TRUE -INF | C FALSE 7 | Def -INF | CDef 9 | StrToFloat -INF | StrToCurr  | StrToCurr EConvertError: '-INF' is not a valid floating point value
[+INF] D TRUE INF | E TRUE INF | S TRUE INF | C FALSE 7 | Def INF | CDef 9 | StrToFloat INF | StrToCurr  | StrToCurr EConvertError: '+INF' is not a valid floating point value
[NAN] D TRUE NAN | E TRUE NAN | S TRUE NAN | C FALSE 7 | Def NAN | CDef 9 | StrToFloat NAN | StrToCurr  | StrToCurr EConvertError: 'NAN' is not a valid floating point value
[-NAN] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '-NAN' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '-NAN' is not a valid floating point value
[Inf] D TRUE INF | E TRUE INF | S TRUE INF | C FALSE 7 | Def INF | CDef 9 | StrToFloat INF | StrToCurr  | StrToCurr EConvertError: 'Inf' is not a valid floating point value
[inf] D TRUE INF | E TRUE INF | S TRUE INF | C FALSE 7 | Def INF | CDef 9 | StrToFloat INF | StrToCurr  | StrToCurr EConvertError: 'inf' is not a valid floating point value
[NaN] D TRUE NAN | E TRUE NAN | S TRUE NAN | C FALSE 7 | Def NAN | CDef 9 | StrToFloat NAN | StrToCurr  | StrToCurr EConvertError: 'NaN' is not a valid floating point value
[nan] D TRUE NAN | E TRUE NAN | S TRUE NAN | C FALSE 7 | Def NAN | CDef 9 | StrToFloat NAN | StrToCurr  | StrToCurr EConvertError: 'nan' is not a valid floating point value
[ INF ] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: ' INF ' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: ' INF ' is not a valid floating point value
[INFINITY] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: 'INFINITY' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: 'INFINITY' is not a valid floating point value
[Infinity] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: 'Infinity' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: 'Infinity' is not a valid floating point value
[IN] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: 'IN' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: 'IN' is not a valid floating point value
[NA] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: 'NA' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: 'NA' is not a valid floating point value
[1E308] D TRUE 1E308 | E TRUE 1E308 | S FALSE 7 | C FALSE 7 | Def 1E308 | CDef 9 | StrToFloat 1E308 | StrToCurr  | StrToCurr EConvertError: '1E308' is not a valid floating point value
[1.7976931348623157E308] D TRUE 1.79769313486232E308 | E TRUE 1.79769313486232E308 | S FALSE 7 | C FALSE 7 | Def 1.79769313486232E308 | CDef 9 | StrToFloat 1.79769313486232E308 | StrToCurr  | StrToCurr EConvertError: '1.7976931348623157E308' is not a valid floating point value
[1.8E308] D FALSE 7 | E FALSE INF | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '1.8E308' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '1.8E308' is not a valid floating point value
[3.5E38] D TRUE 3.5E38 | E TRUE 3.5E38 | S FALSE 7 | C FALSE 7 | Def 3.5E38 | CDef 9 | StrToFloat 3.5E38 | StrToCurr  | StrToCurr EConvertError: '3.5E38' is not a valid floating point value
[3.5E39] D TRUE 3.5E39 | E TRUE 3.5E39 | S FALSE 7 | C FALSE 7 | Def 3.5E39 | CDef 9 | StrToFloat 3.5E39 | StrToCurr  | StrToCurr EConvertError: '3.5E39' is not a valid floating point value
[-3.5E39] D TRUE -3.5E39 | E TRUE -3.5E39 | S FALSE 7 | C FALSE 7 | Def -3.5E39 | CDef 9 | StrToFloat -3.5E39 | StrToCurr  | StrToCurr EConvertError: '-3.5E39' is not a valid floating point value
[1E-50] D TRUE 1E-50 | E TRUE 1E-50 | S TRUE 0 | C TRUE 0 | Def 1E-50 | CDef 0 | StrToFloat 1E-50 | StrToCurr 0
[922337203685477.5807] D TRUE 922337203685478 | E TRUE 922337203685478 | S TRUE 922337180385280 | C TRUE 922337203685477.5807 | Def 922337203685478 | CDef 922337203685477.5807 | StrToFloat 922337203685478 | StrToCurr 922337203685477.5807
[922337203685477.5808] D TRUE 922337203685478 | E TRUE 922337203685478 | S TRUE 922337180385280 | C FALSE 7 | Def 922337203685478 | CDef 9 | StrToFloat 922337203685478 | StrToCurr  | StrToCurr EConvertError: '922337203685477.5808' is not a valid floating point value
[ 1.5] D TRUE 1.5 | E TRUE 1.5 | S TRUE 1.5 | C TRUE 1.5 | Def 1.5 | CDef 1.5 | StrToFloat 1.5 | StrToCurr 1.5
[1.5 ] D TRUE 1.5 | E TRUE 1.5 | S TRUE 1.5 | C TRUE 1.5 | Def 1.5 | CDef 1.5 | StrToFloat 1.5 | StrToCurr 1.5
[ 1.5 ] D TRUE 1.5 | E TRUE 1.5 | S TRUE 1.5 | C TRUE 1.5 | Def 1.5 | CDef 1.5 | StrToFloat 1.5 | StrToCurr 1.5
[	1.5] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '	1.5' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '	1.5' is not a valid floating point value
[1.5	] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '1.5	' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '1.5	' is not a valid floating point value
[ INF] D TRUE INF | E TRUE INF | S TRUE INF | C FALSE 7 | Def INF | CDef 9 | StrToFloat INF | StrToCurr  | StrToCurr EConvertError: ' INF' is not a valid floating point value
[INF ] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: 'INF ' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: 'INF ' is not a valid floating point value
[+NAN] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '+NAN' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '+NAN' is not a valid floating point value
[NAN ] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: 'NAN ' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: 'NAN ' is not a valid floating point value
[1E+] D FALSE 7 | E FALSE 7 | S FALSE 7 | C TRUE 1 | Def 9 | CDef 1 | StrToFloat  | StrToFloat EConvertError: '1E+' is not a valid floating point value | StrToCurr 1
[1e5x] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '1e5x' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '1e5x' is not a valid floating point value
[ 1e5] D TRUE 100000 | E TRUE 100000 | S TRUE 100000 | C TRUE 100000 | Def 100000 | CDef 100000 | StrToFloat 100000 | StrToCurr 100000
[-] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '-' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '-' is not a valid floating point value
[+] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '+' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '+' is not a valid floating point value
[.] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '.' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '.' is not a valid floating point value
[E5] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: 'E5' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: 'E5' is not a valid floating point value
[-.5] D TRUE -0.5 | E TRUE -0.5 | S TRUE -0.5 | C TRUE -0.5 | Def -0.5 | CDef -0.5 | StrToFloat -0.5 | StrToCurr -0.5
[+.5e1] D TRUE 5 | E TRUE 5 | S TRUE 5 | C TRUE 5 | Def 5 | CDef 5 | StrToFloat 5 | StrToCurr 5
[1.5e+3] D TRUE 1500 | E TRUE 1500 | S TRUE 1500 | C TRUE 1500 | Def 1500 | CDef 1500 | StrToFloat 1500 | StrToCurr 1500
[12345678901234567890123] D TRUE 1.23456789012346E22 | E TRUE 1.23456789012346E22 | S TRUE 1.23456793779139E22 | C FALSE 7 | Def 1.23456789012346E22 | CDef 9 | StrToFloat 1.23456789012346E22 | StrToCurr  | StrToCurr EConvertError: '12345678901234567890123' is not a valid floating point value
[0.000000000000000000000000001] D TRUE 1E-27 | E TRUE 1E-27 | S TRUE 1.0000000272452E-27 | C TRUE 0 | Def 1E-27 | CDef 0 | StrToFloat 1E-27 | StrToCurr 0
[1E-] D FALSE 7 | E FALSE 7 | S FALSE 7 | C TRUE 1 | Def 9 | CDef 1 | StrToFloat  | StrToFloat EConvertError: '1E-' is not a valid floating point value | StrToCurr 1
[1.5E] D FALSE 7 | E FALSE 7 | S FALSE 7 | C TRUE 1.5 | Def 9 | CDef 1.5 | StrToFloat  | StrToFloat EConvertError: '1.5E' is not a valid floating point value | StrToCurr 1.5
[1EE] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '1EE' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '1EE' is not a valid floating point value
[1E2E] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '1E2E' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '1E2E' is not a valid floating point value
[- 1] D FALSE 7 | E FALSE 7 | S FALSE 7 | C FALSE 7 | Def 9 | CDef 9 | StrToFloat  | StrToFloat EConvertError: '- 1' is not a valid floating point value | StrToCurr  | StrToCurr EConvertError: '- 1' is not a valid floating point value
[1E19] D TRUE 1E19 | E TRUE 1E19 | S TRUE 9.99999998050645E18 | C FALSE 7 | Def 1E19 | CDef 9 | StrToFloat 1E19 | StrToCurr  | StrToCurr EConvertError: '1E19' is not a valid floating point value
[-922337203685477.5808] D TRUE -922337203685478 | E TRUE -922337203685478 | S TRUE -922337180385280 | C TRUE -922337203685477.5808 | Def -922337203685478 | CDef -922337203685477.5808 | StrToFloat -922337203685478 | StrToCurr -922337203685477.5808
[3.4028234E38] S TRUE 3.40282346638529E38
[3.4028235E38] S FALSE 7
[3.40282356E38] S FALSE 7
[3.4028236E38] S FALSE 7
[-3.4028236E38] S FALSE 7
[1E-45] S TRUE 1.40129846432482E-45
[1E-46] S TRUE 0
[1.4E-45] S TRUE 1.40129846432482E-45
[7E-46] S TRUE 0
[0.7E-45] S TRUE 0
TRUE 1.5
FALSE 7
TRUE INF
FALSE 7
FALSE INF
TRUE NAN
TRUE 2.5
FALSE 7
TRUE 1.5
FALSE 7
-INF
4
INF
3
*)

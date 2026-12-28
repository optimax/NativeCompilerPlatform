program CurrencyText;
{ A Currency's text and a text's Currency (TO-DO-PAS "Native Pascal: Currency and Comp"), as Delphi's SysUtils makes
  them: CurrToStr and CurrToStrF of its own digits, exactly, up to 19 of them, rounded where fewer are written a half
  to the even neighbour, as dcc64 37.0 rounds them (TO-DO-PAS "Native Pascal: CurrToStrF, FormatCurr and %e of a
  Currency as dcc64's"); FormatCurr as FormatFloat formats a real, its zero section for an exact 0 only; Format's e, f,
  g, n and m of a Currency of its own digits, all 19 of them for e and g; StrToCurr, StrToCurrDef and TryStrToCurr reading a text exactly, rounded to four decimals, a half to the
  even neighbour, in the format settings' decimal separator, EConvertError, Default or False for no number or one beyond
  Currency's range. }
uses
  System.SysUtils;

const
  Most: Currency = 922337203685477.5807;
  Least: Currency = -922337203685477.5808;

var
  C: Currency;
  Settings: TFormatSettings;
  Ok: Boolean;

begin
  WriteLn(CurrToStr(Most), ' ', CurrToStr(Least), ' ', CurrToStr(0), ' ', CurrToStr(-0.0001), ' ', CurrToStr(12.5));
  WriteLn(CurrToStrF(1234567.891, ffFixed, 2), ' ', CurrToStrF(1234567.891, ffNumber, 2), ' ', CurrToStrF(1234567.895, ffCurrency, 2),
    ' ', CurrToStrF(-0.005, ffFixed, 2), ' ', CurrToStrF(0.004, ffFixed, 2), ' ', CurrToStrF(99.99995, ffFixed, 0));
  WriteLn(CurrToStrF(Most, ffFixed, 4), ' ', CurrToStrF(Most, ffNumber, 2), ' ', CurrToStrF(Least, ffCurrency, 4));
  WriteLn(CurrToStrF(1.5, ffGeneral, 0), ' ', CurrToStrF(1.5, ffFixed, 6), ' ', CurrToStrF(0.0001, ffGeneral, 0));
  WriteLn(FormatCurr('#,##0.00', Most), ' ', FormatCurr('0.0000', -0.0001), ' ', FormatCurr('0.00;(0.00);zero', -12.345),
    ' ', FormatCurr('0.00;(0.00);zero', 0.001), ' ', FormatCurr('', 2.25), ' ', FormatCurr('0.###', 1.2));
  C := 8;
  WriteLn(Format('%m %f %n %g %e', [C, C, C, C, C]));
  WriteLn(Format('%.4m|%10.2f|%.0n', [Most, Least, Most]));
  C := StrToCurr('12.34565');
  Write(CurrToStr(C));
  C := StrToCurr(' 12.34575 ');
  Write(' ', CurrToStr(C));
  C := StrToCurr('-922337203685477.5808');
  Write(' ', CurrToStr(C));
  C := StrToCurr('1.5e3');
  WriteLn(' ', CurrToStr(C));
  WriteLn(CurrToStr(StrToCurrDef('x', 9.75)), ' ', CurrToStr(StrToCurrDef('2.5', 9.75)));
  Ok := TryStrToCurr('1e15', C);
  Write(Ok, ' ', CurrToStr(C));
  Ok := TryStrToCurr('', C);
  Write(' ', Ok);
  Ok := TryStrToCurr('0.00005', C);
  WriteLn(' ', Ok, ' ', CurrToStr(C));
  try
    StrToCurr('12,5');
  except
    on E: EConvertError do
      WriteLn(E.Message);
  end;
  Settings := TFormatSettings.Create;
  Settings.DecimalSeparator := ',';
  Settings.ThousandSeparator := '.';
  Settings.CurrencyString := 'EUR';
  Settings.CurrencyFormat := 3;
  Settings.NegCurrFormat := 8;
  C := StrToCurr('12,5', Settings);
  WriteLn(CurrToStr(C, Settings), ' ', TryStrToCurr('12.5', C, Settings), ' ', CurrToStrF(-1234.5, ffCurrency, 2, Settings),
    ' ', FormatCurr('#,##0.00', 1234.5, Settings), ' ', CurrToStr(StrToCurrDef('7,25', 0, Settings), Settings));
end.
(* Output:
922337203685477.5807 -922337203685477.5808 0 -0.0001 12.5
1234567.89 1,234,567.89 $1,234,567.90 0.00 0.00 100
922337203685477.5807 922,337,203,685,477.58 ($922,337,203,685,477.5808)
1.5 1.500000 0.0001
922,337,203,685,477.58 -0.0001 (12.34) 0.00 2.25 1.2
$8.00 8.00 8.00 8 8.000000000000000000E+000
$922,337,203,685,477.5807|-922337203685477.58|922,337,203,685,478
12.3456 12.3458 -922337203685477.5808 1500
9.75 2.5
FALSE 1500 FALSE TRUE 0
'12,5' is not a valid floating point value
12,5 FALSE -1.234,50 EUR 1.234,50 7,25
*)

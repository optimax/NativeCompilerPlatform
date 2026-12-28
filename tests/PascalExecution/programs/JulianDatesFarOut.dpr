program JulianDatesFarOut;
{ Julian dates far outside the years 1 to 9999 (TO-DO-PAS "Native Pascal: Julian Dates Far Outside the Years 1 to 9999,
  as dcc64"), as dcc64 37.0's System.DateUtils computes them: days whose whole days, cut to an Integer, wrap into a date
  of those years give a date (-2E9, 2.2E9, 2^32 days after 1 January 2000), others are False (3E9, days beyond an
  Int64), some raise EConvertError (the day before 1 January 1 at noon, by a year of 65537 cut to a Word), and a
  negative day's fraction counts after noon as a positive one's; the Modified Julian Date's forms alike. Written for
  these checks; dcc64 37.0's output. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.DateUtils;

procedure Julian(J: Double);
var
  R: TDateTime;
  B: Boolean;
begin
  R := 7;
  Write(J:0:4, ':');
  try
    B := TryJulianDateToDateTime(J, R);
    Write(' ', B, ' ', R:0:6);
  except
    on E: Exception do
      Write(' ', E.ClassName, ' ', E.Message);
  end;
  try
    R := JulianDateToDateTime(J);
    WriteLn(' | ', R:0:6);
  except
    on E: Exception do
      WriteLn(' | ', E.ClassName, ' ', E.Message);
  end;
end;

procedure Modified(J: Double);
var
  R: TDateTime;
  B: Boolean;
begin
  R := 7;
  Write('Modified ', J:0:4, ':');
  try
    B := TryModifiedJulianDateToDateTime(J, R);
    Write(' ', B, ' ', R:0:6);
  except
    on E: Exception do
      Write(' ', E.ClassName, ' ', E.Message);
  end;
  try
    R := ModifiedJulianDateToDateTime(J);
    WriteLn(' | ', R:0:6);
  except
    on E: Exception do
      WriteLn(' | ', E.ClassName, ' ', E.Message);
  end;
end;

begin
  Julian(-2E9);
  Julian(-2000000000.25);
  Julian(-2000000000.75);
  Julian(-1E9);
  Julian(-3E9);
  Julian(3E9);
  Julian(1E8);
  Julian(1.1E9);
  Julian(2.2E9);
  Julian(4297418841);
  Julian(4297418841.25);
  Julian(1E10);
  Julian(-1E10);
  Julian(1E15);
  Julian(1E19);
  Julian(-1E300);
  Julian(25657957);
  Julian(25657957.5);
  Julian(25657958);
  Julian(1721425.25);
  Julian(-2070756150.890625);
  Julian(-2047448673.1044921875);
  Julian(-1881900733.98828125);
  Julian(-1689645922.49609375);
  Julian(28928205.8974609375);
  Julian(26145486.4716796875);
  Julian(28549398.861328125);
  Modified(-1E9);
  Modified(-997599999.5);
  Modified(1E9);
  Modified(-3E9);
end.
(* Output:
-2000000000.0000: TRUE 1449434.500000 | 1449434.500000
-2000000000.2500: TRUE 1449434.750000 | 1449434.750000
-2000000000.7500: TRUE 1449435.250000 | 1449435.250000
-1000000000.0000: TRUE -482792.500000 | -482792.500000
-3000000000.0000: FALSE 7.000000 | EConvertError -3000000000.00 Julian cannot be represented as a DateTime
3000000000.0000: FALSE 7.000000 | EConvertError 3000000000.00 Julian cannot be represented as a DateTime
100000000.0000: TRUE 1838851.500000 | 1838851.500000
1100000000.0000: TRUE -93375.500000 | -93375.500000
2200000000.0000: TRUE 2228268.500000 | 2228268.500000
4297418841.0000: TRUE 36526.500000 | 36526.500000
4297418841.2500: TRUE 36526.750000 | 36526.750000
10000000000.0000: FALSE 7.000000 | EConvertError 10000000000.00 Julian cannot be represented as a DateTime
-10000000000.0000: FALSE 7.000000 | EConvertError -10000000000.00 Julian cannot be represented as a DateTime
1000000000000000.0000: FALSE 7.000000 | EConvertError 1000000000000000.00 Julian cannot be represented as a DateTime
10000000000000000000.0000: FALSE 7.000000 | EConvertError 1E19 Julian cannot be represented as a DateTime
-1.0E+0300: FALSE 7.000000 | EConvertError -1.0000000000000002E300 Julian cannot be represented as a DateTime
25657957.0000: EConvertError '0.43200000' is not a valid timestamp | EConvertError '0.43200000' is not a valid timestamp
25657957.5000: EConvertError '0.43200000' is not a valid timestamp | EConvertError '0.43200000' is not a valid timestamp
25657958.0000: TRUE -693593.500000 | -693593.500000
1721425.2500: EConvertError '0.43200000' is not a valid timestamp | EConvertError '0.43200000' is not a valid timestamp
-2070756150.8906: TRUE 2502882.390625 | 2502882.390625
-2047448673.1045: TRUE 1873826.604492 | 1873826.604492
-1881900733.9883: TRUE -133961.488281 | -133961.488281
-1689645922.4961: TRUE 628590.996094 | 628590.996094
28928205.8975: TRUE 2576654.397461 | 2576654.397461
26145486.4717: TRUE -206066.971680 | -206066.971680
28549398.8613: TRUE 2197847.361328 | 2197847.361328
Modified -1000000000.0000: TRUE 1917209.000000 | 1917209.000000
Modified -997599999.5000: FALSE 7.000000 | EConvertError -995199999.00 Julian cannot be represented as a DateTime
Modified 1000000000.0000: FALSE 7.000000 | EConvertError 1002400000.50 Julian cannot be represented as a DateTime
Modified -3000000000.0000: FALSE 7.000000 | EConvertError -2997599999.50 Julian cannot be represented as a DateTime
*)

program VariantStringDates;

{ Strings read as dates as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: Strings Read as Dates as dcc64 Reads Them"):
  beside a date, compared with one, in VarAsType to a date and in VarToDateTime, a string is a date and time as Windows'
  OLE reads one in the user's locale ('2.5' and '12.30' the times 2:05 and 12:30), else a number as TryStrToFloat reads
  one ('3', '25.30', '.5', '1e3'; not '$5'); assigned to a TDateTime it is a number as a Double reads one ('$5' too, no
  date). The expected output is dcc64's in the en-US locale the tests run in; strings whose value depends on the year
  or on Windows' two-digit year setting are left out. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

function Dt1: Variant;
var
  T: TDateTime;
begin
  T := 1;
  Result := T;
end;

procedure Probe(const S: string);
var
  V, D: Variant;
  T: TDateTime;
begin
  Write('[', S, ']');
  V := S;
  try
    T := V;
    Write(' assigned ', FloatToStr(T));
  except
    on E: Exception do Write(' assigned ', E.ClassName, ': ', E.Message);
  end;
  try
    D := VarAsType(V, varDate);
    Write(' | VarAsType ', FloatToStr(TVarData(D).VDate));
  except
    on E: Exception do Write(' | VarAsType ', E.ClassName, ': ', E.Message);
  end;
  try
    D := Dt1 + V;
    Write(' | date+ ', VarTypeAsText(VarType(D)), ' ', FloatToStr(TVarData(D).VDate));
  except
    on E: Exception do Write(' | date+ ', E.ClassName, ': ', E.Message);
  end;
  try
    D := V - Dt1;
    Write(' | -date ', VarTypeAsText(VarType(D)), ' ', FloatToStr(TVarData(D).VDouble));
  except
    on E: Exception do Write(' | -date ', E.ClassName, ': ', E.Message);
  end;
  try
    Write(' | cmp ', V > Dt1);
  except
    on E: Exception do Write(' | cmp ', E.ClassName, ': ', E.Message);
  end;
  WriteLn;
end;

procedure ToDate(const V: Variant; const Title: string);
var
  T: TDateTime;
begin
  Write(Title);
  try
    T := VarToDateTime(V);
    Write(' VarToDateTime ', FloatToStr(T));
  except
    on E: Exception do Write(' VarToDateTime ', E.ClassName, ': ', E.Message);
  end;
  WriteLn;
end;

var
  N, W: Variant;
begin
  Probe('2.5');
  Probe('1.25');
  Probe('1.00005');
  Probe('3');
  Probe('-1');
  Probe('0');
  Probe('1e3');
  Probe(' 5 ');
  Probe('');
  Probe('abc');
  Probe('11/13/2026');
  Probe('11/13/2026 3:04 PM');
  Probe('11/13/2026 15:04:05');
  Probe('2026-11-13');
  Probe('13/11/2026');
  Probe('3:04 PM');
  Probe('12:30');
  Probe('12:30:45.5');
  Probe('Nov 13, 2026');
  Probe('13 November 2026');
  Probe('Friday, November 13, 2026');
  Probe('1/1/100');
  Probe('12/31/9999');
  Probe('2.5.2026');
  Probe('25');
  Probe('99999999');
  Probe('$5');
  Probe('TRUE');
  Probe('2026');
  Probe('0.5');
  Probe('.5');
  Probe('12.30');
  Probe('25.30');
  Probe('1.2.3');
  ToDate('2.5', '[2.5]');
  ToDate('3', '[3]');
  ToDate('11/13/2026', '[11/13/2026]');
  ToDate('$5', '[$5]');
  ToDate('abc', '[abc]');
  ToDate(7, '[7]');
  ToDate(2.25, '[2.25]');
  ToDate(True, '[True]');
  N := Null;
  ToDate(N, '[Null]');
  ToDate(Unassigned, '[Empty]');
  W := VarFromDateTime(StrToFloat('2.5'));
  WriteLn('VarFromDateTime ', VarTypeAsText(VarType(W)), ' ', FloatToStr(TVarData(W).VDate));
end.

(* Output:
[2.5] assigned 2.5 | VarAsType 0.0868055555555556 | date+ Date 1.08680555555556 | -date Date -0.913194444444444 | cmp FALSE
[1.25] assigned 1.25 | VarAsType 0.0590277777777778 | date+ Date 1.05902777777778 | -date Date -0.940972222222222 | cmp FALSE
[1.00005] assigned 1.00005 | VarAsType 0.0451388888888889 | date+ Date 1.04513888888889 | -date Date -0.954861111111111 | cmp FALSE
[3] assigned 3 | VarAsType 3 | date+ Date 4 | -date Date 2 | cmp TRUE
[-1] assigned -1 | VarAsType -1 | date+ Date 0 | -date Date -2 | cmp FALSE
[0] assigned 0 | VarAsType 0 | date+ Date 1 | -date Date -1 | cmp FALSE
[1e3] assigned 1000 | VarAsType 1000 | date+ Date 1001 | -date Date 999 | cmp TRUE
[ 5 ] assigned 5 | VarAsType 5 | date+ Date 6 | -date Date 4 | cmp TRUE
[] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | date+ EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | -date EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | cmp  | cmp EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
[abc] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | date+ EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | -date EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | cmp  | cmp EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
[11/13/2026] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType 46339 | date+ Date 46340 | -date Date 46338 | cmp TRUE
[11/13/2026 3:04 PM] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType 46339.6277777778 | date+ Date 46340.6277777778 | -date Date 46338.6277777778 | cmp TRUE
[11/13/2026 15:04:05] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType 46339.6278356481 | date+ Date 46340.6278356481 | -date Date 46338.6278356481 | cmp TRUE
[2026-11-13] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType 46339 | date+ Date 46340 | -date Date 46338 | cmp TRUE
[13/11/2026] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType 46339 | date+ Date 46340 | -date Date 46338 | cmp TRUE
[3:04 PM] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType 0.627777777777778 | date+ Date 1.62777777777778 | -date Date -0.372222222222222 | cmp FALSE
[12:30] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType 0.520833333333333 | date+ Date 1.52083333333333 | -date Date -0.479166666666667 | cmp FALSE
[12:30:45.5] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | date+ EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | -date EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | cmp  | cmp EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
[Nov 13, 2026] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType 46339 | date+ Date 46340 | -date Date 46338 | cmp TRUE
[13 November 2026] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType 46339 | date+ Date 46340 | -date Date 46338 | cmp TRUE
[Friday, November 13, 2026] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | date+ EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | -date EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | cmp  | cmp EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
[1/1/100] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType -657434 | date+ Date -657433 | -date Date -657435 | cmp FALSE
[12/31/9999] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType 2958465 | date+ Date 2958466 | -date Date 2958464 | cmp TRUE
[2.5.2026] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | date+ EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | -date EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | cmp  | cmp EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
[25] assigned 25 | VarAsType 25 | date+ Date 26 | -date Date 24 | cmp TRUE
[99999999] assigned 99999999 | VarAsType 99999999 | date+ Date 100000000 | -date Date 99999998 | cmp TRUE
[$5] assigned 5 | VarAsType EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | date+ EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | -date EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | cmp  | cmp EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
[TRUE] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | date+ EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | -date EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date) | cmp  | cmp EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
[2026] assigned 2026 | VarAsType 2026 | date+ Date 2027 | -date Date 2025 | cmp TRUE
[0.5] assigned 0.5 | VarAsType 0.00347222222222222 | date+ Date 1.00347222222222 | -date Date -0.996527777777778 | cmp FALSE
[.5] assigned 0.5 | VarAsType 0.5 | date+ Date 1.5 | -date Date -0.5 | cmp FALSE
[12.30] assigned 12.3 | VarAsType 0.520833333333333 | date+ Date 1.52083333333333 | -date Date -0.479166666666667 | cmp FALSE
[25.30] assigned 25.3 | VarAsType 25.3 | date+ Date 26.3 | -date Date 24.3 | cmp TRUE
[1.2.3] assigned EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double) | VarAsType 0.0430902777777778 | date+ Date 1.04309027777778 | -date Date -0.956909722222222 | cmp FALSE
[2.5] VarToDateTime 0.0868055555555556
[3] VarToDateTime 3
[11/13/2026] VarToDateTime 46339
[$5] VarToDateTime EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
[abc] VarToDateTime EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Date)
[7] VarToDateTime 7
[2.25] VarToDateTime 2.25
[True] VarToDateTime -1
[Null] VarToDateTime EVariantTypeCastError: Could not convert variant of type (Null) into type (Date)
[Empty] VarToDateTime 0
VarFromDateTime Date 2.5
*)

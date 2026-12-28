unit System.TimeSpan;

{ Delphi's System.TimeSpan (TO-DO-PAS "Native Pascal: System.DateUtils"): TTimeSpan, a length of time in ticks of 100
  nanoseconds, as .NET's TimeSpan, which System.DateUtils' TTimeZone gives its offsets as: made of days, hours,
  minutes, seconds and milliseconds, of a span of days and the like rounded to the millisecond, or of the difference of
  two dates; its parts and totals, its arithmetic with spans and dates, its comparisons, and its text, [-][d.]hh:mm:ss
  with the ticks of a second after a point where there are any, which Parse reads back. Written for Native Pascal:
  nothing in it is copied from Delphi's or Free Pascal's run-time libraries. }

interface

uses
  System.SysUtils;

type
  TTimeSpan = record
  private
    FTicks: Int64;
    function GetDays: Integer;
    function GetHours: Integer;
    function GetMinutes: Integer;
    function GetSeconds: Integer;
    function GetMilliseconds: Integer;
    function GetTotalDays: Double;
    function GetTotalHours: Double;
    function GetTotalMinutes: Double;
    function GetTotalSeconds: Double;
    function GetTotalMilliseconds: Double;
    class function GetZero: TTimeSpan; static;
    class function GetMinValue: TTimeSpan; static;
    class function GetMaxValue: TTimeSpan; static;
    class function Interval(Value: Double; Scale: Int64): TTimeSpan; static;
  public
    const
      TicksPerMillisecond = 10000;
      TicksPerSecond = 10000000;
      TicksPerMinute = 600000000;
      TicksPerHour = 36000000000;
      TicksPerDay = 864000000000;
    constructor Create(ATicks: Int64); overload;
    constructor Create(Hours, Minutes, Seconds: Integer); overload;
    constructor Create(Days, Hours, Minutes, Seconds: Integer); overload;
    constructor Create(Days, Hours, Minutes, Seconds, Milliseconds: Integer); overload;
    function Add(const TS: TTimeSpan): TTimeSpan; overload;
    function Duration: TTimeSpan;
    function Negate: TTimeSpan;
    function Subtract(const TS: TTimeSpan): TTimeSpan; overload;
    function ToString: string;
    class function FromDays(Value: Double): TTimeSpan; static;
    class function FromHours(Value: Double): TTimeSpan; static;
    class function FromMinutes(Value: Double): TTimeSpan; static;
    class function FromSeconds(Value: Double): TTimeSpan; static;
    class function FromMilliseconds(Value: Double): TTimeSpan; static;
    class function FromTicks(Value: Int64): TTimeSpan; static;
    class function Subtract(const D1, D2: TDateTime): TTimeSpan; overload; static;
    class function Parse(const S: string): TTimeSpan; static;
    class function TryParse(const S: string; out Value: TTimeSpan): Boolean; static;
    class operator Add(const Left, Right: TTimeSpan): TTimeSpan; overload;
    class operator Add(const Left: TTimeSpan; Right: TDateTime): TDateTime; overload;
    class operator Add(const Left: TDateTime; Right: TTimeSpan): TDateTime; overload;
    class operator Subtract(const Left, Right: TTimeSpan): TTimeSpan; overload;
    class operator Subtract(const Left: TDateTime; Right: TTimeSpan): TDateTime; overload;
    class operator Equal(const Left, Right: TTimeSpan): Boolean;
    class operator NotEqual(const Left, Right: TTimeSpan): Boolean;
    class operator GreaterThan(const Left, Right: TTimeSpan): Boolean;
    class operator GreaterThanOrEqual(const Left, Right: TTimeSpan): Boolean;
    class operator LessThan(const Left, Right: TTimeSpan): Boolean;
    class operator LessThanOrEqual(const Left, Right: TTimeSpan): Boolean;
    class operator Negative(const Value: TTimeSpan): TTimeSpan;
    class operator Positive(const Value: TTimeSpan): TTimeSpan;
    class operator Implicit(const Value: TTimeSpan): string;
    class operator Explicit(const Value: TTimeSpan): string;
    property Ticks: Int64 read FTicks;
    property Days: Integer read GetDays;
    property Hours: Integer read GetHours;
    property Minutes: Integer read GetMinutes;
    property Seconds: Integer read GetSeconds;
    property Milliseconds: Integer read GetMilliseconds;
    property TotalDays: Double read GetTotalDays;
    property TotalHours: Double read GetTotalHours;
    property TotalMinutes: Double read GetTotalMinutes;
    property TotalSeconds: Double read GetTotalSeconds;
    property TotalMilliseconds: Double read GetTotalMilliseconds;
    class property Zero: TTimeSpan read GetZero;
    class property MinValue: TTimeSpan read GetMinValue;
    class property MaxValue: TTimeSpan read GetMaxValue;
  end;

implementation

const
  SOverflow = 'Timespan too long';
  SInvalidText = 'Invalid Timespan format';

constructor TTimeSpan.Create(ATicks: Int64);
begin
  FTicks := ATicks;
end;

constructor TTimeSpan.Create(Hours, Minutes, Seconds: Integer);
begin
  FTicks := (Int64(Hours) * 3600 + Int64(Minutes) * 60 + Seconds) * TicksPerSecond;
end;

constructor TTimeSpan.Create(Days, Hours, Minutes, Seconds: Integer);
begin
  Create(Days, Hours, Minutes, Seconds, 0);
end;

constructor TTimeSpan.Create(Days, Hours, Minutes, Seconds, Milliseconds: Integer);
var
  Total: Double;
begin
  Total := ((Double(Days) * 86400 + Double(Hours) * 3600 + Double(Minutes) * 60 + Seconds) * 1000 + Milliseconds);
  if Abs(Total) > 922337203685477.0 then
    raise EArgumentOutOfRangeException.Create(SOverflow);
  FTicks := ((Int64(Days) * 86400 + Int64(Hours) * 3600 + Int64(Minutes) * 60 + Seconds) * 1000 + Milliseconds) * TicksPerMillisecond;
end;

function TTimeSpan.GetDays: Integer;
begin
  Result := FTicks div TicksPerDay;
end;

function TTimeSpan.GetHours: Integer;
begin
  Result := (FTicks div TicksPerHour) mod 24;
end;

function TTimeSpan.GetMinutes: Integer;
begin
  Result := (FTicks div TicksPerMinute) mod 60;
end;

function TTimeSpan.GetSeconds: Integer;
begin
  Result := (FTicks div TicksPerSecond) mod 60;
end;

function TTimeSpan.GetMilliseconds: Integer;
begin
  Result := (FTicks div TicksPerMillisecond) mod 1000;
end;

function TTimeSpan.GetTotalDays: Double;
begin
  Result := FTicks / TicksPerDay;
end;

function TTimeSpan.GetTotalHours: Double;
begin
  Result := FTicks / TicksPerHour;
end;

function TTimeSpan.GetTotalMinutes: Double;
begin
  Result := FTicks / TicksPerMinute;
end;

function TTimeSpan.GetTotalSeconds: Double;
begin
  Result := FTicks / TicksPerSecond;
end;

function TTimeSpan.GetTotalMilliseconds: Double;
begin
  Result := FTicks / TicksPerMillisecond;
end;

class function TTimeSpan.GetZero: TTimeSpan;
begin
  Result.FTicks := 0;
end;

class function TTimeSpan.GetMinValue: TTimeSpan;
begin
  Result.FTicks := Low(Int64);
end;

class function TTimeSpan.GetMaxValue: TTimeSpan;
begin
  Result.FTicks := High(Int64);
end;

{ A span of Value units of Scale milliseconds each, rounded to the millisecond, a half away from zero. }
class function TTimeSpan.Interval(Value: Double; Scale: Int64): TTimeSpan;
var
  Milliseconds: Double;
begin
  if (Value <> Value) then
    raise EArgumentException.Create(SInvalidText);
  Milliseconds := Value * Scale;
  if Milliseconds >= 0 then
    Milliseconds := Milliseconds + 0.5
  else
    Milliseconds := Milliseconds - 0.5;
  if (Milliseconds > 922337203685477.0) or (Milliseconds < -922337203685477.0) then
    raise EArgumentOutOfRangeException.Create(SOverflow);
  Result.FTicks := Trunc(Milliseconds) * TicksPerMillisecond;
end;

function TTimeSpan.Add(const TS: TTimeSpan): TTimeSpan;
begin
  if ((TS.FTicks > 0) and (FTicks > High(Int64) - TS.FTicks)) or ((TS.FTicks < 0) and (FTicks < Low(Int64) - TS.FTicks)) then
    raise EArgumentOutOfRangeException.Create(SOverflow);
  Result.FTicks := FTicks + TS.FTicks;
end;

function TTimeSpan.Duration: TTimeSpan;
begin
  if FTicks = Low(Int64) then
    raise EArgumentOutOfRangeException.Create(SOverflow);
  Result.FTicks := Abs(FTicks);
end;

function TTimeSpan.Negate: TTimeSpan;
begin
  if FTicks = Low(Int64) then
    raise EArgumentOutOfRangeException.Create(SOverflow);
  Result.FTicks := -FTicks;
end;

function TTimeSpan.Subtract(const TS: TTimeSpan): TTimeSpan;
begin
  if ((TS.FTicks < 0) and (FTicks > High(Int64) + TS.FTicks)) or ((TS.FTicks > 0) and (FTicks < Low(Int64) + TS.FTicks)) then
    raise EArgumentOutOfRangeException.Create(SOverflow);
  Result.FTicks := FTicks - TS.FTicks;
end;

function TTimeSpan.ToString: string;
var
  Rest: UInt64;
  Fraction: Integer;
begin
  if FTicks < 0 then
  begin
    Result := '-';
    Rest := UInt64(-(FTicks + 1)) + 1;
  end
  else
  begin
    Result := '';
    Rest := UInt64(FTicks);
  end;
  if Rest >= UInt64(TicksPerDay) then
    Result := Result + UIntToStr(Rest div UInt64(TicksPerDay)) + '.';
  Result := Result + Format('%.2d:%.2d:%.2d', [Integer((Rest div UInt64(TicksPerHour)) mod 24),
    Integer((Rest div UInt64(TicksPerMinute)) mod 60), Integer((Rest div UInt64(TicksPerSecond)) mod 60)]);
  Fraction := Integer(Rest mod UInt64(TicksPerSecond));
  if Fraction <> 0 then
    Result := Result + Format('.%.7d', [Fraction]);
end;

class function TTimeSpan.FromDays(Value: Double): TTimeSpan;
begin
  Result := Interval(Value, 86400000);
end;

class function TTimeSpan.FromHours(Value: Double): TTimeSpan;
begin
  Result := Interval(Value, 3600000);
end;

class function TTimeSpan.FromMinutes(Value: Double): TTimeSpan;
begin
  Result := Interval(Value, 60000);
end;

class function TTimeSpan.FromSeconds(Value: Double): TTimeSpan;
begin
  Result := Interval(Value, 1000);
end;

class function TTimeSpan.FromMilliseconds(Value: Double): TTimeSpan;
begin
  Result := Interval(Value, 1);
end;

class function TTimeSpan.FromTicks(Value: Int64): TTimeSpan;
begin
  Result.FTicks := Value;
end;

class function TTimeSpan.Subtract(const D1, D2: TDateTime): TTimeSpan;
begin
  Result.FTicks := (Trunc(TimeStampToMSecs(DateTimeToTimeStamp(D1))) - Trunc(TimeStampToMSecs(DateTimeToTimeStamp(D2))))
    * TicksPerMillisecond;
end;

{ [-][d.]hh:mm[:ss[.fffffff]]: days, then hours below 24, minutes and seconds below 60, and up to seven digits of a
  second, as ToString writes them. }
class function TTimeSpan.TryParse(const S: string; out Value: TTimeSpan): Boolean;
var
  I, Len, Digits, Count: Integer;
  Negative: Boolean;
  Parts: array[0..3] of Int64;
  Fraction, Number: Int64;
  Total: Int64;

  function ReadNumber(out N: Int64; out Read: Integer): Boolean;
  begin
    N := 0;
    Read := 0;
    while (I <= Len) and (S[I] >= '0') and (S[I] <= '9') and (Read < 10) do
    begin
      N := N * 10 + Ord(S[I]) - Ord('0');
      Inc(I);
      Inc(Read);
    end;
    Result := Read > 0;
  end;

begin
  Value.FTicks := 0;
  Result := False;
  Len := Length(S);
  I := 1;
  while (I <= Len) and (S[I] = ' ') do
    Inc(I);
  while (Len >= I) and (S[Len] = ' ') do
    Dec(Len);
  Negative := (I <= Len) and (S[I] = '-');
  if Negative then
    Inc(I);
  Fraction := 0;
  if not ReadNumber(Number, Digits) then
    Exit;
  { A first number followed by a point is the days. }
  if (I <= Len) and (S[I] = '.') then
  begin
    Parts[0] := Number;
    Inc(I);
    if not ReadNumber(Number, Digits) then
      Exit;
  end
  else
    Parts[0] := 0;
  Parts[1] := Number;
  Count := 1;
  while (I <= Len) and (S[I] = ':') and (Count < 3) do
  begin
    Inc(I);
    if not ReadNumber(Number, Digits) then
      Exit;
    Inc(Count);
    Parts[Count] := Number;
  end;
  if Count < 2 then
    Exit;
  if Count = 2 then
    Parts[3] := 0;
  if (I <= Len) and (S[I] = '.') and (Count = 3) then
  begin
    Inc(I);
    if not ReadNumber(Fraction, Digits) or (Digits > 7) then
      Exit;
    while Digits < 7 do
    begin
      Fraction := Fraction * 10;
      Inc(Digits);
    end;
  end;
  if (I <= Len) or (Parts[1] > 23) or (Parts[2] > 59) or (Parts[3] > 59) or (Parts[0] > 10675199) then
    Exit;
  Total := Parts[0] * TicksPerDay + Parts[1] * TicksPerHour + Parts[2] * TicksPerMinute + Parts[3] * TicksPerSecond + Fraction;
  if Total < 0 then
    Exit;
  if Negative then
    Total := -Total;
  Value.FTicks := Total;
  Result := True;
end;

class function TTimeSpan.Parse(const S: string): TTimeSpan;
begin
  if not TryParse(S, Result) then
    raise EConvertError.Create(SInvalidText);
end;

class operator TTimeSpan.Add(const Left, Right: TTimeSpan): TTimeSpan;
begin
  Result := Left.Add(Right);
end;

class operator TTimeSpan.Add(const Left: TTimeSpan; Right: TDateTime): TDateTime;
begin
  Result := TimeStampToDateTime(MSecsToTimeStamp(TimeStampToMSecs(DateTimeToTimeStamp(Right)) + Trunc(Left.TotalMilliseconds)));
end;

class operator TTimeSpan.Add(const Left: TDateTime; Right: TTimeSpan): TDateTime;
begin
  Result := Right + Left;
end;

class operator TTimeSpan.Subtract(const Left, Right: TTimeSpan): TTimeSpan;
begin
  Result := Left.Subtract(Right);
end;

class operator TTimeSpan.Subtract(const Left: TDateTime; Right: TTimeSpan): TDateTime;
begin
  Result := TimeStampToDateTime(MSecsToTimeStamp(TimeStampToMSecs(DateTimeToTimeStamp(Left)) - Trunc(Right.TotalMilliseconds)));
end;

class operator TTimeSpan.Equal(const Left, Right: TTimeSpan): Boolean;
begin
  Result := Left.FTicks = Right.FTicks;
end;

class operator TTimeSpan.NotEqual(const Left, Right: TTimeSpan): Boolean;
begin
  Result := Left.FTicks <> Right.FTicks;
end;

class operator TTimeSpan.GreaterThan(const Left, Right: TTimeSpan): Boolean;
begin
  Result := Left.FTicks > Right.FTicks;
end;

class operator TTimeSpan.GreaterThanOrEqual(const Left, Right: TTimeSpan): Boolean;
begin
  Result := Left.FTicks >= Right.FTicks;
end;

class operator TTimeSpan.LessThan(const Left, Right: TTimeSpan): Boolean;
begin
  Result := Left.FTicks < Right.FTicks;
end;

class operator TTimeSpan.LessThanOrEqual(const Left, Right: TTimeSpan): Boolean;
begin
  Result := Left.FTicks <= Right.FTicks;
end;

class operator TTimeSpan.Negative(const Value: TTimeSpan): TTimeSpan;
begin
  Result := Value.Negate;
end;

class operator TTimeSpan.Positive(const Value: TTimeSpan): TTimeSpan;
begin
  Result := Value;
end;

class operator TTimeSpan.Implicit(const Value: TTimeSpan): string;
begin
  Result := Value.ToString;
end;

class operator TTimeSpan.Explicit(const Value: TTimeSpan): string;
begin
  Result := Value.ToString;
end;

end.

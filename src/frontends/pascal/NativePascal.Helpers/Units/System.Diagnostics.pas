unit System.Diagnostics;

{ Delphi's System.Diagnostics (TO-DO-PAS "Native Pascal: System.Diagnostics, System.Messaging and System.Masks"):
  TStopwatch, a record that measures the time between its starts and stops by Windows' performance counter
  (QueryPerformanceCounter), whose ticks are Frequency a second, ElapsedTicks counting them; Elapsed is a TTimeSpan and
  ElapsedMilliseconds whole milliseconds, both converted from them exactly in integers. Where the counter is missing,
  GetTickCount64's milliseconds stand for it, at TTimeSpan's ten million ticks a second, and IsHighResolution is
  False. Written for Native Pascal: nothing in it is copied from Delphi's run-time library. }

interface

uses
  System.TimeSpan;

type
  TStopwatch = record
  private
    FElapsed: Int64;
    FRunning: Boolean;
    FStartTimeStamp: Int64;
    function GetElapsed: TTimeSpan;
    function GetElapsedDateTimeTicks: Int64;
    function GetElapsedMilliseconds: Int64;
    function GetElapsedTicks: Int64;
    class function GetFrequency: Int64; static;
    class function GetIsHighResolution: Boolean; static;
  public
    class function Create: TStopwatch; static;
    class function StartNew: TStopwatch; static;
    class function GetTimeStamp: Int64; static;
    procedure Reset;
    procedure Restart;
    procedure Start;
    procedure Stop;
    property Elapsed: TTimeSpan read GetElapsed;
    property ElapsedMilliseconds: Int64 read GetElapsedMilliseconds;
    property ElapsedTicks: Int64 read GetElapsedTicks;
    property IsRunning: Boolean read FRunning;
    class property Frequency: Int64 read GetFrequency;
    class property IsHighResolution: Boolean read GetIsHighResolution;
  end;

implementation

{$IFDEF POSIX}
type
  _TDiagTimeSpec = record Sec, NSec: Int64; end;
function _diag_clock_gettime(ClockId: Integer; Ts: Pointer): Integer; cdecl; external 'libSystem' name 'clock_gettime';

function QueryPerformanceCounter(var Count: Int64): LongBool;
var
  Ts: _TDiagTimeSpec;
begin
  Ts.Sec := 0; Ts.NSec := 0;
  _diag_clock_gettime({$IFDEF LINUX}1{$ELSE}6{$ENDIF}, @Ts);
  Count := Ts.Sec * 1000000000 + Ts.NSec;
  Result := True;
end;

function QueryPerformanceFrequency(var Frequency: Int64): LongBool;
begin
  Frequency := 1000000000;
  Result := True;
end;

function GetTickCount64: UInt64;
var
  Ts: _TDiagTimeSpec;
begin
  Ts.Sec := 0; Ts.NSec := 0;
  _diag_clock_gettime({$IFDEF LINUX}1{$ELSE}6{$ENDIF}, @Ts);
  Result := UInt64(Ts.Sec) * 1000 + UInt64(Ts.NSec div 1000000);
end;
{$ELSE}
function QueryPerformanceCounter(var Count: Int64): LongBool; stdcall; external 'kernel32.dll' name 'QueryPerformanceCounter';
function QueryPerformanceFrequency(var Frequency: Int64): LongBool; stdcall; external 'kernel32.dll' name 'QueryPerformanceFrequency';
function GetTickCount64: UInt64; stdcall; external 'kernel32.dll' name 'GetTickCount64';
{$ENDIF}

var
  CounterFrequency: Int64;
  HighResolution: Boolean;

class function TStopwatch.GetFrequency: Int64;
begin
  Result := CounterFrequency;
end;

class function TStopwatch.GetIsHighResolution: Boolean;
begin
  Result := HighResolution;
end;

{ The counter now, in Frequency's ticks. }
class function TStopwatch.GetTimeStamp: Int64;
begin
  if HighResolution then
    QueryPerformanceCounter(Result)
  else
    Result := Int64(GetTickCount64) * TTimeSpan.TicksPerMillisecond;
end;

class function TStopwatch.Create: TStopwatch;
begin
  Result.Reset;
end;

class function TStopwatch.StartNew: TStopwatch;
begin
  Result.Reset;
  Result.Start;
end;

procedure TStopwatch.Reset;
begin
  FElapsed := 0;
  FRunning := False;
  FStartTimeStamp := 0;
end;

procedure TStopwatch.Restart;
begin
  FElapsed := 0;
  FRunning := True;
  FStartTimeStamp := GetTimeStamp;
end;

procedure TStopwatch.Start;
begin
  if not FRunning then
  begin
    FStartTimeStamp := GetTimeStamp;
    FRunning := True;
  end;
end;

procedure TStopwatch.Stop;
begin
  if FRunning then
  begin
    FElapsed := FElapsed + GetTimeStamp - FStartTimeStamp;
    FRunning := False;
  end;
end;

{ The counter's ticks between the starts and the stops, and since the last start while it runs. }
function TStopwatch.GetElapsedTicks: Int64;
begin
  Result := FElapsed;
  if FRunning then
    Result := Result + GetTimeStamp - FStartTimeStamp;
end;

{ The elapsed ticks in TTimeSpan's, ten million a second: whole seconds and the rest apart, so that nothing overflows. }
function TStopwatch.GetElapsedDateTimeTicks: Int64;
var
  Ticks: Int64;
begin
  Ticks := GetElapsedTicks;
  Result := (Ticks div CounterFrequency) * TTimeSpan.TicksPerSecond
    + (Ticks mod CounterFrequency) * TTimeSpan.TicksPerSecond div CounterFrequency;
end;

function TStopwatch.GetElapsed: TTimeSpan;
begin
  Result := TTimeSpan.Create(GetElapsedDateTimeTicks);
end;

function TStopwatch.GetElapsedMilliseconds: Int64;
begin
  Result := GetElapsedDateTimeTicks div TTimeSpan.TicksPerMillisecond;
end;

initialization
  HighResolution := QueryPerformanceFrequency(CounterFrequency) and (CounterFrequency > 0);
  if not HighResolution then
    CounterFrequency := TTimeSpan.TicksPerSecond;
end.

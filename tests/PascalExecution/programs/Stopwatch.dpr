program Stopwatch;
{ System.Diagnostics' TStopwatch (TO-DO-PAS "Native Pascal: System.Diagnostics, System.Messaging and System.Masks"): a
  new one stopped at zero, one started new running, the performance counter's frequency and time stamps rising; the
  time between a start and a stop at least what the program slept and no more than a few seconds, kept while it is
  stopped, added to by a second start, a start while it runs and a stop while it is stopped changing nothing; Elapsed,
  ElapsedMilliseconds and ElapsedTicks agreeing, below a second and above; Reset and Restart. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.TimeSpan, System.Diagnostics;

var
  W, V: TStopwatch;
  T0, T1, Ms, Ticks: Int64;

begin
  W := TStopwatch.Create;
  WriteLn(W.IsRunning, ' ', W.ElapsedTicks, ' ', W.ElapsedMilliseconds, ' ', W.Elapsed.Ticks);
  WriteLn(TStopwatch.IsHighResolution, ' ', TStopwatch.Frequency >= 1000);
  T0 := TStopwatch.GetTimeStamp;
  Sleep(2);
  T1 := TStopwatch.GetTimeStamp;
  WriteLn(T1 > T0);
  W.Start;
  WriteLn(W.IsRunning);
  Sleep(40);
  W.Stop;
  Ms := W.ElapsedMilliseconds;
  Ticks := W.ElapsedTicks;
  WriteLn(W.IsRunning, ' ', (Ms >= 35) and (Ms < 5000));
  WriteLn(W.Elapsed.Ticks div TTimeSpan.TicksPerMillisecond = Ms, ' ', Ticks * 1000 div TStopwatch.Frequency = Ms,
    ' ', W.Elapsed.Ticks = Ticks * 10000000 div TStopwatch.Frequency);
  Sleep(20);
  W.Stop;
  WriteLn(W.ElapsedMilliseconds = Ms, ' ', W.ElapsedTicks = Ticks);
  W.Start;
  Sleep(20);
  W.Start;
  Sleep(20);
  W.Stop;
  WriteLn(W.ElapsedMilliseconds >= Ms + 35, ' ', W.ElapsedMilliseconds < Ms + 5000);
  W.Reset;
  WriteLn(W.IsRunning, ' ', W.ElapsedTicks, ' ', W.ElapsedMilliseconds);
  V := TStopwatch.StartNew;
  WriteLn(V.IsRunning);
  Sleep(40);
  WriteLn(V.ElapsedMilliseconds >= 35, ' ', V.IsRunning);
  V.Stop;
  V.Restart;
  WriteLn(V.IsRunning, ' ', V.ElapsedMilliseconds < 35);
  V.Stop;
  WriteLn(V.IsRunning, ' ', V.Elapsed.TotalMilliseconds < 35);
  V := TStopwatch.StartNew;
  Sleep(1100);
  V.Stop;
  Ticks := V.ElapsedTicks;
  WriteLn(V.ElapsedMilliseconds >= 1050, ' ', V.Elapsed.Ticks = Ticks * 10000000 div TStopwatch.Frequency, ' ',
    V.ElapsedMilliseconds = Ticks * 1000 div TStopwatch.Frequency);
end.

(* Output:
FALSE 0 0 0
TRUE TRUE
TRUE
TRUE
FALSE TRUE
TRUE TRUE TRUE
TRUE TRUE
TRUE TRUE
FALSE 0 0
TRUE
TRUE TRUE
TRUE TRUE
FALSE TRUE
TRUE TRUE TRUE
*)

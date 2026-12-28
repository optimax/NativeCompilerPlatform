program SyncObjects;
{ System.SyncObjs and the System unit's TMonitor (TO-DO-PAS "Native Pascal: Threads"), as Delphi's: threads count under
  a TCriticalSection, a TMutex and a TSemaphore, and with TInterlocked, after a TEvent set by hand lets them go; an
  event reset by the wait it ends; TInterlocked's exchanges; a producer and a consumer on an object's monitor, which the
  consumer enters twice, waiting while the box is full or empty and pulsed when it changes; a wait that times out; and
  EMonitorLockException for a monitor the thread does not hold. }
uses
  System.SysUtils, System.Classes, System.SyncObjs;

type
  TBox = class
    Items: array[0..3] of Integer;
    Count: Integer;
  end;

var
  Section: TCriticalSection;
  Mutex: TMutex;
  Semaphore: TSemaphore;
  Go, Auto: TEvent;
  Locked, Muted, Counted, Atomic: Integer;
  Big: Int64;
  Box: TBox;
  Taken: Integer;
  Threads: array[0..3] of TThread;
  I: Integer;
  Old: TObject;
  Done: Boolean;

begin
  Section := TCriticalSection.Create;
  Mutex := TMutex.Create;
  Semaphore := TSemaphore.Create(nil, 1, 1, '');
  Go := TEvent.Create(nil, True, False, '');
  for I := 0 to High(Threads) do
  begin
    Threads[I] := TThread.CreateAnonymousThread(
      procedure
      var
        J: Integer;
      begin
        Go.WaitFor(INFINITE);
        for J := 1 to 20000 do
        begin
          Section.Enter;
          Inc(Locked);
          Section.Leave;
          Mutex.Acquire;
          Inc(Muted);
          Mutex.Release;
          Semaphore.Acquire;
          Inc(Counted);
          Semaphore.Release;
          TInterlocked.Increment(Atomic);
          TInterlocked.Add(Big, 3);
        end;
      end);
    Threads[I].FreeOnTerminate := False;
    Threads[I].Start;
  end;
  WriteLn('not set yet: ', Go.WaitFor(10) = wrTimeout);
  Go.SetEvent;
  for I := 0 to High(Threads) do
  begin
    Threads[I].WaitFor;
    Threads[I].Free;
  end;
  WriteLn('critical section ', Locked, ', mutex ', Muted, ', semaphore ', Counted, ', interlocked ', Atomic, ' ', TInterlocked.Read(Big));

  Auto := TEvent.Create(nil, False, True, '');
  WriteLn('reset by the wait: ', Auto.WaitFor(0) = wrSignaled, ' ', Auto.WaitFor(0) = wrTimeout);
  WriteLn('exchange ', TInterlocked.Exchange(Atomic, 7), ' ', Atomic);
  WriteLn('compare-exchange ', TInterlocked.CompareExchange(Atomic, 9, 7, Done), ' ', Done, ' ', Atomic);
  WriteLn('compare-exchange ', TInterlocked.CompareExchange(Atomic, 1, 7, Done), ' ', Done, ' ', Atomic);
  Old := nil;
  WriteLn('an object exchanged ', TInterlocked.Exchange(Old, Section) = nil, ' ', Old = Section);
  WriteLn('TryEnter ', Section.TryEnter);
  Section.Leave;

  Box := TBox.Create;
  Threads[0] := TThread.CreateAnonymousThread(
    procedure
    var
      K: Integer;
    begin
      for K := 1 to 10 do
      begin
        TMonitor.Enter(Box);
        while Box.Count = Length(Box.Items) do
          TMonitor.Wait(Box, INFINITE);
        Box.Items[Box.Count] := K;
        Inc(Box.Count);
        TMonitor.PulseAll(Box);
        TMonitor.Exit(Box);
      end;
    end);
  Threads[0].FreeOnTerminate := False;
  Threads[0].Start;
  while Taken < 55 do
  begin
    TMonitor.Enter(Box);
    TMonitor.Enter(Box);
    while Box.Count = 0 do
      TMonitor.Wait(Box, INFINITE);
    Dec(Box.Count);
    Taken := Taken + Box.Items[Box.Count];
    TMonitor.Pulse(Box);
    TMonitor.Exit(Box);
    TMonitor.Exit(Box);
  end;
  Threads[0].WaitFor;
  Threads[0].Free;
  WriteLn('taken ', Taken);
  WriteLn('a wait that times out: ', TMonitor.Enter(Box, 100) and not TMonitor.Wait(Box, 20));
  TMonitor.Exit(Box);
  try
    TMonitor.Exit(Box);
  except
    on E: EMonitorLockException do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  WriteLn('TryEnter ', TMonitor.TryEnter(Box), ' ', MonitorTryEnter(Box));
  MonitorExit(Box);
  MonitorExit(Box);
  Box.Free;
  Auto.Free;
  Go.Free;
  Semaphore.Free;
  Mutex.Free;
  Section.Free;
end.
(* Output:
not set yet: TRUE
critical section 80000, mutex 80000, semaphore 80000, interlocked 80000 240000
reset by the wait: TRUE TRUE
exchange 80000 7
compare-exchange 7 TRUE 9
compare-exchange 9 FALSE 9
an object exchanged TRUE TRUE
TryEnter TRUE
taken 55
a wait that times out: TRUE
EMonitorLockException: Object lock not owned
TryEnter TRUE TRUE
*)

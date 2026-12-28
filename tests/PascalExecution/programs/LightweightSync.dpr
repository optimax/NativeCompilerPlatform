program LightweightSync;
{ The remaining synchronization objects (TO-DO-PAS "Native Pascal: System.Threading and the Remaining Synchronization
  Objects"): SyncObjs' TSpinLock (with and without thread tracking), TLightweightEvent, TLightweightSemaphore and
  TCountdownEvent; SysUtils' TMultiReadExclusiveWriteSynchronizer (readers together, a writer alone, reads inside a
  write, a write inside reads and its result) and TSimpleRWSync; TThread's Priority, Suspend, Resume and
  ProcessorCount. }
uses
  System.SysUtils, System.Classes, System.SyncObjs;

var
  Counter: Integer;
  Lock: TSpinLock;

type
  TAdder = class(TThread)
  protected
    procedure Execute; override;
  end;

procedure TAdder.Execute;
var
  I: Integer;
begin
  for I := 1 to 10000 do
  begin
    Lock.Enter;
    Counter := Counter + 1;
    Lock.Exit;
  end;
end;

procedure SpinLocks;
var
  Threads: array[0..3] of TAdder;
  I: Integer;
  Tracked: TSpinLock;
begin
  Lock := TSpinLock.Create(False);
  for I := 0 to High(Threads) do
    Threads[I] := TAdder.Create(False);
  for I := 0 to High(Threads) do
  begin
    Threads[I].WaitFor;
    Threads[I].Free;
  end;
  WriteLn('spin lock: ', Counter, ' ', Lock.IsLocked);
  WriteLn('try: ', Lock.TryEnter, ' ', Lock.IsLocked, ' ', Lock.TryEnter, ' ', Lock.TryEnter(10));
  Lock.Exit;
  Tracked := TSpinLock.Create(True);
  Tracked.Enter;
  WriteLn('tracked: ', Tracked.IsThreadTrackingEnabled, ' ', Tracked.IsLockedByCurrentThread);
  try
    Tracked.Enter;
  except
    on E: ELockRecursionException do
      WriteLn('recursion: ', E.ClassName);
  end;
  Tracked.Exit;
  try
    Tracked.Exit;
  except
    on E: ESyncObjectException do
      WriteLn('not held: ', E.ClassName);
  end;
end;

procedure Events;
var
  Event: TLightweightEvent;
  Waiter: TThread;
  Seen: Integer;
begin
  Event := TLightweightEvent.Create;
  WriteLn('event: ', Event.IsSet, ' ', Ord(Event.WaitFor(20)) = Ord(wrTimeout));
  Seen := 0;
  Waiter := TThread.CreateAnonymousThread(procedure
    begin
      if Event.WaitFor(5000) = wrSignaled then
        AtomicIncrement(Seen);
    end);
  Waiter.FreeOnTerminate := False;
  Waiter.Start;
  TThread.Sleep(20);
  Event.SetEvent;
  Waiter.WaitFor;
  Waiter.Free;
  WriteLn('set: ', Seen, ' ', Event.IsSet, ' ', Ord(Event.WaitFor(0)) = Ord(wrSignaled));
  Event.ResetEvent;
  WriteLn('reset: ', Event.IsSet);
  Event.Free;
  Event := TLightweightEvent.Create(True);
  WriteLn('initially: ', Event.IsSet);
  Event.Free;
end;

procedure Semaphores;
var
  Semaphore: TLightweightSemaphore;
  Inside, Most, I: Integer;
  Threads: array[0..5] of TThread;
begin
  Semaphore := TLightweightSemaphore.Create(2, 2);
  WriteLn('semaphore: ', Semaphore.CurrentCount, ' ', Ord(Semaphore.WaitFor(0)) = Ord(wrSignaled), ' ', Semaphore.CurrentCount);
  WriteLn('release: ', Semaphore.Release, ' ', Semaphore.CurrentCount);
  try
    Semaphore.Release;
  except
    on E: ESyncObjectException do
      WriteLn('over: ', E.ClassName);
  end;
  Inside := 0;
  Most := 0;
  for I := 0 to High(Threads) do
  begin
    Threads[I] := TThread.CreateAnonymousThread(procedure
      var
        Now: Integer;
      begin
        Semaphore.WaitFor;
        Now := AtomicIncrement(Inside);
        if Now > Most then
          Most := Now;
        TThread.Sleep(10);
        AtomicDecrement(Inside);
        Semaphore.Release;
      end);
    Threads[I].FreeOnTerminate := False;
    Threads[I].Start;
  end;
  for I := 0 to High(Threads) do
  begin
    Threads[I].WaitFor;
    Threads[I].Free;
  end;
  WriteLn('at most: ', Most <= 2, ' ', Semaphore.CurrentCount);
  Semaphore.Free;
end;

procedure Countdowns;
var
  Countdown: TCountdownEvent;
  I: Integer;
begin
  Countdown := TCountdownEvent.Create(3);
  WriteLn('countdown: ', Countdown.CurrentCount, ' ', Countdown.InitialCount, ' ', Countdown.IsSet);
  for I := 1 to 3 do
    TThread.CreateAnonymousThread(procedure
      begin
        Countdown.Signal;
      end).Start;
  WriteLn('waited: ', Ord(Countdown.WaitFor(5000)) = Ord(wrSignaled), ' ', Countdown.IsSet);
  WriteLn('add: ', Countdown.TryAddCount);
  try
    Countdown.Signal;
  except
    on E: ESyncObjectException do
      WriteLn('below zero: ', E.ClassName);
  end;
  Countdown.Reset(2);
  Countdown.AddCount(2);
  WriteLn('reset: ', Countdown.CurrentCount, ' ', Countdown.Signal(3), ' ', Countdown.Signal, ' ', Countdown.IsSet);
  Countdown.Free;
end;

procedure ReadersWriters;
var
  Sync: TMultiReadExclusiveWriteSynchronizer;
  Readers, MostReaders, Writing, Value: Integer;
  Overlap: Boolean;
  Threads: array[0..7] of TThread;
  I: Integer;
  Simple: IReadWriteSync;
  Ready: TLightweightEvent;
begin
  Sync := TMultiReadExclusiveWriteSynchronizer.Create;
  Readers := 0;
  MostReaders := 0;
  Writing := 0;
  Value := 0;
  Overlap := False;
  for I := 0 to High(Threads) do
  begin
    Threads[I] := TThread.CreateAnonymousThread(procedure
      var
        K, Now: Integer;
      begin
        for K := 1 to 50 do
          if K mod 10 = 0 then
          begin
            Sync.BeginWrite;
            if (AtomicIncrement(Writing) > 1) or (Readers > 0) then
              Overlap := True;
            Inc(Value);
            AtomicDecrement(Writing);
            Sync.EndWrite;
          end
          else
          begin
            Sync.BeginRead;
            Now := AtomicIncrement(Readers);
            if Now > MostReaders then
              MostReaders := Now;
            if Writing > 0 then
              Overlap := True;
            TThread.Sleep(1);
            AtomicDecrement(Readers);
            Sync.EndRead;
          end;
      end);
    Threads[I].FreeOnTerminate := False;
    Threads[I].Start;
  end;
  for I := 0 to High(Threads) do
  begin
    Threads[I].WaitFor;
    Threads[I].Free;
  end;
  WriteLn('readers and writers: ', Value, ' ', Overlap, ' ', Sync.RevisionLevel);
  Sync.BeginWrite;
  Sync.BeginRead;
  Sync.BeginWrite;
  Sync.EndWrite;
  Sync.EndRead;
  Sync.EndWrite;
  Sync.BeginRead;
  Sync.BeginRead;
  WriteLn('promoted: ', Sync.BeginWrite, ' ', Sync.RevisionLevel);
  Sync.EndWrite;
  Sync.EndRead;
  Sync.EndRead;
  Sync.BeginRead;
  Ready := TLightweightEvent.Create;
  Threads[0] := TThread.CreateAnonymousThread(procedure
    begin
      Ready.SetEvent;
      Sync.BeginWrite;
      Inc(Value);
      Sync.EndWrite;
    end);
  Threads[0].FreeOnTerminate := False;
  Threads[0].Start;
  { The other thread about to wait to write, then given time to wait. }
  Ready.WaitFor;
  TThread.Sleep(100);
  WriteLn('other writer waits: ', Value);
  WriteLn('written between: ', Sync.BeginWrite, ' ', Value);
  Sync.EndWrite;
  Sync.EndRead;
  Threads[0].WaitFor;
  Threads[0].Free;
  Ready.Free;
  Sync.Free;
  Simple := TSimpleRWSync.Create;
  Simple.BeginRead;
  Simple.EndRead;
  WriteLn('simple: ', Simple.BeginWrite);
  Simple.EndWrite;
end;

type
  TSpinner = class(TThread)
  public
    Count: Int64;
    Stop: Integer;
  protected
    procedure Execute; override;
  end;

{ Atomic reads and writes, which the optimizer neither keeps in registers nor moves out of the loop. }
procedure TSpinner.Execute;
begin
  while TInterlocked.CompareExchange(Stop, 0, 0) = 0 do
    AtomicIncrement(Count);
end;

{ Up to 5 seconds for the spinner to count past Count. }
procedure WaitPast(Spinner: TSpinner; Count: Int64);
var
  Tries: Integer;
begin
  Tries := 0;
  while (TInterlocked.Read(Spinner.Count) <= Count) and (Tries < 5000) do
  begin
    TThread.Sleep(1);
    Inc(Tries);
  end;
end;

procedure Priorities;
var
  Spinner: TSpinner;
  Before, After: Int64;
begin
  WriteLn('processors: ', TThread.ProcessorCount > 0);
  Spinner := TSpinner.Create(True);
  WriteLn('priority: ', Ord(Spinner.Priority) = Ord(tpNormal));
  Spinner.Priority := tpLower;
  WriteLn('lowered: ', Ord(Spinner.Priority) = Ord(tpLower));
  Spinner.Priority := tpHigher;
  WriteLn('raised: ', Ord(Spinner.Priority) = Ord(tpHigher));
  Spinner.Resume;
  WaitPast(Spinner, 0);
  Spinner.Suspend;
  WriteLn('suspended: ', Spinner.Suspended);
  { Windows suspends the thread soon after SuspendThread returns, not before. }
  TThread.Sleep(20);
  Before := TInterlocked.Read(Spinner.Count);
  TThread.Sleep(30);
  After := TInterlocked.Read(Spinner.Count);
  WriteLn('still: ', Before = After, ' ', Before > 0);
  Spinner.Resume;
  WaitPast(Spinner, After);
  WriteLn('resumed: ', Spinner.Suspended, ' ', TInterlocked.Read(Spinner.Count) > After);
  TInterlocked.Exchange(Spinner.Stop, 1);
  Spinner.WaitFor;
  Spinner.Free;
end;

begin
  SpinLocks;
  Events;
  Semaphores;
  Countdowns;
  ReadersWriters;
  Priorities;
end.
(* Runs: 8 *)

(* Output:
spin lock: 40000 FALSE
try: TRUE TRUE FALSE FALSE
tracked: TRUE TRUE
recursion: ELockRecursionException
not held: ESyncObjectException
event: FALSE TRUE
set: 1 TRUE TRUE
reset: FALSE
initially: TRUE
semaphore: 2 TRUE 1
release: 1 2
over: ESyncObjectException
at most: TRUE 2
countdown: 3 3 FALSE
waited: TRUE TRUE
add: FALSE
below zero: ESyncObjectException
reset: 4 FALSE TRUE TRUE
readers and writers: 40 FALSE 40
promoted: TRUE 42
other writer waits: 40
written between: FALSE 41
simple: TRUE
processors: TRUE
priority: TRUE
lowered: TRUE
raised: TRUE
suspended: TRUE
still: TRUE TRUE
resumed: FALSE TRUE
*)

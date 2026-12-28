program ParallelFor;
{ System.Threading's TParallel.For (TO-DO-PAS "Native Pascal: System.Threading and the Remaining Synchronization
  Objects"): each iteration run once, on the pool's threads and the calling one; a stride; Int64 bounds; an empty range;
  Break, after which no later iteration starts and every earlier one runs; Stop; ShouldExit; the iterations'
  exceptions gathered in an EAggregateException; a loop inside a loop's iteration; a pool of its own. }
uses
  System.SysUtils, System.Variants, System.Classes, System.SyncObjs, System.Threading;

type
  EMine = class(Exception);

var
  Seen: array[0..999] of Integer;
  Sum: Int64;
  Threads: TArray<Cardinal>;
  ThreadLock: TCriticalSection;

procedure Note(I: Integer);
var
  K: Integer;
  Id: Cardinal;
  Known: Boolean;
begin
  AtomicIncrement(Seen[I]);
  Id := TThread.CurrentThread.ThreadID;
  ThreadLock.Enter;
  Known := False;
  for K := 0 to High(Threads) do
    if Threads[K] = Id then
      Known := True;
  if not Known then
  begin
    SetLength(Threads, Length(Threads) + 1);
    Threads[High(Threads)] := Id;
  end;
  ThreadLock.Leave;
end;

procedure Each;
var
  I, Once: Integer;
  Result: TParallel.TLoopResult;
begin
  FillChar(Seen, SizeOf(Seen), 0);
  Result := TParallel.For(0, 999, procedure(I: Integer)
    begin
      Note(I);
      { Slow enough that the pool's workers start before the calling thread could run every block itself. }
      if I mod 10 = 0 then
        TThread.Sleep(1);
    end);
  Once := 0;
  for I := 0 to 999 do
    if Seen[I] = 1 then
      Inc(Once);
  WriteLn('each once: ', Once, ' ', Result.Completed, ' ', (Length(Threads) > 1) or (TThread.ProcessorCount = 1), ' ',
    VarIsNull(Result.LowestBreakIteration));
end;

procedure Strides;
var
  Result: TParallel.TLoopResult;
begin
  Sum := 0;
  Result := TParallel.For(3, 1, 20, procedure(I: Integer)
    begin
      AtomicIncrement(Sum, I);
    end);
  WriteLn('stride: ', Sum, ' ', Result.Completed);
  Sum := 0;
  TParallel.For(Int64(5000000000), Int64(5000000099), procedure(I: Int64)
    begin
      AtomicIncrement(Sum, I - 5000000000);
    end);
  WriteLn('int64: ', Sum);
  Sum := 0;
  Result := TParallel.For(10, 9, procedure(I: Integer)
    begin
      AtomicIncrement(Sum);
    end);
  WriteLn('empty: ', Sum, ' ', Result.Completed);
end;

procedure Breaks;
var
  Result: TParallel.TLoopResult;
  I, Below, Above: Integer;
begin
  FillChar(Seen, SizeOf(Seen), 0);
  Result := TParallel.For(0, 999, procedure(I: Integer; State: TParallel.TLoopState)
    begin
      if I = 500 then
        State.Break
      else if I > 500 then
        TThread.Sleep(1);
      AtomicIncrement(Seen[I]);
    end);
  Below := 0;
  Above := 0;
  for I := 0 to 499 do
    Inc(Below, Seen[I]);
  for I := 501 to 999 do
    Inc(Above, Seen[I]);
  WriteLn('break: ', Result.Completed, ' ', Result.LowestBreakIteration, ' ', Below, ' ', Above < 499);
  Sum := 0;
  Result := TParallel.For(1, 100000, procedure(I: Integer; State: TParallel.TLoopState)
    begin
      if I = 1 then
        State.Stop;
      if not State.ShouldExit then
        AtomicIncrement(Sum);
    end);
  WriteLn('stop: ', Result.Completed, ' ', Sum < 100000);
end;

procedure Failures;
begin
  try
    TParallel.For(1, 100, procedure(I: Integer)
      begin
        if I mod 50 = 0 then
          raise EMine.CreateFmt('iteration %d', [I]);
      end);
  except
    on E: EAggregateException do
      WriteLn('failed: ', E.Count >= 1, ' ', E[0].ClassName, ' ', Copy(E[0].Message, 1, 9));
  end;
end;

procedure Nested;
begin
  Sum := 0;
  TParallel.For(1, 10, procedure(I: Integer)
    begin
      TParallel.For(1, 10, procedure(J: Integer)
        begin
          AtomicIncrement(Sum, I * J);
        end);
    end);
  WriteLn('nested: ', Sum);
end;

procedure OwnPool;
var
  Pool: TThreadPool;
begin
  Pool := TThreadPool.Create;
  Pool.SetMinWorkerThreads(1);
  Pool.SetMaxWorkerThreads(2);
  Sum := 0;
  TParallel.For(1, 1000, procedure(I: Integer)
    begin
      AtomicIncrement(Sum, I);
    end, Pool);
  WriteLn('own pool: ', Sum);
  Pool.Free;
end;

begin
  ThreadLock := TCriticalSection.Create;
  Each;
  Strides;
  Breaks;
  Failures;
  Nested;
  OwnPool;
  ThreadLock.Free;
end.
(* Runs: 8 *)

(* Output:
each once: 1000 TRUE TRUE TRUE
stride: 70 TRUE
int64: 4950
empty: 0 TRUE
break: FALSE 500 500 TRUE
stop: FALSE TRUE
failed: TRUE EMine iteration
nested: 3025
own pool: 500500
*)

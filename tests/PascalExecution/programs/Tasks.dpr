program Tasks;
{ System.Threading's tasks, futures and pool (TO-DO-PAS "Native Pascal: System.Threading and the Remaining
  Synchronization Objects"): TTask.Run and Create with Start, Wait with and without a timeout, Status, WaitForAll and
  WaitForAny, a task's exception given in an EAggregateException by Wait and by WaitForAll, Cancel and CheckCanceled,
  futures of an integer and a string, tasks that wait for tasks (run in the waiting thread where they have not started),
  TThreadPool's counts and work items. }
uses
  System.SysUtils, System.Classes, System.SyncObjs, System.Threading;

type
  EMine = class(Exception);

var
  Total: Integer;
  Started: TLightweightEvent;
  Release: TLightweightEvent;

procedure Simple;
var
  Task: ITask;
  Tasks: array of ITask;
  I: Integer;
begin
  Task := TTask.Run(procedure
    begin
      AtomicIncrement(Total, 5);
    end);
  WriteLn('wait: ', Task.Wait, ' ', Ord(Task.Status) = Ord(TTaskStatus.Completed), ' ', Total);
  Task := TTask.Create(procedure
    begin
      AtomicIncrement(Total, 10);
    end);
  WriteLn('created: ', Ord(Task.Status) = Ord(TTaskStatus.Created), ' ', Total);
  Task.Start;
  Task.Wait;
  WriteLn('started: ', Total);
  SetLength(Tasks, 20);
  for I := 0 to High(Tasks) do
    Tasks[I] := TTask.Run(procedure
      begin
        AtomicIncrement(Total);
      end);
  WriteLn('all: ', TTask.WaitForAll(Tasks), ' ', Total);
end;

procedure Timeouts;
var
  Slow: ITask;
  Index: Integer;
begin
  Started := TLightweightEvent.Create;
  Release := TLightweightEvent.Create;
  Slow := TTask.Run(procedure
    begin
      Started.SetEvent;
      Release.WaitFor;
    end);
  Started.WaitFor;
  WriteLn('timeout: ', Slow.Wait(50), ' ', Ord(Slow.Status) = Ord(TTaskStatus.Running));
  Index := TTask.WaitForAny([Slow, TTask.Run(procedure begin end)]);
  WriteLn('any: ', Index);
  Release.SetEvent;
  WriteLn('released: ', Slow.Wait(5000));
  Started.Free;
  Release.Free;
end;

procedure Failures;
var
  Task, Other: ITask;
begin
  Task := TTask.Run(procedure
    begin
      raise EMine.Create('task failed');
    end);
  try
    Task.Wait;
  except
    on E: EAggregateException do
      WriteLn('aggregate: ', E.Count, ' ', E.InnerExceptions[0].ClassName, ' ', E.InnerExceptions[0].Message, ' ', E.Message);
  end;
  WriteLn('status: ', Ord(Task.Status) = Ord(TTaskStatus.Exception));
  try
    Task.Wait;
  except
    on E: EAggregateException do
      WriteLn('again: ', E[0].ClassName, ' ', E[0].Message);
  end;
  Other := TTask.Run(procedure
    begin
      raise EConvertError.Create('second');
    end);
  try
    TTask.WaitForAll([TTask.Run(procedure begin raise EMine.Create('first'); end), Other]);
  except
    on E: EAggregateException do
      WriteLn('all failed: ', E.Count, ' ', E[0].Message, ' ', E[1].Message);
  end;
end;

procedure Cancels;
var
  Task: ITask;
  Gate, Started: TLightweightEvent;
begin
  Task := TTask.Create(procedure
    begin
      WriteLn('never runs');
    end);
  Task.Cancel;
  WriteLn('canceled: ', Ord(Task.Status) = Ord(TTaskStatus.Canceled));
  try
    Task.Wait;
  except
    on E: EOperationCancelled do
      WriteLn('cancelled wait: ', E.ClassName);
  end;
  Gate := TLightweightEvent.Create;
  Started := TLightweightEvent.Create;
  Task := TTask.Run(procedure
    begin
      Started.SetEvent;
      Gate.WaitFor;
      TTask.CurrentTask.CheckCanceled;
    end);
  { Canceled while it runs, so that its own CheckCanceled ends it. }
  Started.WaitFor;
  Task.Cancel;
  WriteLn('running: ', Ord(Task.Status) = Ord(TTaskStatus.Running));
  Gate.SetEvent;
  try
    Task.Wait;
  except
    on E: EOperationCancelled do
      WriteLn('checked: ', Ord(Task.Status) = Ord(TTaskStatus.Canceled));
  end;
  WriteLn('outside: ', TTask.CurrentTask = nil);
  Started.Free;
  Gate.Free;
end;

procedure Futures;
var
  Number: IFuture<Integer>;
  Text: IFuture<string>;
  Failing: IFuture<Integer>;
begin
  Number := TTask.Future<Integer>(function: Integer
    begin
      Result := 6 * 7;
    end);
  Text := TTask.Future<string>(function: string
    begin
      Result := 'future ' + IntToStr(Number.Value);
    end);
  WriteLn('futures: ', Number.Value, ' ', Text.Value);
  Failing := TTask.Future<Integer>(function: Integer
    begin
      raise EMine.Create('no value');
    end);
  try
    WriteLn(Failing.Value);
  except
    on E: EAggregateException do
      WriteLn('future failed: ', E[0].Message);
  end;
end;

procedure Nested;
var
  Outer: ITask;
  Sum: Integer;
begin
  Sum := 0;
  Outer := TTask.Run(procedure
    var
      Inner: array of ITask;
      I: Integer;
    begin
      SetLength(Inner, 100);
      for I := 0 to High(Inner) do
        Inner[I] := TTask.Run(procedure
          begin
            AtomicIncrement(Sum);
          end);
      TTask.WaitForAll(Inner);
    end);
  Outer.Wait;
  WriteLn('nested: ', Sum);
end;

{ A pool of one worker, whose task waits for another task of the pool: that one runs in the waiting thread. }
procedure Inlined;
var
  Single: TThreadPool;
  Outer: ITask;
  Value: Integer;
begin
  Single := TThreadPool.Create;
  Single.SetMinWorkerThreads(1);
  Single.SetMaxWorkerThreads(1);
  Value := 0;
  Outer := TTask.Run(procedure
    var
      Inner: ITask;
    begin
      Inner := TTask.Create(procedure
        begin
          Value := 7;
        end, Single);
      Inner.Start;
      Inner.Wait;
    end, Single);
  WriteLn('inlined: ', Outer.Wait(5000), ' ', Value);
  Single.Free;
end;

procedure Pool;
var
  Mine: TThreadPool;
  Done: TCountdownEvent;
  I: Integer;
begin
  WriteLn('default: ', TThreadPool.Default.MinWorkerThreads = TThread.ProcessorCount, ' ',
    TThreadPool.Default.MaxWorkerThreads = TThread.ProcessorCount * 25);
  Mine := TThreadPool.Create;
  WriteLn('counts: ', Mine.SetMinWorkerThreads(1), ' ', Mine.SetMaxWorkerThreads(0), ' ', Mine.SetMaxWorkerThreads(2), ' ', Mine.SetMinWorkerThreads(3), ' ',
    Mine.MaxWorkerThreads, ' ', Mine.MinWorkerThreads);
  Done := TCountdownEvent.Create(10);
  for I := 1 to 10 do
    Mine.QueueWorkItem(procedure
      begin
        AtomicIncrement(Total, 100);
        Done.Signal;
      end);
  Done.WaitFor;
  WriteLn('work items: ', Total);
  TTask.Run(procedure
    begin
      AtomicIncrement(Total, 1000);
    end, Mine).Wait;
  WriteLn('own pool: ', Total);
  Done.Free;
  Mine.Free;
end;

begin
  Simple;
  Timeouts;
  Failures;
  Cancels;
  Futures;
  Nested;
  Inlined;
  Pool;
end.
(* Output:
wait: TRUE TRUE 5
created: TRUE 5
started: 15
all: TRUE 35
timeout: FALSE TRUE
any: 1
released: TRUE
aggregate: 1 EMine task failed One or more errors occurred
status: TRUE
again: EMine task failed
all failed: 2 first second
canceled: TRUE
cancelled wait: EOperationCancelled
running: TRUE
checked: TRUE
outside: TRUE
futures: 42 future 42
future failed: no value
nested: 100
inlined: TRUE 7
default: TRUE TRUE
counts: TRUE FALSE TRUE FALSE 2 1
work items: 1035
own pool: 2035
*)

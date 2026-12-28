program ThreadClasses;
{ Classes' TThread (TO-DO-PAS "Native Pascal: Threads"), as Delphi's: a thread starts after its constructor, unless it is
  created suspended and started; Execute's ReturnValue is what WaitFor gives; Synchronize runs a method or a procedure
  in the main thread, which runs it while it waits for the thread (WaitFor) or when it calls CheckSynchronize, and Queue
  one without waiting; OnTerminate is called in the main thread; Terminate sets Terminated; an exception that leaves
  Execute is FatalException; one a synchronized procedure raises is raised again in the thread; FreeOnTerminate frees
  the thread; CreateAnonymousThread runs a procedure; CurrentThread is the thread, or an external one in the main
  thread; Start of a started thread, and CheckSynchronize in another thread than the main one, raise EThread. }
uses
  System.SysUtils, System.Classes;

type
  TSummer = class(TThread)
  private
    FLimit: Integer;
    FSum: Integer;
    procedure Report;
  protected
    procedure Execute; override;
  public
    constructor Create(ALimit: Integer; AOnTerminate: TNotifyEvent);
  end;

  TLooper = class(TThread)
  protected
    procedure Execute; override;
  end;

  TFailing = class(TThread)
  protected
    procedure Execute; override;
  end;

  TSyncRaiser = class(TThread)
  protected
    procedure Execute; override;
  public
    Caught: string;
  end;

  TFreeing = class(TThread)
  protected
    procedure Execute; override;
  public
    constructor Create(AOnTerminate: TNotifyEvent);
  end;

  TWatcher = class
    Ended: Integer;
    procedure ThreadEnded(Sender: TObject);
  end;

var
  Log: TStringList;
  Ran: Integer;
  { Set when TLooper's Execute runs: a thread terminated before its Execute starts never runs it, as Delphi's. }
  Looping: Integer;

constructor TSummer.Create(ALimit: Integer; AOnTerminate: TNotifyEvent);
begin
  inherited Create(False);
  { The thread starts after the constructor, so that Execute sees these. }
  FLimit := ALimit;
  OnTerminate := AOnTerminate;
end;

procedure TSummer.Report;
begin
  Log.Add(Format('report %d, in the main thread %s', [FSum, BoolToStr(TThread.CurrentThread.ThreadID = MainThreadID, True)]));
end;

procedure TSummer.Execute;
var
  I: Integer;
begin
  for I := 1 to FLimit do
    Inc(FSum, I);
  Synchronize(Report);
  Synchronize(procedure begin Log.Add('synchronized, external ' + BoolToStr(TThread.CurrentThread.ExternalThread, True)) end);
  Queue(procedure begin Log.Add('queued') end);
  ReturnValue := FSum mod 1000;
  if TThread.CurrentThread <> Self then
    ReturnValue := -1;
end;

procedure TLooper.Execute;
begin
  AtomicIncrement(Looping);
  while not Terminated do
    TThread.Sleep(1);
  ReturnValue := 7;
end;

procedure TFailing.Execute;
begin
  raise EInvalidOpException.Create('failed in the thread');
end;

procedure TSyncRaiser.Execute;
begin
  try
    Synchronize(procedure begin raise EConvertError.Create('raised in the main thread') end);
  except
    on E: EConvertError do
      Caught := E.ClassName + ': ' + E.Message;
  end;
  try
    CheckSynchronize;
  except
    on E: EThread do
      Caught := Caught + '; ' + E.ClassName;
  end;
end;

constructor TFreeing.Create(AOnTerminate: TNotifyEvent);
begin
  inherited Create(False);
  FreeOnTerminate := True;
  OnTerminate := AOnTerminate;
end;

procedure TFreeing.Execute;
begin
  TThread.Sleep(5);
end;

procedure TWatcher.ThreadEnded(Sender: TObject);
begin
  Inc(Ended);
  Log.Add('terminated ' + Sender.ClassName + ', in the main thread ' + BoolToStr(TThread.CurrentThread.ThreadID = MainThreadID, True));
end;

var
  Summer: TSummer;
  Looper: TLooper;
  Failing: TFailing;
  Raiser: TSyncRaiser;
  Anonymous: TThread;
  Watcher: TWatcher;
begin
  Log := TStringList.Create;
  Watcher := TWatcher.Create;
  WriteLn('nothing to synchronize: ', CheckSynchronize);
  Summer := TSummer.Create(100, Watcher.ThreadEnded);
  WriteLn('WaitFor: ', Summer.WaitFor, ', finished ', Summer.Finished);
  Write(Log.Text);
  Log.Clear;
  Summer.Free;

  Looper := TLooper.Create(True);
  WriteLn('suspended: started ', Looper.Started);
  Looper.Start;
  try
    Looper.Start;
  except
    on E: EThread do
      WriteLn('started again: ', E.ClassName);
  end;
  { Started is not running: under load the thread may not have begun, and terminated first it would skip Execute. }
  while AtomicCmpExchange(Looping, 0, 0) = 0 do
    TThread.Sleep(1);
  Looper.Terminate;
  WriteLn('terminated: ', Looper.WaitFor);
  Looper.Free;

  Failing := TFailing.Create;
  Failing.WaitFor;
  WriteLn('fatal: ', Failing.FatalException.ClassName, ': ', (Failing.FatalException as Exception).Message);
  Failing.Free;

  Raiser := TSyncRaiser.Create;
  Raiser.WaitFor;
  WriteLn(Raiser.Caught);
  Raiser.Free;

  Anonymous := TThread.CreateAnonymousThread(procedure begin AtomicIncrement(Ran) end);
  WriteLn('anonymous frees itself: ', Anonymous.FreeOnTerminate);
  Anonymous.Start;
  while AtomicCmpExchange(Ran, 0, 0) = 0 do
    TThread.Sleep(1);
  WriteLn('anonymous ran');

  TFreeing.Create(Watcher.ThreadEnded);
  while Watcher.Ended < 2 do
    CheckSynchronize(10);
  Write(Log.Text);
  WriteLn('the main thread: external ', TThread.CurrentThread.ExternalThread, ', its id ', TThread.CurrentThread.ThreadID = MainThreadID);
  Watcher.Free;
  Log.Free;
end.
(* Runs: 24 *)

(* Output:
nothing to synchronize: FALSE
WaitFor: 50, finished TRUE
report 5050, in the main thread True
synchronized, external True
queued
terminated TSummer, in the main thread True
suspended: started FALSE
started again: EThread
terminated: 7
fatal: EInvalidOpException: failed in the thread
EConvertError: raised in the main thread; EThread
anonymous frees itself: TRUE
anonymous ran
terminated TFreeing, in the main thread True
the main thread: external TRUE, its id TRUE
*)

program ClassesThreadWake;
{ System.Classes' WakeMainThread and TThread.Current (TO-DO-PAS "Native Pascal: System.Classes for the VCL"): the
  method a thread calls, with the thread that synchronizes or queues, nil for a class method's call without one, as
  dcc64 37.0's; TThread.Current in the main thread, an external thread, and in a thread, the thread itself. Written for
  these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes;

type
  TWaker = class
    Calls: Integer;
    Senders: string;
    procedure Wake(Sender: TObject);
  end;

  TWorker = class(TThread)
  protected
    procedure Execute; override;
  public
    SawSelf: Boolean;
    SawExternal: Boolean;
    Ran: Integer;
    procedure Step;
  end;

var
  Waker: TWaker;
  Worker: TWorker;

procedure TWaker.Wake(Sender: TObject);
begin
  Inc(Calls);
  if Sender = nil then
    Senders := Senders + 'n'
  else if Sender = Worker then
    Senders := Senders + 'W'
  else
    Senders := Senders + '?';
end;

procedure TWorker.Step;
begin
  Inc(Ran);
end;

procedure TWorker.Execute;
begin
  SawSelf := TThread.Current = Self;
  SawExternal := TThread.Current.ExternalThread;
  Synchronize(Step);
  TThread.Synchronize(nil, Step);
  Queue(Step);
  TThread.Queue(nil,
    procedure
    begin
      Inc(Ran);
    end);
end;

begin
  Waker := TWaker.Create;
  Writeln(Assigned(WakeMainThread));
  WakeMainThread := Waker.Wake;
  Writeln(TThread.Current.ExternalThread, ' ', TThread.Current.ThreadID = MainThreadID, ' ',
    TThread.Current = TThread.CurrentThread);
  Worker := TWorker.Create(True);
  Worker.Start;
  while not Worker.Finished do
    CheckSynchronize(10);
  Worker.WaitFor;
  while CheckSynchronize do
    ;
  Writeln(Worker.SawSelf, ' ', Worker.SawExternal, ' ', Worker.Ran);
  Writeln(Waker.Calls, ' ', Waker.Senders);
  TThread.Queue(nil, Worker.Step);
  Writeln(Worker.Ran, ' ', Waker.Calls);
  WakeMainThread := nil;
  Worker.Free;
  Waker.Free;
end.

(* Output:
FALSE
TRUE TRUE TRUE
TRUE FALSE 4
4 WnWn
5 4
*)

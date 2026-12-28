program ClassesWindowProcedures;

{ Window procedures of methods (TO-DO-PAS "System.Classes for the VCL: Window Procedures of Methods"): hidden windows of
  AllocateHWnd whose messages, sent and posted, go to their objects' methods as TMessages, each method's Result the
  message's result, DefWindowProc's for the messages a method does not handle and for a window without a method; a
  window destroyed by DeallocateHWnd; window procedures of MakeObjectInstance called with CallWindowProc, more of them
  than a page of memory holds, freed and made again. Its output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, Winapi.Messages, System.SysUtils, System.Classes;

const
  WM_ADD = WM_USER + 1;
  WM_GETTEXTLENGTH = $000E;

type
  TReceiver = class
  private
    FName: string;
    FWindow: HWND;
    FCount: Integer;
    procedure WndProc(var Message: TMessage);
  public
    constructor Create(const AName: string);
    destructor Destroy; override;
    property Window: HWND read FWindow;
    property Count: Integer read FCount;
  end;

  TCounter = class
  public
    Total: NativeInt;
    Calls: Integer;
    procedure WndProc(var Message: TMessage);
  end;

constructor TReceiver.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
  FWindow := AllocateHWnd(WndProc);
end;

destructor TReceiver.Destroy;
begin
  DeallocateHWnd(FWindow);
  inherited Destroy;
end;

procedure TReceiver.WndProc(var Message: TMessage);
begin
  if Message.Msg = WM_ADD then
  begin
    Inc(FCount);
    Writeln(FName, ' adds ', Message.WParam, ' and ', Message.LParam);
    Message.Result := LRESULT(Message.WParam) + Message.LParam;
  end
  else
    Message.Result := DefWindowProc(FWindow, Message.Msg, Message.WParam, Message.LParam);
end;

procedure TCounter.WndProc(var Message: TMessage);
begin
  Inc(Calls);
  Inc(Total, Message.WParam);
  Message.Result := Message.WParam * 2;
end;

procedure Instances(Counter: TCounter; Count: Integer);
var
  Procs: array of Pointer;
  Sum: NativeInt;
  I: Integer;
begin
  SetLength(Procs, Count);
  for I := 0 to Count - 1 do
    Procs[I] := MakeObjectInstance(Counter.WndProc);
  Sum := 0;
  for I := 0 to Count - 1 do
    Inc(Sum, CallWindowProc(Procs[I], 0, WM_ADD, I, 0));
  Writeln(Count, ' instances: results ', Sum, ', calls ', Counter.Calls, ', total ', Counter.Total, ', distinct ',
    Procs[0] <> Procs[Count - 1]);
  for I := 0 to Count - 1 do
    FreeObjectInstance(Procs[I]);
end;

var
  A, B: TReceiver;
  Counter: TCounter;
  Msg: TMsg;
  Plain, Gone: HWND;
  Dispatched: Integer;
  Given: LRESULT;

begin
  A := TReceiver.Create('A');
  B := TReceiver.Create('B');
  Writeln('windows ', IsWindow(A.Window), ' ', IsWindow(B.Window), ' distinct ', A.Window <> B.Window);
  Given := SendMessage(A.Window, WM_ADD, 2, 3);
  Writeln('A gives ', Given);
  Given := SendMessage(B.Window, WM_ADD, 10, 20);
  Writeln('B gives ', Given);
  Given := SendMessage(A.Window, WM_GETTEXTLENGTH, 0, 0);
  Writeln('A''s text length ', Given);

  PostMessage(A.Window, WM_ADD, 7, 8);
  PostMessage(B.Window, WM_ADD, 1, 1);
  PostMessage(A.Window, WM_ADD, 100, 200);
  Dispatched := 0;
  while PeekMessage(Msg, 0, WM_ADD, WM_ADD, PM_REMOVE) do
  begin
    DispatchMessage(Msg);
    Inc(Dispatched);
  end;
  Writeln('dispatched ', Dispatched, ', A ', A.Count, ', B ', B.Count);

  Plain := AllocateHWnd(nil);
  Given := SendMessage(Plain, WM_ADD, 1, 2);
  Writeln('without a method ', IsWindow(Plain), ' gives ', Given);
  DeallocateHWnd(Plain);
  Writeln('destroyed ', IsWindow(Plain));

  Counter := TCounter.Create;
  Instances(Counter, 5);
  Instances(Counter, 300);
  Instances(Counter, 300);
  Counter.Free;

  Gone := A.Window;
  A.Free;
  Writeln('A destroyed ', IsWindow(Gone), ', B ', IsWindow(B.Window));
  Given := SendMessage(B.Window, WM_ADD, 4, 5);
  Writeln('B gives ', Given);
  B.Free;
  Writeln('done');
end.

(* Output:
windows TRUE TRUE distinct TRUE
A adds 2 and 3
A gives 5
B adds 10 and 20
B gives 30
A's text length 0
A adds 7 and 8
B adds 1 and 1
A adds 100 and 200
dispatched 3, A 3, B 2
without a method TRUE gives 0
destroyed FALSE
5 instances: results 20, calls 5, total 10, distinct TRUE
300 instances: results 89700, calls 305, total 44860, distinct TRUE
300 instances: results 89700, calls 605, total 89710, distinct TRUE
A destroyed FALSE, B TRUE
B adds 4 and 5
B gives 9
done
*)

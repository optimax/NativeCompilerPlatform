program MethodPointerRecords;

(* Records with fields of method pointer types (TO-DO-PAS "Native Pascal: Method Pointers in Records"): a method pointer's
   bytes in the record's layout, as SizeOf gives them; its method called, assigned, compared with nil and copied with
   the record, in a variable, an array, a dynamic array, a parameter and a function's result; beside a string, which the
   record finalizes. Its output is dcc64's but for the sizes (below). *)

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TNotify = procedure(Sender: TObject) of object;
  TCompute = function(A, B: Integer): Integer of object;

  TCounter = class
    Name: string;
    Total: Integer;
    constructor Create(const AName: string);
    procedure Notify(Sender: TObject);
    function Add(A, B: Integer): Integer;
    function Times(A, B: Integer): Integer;
  end;

  THandler = record
    Count: Integer;
    Event: TNotify;
  end;

  TPair = record
    Flag: Byte;
    Compute: TCompute;
    Caption: string;
    Last: TNotify;
  end;

  THandlers = array[0..2] of THandler;

constructor TCounter.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

procedure TCounter.Notify(Sender: TObject);
begin
  Inc(Total);
  if Sender = nil then
    Writeln(Name, ' notified (nil), total ', Total)
  else
    Writeln(Name, ' notified by ', Sender.ClassName, ', total ', Total);
end;

function TCounter.Add(A, B: Integer): Integer;
begin
  Result := A + B;
end;

function TCounter.Times(A, B: Integer): Integer;
begin
  Result := A * B;
end;

function MakePair(Counter: TCounter; const Caption: string): TPair;
begin
  Result.Flag := 7;
  Result.Compute := Counter.Times;
  Result.Caption := Caption;
  Result.Last := Counter.Notify;
end;

procedure Fire(const Handler: THandler);
begin
  if Assigned(Handler.Event) then
    Handler.Event(nil)
  else
    Writeln('no event, count ', Handler.Count);
end;

procedure Retarget(var Handler: THandler; Counter: TCounter);
begin
  Handler.Event := Counter.Notify;
  Inc(Handler.Count);
end;

var
  First, Second: TCounter;
  Handler, Copy: THandler;
  Pair, Other: TPair;
  Fixed: THandlers;
  Dynamic: array of THandler;
  I: Integer;
begin
  Writeln('SizeOf THandler ', SizeOf(THandler), ', TPair ', SizeOf(TPair), ', THandlers ', SizeOf(THandlers));
  First := TCounter.Create('first');
  Second := TCounter.Create('second');
  try
    Handler.Count := 1;
    Handler.Event := nil;
    Writeln('assigned ', Assigned(Handler.Event));
    Fire(Handler);
    Handler.Event := First.Notify;
    Writeln('assigned ', Assigned(Handler.Event), ', data is first ', TMethod(Handler.Event).Data = Pointer(First));
    Handler.Event(First);
    Copy := Handler;
    Retarget(Handler, Second);
    Fire(Copy);
    Fire(Handler);
    Writeln('counts ', Copy.Count, ' ', Handler.Count);

    Pair := MakePair(First, 'times');
    Writeln(Pair.Caption, ' ', Pair.Flag, ' ', Pair.Compute(6, 7));
    Other := Pair;
    Other.Compute := Second.Add;
    Other.Caption := Other.Caption + ' changed';
    Writeln(Pair.Caption, ' ', Pair.Compute(6, 7), '; ', Other.Caption, ' ', Other.Compute(6, 7));
    Other.Last(Second);
    Other.Last := nil;
    Writeln('last assigned ', Assigned(Pair.Last), ' ', Assigned(Other.Last));

    for I := Low(Fixed) to High(Fixed) do
    begin
      Fixed[I].Count := I;
      if Odd(I) then
        Fixed[I].Event := Second.Notify
      else
        Fixed[I].Event := First.Notify;
    end;
    for I := Low(Fixed) to High(Fixed) do
      Fire(Fixed[I]);

    SetLength(Dynamic, 2);
    Dynamic[0] := Fixed[1];
    Dynamic[1].Count := 9;
    Fire(Dynamic[0]);
    Fire(Dynamic[1]);
    SetLength(Dynamic, 3);
    Dynamic[2] := Dynamic[0];
    Fire(Dynamic[2]);
    Writeln('totals ', First.Total, ' ', Second.Total);
  finally
    First.Free;
    Second.Free;
  end;
end.

{ The sizes are the platform's, not dcc64 37.0's: a method pointer is the platform's delegate, 8 bytes, where Delphi's is
  TMethod's 16 (TO-DO-PAS "Native Pascal: SizeOf of a Method Pointer Type Beside Its Value's Bytes"). dcc64's line was:
  SizeOf THandler 24, TPair 48, THandlers 72. }

(* Output:
SizeOf THandler 16, TPair 32, THandlers 48
assigned FALSE
no event, count 1
assigned TRUE, data is first TRUE
first notified by TCounter, total 1
first notified (nil), total 2
second notified (nil), total 1
counts 1 2
times 7 42
times 42; times changed 13
first notified by TCounter, total 3
last assigned TRUE FALSE
first notified (nil), total 4
second notified (nil), total 2
first notified (nil), total 5
second notified (nil), total 3
no event, count 9
second notified (nil), total 4
totals 5 4
*)

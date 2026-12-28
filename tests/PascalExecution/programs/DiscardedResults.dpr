program DiscardedResults;

{ A discarded call's result whose release may run code, kept as dcc64 37.0 keeps it (TO-DO-PAS "Native Pascal: A
  Discarded Record Result Released at the Routine's End"): in a hidden local until the innermost statement list around
  the call ends (a begin-end block, a loop's body on each pass, a try block, an exception leaving it too, a finally part,
  a handler), Break and Continue releasing it as they leave, otherwise until the routine ends, where such results are
  released before its locals (its managed records, then its other locals), the last kept first, a record's fields from
  the last; a managed record's result finalized when its statement ends. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IFoo = interface
    ['{7A2B3C4D-2222-4333-8444-A55566667777}']
    function N: Integer;
  end;

  TFoo = class(TInterfacedObject, IFoo)
    FN: Integer;
    constructor Create(AN: Integer);
    destructor Destroy; override;
    function N: Integer;
  end;

  TPair = record
    A, B: IFoo;
  end;

  TManaged = record
    N: Integer;
    class operator Initialize(out R: TManaged);
    class operator Finalize(var R: TManaged);
  end;

  TMixed = record
    M: TManaged;
    F: IFoo;
  end;

constructor TFoo.Create(AN: Integer);
begin
  inherited Create;
  FN := AN;
end;

destructor TFoo.Destroy;
begin
  WriteLn('destroy ', FN);
  inherited;
end;

function TFoo.N: Integer;
begin
  Result := FN;
end;

class operator TManaged.Initialize(out R: TManaged);
begin
  R.N := 0;
end;

class operator TManaged.Finalize(var R: TManaged);
begin
  WriteLn('finalize ', R.N);
end;

function MakePair(A, B: Integer): TPair;
begin
  Result.A := TFoo.Create(A);
  Result.B := TFoo.Create(B);
end;

function MakeIntf(N: Integer): IFoo;
begin
  Result := TFoo.Create(N);
end;

function MakeManaged(N: Integer): TManaged;
begin
  Result.N := N;
end;

function MakeMixed(N: Integer): TMixed;
begin
  Result.M.N := N;
  Result.F := TFoo.Create(N + 1);
end;

function MakeString(N: Integer): string;
begin
  Result := IntToStr(N);
end;

procedure DiscardedPairs;
var
  L: IFoo;
begin
  L := TFoo.Create(10);
  MakePair(11, 12);
  WriteLn('after first');
  MakePair(13, 14);
  WriteLn('pairs end');
end;

procedure DiscardedInLoop;
var
  I: Integer;
begin
  for I := 1 to 3 do
  begin
    MakePair(20 + I * 2, 21 + I * 2);
    WriteLn('loop ', I);
  end;
  WriteLn('loop end');
end;

procedure DiscardedInterface;
begin
  MakeIntf(30);
  WriteLn('after intf');
  MakeIntf(31);
  WriteLn('second');
  WriteLn('intf end');
end;

procedure DiscardedManaged;
var
  L: TManaged;
begin
  L.N := 50;
  MakeManaged(51);
  WriteLn('after managed');
  MakeMixed(52);
  WriteLn('managed end');
end;

procedure DiscardedThenRaise;
begin
  MakePair(61, 62);
  WriteLn('raising');
  raise Exception.Create('raised');
end;

procedure DiscardedString;
begin
  MakeString(7);
  WriteLn('string end');
end;

procedure InterfaceOrder;
var
  L: IFoo;
begin
  MakeIntf(1);
  L := TFoo.Create(2);
  MakeIntf(3);
  MakeIntf(4);
  WriteLn('intf order end');
end;

procedure MixedOrder;
var
  L: IFoo;
begin
  MakeIntf(11);
  MakePair(12, 13);
  L := TFoo.Create(14);
  MakeIntf(15);
  MakePair(16, 17);
  WriteLn('mixed end');
end;

procedure InterfaceInLoop;
var
  I: Integer;
begin
  for I := 1 to 2 do
  begin
    MakeIntf(20 + I);
    WriteLn('iloop ', I);
  end;
  WriteLn('iloop end');
end;

procedure WhileAndNested;
var
  I, J: Integer;
begin
  I := 0;
  while I < 2 do
  begin
    Inc(I);
    MakePair(30 + I * 10, 31 + I * 10);
    for J := 1 to 2 do
    begin
      MakePair(32 + I * 10 + J * 2, 33 + I * 10 + J * 2);
      WriteLn('inner ', I, ' ', J);
    end;
    WriteLn('outer ', I);
  end;
  WriteLn('while end');
end;

procedure LoopIfBlock;
var
  I: Integer;
begin
  for I := 1 to 2 do
    if I > 0 then
    begin
      MakePair(80 + I * 2, 81 + I * 2);
      WriteLn('if loop ', I);
    end;
  WriteLn('if loop end');
end;

procedure RepeatLoop;
var
  I: Integer;
begin
  I := 0;
  repeat
    Inc(I);
    MakePair(90 + I * 2, 91 + I * 2);
    WriteLn('repeat ', I);
  until I = 2;
  WriteLn('repeat end');
end;

procedure TryBlock;
begin
  try
    MakePair(101, 102);
    WriteLn('in try');
  finally
    WriteLn('finally');
  end;
  WriteLn('try end');
end;

procedure IfBlock(B: Boolean);
begin
  if B then
  begin
    MakePair(8, 9);
    WriteLn('in if');
  end;
  WriteLn('after if');
end;

procedure ExceptBlock;
begin
  try
    MakePair(10, 11);
    WriteLn('in try');
  except
    WriteLn('except');
  end;
  WriteLn('after try');
end;

procedure FinallyPart;
begin
  try
    WriteLn('try part');
  finally
    MakePair(12, 13);
    WriteLn('in finally');
  end;
  WriteLn('after finally');
end;

procedure LoopBreak;
var
  I: Integer;
begin
  for I := 1 to 3 do
  begin
    MakePair(20 + I * 2, 21 + I * 2);
    if I = 2 then
      Break;
    WriteLn('break loop ', I);
  end;
  WriteLn('after break');
end;

procedure LoopContinue;
var
  I: Integer;
begin
  for I := 1 to 2 do
  begin
    MakePair(30 + I * 2, 31 + I * 2);
    if I = 1 then
      Continue;
    WriteLn('continue loop ', I);
  end;
  WriteLn('after continue');
end;

procedure TryInLoop;
var
  I: Integer;
begin
  for I := 1 to 2 do
    try
      MakePair(40 + I * 2, 41 + I * 2);
      WriteLn('try loop ', I);
    finally
      WriteLn('finally ', I);
    end;
  WriteLn('after try loop');
end;

procedure ExceptHandler;
begin
  try
    raise Exception.Create('x');
  except
    MakePair(50, 51);
    WriteLn('in handler');
  end;
  WriteLn('after handler');
end;

procedure SingleStatementLoop;
var
  I: Integer;
begin
  for I := 1 to 2 do
    MakePair(60 + I * 2, 61 + I * 2);
  WriteLn('single loop end');
end;

procedure ExitInIf(B: Boolean);
begin
  MakePair(70, 71);
  if B then
  begin
    WriteLn('exiting');
    Exit;
  end;
  WriteLn('not exiting');
end;

procedure WithManagedLocal;
var
  M: TManaged;
  L: IFoo;
begin
  M.N := 1;
  L := TFoo.Create(2);
  MakePair(3, 4);
  MakeIntf(5);
  WriteLn('managed local end');
end;

procedure ExitNested(B: Boolean);
var
  M: TManaged;
begin
  M.N := 10;
  MakePair(11, 12);
  if B then
  begin
    MakePair(13, 14);
    WriteLn('exiting');
    Exit;
  end;
  WriteLn('not exiting');
end;

procedure RaiseNested;
var
  L: IFoo;
begin
  L := TFoo.Create(20);
  MakeIntf(21);
  try
    begin
      MakePair(22, 23);
      raise Exception.Create('nested');
    end;
  except
    WriteLn('caught nested');
  end;
  WriteLn('raise nested end');
end;

begin
  DiscardedPairs;
  WriteLn('-');
  DiscardedInLoop;
  WriteLn('-');
  DiscardedInterface;
  WriteLn('-');
  DiscardedManaged;
  WriteLn('-');
  try
    DiscardedThenRaise;
  except
    on E: Exception do
      WriteLn('caught ', E.Message);
  end;
  WriteLn('-');
  DiscardedString;
  WriteLn('-');
  InterfaceOrder;
  WriteLn('-');
  MixedOrder;
  WriteLn('-');
  InterfaceInLoop;
  WriteLn('-');
  WhileAndNested;
  WriteLn('-');
  LoopIfBlock;
  WriteLn('-');
  RepeatLoop;
  WriteLn('-');
  TryBlock;
  WriteLn('-');
  IfBlock(True);
  WriteLn('-');
  ExceptBlock;
  WriteLn('-');
  FinallyPart;
  WriteLn('-');
  LoopBreak;
  WriteLn('-');
  LoopContinue;
  WriteLn('-');
  TryInLoop;
  WriteLn('-');
  ExceptHandler;
  WriteLn('-');
  SingleStatementLoop;
  WriteLn('-');
  ExitInIf(True);
  WriteLn('-');
  WithManagedLocal;
  WriteLn('-');
  ExitNested(True);
  WriteLn('-');
  RaiseNested;
  WriteLn('-');
  WriteLn('done');
end.

(* Output:
after first
pairs end
destroy 14
destroy 13
destroy 12
destroy 11
destroy 10
-
loop 1
destroy 23
destroy 22
loop 2
destroy 25
destroy 24
loop 3
destroy 27
destroy 26
loop end
-
after intf
second
intf end
destroy 31
destroy 30
-
finalize 51
after managed
destroy 53
finalize 52
managed end
finalize 50
-
raising
destroy 62
destroy 61
caught raised
-
string end
-
intf order end
destroy 4
destroy 3
destroy 1
destroy 2
-
mixed end
destroy 17
destroy 16
destroy 15
destroy 13
destroy 12
destroy 11
destroy 14
-
iloop 1
destroy 21
iloop 2
destroy 22
iloop end
-
inner 1 1
destroy 45
destroy 44
inner 1 2
destroy 47
destroy 46
outer 1
destroy 41
destroy 40
inner 2 1
destroy 55
destroy 54
inner 2 2
destroy 57
destroy 56
outer 2
destroy 51
destroy 50
while end
-
if loop 1
destroy 83
destroy 82
if loop 2
destroy 85
destroy 84
if loop end
-
repeat 1
destroy 93
destroy 92
repeat 2
destroy 95
destroy 94
repeat end
-
in try
destroy 102
destroy 101
finally
try end
-
in if
destroy 9
destroy 8
after if
-
in try
destroy 11
destroy 10
after try
-
try part
in finally
destroy 13
destroy 12
after finally
-
break loop 1
destroy 23
destroy 22
destroy 25
destroy 24
after break
-
destroy 33
destroy 32
continue loop 2
destroy 35
destroy 34
after continue
-
try loop 1
destroy 43
destroy 42
finally 1
try loop 2
destroy 45
destroy 44
finally 2
after try loop
-
in handler
destroy 51
destroy 50
after handler
-
destroy 63
destroy 62
destroy 65
destroy 64
single loop end
-
exiting
destroy 71
destroy 70
-
managed local end
destroy 5
destroy 4
destroy 3
finalize 1
destroy 2
-
exiting
destroy 14
destroy 13
destroy 12
destroy 11
finalize 10
-
destroy 23
destroy 22
caught nested
raise nested end
destroy 21
destroy 20
-
done
*)

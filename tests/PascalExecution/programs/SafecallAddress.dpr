program SafecallAddress;
{ The address a safecall method gives SafeCallException (TO-DO-PAS "Native Pascal: The Address a safecall Thunk Gives
  SafeCallException"), as dcc64 37.0 gives it: where its exception was raised, a raise's address in the raising
  routine's code, a division by zero's in the failing routine's, what raise … at gave; and SafeCallException runs as a
  handler of the exception, ExceptObject and ExceptAddr its own, which is freed after it, unless acquired. The routines
  that raise are methods called through method pointers, never inlined where they are called, whose code TMethod gives
  (tests\PascalExecution's RaiseAddress); the safecall methods are called through their interface, and through the
  interface as Windows sees it, the HRESULT returned. The output is dcc64's. }
uses
  System.SysUtils;

type
  TAction = procedure of object;

  ICounter = interface(IUnknown)
    ['{6F1C2A41-8D3B-4E57-9A61-2B7C4D5E6F72}']
    function Next: Integer; safecall;
    procedure Fail; safecall;
    procedure Divide; safecall;
    procedure FailAt; safecall;
  end;

  { ICounter as Windows sees it. }
  ICounterRaw = interface(IUnknown)
    ['{6F1C2A41-8D3B-4E57-9A61-2B7C4D5E6F72}']
    function Next(out Value: Integer): HRESULT; stdcall;
    function Fail: HRESULT; stdcall;
    function Divide: HRESULT; stdcall;
    function FailAt: HRESULT; stdcall;
  end;

  ETracked = class(Exception)
    destructor Destroy; override;
  end;

  TCounter = class(TInterfacedObject, ICounter)
  public
    Zero, Index: Integer;
    Raising, Dividing: TAction;
    Keep: Boolean;
    Kept: TObject;
    function Next: Integer; safecall;
    procedure Fail; safecall;
    procedure Divide; safecall;
    procedure FailAt; safecall;
    procedure Raiser;
    procedure Divider;
    procedure Marker;
    function SafeCallException(ExceptObject: TObject; ExceptAddr: Pointer): HRESULT; override;
  end;

var
  Counter: TCounter;
  Starts: array of NativeUInt;
  Mark: Pointer;

destructor ETracked.Destroy;
begin
  WriteLn('  freed: ', Message);
  inherited;
end;

function CodeOf(Action: TAction): NativeUInt;
begin
  Result := NativeUInt(TMethod(Action).Code);
end;

{ Whether P lies in Action's routine: at or after its code, before the next of the methods' codes. }
function Inside(P: Pointer; Action: TAction): Boolean;
var
  Start, Next, Code: NativeUInt;
begin
  Start := CodeOf(Action);
  Next := High(NativeUInt);
  for Code in Starts do
    if (Code > Start) and (Code < Next) then
      Next := Code;
  Result := (NativeUInt(P) >= Start) and (NativeUInt(P) < Next);
end;

function TCounter.Next: Integer;
begin
  Inc(Index);
  Result := Index;
end;

procedure TCounter.Fail;
begin
  Raising;
end;

procedure TCounter.Divide;
begin
  Dividing;
end;

procedure TCounter.FailAt;
begin
  raise ETracked.Create('at the mark') at Mark;
end;

procedure TCounter.Raiser;
begin
  raise ETracked.Create('raised');
end;

procedure TCounter.Divider;
begin
  Index := 10 div Zero;
end;

procedure TCounter.Marker;
begin
end;

function TCounter.SafeCallException(ExceptObject: TObject; ExceptAddr: Pointer): HRESULT;
var
  Address: string;
begin
  if ExceptAddr = nil then
    Address := 'nil'
  else if ExceptAddr = Mark then
    Address := 'the mark'
  else if Inside(ExceptAddr, Raiser) then
    Address := 'in Raiser'
  else if Inside(ExceptAddr, Divider) then
    Address := 'in Divider'
  else
    Address := 'elsewhere';
  WriteLn('SafeCallException: ', ExceptObject.ClassName, ' ', Address, ', ExceptObject its own ',
    System.ExceptObject = ExceptObject, ', ExceptAddr its own ', System.ExceptAddr = ExceptAddr);
  if Keep then
    Kept := AcquireExceptionObject;
  Result := HRESULT($80004005);
end;

var
  Counting: ICounter;
  Raw: ICounterRaw;
  Value: Integer;
begin
  Counter := TCounter.Create;
  Counter.Raising := Counter.Raiser;
  Counter.Dividing := Counter.Divider;
  Starts := [CodeOf(Counter.Raiser), CodeOf(Counter.Divider), CodeOf(Counter.Marker)];
  Mark := Pointer(CodeOf(Counter.Marker));
  Counting := Counter;
  WriteLn('next: ', Counting.Next);
  try
    Counting.Fail;
  except
    on E: Exception do
      WriteLn('caught: ', E.ClassName);
  end;
  try
    Counting.Divide;
  except
    on E: Exception do
      WriteLn('caught: ', E.ClassName);
  end;
  try
    Counting.FailAt;
  except
    on E: Exception do
      WriteLn('caught: ', E.ClassName);
  end;
  Raw := Counting as ICounterRaw;
  WriteLn('raw: ', IntToHex(Raw.Fail, 8));
  Counter.Keep := True;
  WriteLn('raw, acquired: ', IntToHex(Raw.Fail, 8), ' ', Counter.Kept <> nil);
  Counter.Kept.Free;
  WriteLn('raw next: ', Raw.Next(Value) = 0, ' ', Value);
  WriteLn('after: ', ExceptObject = nil, ' ', ExceptAddr = nil);
  Raw := nil;
  Counting := nil;
end.

(* Output:
next: 1
SafeCallException: ETracked in Raiser, ExceptObject its own TRUE, ExceptAddr its own TRUE
  freed: raised
caught: ESafecallException
SafeCallException: EDivByZero in Divider, ExceptObject its own TRUE, ExceptAddr its own TRUE
caught: ESafecallException
SafeCallException: ETracked the mark, ExceptObject its own TRUE, ExceptAddr its own TRUE
  freed: at the mark
caught: ESafecallException
raw: SafeCallException: ETracked in Raiser, ExceptObject its own TRUE, ExceptAddr its own TRUE
  freed: raised
80004005
raw, acquired: SafeCallException: ETracked in Raiser, ExceptObject its own TRUE, ExceptAddr its own TRUE
80004005 TRUE
  freed: raised
raw next: TRUE 2
after: TRUE TRUE
*)

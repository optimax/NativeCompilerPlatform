program SafecallAddressSystem;
{ The address a safecall method gives SafeCallException, without SysUtils (TO-DO-PAS "Native Pascal: The Address a
  safecall Thunk Gives SafeCallException"), as dcc64 37.0 gives it: where its exception was raised, in the raising
  routine's code, or what raise … at gave; SafeCallException runs as a handler of the exception, ExceptObject and
  ExceptAddr its own, which is freed after it. The safecall methods are called through the interface as Windows sees it,
  the HRESULT returned (a failed safecall without SysUtils is runtime error 229). The routine that raises is a method
  called through a method pointer, whose code TMethod gives (tests\PascalExecution's RaiseAddressSystem). The output is
  dcc64's. }

type
  TAction = procedure of object;

  ICounter = interface(IUnknown)
    ['{6F1C2A41-8D3B-4E57-9A61-2B7C4D5E6F73}']
    procedure Fail; safecall;
    procedure FailAt; safecall;
  end;

  { ICounter as Windows sees it. }
  ICounterRaw = interface(IUnknown)
    ['{6F1C2A41-8D3B-4E57-9A61-2B7C4D5E6F73}']
    function Fail: HRESULT; stdcall;
    function FailAt: HRESULT; stdcall;
  end;

  ETracked = class
    destructor Destroy; override;
  end;

  TCounter = class(TInterfacedObject, ICounter)
  public
    Raising: TAction;
    procedure Fail; safecall;
    procedure FailAt; safecall;
    procedure Raiser;
    procedure Marker;
    function SafeCallException(ExceptObject: TObject; ExceptAddr: Pointer): HRESULT; override;
  end;

var
  Counter: TCounter;
  Starts: array of NativeUInt;
  Mark: Pointer;

destructor ETracked.Destroy;
begin
  WriteLn('  freed');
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

procedure TCounter.Fail;
begin
  Raising;
end;

procedure TCounter.FailAt;
begin
  raise ETracked.Create at Mark;
end;

procedure TCounter.Raiser;
begin
  raise ETracked.Create;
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
  else
    Address := 'elsewhere';
  WriteLn('SafeCallException: ', ExceptObject.ClassName, ' ', Address, ', ExceptObject its own ',
    System.ExceptObject = ExceptObject, ', ExceptAddr its own ', System.ExceptAddr = ExceptAddr);
  Result := HRESULT($80004005);
end;

var
  Counting: ICounter;
  Raw: ICounterRaw;
  Code: HRESULT;
begin
  Counter := TCounter.Create;
  Counter.Raising := Counter.Raiser;
  Starts := [CodeOf(Counter.Raiser), CodeOf(Counter.Marker)];
  Mark := Pointer(CodeOf(Counter.Marker));
  Counting := Counter;
  Raw := Counting as ICounterRaw;
  Code := Raw.Fail;
  WriteLn('raw: ', Code = HRESULT($80004005));
  Code := Raw.FailAt;
  WriteLn('raw at: ', Code = HRESULT($80004005));
  WriteLn('after: ', ExceptObject = nil, ' ', ExceptAddr = nil);
  Raw := nil;
  Counting := nil;
end.

(* Output:
SafeCallException: ETracked in Raiser, ExceptObject its own TRUE, ExceptAddr its own TRUE
  freed
raw: TRUE
SafeCallException: ETracked the mark, ExceptObject its own TRUE, ExceptAddr its own TRUE
  freed
raw at: TRUE
after: TRUE TRUE
*)

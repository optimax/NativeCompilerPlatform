program ExceptInFinallySystem;
{ ExceptObject and ExceptAddr while an exception passes, without SysUtils (TO-DO-PAS "Native Pascal: ExceptAddr and
  ExceptObject in a finally an Exception Passes Through"), as dcc64 37.0 gives them: in a finally part an exception
  passes through, that exception and its address; an exception raised and handled there its handler's, then the passing
  one's again, for its own handler too; one raised in a finally part going on in place of the passing one; in a
  destructor an interface's release calls as an exception passes, that exception; nil outside. The routines that raise
  are methods called through method pointers, whose code TMethod gives (tests\PascalExecution's RaiseAddressSystem). The
  output is dcc64's. }

type
  TAction = procedure of object;

  EFirst = class
  end;

  ESecond = class
  end;

  THolder = class(TInterfacedObject)
    destructor Destroy; override;
  end;

  TThing = class
    One, Two: TAction;
    procedure Raiser;
    procedure Second;
    procedure FinallyHandled;
    procedure FinallyEscapes;
    procedure Holding;
  end;

var
  Thing: TThing;
  Starts: array of NativeUInt;
  G: Integer;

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

{ ExceptObject's class, and where ExceptAddr lies. }
procedure Show(const Where: string);
var
  Name, Address: string;
begin
  if ExceptObject = nil then
    Name := 'nil'
  else
    Name := ExceptObject.ClassName;
  if ExceptAddr = nil then
    Address := 'nil'
  else if Inside(ExceptAddr, Thing.Raiser) then
    Address := 'in Raiser'
  else if Inside(ExceptAddr, Thing.Second) then
    Address := 'in Second'
  else
    Address := 'elsewhere';
  WriteLn(Where, ': ', Name, ' ', Address);
end;

destructor THolder.Destroy;
begin
  Show('destructor');
  try
    Thing.Two;
  except
    Show('destructor''s handler');
  end;
  Show('destructor after it');
  inherited;
end;

procedure TThing.Raiser;
begin
  raise EFirst.Create;
end;

procedure TThing.Second;
begin
  raise ESecond.Create;
end;

procedure TThing.FinallyHandled;
begin
  try
    One;
  finally
    Show('finally passing');
    try
      Two;
    except
      Show('handler in finally');
    end;
    Show('finally after the handler');
  end;
end;

procedure TThing.FinallyEscapes;
begin
  try
    One;
  finally
    Two;
  end;
end;

procedure TThing.Holding;
var
  Held: IInterface;
begin
  Held := THolder.Create;
  One;
end;

begin
  Thing := TThing.Create;
  Thing.One := Thing.Raiser;
  Thing.Two := Thing.Second;
  Starts := [CodeOf(Thing.Raiser), CodeOf(Thing.Second), CodeOf(Thing.FinallyHandled), CodeOf(Thing.FinallyEscapes),
    CodeOf(Thing.Holding)];
  try
    G := 0;
  finally
    Show('finally at its end');
  end;
  try
    Thing.FinallyHandled;
  except
    Show('its handler');
  end;
  try
    Thing.FinallyEscapes;
  except
    Show('handler of the second');
  end;
  Show('after it');
  try
    Thing.Holding;
  except
    Show('handler after the destructor');
  end;
  Show('end');
  Thing.Free;
end.

(* Output:
finally at its end: nil nil
finally passing: EFirst in Raiser
handler in finally: ESecond in Second
finally after the handler: EFirst in Raiser
its handler: EFirst in Raiser
handler of the second: ESecond in Second
after it: nil nil
destructor: EFirst in Raiser
destructor's handler: ESecond in Second
destructor after it: EFirst in Raiser
handler after the destructor: EFirst in Raiser
end: nil nil
*)

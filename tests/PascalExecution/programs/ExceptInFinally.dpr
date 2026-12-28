program ExceptInFinally;
{ ExceptObject and ExceptAddr while an exception passes (TO-DO-PAS "Native Pascal: ExceptAddr and ExceptObject in a
  finally an Exception Passes Through"), as dcc64 37.0 gives them: in a finally part an exception passes through, that
  exception and its address, in the finally parts of each routine it leaves, a division by zero's too; in a finally
  part that runs at its end, the handler's exception around, nil outside one; an exception raised and handled in a
  finally part the passing one goes through is its handler's, and the passing one's again after, for its own handler
  too; one raised in a finally part goes on in place of the passing one, and one raised in a handler passes the finally
  parts out of it; in a destructor an interface's release calls as an exception passes, that exception, one raised and
  handled there its own; an exception acquired in a finally part, nil to its handler, which does not free it. The
  routines that raise are methods called through method pointers, never inlined where they are called, whose code TMethod
  gives (tests\PascalExecution's RaiseAddress). The output is dcc64's. }
uses
  System.SysUtils;

type
  TAction = procedure of object;

  THolder = class(TInterfacedObject)
    destructor Destroy; override;
  end;

  TThing = class
    Zero, Index: Integer;
    One, Two, Divide: TAction;
    procedure Raiser;
    procedure Second;
    procedure Divider;
    procedure FinallyPassing;
    procedure FinallyHandled;
    procedure FinallyNested;
    procedure FinallyEscapes;
    procedure HandlerRaises;
    procedure Holding;
    procedure Acquiring;
  end;

var
  Thing: TThing;
  Starts: array of NativeUInt;
  G: Integer;
  Kept: TObject;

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

function NameOf(O: TObject): string;
begin
  if O = nil then
    Result := 'nil'
  else if O is Exception then
    Result := O.ClassName + '(' + Exception(O).Message + ')'
  else
    Result := O.ClassName;
end;

{ ExceptObject, and where ExceptAddr lies. }
procedure Show(const Where: string);
var
  Address: string;
begin
  if ExceptAddr = nil then
    Address := 'nil'
  else if Inside(ExceptAddr, Thing.Raiser) then
    Address := 'in Raiser'
  else if Inside(ExceptAddr, Thing.Second) then
    Address := 'in Second'
  else if Inside(ExceptAddr, Thing.Divider) then
    Address := 'in Divider'
  else
    Address := 'elsewhere';
  WriteLn(Where, ': ', NameOf(ExceptObject), ' ', Address);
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
  try
    G := 1;
  finally
    Show('destructor''s finally');
  end;
  inherited;
end;

procedure TThing.Raiser;
begin
  raise Exception.Create('one');
end;

procedure TThing.Second;
begin
  raise Exception.Create('two');
end;

procedure TThing.Divider;
begin
  Index := 10 div Zero;
end;

procedure TThing.FinallyPassing;
begin
  try
    One;
  finally
    Show('finally passing');
  end;
end;

procedure TThing.FinallyHandled;
begin
  try
    One;
  finally
    Show('finally before');
    try
      Two;
    except
      Show('handler in finally');
    end;
    Show('finally after the handler');
    try
      Index := 1;
    finally
      Show('nested finally at its end');
    end;
  end;
end;

procedure TThing.FinallyNested;
begin
  try
    try
      Divide;
    finally
      Show('inner finally');
    end;
  finally
    Show('outer finally');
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

procedure TThing.HandlerRaises;
begin
  try
    try
      One;
    except
      try
        Two;
      finally
        Show('finally in a handler');
      end;
    end;
  finally
    Show('finally out of the handler');
  end;
end;

procedure TThing.Holding;
var
  Held: IInterface;
begin
  Held := THolder.Create;
  One;
end;

procedure TThing.Acquiring;
begin
  try
    One;
  finally
    Kept := AcquireExceptionObject;
    WriteLn('acquired in finally: ', NameOf(Kept), ', then ', NameOf(ExceptObject));
  end;
end;

begin
  Thing := TThing.Create;
  Thing.One := Thing.Raiser;
  Thing.Two := Thing.Second;
  Thing.Divide := Thing.Divider;
  Starts := [CodeOf(Thing.Raiser), CodeOf(Thing.Second), CodeOf(Thing.Divider), CodeOf(Thing.FinallyPassing),
    CodeOf(Thing.FinallyHandled), CodeOf(Thing.FinallyNested), CodeOf(Thing.FinallyEscapes), CodeOf(Thing.HandlerRaises),
    CodeOf(Thing.Holding), CodeOf(Thing.Acquiring)];
  try
    G := 0;
  finally
    Show('finally at its end');
  end;
  try
    Thing.FinallyPassing;
  except
    Show('handler');
  end;
  try
    Thing.FinallyHandled;
  except
    Show('its handler');
  end;
  try
    Thing.FinallyNested;
  except
    Show('division''s handler');
  end;
  try
    Thing.FinallyEscapes;
  except
    Show('handler of the second');
  end;
  Show('after it');
  try
    Thing.HandlerRaises;
  except
    Show('handler of the one raised in a handler');
  end;
  try
    Thing.Holding;
  except
    Show('handler after the destructor');
  end;
  try
    Thing.Acquiring;
  except
    Show('handler of the acquired');
  end;
  WriteLn('kept: ', NameOf(Kept));
  Kept.Free;
  try
    Thing.One;
  except
    try
      G := 2;
    finally
      Show('finally at its end in a handler');
    end;
    try
      Thing.Two;
    except
      Show('nested handler');
    end;
    Show('after the nested handler');
  end;
  Show('end');
  Thing.Free;
end.

(* Output:
finally at its end: nil nil
finally passing: Exception(one) in Raiser
handler: Exception(one) in Raiser
finally before: Exception(one) in Raiser
handler in finally: Exception(two) in Second
finally after the handler: Exception(one) in Raiser
nested finally at its end: Exception(one) in Raiser
its handler: Exception(one) in Raiser
inner finally: EDivByZero(Division by zero) in Divider
outer finally: EDivByZero(Division by zero) in Divider
division's handler: EDivByZero(Division by zero) in Divider
handler of the second: Exception(two) in Second
after it: nil nil
finally in a handler: Exception(two) in Second
finally out of the handler: Exception(two) in Second
handler of the one raised in a handler: Exception(two) in Second
destructor: Exception(one) in Raiser
destructor's handler: Exception(two) in Second
destructor after it: Exception(one) in Raiser
destructor's finally: Exception(one) in Raiser
handler after the destructor: Exception(one) in Raiser
acquired in finally: Exception(one), then nil
handler of the acquired: nil in Raiser
kept: Exception(one)
finally at its end in a handler: Exception(one) in Raiser
nested handler: Exception(two) in Second
after the nested handler: Exception(one) in Raiser
end: nil nil
*)

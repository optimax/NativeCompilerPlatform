program RaiseAddress;
{ ExceptAddr as the raise's address (TO-DO-PAS "Native Pascal: ExceptAddr as the Raise's Address"), as dcc64 37.0 gives
  it: in a handler, an address in the code of the routine whose raise statement raised the exception, the same each time
  that raise runs and another for another raise; in the failing routine's for an operation's failure (a division by zero,
  an access through a nil object, a range check); the first raise's again after raise;, the new raise's where an
  exception is raised again; nil for raise … at nil; nil outside a handler, and the outer handler's again after a nested
  one. The routines are methods called through method pointers, never inlined where they are called, whose code TMethod
  gives: an address lies in a routine where it is at or after the routine's code and before the next of the methods'.
  The output is dcc64's. }
uses
  System.SysUtils;

type
  TAction = procedure of object;

  TThing = class
    Zero: Integer;
    Index: Integer;
    Values: array[0..3] of Integer;
    Other: TThing;
    Inner: TAction;
    procedure Raiser;
    procedure Second;
    procedure RaiseObject;
    procedure Divider;
    procedure NilAccess;
    procedure Ranger;
    procedure Reraiser;
    procedure RaiseAgain;
    procedure RaiseAtNil;
  end;

var
  Thing: TThing;
  Starts: array of NativeUInt;

procedure TThing.Raiser;
begin
  raise Exception.Create('raised');
end;

procedure TThing.Second;
begin
  raise EArgumentException.Create('second');
end;

procedure TThing.RaiseObject;
begin
  raise TObject.Create;
end;

procedure TThing.Divider;
begin
  Index := 10 div Zero;
end;

procedure TThing.NilAccess;
begin
  Other.Index := 5;
end;

procedure TThing.Ranger;
begin
{$R+}
  Values[Index] := 1;
{$R-}
end;

procedure TThing.Reraiser;
begin
  try
    Inner;
  except
    raise;
  end;
end;

procedure TThing.RaiseAgain;
var
  Kept: TObject;
begin
  Kept := nil;
  try
    Inner;
  except
    Kept := AcquireExceptionObject;
  end;
  raise Kept;
end;

procedure TThing.RaiseAtNil;
begin
  raise Exception.Create('at nil') at nil;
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

{ The address of the exception Action raises, its class's name in Name. }
function Raised(Action: TAction; out Name: string): Pointer;
begin
  Result := nil;
  Name := '';
  try
    Action;
  except
    Name := ExceptObject.ClassName;
    Result := ExceptAddr;
  end;
end;

var
  First, Address: Pointer;
  Name: string;
  Action: TAction;
begin
  Thing := TThing.Create;
  Starts := [CodeOf(Thing.Raiser), CodeOf(Thing.Second), CodeOf(Thing.RaiseObject), CodeOf(Thing.Divider),
    CodeOf(Thing.NilAccess), CodeOf(Thing.Ranger), CodeOf(Thing.Reraiser), CodeOf(Thing.RaiseAgain),
    CodeOf(Thing.RaiseAtNil)];
  WriteLn('outside: ', ExceptAddr = nil);
  First := Raised(Thing.Raiser, Name);
  WriteLn('raise: ', Name, ' ', First <> nil, ', in the raiser ', Inside(First, Thing.Raiser));
  Address := Raised(Thing.Raiser, Name);
  WriteLn('the same raise again: ', Address = First);
  Address := Raised(Thing.Second, Name);
  WriteLn('another raise: ', Name, ' in its routine ', Inside(Address, Thing.Second), ', another address ',
    Address <> First);
  Address := Raised(Thing.RaiseObject, Name);
  WriteLn('an object: ', Name, ' in its routine ', Inside(Address, Thing.RaiseObject));
  Address := Raised(Thing.Divider, Name);
  WriteLn('a division by zero: ', Name, ' in its routine ', Inside(Address, Thing.Divider));
  Address := Raised(Thing.NilAccess, Name);
  WriteLn('an access through nil: ', Name, ' in its routine ', Inside(Address, Thing.NilAccess));
  Thing.Index := 4;
  Address := Raised(Thing.Ranger, Name);
  WriteLn('a range check: ', Name, ' in its routine ', Inside(Address, Thing.Ranger));
  Thing.Inner := Thing.Raiser;
  Address := Raised(Thing.Reraiser, Name);
  WriteLn('raise; keeps the raise''s: ', Name, ' ', Address = First);
  Address := Raised(Thing.RaiseAgain, Name);
  WriteLn('raised again: ', Name, ' in the routine raising it again ', Inside(Address, Thing.RaiseAgain));
  Address := Raised(Thing.RaiseAtNil, Name);
  WriteLn('raise at nil: ', Name, ' ', Address = nil);
  Action := Thing.Raiser;
  try
    Action;
  except
    Address := Raised(Thing.Second, Name);
    WriteLn('nested: ', Inside(Address, Thing.Second), ', restored ', ExceptAddr = First);
  end;
  WriteLn('after: ', ExceptAddr = nil);
  Thing.Free;
end.

(* Output:
outside: TRUE
raise: Exception TRUE, in the raiser TRUE
the same raise again: TRUE
another raise: EArgumentException in its routine TRUE, another address TRUE
an object: TObject in its routine TRUE
a division by zero: EDivByZero in its routine TRUE
an access through nil: EAccessViolation in its routine TRUE
a range check: ERangeError in its routine TRUE
raise; keeps the raise's: Exception TRUE
raised again: Exception in the routine raising it again TRUE
raise at nil: Exception TRUE
nested: TRUE, restored TRUE
after: TRUE
*)

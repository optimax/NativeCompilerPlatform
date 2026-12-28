program RaiseAddressSystem;
{ ExceptAddr as the raise's address without SysUtils (TO-DO-PAS "Native Pascal: ExceptAddr as the Raise's Address"), as
  dcc64 37.0 gives it: in a handler, an address in the code of the routine whose raise statement raised the exception,
  the same each time that raise runs and another for another raise; the first raise's again after raise;; what raise … at
  gives, nil too; nil outside a handler. The routines are methods called through method pointers, never inlined where
  they are called, whose code TMethod gives: an address lies in a routine where it is at or after the routine's code and
  before the next of the methods'. The output is dcc64's. }

type
  TAction = procedure of object;

  TThing = class
    Inner: TAction;
    procedure Raiser;
    procedure Second;
    procedure Reraiser;
    procedure RaiseAt;
    procedure RaiseAtNil;
  end;

var
  Thing: TThing;
  Starts: array[0..4] of NativeUInt;

procedure TThing.Raiser;
begin
  raise TObject.Create;
end;

procedure TThing.Second;
begin
  raise TObject.Create;
end;

procedure TThing.Reraiser;
begin
  try
    Inner;
  except
    raise;
  end;
end;

procedure TThing.RaiseAt;
begin
  raise TObject.Create at Pointer($1234);
end;

procedure TThing.RaiseAtNil;
begin
  raise TObject.Create at nil;
end;

function CodeOf(Action: TAction): NativeUInt;
begin
  Result := NativeUInt(TMethod(Action).Code);
end;

{ Whether P lies in Action's routine: at or after its code, before the next of the methods' codes. }
function Inside(P: Pointer; Action: TAction): Boolean;
var
  Start, Next: NativeUInt;
  I: Integer;
begin
  Start := CodeOf(Action);
  Next := High(NativeUInt);
  for I := Low(Starts) to High(Starts) do
    if (Starts[I] > Start) and (Starts[I] < Next) then
      Next := Starts[I];
  Result := (NativeUInt(P) >= Start) and (NativeUInt(P) < Next);
end;

{ The address of the exception Action raises. }
function Raised(Action: TAction): Pointer;
begin
  Result := nil;
  try
    Action;
  except
    Result := ExceptAddr;
  end;
end;

var
  First, Address: Pointer;
begin
  Thing := TThing.Create;
  Starts[0] := CodeOf(Thing.Raiser);
  Starts[1] := CodeOf(Thing.Second);
  Starts[2] := CodeOf(Thing.Reraiser);
  Starts[3] := CodeOf(Thing.RaiseAt);
  Starts[4] := CodeOf(Thing.RaiseAtNil);
  WriteLn('outside: ', ExceptAddr = nil);
  First := Raised(Thing.Raiser);
  WriteLn('raise: ', First <> nil, ', in the raiser ', Inside(First, Thing.Raiser));
  Address := Raised(Thing.Raiser);
  WriteLn('the same raise again: ', Address = First);
  Address := Raised(Thing.Second);
  WriteLn('another raise: in its routine ', Inside(Address, Thing.Second), ', another address ', Address <> First);
  Thing.Inner := Thing.Raiser;
  Address := Raised(Thing.Reraiser);
  WriteLn('raise; keeps the raise''s: ', Address = First);
  Address := Raised(Thing.RaiseAt);
  WriteLn('raise at: ', NativeUInt(Address));
  Address := Raised(Thing.RaiseAtNil);
  WriteLn('raise at nil: ', Address = nil);
  WriteLn('after: ', ExceptAddr = nil);
  Thing.Free;
end.

(* Output:
outside: TRUE
raise: TRUE, in the raiser TRUE
the same raise again: TRUE
another raise: in its routine TRUE, another address TRUE
raise; keeps the raise's: TRUE
raise at: 4660
raise at nil: TRUE
after: TRUE
*)

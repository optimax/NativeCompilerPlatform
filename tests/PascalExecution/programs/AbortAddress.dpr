program AbortAddress;
{ Abort's ExceptAddr and ReturnAddress (TO-DO-PAS "Native Pascal: Abort's ExceptAddr as Its Caller's"), as dcc64 37.0
  gives them: Abort raises EAbort at its caller's address, an address in the code of the routine that calls it, its last
  statement too; ReturnAddress is the return address of the routine that calls it, in its caller's code, a function's
  result too, and raise … at ReturnAddress raises in the caller's. The routines are methods called through method
  pointers, whose code TMethod gives (tests\PascalExecution's RaiseAddress). The output is dcc64's. }
uses
  System.SysUtils;

type
  TAction = procedure of object;

  TThing = class
    Index: Integer;
    procedure Aborter;
    procedure AborterLast;
    procedure Returner;
    procedure Asker;
    procedure RaiseAtReturn;
  end;

var
  Thing: TThing;
  Starts: array of NativeUInt;
  Got: Pointer;
  Action: TAction;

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

procedure Keep;
begin
  Got := ReturnAddress;
end;

function Here: Pointer;
begin
  Result := ReturnAddress;
end;

procedure RaiseHere;
begin
  raise Exception.Create('at the caller''s') at ReturnAddress;
end;

procedure TThing.Aborter;
begin
  Abort;
  Index := 1;
end;

procedure TThing.AborterLast;
begin
  if Index = 0 then
    Abort;
end;

procedure TThing.Returner;
begin
  Keep;
  Index := 2;
end;

procedure TThing.Asker;
begin
  Got := Here;
  Index := 3;
end;

procedure TThing.RaiseAtReturn;
begin
  RaiseHere;
  Index := 4;
end;

{ The class of the exception Action raises and whether its address lies in Action's routine. }
procedure Run(const Name: string; Action: TAction);
var
  Address: Pointer;
  Raised: string;
begin
  Address := nil;
  Raised := 'nothing';
  try
    Action;
  except
    Raised := ExceptObject.ClassName;
    Address := ExceptAddr;
  end;
  WriteLn(Name, ': ', Raised, ' in the caller ', Inside(Address, Action));
end;

begin
  Thing := TThing.Create;
  Starts := [CodeOf(Thing.Aborter), CodeOf(Thing.AborterLast), CodeOf(Thing.Returner), CodeOf(Thing.Asker),
    CodeOf(Thing.RaiseAtReturn)];
  Run('Abort', Thing.Aborter);
  Run('Abort last', Thing.AborterLast);
  Run('raise at ReturnAddress', Thing.RaiseAtReturn);
  Action := Thing.Returner;
  Action;
  WriteLn('ReturnAddress: in the caller ', Inside(Got, Thing.Returner));
  Action := Thing.Asker;
  Action;
  WriteLn('ReturnAddress as a result: in the caller ', Inside(Got, Thing.Asker));
  Thing.Free;
end.

(* Output:
Abort: EAbort in the caller TRUE
Abort last: EAbort in the caller TRUE
raise at ReturnAddress: Exception in the caller TRUE
ReturnAddress: in the caller TRUE
ReturnAddress as a result: in the caller TRUE
*)

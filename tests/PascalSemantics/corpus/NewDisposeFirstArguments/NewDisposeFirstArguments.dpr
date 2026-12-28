program NewDisposeFirstArguments;

{ New's and Dispose's first argument beside a second, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: Str's E2066
  and New's or Dispose's Second Argument, as dcc64", its probes): in error its error alone, of no pointer E2008, the
  rest of the block skipped, as after an object type's third argument's E2029 at the comma before it and after E2467 in
  a compound statement, whose end dcc64 takes for the block's, its parser derailed. }

{$APPTYPE CONSOLE}

type
  TObj = object
    X: Integer;
    constructor Init;
    destructor Done;
  end;
  PObj = ^TObj;
  TRec = record X: Integer; end;
  PRec = ^TRec;

constructor TObj.Init; begin end;
destructor TObj.Done; begin end;

var
  I: Integer; P: PInteger; PO: PObj; PR: PRec;

procedure NewNoPointer;
begin
  New(I, I);
  I := 'a';
end;

procedure NewNoPointerNumber;
begin
  New(I, 1);
  I := 'a';
end;

procedure DisposeNoPointer;
begin
  Dispose(I, I);
  I := 'a';
end;

procedure NewObjectThird;
begin
  New(PO, Init, 1);
  I := 'a';
end;

procedure NewMissing;
begin
  New(Missing, I);
  I := 'a';
end;

procedure NewNested;
begin
  begin
    New(P, I);
  end;
  I := 'a';
end;

begin
  NewNoPointer; NewNoPointerNumber; DisposeNoPointer; NewObjectThird; NewMissing; NewNested;
end.

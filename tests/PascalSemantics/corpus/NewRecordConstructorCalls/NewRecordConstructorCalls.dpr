program NewRecordConstructorCalls;

{ New of a pointer to a record type with a call of the record's constructor, as dcc64 37.0 takes and reports it (TO-DO-PAS
  "Native Pascal: What dcc64 Reads After a System Routine's Extra Argument", its probes): New(P, Create(1)) and New(PC,
  Create(1)) taken; the constructor named without its arguments E2035, given a wrong one E2010; a method that is no
  constructor E2079, a name the record has no member of E2601; a third argument "')' expected" at the comma before it, the
  rest of the routine skipped; an object type's constructor as before. Written for these checks; the lines are dcc64
  37.0's. }

{$APPTYPE CONSOLE}

type
  TC = record
    X: Integer;
    constructor Create(A: Integer);
    procedure Done;
  end;
  PC = ^TC;
  TObj = object
    X: Integer;
    constructor Init(A: Integer);
  end;
  PObj = ^TObj;

constructor TC.Create(A: Integer); begin X := A; end;
procedure TC.Done; begin end;
constructor TObj.Init(A: Integer); begin X := A; end;

var
  I: Integer; P: PC; PO: PObj;

procedure Taken; begin New(P, Create(1)); I := 'a'; end;
procedure TakenAsValue; begin P := New(PC, Create(1)); I := 'a'; end;
procedure NoArguments; begin New(P, Create); I := 'a'; end;
procedure WrongArgument; begin New(P, Create('x')); I := 'a'; end;
procedure NoConstructor; begin New(P, Done); I := 'a'; end;
procedure NoMember; begin New(P, Lost); I := 'a'; end;
procedure ThirdArgument; begin New(P, Create(1), 2); I := 'a'; end;
procedure ObjectTaken; begin New(PO, Init(1)); I := 'a'; end;

begin
  Taken; TakenAsValue; NoArguments; WrongArgument; NoConstructor; NoMember; ThirdArgument; ObjectTaken;
  I := 'z';
end.

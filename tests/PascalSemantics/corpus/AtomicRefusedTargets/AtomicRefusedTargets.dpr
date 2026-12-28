program AtomicRefusedTargets;

{ An atomic call whose target is refused, that target a field, an element or a dereference, as dcc64 37.0 reads it
  (TO-DO-PAS "Native Pascal: E2066 After a Refused Atomic Call on a Field or an Element, as dcc64", its probes): the
  call a value it reads as a name no scope declares, a dot after it ending the statement's part, E2066 at the name after
  it, for a record's, a class's or Self's field, a field through a pointer, a nested record's field, a property, an
  element of a static, a dynamic or a two-dimensional array, a dereference and any of them in parentheses; within 10
  columns of the target's E2008 left out; E2029 for the then a condition's dot leaves out; an integer's or a pointer's
  target taken, E2671 after the dot. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TR = record O: TObject; B: Boolean; Inner: record O: TObject; end; end;
  PR = ^TR;
  TC = class O: TObject; Ob: TObject; procedure M; property PO: TObject read Ob write Ob; end;
  POb = ^TObject;

var
  R: TR; A: array[0..1] of TObject; C: TC; P: PR; PO: POb; I: Integer;
  D: array of TObject; AB: array[0..1] of Boolean; M2: array[0..1, 0..1] of TObject;
  AI: array[0..1] of Integer; RP: record Q: Pointer; end;

procedure TC.M; begin AtomicExchange(Self.O, nil)              .Free; I := 'a'; end;
procedure OfField; begin AtomicExchange(R.O, nil)              .Free; I := 'a'; end;
procedure OfElement; begin AtomicExchange(A[0], nil)              .Free; I := 'a'; end;
procedure OfClassField; begin AtomicExchange(C.O, nil)              .Free; I := 'a'; end;
procedure Dereferenced; begin AtomicExchange(P^.O, nil)              .Free; I := 'a'; end;
procedure ThroughPointer; begin AtomicExchange(P.O, nil)              .Free; I := 'a'; end;
procedure OfDereference; begin AtomicExchange(PO^, nil)              .Free; I := 'a'; end;
procedure OfNested; begin AtomicExchange(R.Inner.O, nil)              .Free; I := 'a'; end;
procedure OfDynamic; begin AtomicExchange(D[0], nil)              .Free; I := 'a'; end;
procedure Incremented; begin AtomicIncrement(R.O)              .Free; I := 'a'; end;
procedure OfBoolean; begin AtomicExchange(R.B, True)              .Free; I := 'a'; end;
procedure OfBooleans; begin AtomicExchange(AB[1], True)              .Free; I := 'a'; end;
procedure Parenthesized; begin AtomicExchange((R.O), nil)              .Free; I := 'a'; end;
procedure OfTwo; begin AtomicExchange(M2[0, 1], nil)              .Free; I := 'a'; end;
procedure OfTwoApart; begin AtomicExchange(M2[0][1], nil)              .Free; I := 'a'; end;
procedure OfProperty; begin AtomicExchange(C.PO, nil)              .Free; I := 'a'; end;
procedure OfIntegers; begin AtomicExchange(AI[0], 1)              .Free; I := 'a'; end;
procedure OfPointer; begin AtomicExchange(RP.Q, nil)              .Free; I := 'a'; end;
procedure InValue; begin I := AtomicExchange(R.O, nil)              .Y + 1; I := 'a'; end;
procedure Near; begin AtomicExchange(R.O, nil).Free; AtomicExchange(A[0], nil).Free; I := 'a'; end;
procedure CmpExchanged; begin AtomicCmpExchange(A[0], nil, nil)              .Free; I := 'a'; end;

begin
  OfField; OfElement; OfClassField; Dereferenced; ThroughPointer; OfDereference; OfNested; OfDynamic; Incremented;
  OfBoolean; OfBooleans; Parenthesized; OfTwo; OfTwoApart; OfProperty; OfIntegers; OfPointer; InValue; Near;
  CmpExchanged;
  if AtomicExchange(A[0], nil)              .Y then
    WriteLn(1);
end.

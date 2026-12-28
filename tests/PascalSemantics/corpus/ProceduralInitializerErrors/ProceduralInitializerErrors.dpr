program ProceduralInitializerErrors;

{ A routine or its address as a typed constant's or an initialized variable's value (TO-DO-PAS "Native Pascal: A
  Procedural Global or Typed Constant Initialized With a Routine"), on dcc64 37.0's lines. A procedural type or a method
  pointer takes a routine's name, not its address (E2026, in an array or a record constant too); a method pointer a class
  method named through its class, not Self's nor an object's method (E2026), and a plain procedural type a static class
  method named bare too. A reference to type takes no routine: its address is E2010 (a Pointer), its name the routine's
  call without arguments, as a Pointer's typed value takes a routine's name: E2035 where it needs arguments, E2010 for a
  procedure's (named 'procedure, untyped pointer or untyped parameter', as dcc64 names it) and for a function's result of
  another type. What stays legal: a routine's name of the type's signature, a static class method's and a record's,
  through their types, a class method's for a method pointer, nil, and a routine's address as a Pointer. Written for
  these checks. }

{$APPTYPE CONSOLE}

type
  TFunc2 = function(A, B: Integer): Integer;
  TRef2 = reference to function(A, B: Integer): Integer;
  TRefFn = reference to function: Integer;
  TRefProc = reference to procedure;
  TNotify = procedure(Sender: TObject) of object;
  TStd = function(X: Integer): Integer stdcall;
  TRec = record
    F: TFunc2;
  end;
  TFoo = class
    procedure Click(Sender: TObject);
    class procedure ClassClick(Sender: TObject);
    class function Twice(A, B: Integer): Integer; static;
    procedure Run;
  end;
  TStatics = record
    class function Sum(A, B: Integer): Integer; static;
  end;

var
  O: TFoo;

procedure TFoo.Click(Sender: TObject);
begin
end;

class procedure TFoo.ClassClick(Sender: TObject);
begin
end;

class function TFoo.Twice(A, B: Integer): Integer;
begin
  Result := A + B;
end;

class function TStatics.Sum(A, B: Integer): Integer;
begin
  Result := A + B;
end;

procedure TFoo.Run;
const
  L1: TNotify = Click;
  L2: TNotify = ClassClick;
  L3: TFunc2 = Twice;
begin
end;

procedure Hello;
begin
end;

function Add(A, B: Integer): Integer;
begin
  Result := A + B;
end;

function F0: Integer;
begin
  Result := 1;
end;

procedure WithDefault(X: Integer = 1);
begin
end;

function Std(X: Integer): Integer; stdcall;
begin
  Result := X;
end;

var
  A1: TFunc2 = @Add;
  A2: TStd = @Std;
  A3: TRef2 = @Add;
  M1: TNotify = O.Click;
  M2: TNotify = O.ClassClick;
  R1: TRef2 = Add;
  R2: TRefFn = F0;
  R3: TRefProc = Hello;
  R4: TRefProc = WithDefault;
  P1: Pointer = Add;
  P2: Pointer = F0;
  P3: Pointer = Hello;
  Legal1: TFunc2 = Add;
  Legal2: TFunc2 = TFoo.Twice;
  Legal3: TFunc2 = TStatics.Sum;
  Legal4: TNotify = TFoo.ClassClick;
  Legal5: TStd = Std;
  Legal6: TRef2 = nil;
  Legal7: Pointer = @Add;

const
  C1: TFunc2 = @Add;
  C2: TRef2 = Add;
  C3: array[0..0] of TFunc2 = (@Add);
  C4: TRec = (F: @Add);
  Legal8: TNotify = TFoo.ClassClick;
  Legal9: array[0..1] of TFunc2 = (Add, TFoo.Twice);
  Legal10: TRec = (F: Add);

begin
end.

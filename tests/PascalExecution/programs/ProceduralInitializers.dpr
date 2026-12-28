program ProceduralInitializers;

{ Globals and typed constants of procedural types initialized with routines, as dcc64 37.0 initializes them (TO-DO-PAS
  "Native Pascal: A Procedural Global or Typed Constant Initialized With a Routine"): each holds its routine from the
  program's start, before any unit's initialization, a global and a typed constant, of a procedure, of a function with
  parameters, of an overloaded routine (the overload of the type's signature), of a static class method, of a stdcall
  type, in a unit and in the program; an array typed constant of handlers, a record typed constant holding one, and a
  record's field of a stdcall type; a method pointer initialized with a class method named through its class, which it
  is bound to; a writable typed constant reassigned, a local one keeping its value between calls; nil where it is
  initialized so, a reference to type's too. The output at the end is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  ProceduralInitializersUnit;

type
  TProc0 = procedure;
  TFunc2 = function(A, B: Integer): Integer;
  TNotify = procedure(Sender: TObject) of object;
  TRef2 = reference to function(A, B: Integer): Integer;
  TStd = function(X: Integer): Integer stdcall;
  THandlers = array[0..2] of TFunc2;
  TEntry = record
    Name: string;
    Op: TFunc2;
  end;
  TStdEntry = record
    Code: Integer;
    Hook: TStd;
  end;

  TFoo = class
    class procedure ClassClick(Sender: TObject);
    class function Twice(A, B: Integer): Integer; static;
  end;
  TBar = class(TFoo)
  end;
  TRec = record
    class function Sum(A, B: Integer): Integer; static;
  end;

class procedure TFoo.ClassClick(Sender: TObject);
begin
  WriteLn('ClassClick of ', ClassName, ', sender ', Sender.ClassName);
end;

class function TFoo.Twice(A, B: Integer): Integer;
begin
  Result := 2 * (A + B);
end;

class function TRec.Sum(A, B: Integer): Integer;
begin
  Result := A + B + 1000;
end;

procedure Hello;
begin
  WriteLn('Hello');
end;

function Add(A, B: Integer): Integer;
begin
  Result := A + B;
end;

function Sub(A, B: Integer): Integer;
begin
  Result := A - B;
end;

function Mul(A, B: Integer): Integer;
begin
  Result := A * B;
end;

function Over(A, B: Integer): Integer; overload;
begin
  Result := A * 100 + B;
end;

function Over(const S: string): Integer; overload;
begin
  Result := Length(S);
end;

function StdTen(X: Integer): Integer; stdcall;
begin
  Result := X + 10;
end;

var
  GHello: TProc0 = Hello;
  GAdd: TFunc2 = Add;
  GNil: TFunc2 = nil;
  GOver: TFunc2 = Over;
  GStatic: TFunc2 = TFoo.Twice;
  GRecord: TFunc2 = TRec.Sum;
  GStd: TStd = StdTen;
  GNotify: TNotify = TFoo.ClassClick;
  GBar: TNotify = TBar.ClassClick;
  GNoNotify: TNotify = nil;
  GRef: TRef2 = nil;

const
  CHello: TProc0 = Hello;
  CMul: TFunc2 = Mul;
  CNotify: TNotify = TFoo.ClassClick;
  Handlers: THandlers = (Add, Sub, Mul);
  Entries: array[0..1] of TEntry = ((Name: 'add'; Op: Add), (Name: 'mul'; Op: Mul));
  StdEntry: TStdEntry = (Code: 7; Hook: StdTen);

{$J+}
const
  Writable: TFunc2 = Add;
{$J-}

{ A local typed constant: initialized once, kept between calls. }
function Alternate: Integer;
{$J+}
const
  Current: TFunc2 = Add;
{$J-}
begin
  Result := Current(10, 1);
  if @Current = @Add then Current := Sub else Current := Add;
end;

var
  I: Integer;
  O: TObject;
begin
  WriteLn('program: ', UnitSaw, ' ', UnitFn(8), ' ', UnitConst(9), ' ', UnitTable[1](3));
  UnitShow('from the program');
  WriteLn(Assigned(GHello), ' ', Assigned(GAdd), ' ', Assigned(GNil), ' ', Assigned(GNoNotify), ' ', Assigned(GRef));
  GHello;
  CHello;
  WriteLn(GAdd(3, 4), ' ', CMul(6, 7), ' ', GOver(1, 2), ' ', GStatic(1, 2), ' ', GRecord(1, 2), ' ', GStd(5));
  for I := Low(Handlers) to High(Handlers) do
    WriteLn('Handlers[', I, '] = ', Handlers[I](12, 3));
  for I := Low(Entries) to High(Entries) do
    WriteLn(Entries[I].Name, ' ', Entries[I].Op(5, 6));
  WriteLn('StdEntry ', StdEntry.Code, ' ', Assigned(StdEntry.Hook), ' ', StdEntry.Hook(StdEntry.Code));
  WriteLn(@GAdd = @Add, ' ', @CMul = @Mul, ' ', @Handlers[1] = @Sub, ' ', @GAdd = @Sub, ' ', @UnitFn = @Twice);
  O := TObject.Create;
  GNotify(O);
  GBar(O);
  CNotify(O);
  WriteLn(TClass(TMethod(GNotify).Data).ClassName, ' ', TClass(TMethod(GBar).Data).ClassName);
  O.Free;
  WriteLn('Writable ', Writable(2, 3));
  Writable := Sub;
  WriteLn('Writable ', Writable(2, 3));
  GAdd := Mul;
  WriteLn('GAdd ', GAdd(3, 4));
  for I := 1 to 3 do
    Write(Alternate, ';');
  WriteLn;
end.

(* Libraries: ProceduralInitializersUnit *)

(* Output:
unit initialization: 42 25 8 16 FALSE
TReporter reports from the unit
program: 42 16 81 9
TReporter reports from the program
TRUE TRUE FALSE FALSE FALSE
Hello
Hello
7 42 102 6 1003 15
Handlers[0] = 15
Handlers[1] = 9
Handlers[2] = 36
add 11
mul 30
StdEntry 7 TRUE 17
TRUE TRUE TRUE FALSE TRUE
ClassClick of TFoo, sender TObject
ClassClick of TBar, sender TObject
ClassClick of TFoo, sender TObject
TFoo TBar
Writable 5
Writable -1
GAdd 12
11;9;11;
*)

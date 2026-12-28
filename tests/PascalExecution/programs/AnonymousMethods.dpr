program AnonymousMethods;
{ Anonymous methods (TO-DO-PAS "Native Pascal: Anonymous Methods and Method Pointers"): a counter whose captured local
  outlives the function that made it, each counter with its own; a captured value parameter; procedural values
  captured and composed; one variable shared by two anonymous methods and the routine that declares it; a loop's
  variable shared by the methods made in the loop, as Delphi shares it; an anonymous method inside another, capturing
  the outer one's local, its routine's local and parameter; a method's Self captured, its fields and class reached
  through it; a captured interface released when the last method holding it is (here when the program's block ends,
  since a call's result assigned to a global is kept until then, as dcc64 37.0 keeps it); an anonymous method passed as an
  argument, with a var parameter, recursive through a captured variable, and in the main block using globals;
  SysUtils' TProc, TProc<T>, TFunc<T, TResult> and TPredicate<T>; and anonymous methods in generic routines and in a
  generic class's method, of their instances' types. }
uses
  SysUtils;

type
  TCounter = reference to function: Integer;
  TAction = reference to procedure;
  TTransform = reference to function(X: Integer): Integer;
  TLines = reference to procedure(const Line: string);
  TModify = reference to procedure(var X: Integer);

  TGreeter = class
    Greeting: string;
    function Greet: TLines;
    function Times(N: Integer): TTransform;
  end;

  TBox<T> = class
    Value: T;
    function Getter: TFunc<T>;
  end;

  TTracked = class(TInterfacedObject)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

function TGreeter.Greet: TLines;
begin
  Result := procedure(const Line: string)
    begin
      WriteLn(Greeting, ', ', Line, ' (', ClassName, ')');
    end;
end;

function TGreeter.Times(N: Integer): TTransform;
begin
  Result := function(X: Integer): Integer
    begin
      Result := X * N * Length(Self.Greeting);
    end;
end;

function TBox<T>.Getter: TFunc<T>;
begin
  Result := function: T
    begin
      Result := Value;
    end;
end;

function Constant<T>(const Value: T): TFunc<T>;
begin
  Result := function: T
    begin
      Result := Value;
    end;
end;

function Keep<T>(const Value: T): TFunc<T, T>;
var
  Kept: T;
begin
  Kept := Value;
  Result := function(X: T): T
    begin
      Result := Kept;
      Kept := X;
    end;
end;

constructor TTracked.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TTracked.Destroy;
begin
  WriteLn('freed ', Name);
  inherited;
end;

function MakeCounter(Start: Integer): TCounter;
var
  Count: Integer;
begin
  Count := Start;
  Result := function: Integer
    begin
      Inc(Count);
      Result := Count;
    end;
end;

function Adder(Amount: Integer): TTransform;
begin
  Result := function(X: Integer): Integer
    begin
      Result := X + Amount;
    end;
end;

function Compose(F, G: TTransform): TTransform;
begin
  Result := function(X: Integer): Integer
    begin
      Result := G(F(X));
    end;
end;

function Nested(Base: Integer): TTransform;
var
  Offset: Integer;
begin
  Offset := 100;
  Result := function(X: Integer): Integer
    var
      Inner: TTransform;
      Doubled: Integer;
    begin
      Doubled := X * 2;
      Inner := function(Y: Integer): Integer
        begin
          Result := Y + Doubled + Offset + Base;
        end;
      Result := Inner(1);
    end;
end;

procedure Shared;
var
  Total: Integer;
  AddTo: TTransform;
  Show: TAction;
begin
  Total := 0;
  AddTo := function(X: Integer): Integer
    begin
      Total := Total + X;
      Result := Total;
    end;
  Show := procedure
    begin
      WriteLn('total ', Total);
    end;
  AddTo(3);
  AddTo(4);
  Show;
  Total := 100;
  WriteLn(AddTo(1));
end;

procedure InLoop;
var
  I: Integer;
  Actions: array[1..3] of TAction;
begin
  for I := 1 to 3 do
    Actions[I] := procedure
      begin
        Write('<', I * 10, '>');
      end;
  I := 7;
  Actions[1]();
  Actions[3]();
  WriteLn;
end;

function Holding: TAction;
var
  Held: IInterface;
  Tracked: TTracked;
begin
  Tracked := TTracked.Create('held');
  Held := Tracked;
  Result := procedure
    begin
      WriteLn('holding ', Tracked.Name, ' ', Held <> nil);
    end;
end;

procedure RunTwice(Action: TAction);
begin
  Action;
  Action();
end;

procedure Recursive;
var
  Factorial: TTransform;
begin
  Factorial := function(N: Integer): Integer
    begin
      if N <= 1 then Result := 1 else Result := N * Factorial(N - 1);
    end;
  WriteLn(Factorial(5));
end;

function CountIf(const Values: array of Integer; Test: TPredicate<Integer>): Integer;
var
  I: Integer;
begin
  Result := 0;
  for I := 0 to High(Values) do
    if Test(Values[I]) then Inc(Result);
end;

var
  First, Second: TCounter;
  Transform: TTransform;
  Greeter: TGreeter;
  Lines: TLines;
  Action: TAction;
  Modify: TModify;
  Value: Integer;
  Prefix: string;
  Plain: TProc;
  Say: TProc<string>;
  Describe: TFunc<Integer, string>;
  Box: TBox<string>;
  Kept: TFunc<string, string>;
begin
  First := MakeCounter(0);
  Second := MakeCounter(10);
  First();
  First();
  WriteLn(First(), ' ', Second(), ' ', First(), ' ', Second());
  WriteLn(Adder(5)(1), ' ', Compose(Adder(1), Adder(10))(100));
  Transform := Compose(Adder(2), Nested(5));
  WriteLn(Nested(5)(3), ' ', Transform(4));
  Shared;
  InLoop;
  Greeter := TGreeter.Create;
  Greeter.Greeting := 'Hi';
  Lines := Greeter.Greet();
  Transform := Greeter.Times(3);
  Greeter.Greeting := 'Hello';
  Lines('anonymous');
  WriteLn(Transform(2));
  Greeter.Free;
  Action := Holding();
  Action();
  Action := nil;
  WriteLn('released');
  RunTwice(procedure
    begin
      Write('(run)');
    end);
  WriteLn;
  Modify := procedure(var X: Integer)
    begin
      X := X * 3;
    end;
  Value := 2;
  Modify(Value);
  Modify(Value);
  WriteLn(Value);
  Recursive;
  Prefix := 'main';
  Plain := procedure
    begin
      WriteLn('from ', Prefix, ' ', Value);
    end;
  Value := 19;
  Plain();
  Say := procedure(Arg: string)
    begin
      WriteLn('say ', Arg);
    end;
  Say('hi');
  Describe := function(N: Integer): string
    begin
      Result := IntToStr(N) + '!';
    end;
  WriteLn(Describe(42), ' ', CountIf([1, 5, 8, 12], function(X: Integer): Boolean
    begin
      Result := X > 4;
    end));
  Box := TBox<string>.Create;
  Box.Value := 'boxed';
  Describe := nil;
  Kept := Keep<string>('first');
  WriteLn(Constant<Integer>(7)(), ' ', Constant<string>('seven')(), ' ', Kept('second'), ' ', Kept('third'), ' ', Box.Getter()());
  Box.Free;
end.
(* Output:
3 11 4 12
6 111
112 118
total 7
101
<70><70>
Hello, anonymous (TGreeter)
30
holding held TRUE
released
(run)(run)
18
120
from main 19
say hi
42! 3
7 seven first second boxed
freed held
*)

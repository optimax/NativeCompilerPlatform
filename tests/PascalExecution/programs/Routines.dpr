program Routines;
{ Procedures and functions: recursion, Exit with a value, a function's name as its result, var and out parameters,
  default parameters, overloads, a nested routine, a forward declaration, a typed global's initial value, and a function
  called without parentheses. }
var
  Total: Integer;
  Counter: Integer = 10;

procedure Countdown(N: Integer); forward;

function Fib(N: Integer): Int64;
begin
  if N < 2 then
    Exit(N);
  Result := Fib(N - 1) + Fib(N - 2);
end;

procedure AddTo(var Sum: Integer; Value: Integer = 1);
begin
  Sum := Sum + Value;
end;

procedure Split(Value: Integer; out Tens, Ones: Integer);
begin
  Tens := Value div 10;
  Ones := Value mod 10;
end;

function Max(A, B: Integer): Integer; overload;
begin
  if A > B then
    Max := A
  else
    Max := B;
end;

function Max(A, B: Double): Double; overload;
begin
  if A > B then
    Result := A
  else
    Result := B;
end;

function Describe(const Name: string; Value: Integer): Integer;
begin
  WriteLn(Name, ' = ', Value);
  Result := Length(Name);
end;

procedure Outer;

  function Twice(X: Integer): Integer;
  begin
    Result := X * 2;
  end;

begin
  WriteLn('twice ', Twice(21));
end;

procedure Countdown(N: Integer);
begin
  if N > 0 then
  begin
    Write(N, ' ');
    Countdown(N - 1);
  end
  else
    WriteLn('done');
end;

function Next: Integer;
begin
  Inc(Counter);
  Result := Counter;
end;

var
  Tens, Ones: Integer;

begin
  WriteLn(Fib(10), ' ', Fib(30));
  Total := 0;
  AddTo(Total);
  AddTo(Total, 41);
  WriteLn(Total);
  Split(97, Tens, Ones);
  WriteLn(Tens, ' ', Ones);
  WriteLn(Max(3, 8), ' ', Max(2.5, 1.5):0:1);
  WriteLn(Describe('width', 7));
  Outer;
  Countdown(3);
  WriteLn(Next, ' ', Next, ' ', Counter);
end.

(* Output:
55 832040
42
9 7
8 2.5
width = 7
5
twice 42
3 2 1 done
11 12 12
*)

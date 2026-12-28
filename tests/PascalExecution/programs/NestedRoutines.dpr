program NestedRoutines;
{ Nested routines' use of the variables around them (TO-DO-PAS "Native Pascal: Nested Routines' Outer Variables"): a
  nested procedure reading and writing its routine's locals and value parameters; its routine's var parameter, which the
  caller's variable then holds; the function's Result set by a nested routine; a routine nested two deep, using its
  routine's and the middle one's variables; a recursive routine whose calls each have their own variables; a recursive
  nested routine; nested routines calling each other; a method's nested routine using Self's fields and methods, and a
  class method's using the class; an anonymous method in a nested routine; a loop's variable and strings; and a generic
  routine's nested routine, with its type argument's variables. }
uses
  SysUtils;

type
  TCounter = class
    Count: Integer;
    Name: string;
    procedure Bump(Times: Integer);
    function Describe: string;
    class function Title: string;
  end;

procedure TCounter.Bump(Times: Integer);
var
  Done: Integer;

  procedure Once;
  begin
    Inc(Count);
    Inc(Done);
  end;

begin
  Done := 0;
  while Done < Times do Once;
end;

function TCounter.Describe: string;

  function Part: string;
  begin
    Result := Name + '=' + IntToStr(Count);
  end;

begin
  Result := '[' + Part + ']';
end;

class function TCounter.Title: string;

  function Named: string;
  begin
    Result := 'class ' + ClassName;
  end;

begin
  Result := Named;
end;

function Total(Start: Integer): Integer;
var
  Sum: Integer;

  procedure Add(N: Integer);
  begin
    Sum := Sum + N;
    Start := Start + 1;
  end;

begin
  Sum := 0;
  Add(Start);
  Add(Start);
  Add(Start);
  Result := Sum * 100 + Start;
end;

procedure Swap(var A, B: Integer);

  procedure Exchange;
  var
    T: Integer;
  begin
    T := A;
    A := B;
    B := T;
  end;

begin
  Exchange;
end;

function Squares(N: Integer): Integer;

  procedure Accumulate(I: Integer);
  begin
    Result := Result + I * I;
  end;

var
  I: Integer;
begin
  Result := 0;
  for I := 1 to N do Accumulate(I);
end;

function Deep(Base: Integer): string;
var
  Outer: string;

  function Middle(Step: Integer): string;
  var
    Mid: Integer;

    function Inner: string;
    begin
      Mid := Mid + Step;
      Result := Outer + IntToStr(Base + Mid);
    end;

  begin
    Mid := 0;
    Result := Inner + ',' + Inner;
  end;

begin
  Outer := 'x';
  Result := Middle(10) + ';' + Middle(1);
end;

function Depth(Level: Integer): Integer;
var
  Mine: Integer;

  procedure Note;
  begin
    Mine := Level * 10;
  end;

begin
  Note;
  if Level > 1 then Result := Depth(Level - 1) + Mine else Result := Mine;
end;

function Factorial(N: Integer): Int64;
var
  Calls: Integer;

  function Go(K: Integer): Int64;
  begin
    Inc(Calls);
    if K <= 1 then Result := 1 else Result := K * Go(K - 1);
  end;

begin
  Calls := 0;
  Result := Go(N);
  WriteLn('calls ', Calls);
end;

function Pair: string;
var
  Text: string;

  procedure First;
  begin
    Text := Text + 'a';
  end;

  procedure Second;
  begin
    First;
    Text := Text + 'b';
    First;
  end;

begin
  Text := '';
  Second;
  Result := Text;
end;

function Later(Count: Integer): TFunc<Integer>;
var
  Kept: Integer;

  procedure Make;
  var
    Own: Integer;
  begin
    Own := 5;
    Result := function: Integer
      begin
        Inc(Kept);
        Result := Kept * 100 + Own;
      end;
  end;

begin
  Kept := Count;
  Make;
end;

function Joined<T>(const A, B: T; Separator: string): string;
var
  Items: array[0..1] of T;

  function Show(const Value: T): string;
  begin
    Result := Separator + '<' + IntToStr(SizeOf(Value)) + '>';
  end;

begin
  Items[0] := A;
  Items[1] := B;
  Result := Show(Items[0]) + Show(Items[1]);
end;

var
  X, Y: Integer;
  Counter: TCounter;
  Next: TFunc<Integer>;
begin
  WriteLn(Total(5));
  X := 1;
  Y := 2;
  Swap(X, Y);
  WriteLn(X, ' ', Y);
  WriteLn(Squares(4));
  WriteLn(Deep(100));
  WriteLn(Depth(3));
  WriteLn(Factorial(10));
  WriteLn(Pair);
  Counter := TCounter.Create;
  Counter.Name := 'clicks';
  Counter.Bump(3);
  WriteLn(Counter.Describe, ' ', TCounter.Title);
  Counter.Free;
  Next := Later(7);
  WriteLn(Next(), ' ', Next());
  WriteLn(Joined<Integer>(1, 2, '/'), ' ', Joined<Int64>(1, 2, '-'));
end.
(* Output:
1808
2 1
30
x110,x120;x101,x102
60
calls 10
3628800
aba
[clicks=3] class TCounter
805 905
/<4>/<4> -<8>-<8>
*)

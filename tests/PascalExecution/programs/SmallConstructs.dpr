program SmallConstructs;
{ The refusal table's small constructs (TO-DO-PAS "Native Pascal: The Refusal Table's Small Constructs"): an array
  constructor given to a dynamic array and to an open array, empty too, the elements evaluated once each, in order (with
  no ranges, a set to dcc64 37.0, E2010 'TArray<Integer>' and 'Set'; TO-DO-PAS "Native Pascal: Ranges in a Dynamic
  Array's Bracketed List"); inline variables each given a value, a copy of another's (dcc64 37.0
  initializes no two together, E2196; TO-DO-PAS "Native Pascal: E2196 for Inline Variables Initialized Together");
  what functions return through procedural values compared (F = G calls them, @F = @G compares the routines); static
  arrays of more than 4,096 elements of a type that is not primitive, in parts, each copied whole (to a global and to a
  local, of records and of strings), and taken by value and returned (TO-DO-PAS "Platform: Large Structs by Value"),
  which builds at -O2 in seconds (TO-DO-PAS "Platform: Large Records Copied"; its BuildSeconds comment at the end); a with statement's objects used in anonymous methods inside it, kept where the
  anonymous methods reach them, as long as they live. }
uses
  System.SysUtils;

type
  TColor = (Red, Green, Blue, Yellow);
  TIntFunc = function: Integer;
  TTextFunc = function: string;
  TIntMethod = function: Integer of object;
  TAction = reference to procedure;
  TPoint = record
    X, Y: Integer;
  end;
  PPoint = ^TPoint;
  TCounter = class
    Count: Integer;
    Name: string;
    function Next: Integer;
    procedure Show;
  end;
  ICounted = interface
    function Value: Integer;
  end;
  TCounted = class(TInterfacedObject, ICounted)
    FValue: Integer;
    function Value: Integer;
  end;
  TCounterClass = class of TCounter;
  TBig = array[0..9999] of TPoint;
  TPoints = array[0..4999] of TPoint;
  TNames = array[1..4100] of string;
  TTailed = record
    Points: TPoints;
    Tail: Integer;
  end;

var
  Ticks: Integer;
  Big, Copied: TBig;
  Names: TNames;
  Huge: array[0..4096 * 3] of TPoint;
  Tailed: TTailed;
  Spare: TPoints;

function TCounter.Next: Integer;
begin
  Inc(Count);
  Result := Count;
end;

procedure TCounter.Show;
begin
  WriteLn('counter ', Name, ' at ', Count);
end;

function TCounted.Value: Integer;
begin
  Result := FValue;
end;

function Tick: Integer;
begin
  Inc(Ticks);
  Result := Ticks;
end;

function Five: Integer;
begin
  Inc(Ticks);
  Result := 5;
end;

function AlsoFive: Integer;
begin
  Inc(Ticks);
  Result := 5;
end;

function Six: Integer;
begin
  Inc(Ticks);
  Result := 6;
end;

function Hello: string;
begin
  Result := 'hello';
end;

function Sum(const Values: array of Integer): Integer;
var
  I: Integer;
begin
  Result := 0;
  for I := 0 to High(Values) do
    Inc(Result, Values[I]);
  Write('(', Length(Values), ' values) ');
end;

function Total(const Points: array of TPoint): Int64;
var
  I: Integer;
begin
  Result := 0;
  for I := Low(Points) to High(Points) do
    Inc(Result, Points[I].X + Points[I].Y);
end;

procedure ShowInts(const Title: string; const Values: TArray<Integer>);
var
  I: Integer;
begin
  Write(Title, ':');
  for I := 0 to High(Values) do
    Write(' ', Values[I]);
  WriteLn(' (', Length(Values), ')');
end;

procedure BracketedLists;
var
  A: TArray<Integer>;
  C: TArray<Char>;
  E: TArray<TColor>;
  B: TArray<Byte>;
  I, N: Integer;
begin
  A := [1, 2, 3, 7];
  ShowInts('listed', A);
  A := [];
  ShowInts('empty', A);
  A := [10, 2, 3, 4, -1, 0, 9];
  ShowInts('mixed', A);
  N := 4;
  A := [1, N, N * 10, N * 10 + 1];
  ShowInts('variables', A);
  Ticks := 0;
  A := [Tick, Tick + 3, Tick, Tick * 10];
  ShowInts('evaluated once, in order', A);
  C := ['a', 'b', 'e', 'z'];
  Write('chars: ');
  for I := 0 to High(C) do
    Write(C[I]);
  WriteLn;
  E := [Green, Yellow, Red];
  Write('enums:');
  for I := 0 to High(E) do
    Write(' ', Ord(E[I]));
  WriteLn;
  B := [253, 255, 0, 1];
  Write('bytes:');
  for I := 0 to High(B) do
    Write(' ', B[I]);
  WriteLn;
  WriteLn('open: ', Sum([1, 2, 3, 4, 5, 6, 7, 8, 9, 10]));
  WriteLn('open: ', Sum([]));
  WriteLn('open: ', Sum([1, 3, 100, 7, 8]));
end;

procedure InlineVariables;
begin
  Ticks := 0;
  var X: Integer := Tick * 10;
  var Y := X;
  var Z: Integer := Y;
  WriteLn('integers: ', X, ' ', Y, ' ', Z, ' (', Ticks, ' call)');
  var S1: string := 'ab' + IntToStr(Ticks);
  var S2 := S1;
  S1 := S1 + '!';
  WriteLn('strings: ', S1, ' ', S2);
  var P := 2.5;
  var Q := P;
  Q := Q * 2;
  WriteLn('inferred: ', P:0:1, ' ', Q:0:1);
  var I1: ICounted := TCounted.Create;
  var I2 := I1;
  WriteLn('interfaces: ', I1 = I2, ' ', I1.Value);
end;

procedure CalledComparisons;
var
  F, G: TIntFunc;
  T: TTextFunc;
  Counter: TCounter;
  M: TIntMethod;
begin
  F := Five;
  G := AlsoFive;
  Ticks := 0;
  WriteLn('results equal: ', F = G, ', routines: ', @F = @G, ' (', Ticks, ' calls)');
  G := Six;
  Ticks := 0;
  WriteLn('results differ: ', F = G, ' ', F <> G, ' (', Ticks, ' calls)');
  Ticks := 0;
  WriteLn('with a value: ', F = 5, ' ', 6 = F, ' ', F <> 7, ' (', Ticks, ' calls)');
  Ticks := 0;
  WriteLn('with a function: ', F = Five, ' ', G = Five, ' (', Ticks, ' calls)');
  T := Hello;
  WriteLn('strings: ', T = 'hello', ' ', 'world' = T, ' ', T <> 'Hello');
  Counter := TCounter.Create;
  M := Counter.Next;
  WriteLn('method: ', M = 1, ' ', M = 1, ' ', M = 3, ' ', Counter.Count);
  WriteLn('nil: ', Assigned(F), ' ', @F <> nil);
  Counter.Free;
end;

procedure FillBig;
var
  I: Integer;
begin
  for I := 0 to High(Big) do
  begin
    Big[I].X := I;
    Big[I].Y := 2 * I;
  end;
  WriteLn('large: ', Big[0].X, ' ', Big[4095].Y, ' ', Big[4096].X, ' ', Big[9999].Y, ' ', SizeOf(TBig), ' ', Length(Big));
  for I := 0 to 3 do
    Write(' ', Big[I * 3000 + 1].X);
  WriteLn;
end;

procedure CopyBig;
begin
  WriteLn('open array: ', Total(Big));
  Copied := Big;
  Copied[8191].X := -1;
  WriteLn('copied: ', Copied[8191].X, ' ', Big[8191].X, ' ', Copied[9999].Y);
end;

procedure LocalBig;
var
  Local: TBig;
  Point: PPoint;
begin
  Local := Big;
  Local[9000].X := -9000;
  Point := @Local[4095];
  Inc(Point);
  WriteLn('local: ', Local[9000].X, ' ', Big[9000].X, ' ', Point^.X, ' ', Total(Big) - Total(Local));
end;

{ An array of 80,000 bytes taken by value and returned, and taken as a const parameter (TO-DO-PAS "Platform: Large
  Structs by Value"): the platform passes each as the address of a copy the caller makes, or of its place, and returns
  it through the address of the caller's place (object ABI version 2), which builds in seconds. }
function Shifted(Points: TBig; By: Integer): TBig;
var
  I: Integer;
begin
  Points[0].X := -5;
  for I := Low(Points) to High(Points) do
  begin
    Result[I].X := Points[I].X + By;
    Result[I].Y := Points[I].Y;
  end;
end;

function SumOfX(const Points: TBig): Int64;
var
  I: Integer;
begin
  Result := 0;
  for I := Low(Points) to High(Points) do
    Inc(Result, Points[I].X);
end;

procedure BigByValue;
var
  Moved: TBig;
begin
  Moved := Shifted(Big, 1);
  WriteLn('by value: ', Moved[0].X, ' ', Moved[1].X, ' ', Moved[9999].X, ' ', Moved[9999].Y, ' ', Big[0].X, ' ', SumOfX(Moved) - SumOfX(Big));
end;

procedure NamesBig;
var
  Local: TNames;
  I: Integer;
begin
  for I := Low(Names) to High(Names) do
    Names[I] := IntToStr(I);
  WriteLn('strings: ', Names[1], ' ', Names[4096], ' ', Names[4097], ' ', Names[4100]);
  Local := Names;
  Local[4097] := 'changed';
  Names[1] := Names[1] + '!';
  WriteLn('strings copied: ', Local[1], ' ', Names[1], ' ', Local[4097], ' ', Names[4097], ' ', Local[4100]);
end;

procedure HugeParts;
begin
  Huge[High(Huge)].Y := 77;
  Huge[0].X := 11;
  WriteLn('parts: ', Length(Huge), ' ', Huge[High(Huge)].Y, ' ', Huge[0].X, ' ', Huge[8192].X, ' ', SizeOf(Huge));
  Tailed.Tail := 5;
  Tailed.Points[4999].Y := 6;
  WriteLn('tail: ', NativeInt(@Tailed.Tail) - NativeInt(@Tailed), ' ', SizeOf(TTailed), ' ', Tailed.Tail, ' ', Tailed.Points[4999].Y);
  Spare[4999].X := 9;
  Tailed.Points := Spare;
  WriteLn('field assigned: ', Tailed.Tail, ' ', Tailed.Points[4999].X, ' ', Tailed.Points[4999].Y);
end;

procedure LargeArrays;
begin
  FillBig;
  CopyBig;
  LocalBig;
  BigByValue;
  NamesBig;
  HugeParts;
end;

function MakeShow(Counter: TCounter): TAction;
begin
  with Counter do
    Result := procedure
      begin
        Show;
        Inc(Count);
      end;
end;

procedure WithObjects;
var
  Counter: TCounter;
  Point: TPoint;
  Points: array[0..2] of TPoint;
  P: PPoint;
  Action, Inner: TAction;
  Counted: ICounted;
  Kind: TCounterClass;
  I: Integer;
begin
  Counter := TCounter.Create;
  Counter.Name := 'first';
  with Counter do
  begin
    Action := procedure
      begin
        Inc(Count, 10);
        Name := Name + '+';
      end;
    Action;
    Action;
  end;
  WriteLn('object: ', Counter.Count, ' ', Counter.Name);
  Action := MakeShow(Counter);
  Action;
  Action;
  Counter.Show;
  Point.X := 1;
  Point.Y := 2;
  with Point do
    Action := procedure
      begin
        X := X + 100;
        Inc(Y);
      end;
  Action;
  WriteLn('record variable: ', Point.X, ' ', Point.Y);
  I := 1;
  with Points[I] do
  begin
    X := 5;
    Action := procedure
      begin
        Y := X * 3;
      end;
  end;
  I := 2;
  Action;
  WriteLn('record place: ', Points[1].X, ' ', Points[1].Y, ' ', Points[2].Y);
  P := @Points[0];
  with P^ do
    Action := procedure
      begin
        X := 42;
      end;
  P := nil;
  Action;
  WriteLn('pointer: ', Points[0].X);
  Counted := TCounted.Create;
  (Counted as TCounted).FValue := 8;
  with Counted do
    Action := procedure
      begin
        WriteLn('interface: ', Value);
      end;
  Counted := nil;
  Action;
  Kind := TCounter;
  with Kind do
    Action := procedure
      var
        Made: TCounter;
      begin
        Made := Create;
        WriteLn('class reference: ', Made.ClassName);
        Made.Free;
      end;
  Action;
  with Counter do
    Action := procedure
      begin
        Inner := procedure
          begin
            Inc(Count, 1000);
          end;
        Inner;
      end;
  Action;
  Inner;
  WriteLn('nested: ', Counter.Count);
  Action := nil;
  Inner := nil;
  Counter.Free;
end;

begin
  BracketedLists;
  InlineVariables;
  CalledComparisons;
  LargeArrays;
  WithObjects;
end.

(* BuildSeconds: 60 *)

(* Output:
listed: 1 2 3 7 (4)
empty: (0)
mixed: 10 2 3 4 -1 0 9 (7)
variables: 1 4 40 41 (4)
evaluated once, in order: 1 5 3 40 (4)
chars: abez
enums: 1 3 0
bytes: 253 255 0 1
open: (10 values) 55
open: (0 values) 0
open: (5 values) 119
integers: 10 10 10 (1 call)
strings: ab1! ab1
inferred: 2.5 5.0
interfaces: TRUE 0
results equal: TRUE, routines: FALSE (2 calls)
results differ: FALSE TRUE (4 calls)
with a value: TRUE FALSE TRUE (3 calls)
with a function: TRUE FALSE (4 calls)
strings: TRUE FALSE TRUE
method: TRUE FALSE TRUE 3
nil: TRUE TRUE
large: 0 8190 4096 19998 80000 10000
 1 3001 6001 9001
open array: 149985000
copied: -1 8191 19998
local: -9000 9000 4096 18000
by value: -4 2 10000 19998 0 9995
strings: 1 4096 4097 4100
strings copied: 1 1! changed 4097 4100
parts: 12289 77 11 0 98312
tail: 40000 40004 5 6
field assigned: 5 9 0
object: 20 first++
counter first++ at 20
counter first++ at 21
counter first++ at 22
record variable: 101 3
record place: 5 15 0
pointer: 42
interface: 8
class reference: TCounter
nested: 2022
*)

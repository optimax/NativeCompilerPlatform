program RandomProcs;

{ System's Random32Proc and RandomizeProc, as dcc64 37.0's programs show them (TO-DO-PAS "Native Pascal: A Procedural
  Global or Typed Constant Initialized With a Routine"): they start as DefaultRandom32 and DefaultRandomize; Random and
  Random(N) take their 32 bits from Random32Proc, once each call, so that a program's own function changes what they
  give and leaves RandSeed as it is; Randomize reads the performance counter, then takes Random(MaxInt) through
  Random32Proc, and gives RandomizeProc the counter with that number xor'ed into its high 32 bits, once. The counter is
  checked against the program's own readings before and after, not printed. The output at the end is dcc64 37.0's. }

{$APPTYPE CONSOLE}

function QueryPerformanceCounter(var Count: Int64): LongBool; stdcall; external 'kernel32.dll' name 'QueryPerformanceCounter';

var
  Calls: Integer;
  Next: UInt32;
  InRandom: Int64;
  Seeds: Integer;
  LastSeed: UInt64;

{ A Random32Proc of its own: Next, counting its calls; the counter when it is called, and it returns only once the
  counter has moved past that, so that a counter read after it is later. }
function Fixed32: UInt32;
var
  Now: Int64;
begin
  Inc(Calls);
  QueryPerformanceCounter(InRandom);
  repeat
    QueryPerformanceCounter(Now);
  until Now > InRandom;
  Result := Next;
end;

{ A RandomizeProc of its own: the seed it is given, counting its calls. }
procedure Recorded(NewSeed: UInt64);
begin
  Inc(Seeds);
  LastSeed := NewSeed;
end;

procedure Defaults;
begin
  WriteLn('assigned: ', Assigned(Random32Proc), ' ', Assigned(RandomizeProc));
  WriteLn('the defaults: ', @Random32Proc = @DefaultRandom32, ' ', @RandomizeProc = @DefaultRandomize);
  RandSeed := 42;
  WriteLn('Random(1000) from 42: ', Random(1000), ' -> ', RandSeed);
end;

{ Random and Random(N) through a Random32Proc of the program's. }
procedure OwnRandom32;
const
  Values: array[0..4] of UInt32 = ($80000000, $FFFFFFFF, 0, 12345, $40000001);
var
  I: Integer;
begin
  Random32Proc := Fixed32;
  RandSeed := 42;
  for I := Low(Values) to High(Values) do
  begin
    Next := Values[I];
    Calls := 0;
    Write(Next, ': ', Random(10), ' ', Random(100), ' ', Random(-10), ' ', Random(0), ' ', Random(MaxInt));
    WriteLn(' ', Random:0:10, ', calls ', Calls, ', RandSeed ', RandSeed);
  end;
  WriteLn('DefaultRandom32 still steps RandSeed: ', DefaultRandom32, ' -> ', RandSeed);
end;

{ Randomize through a RandomizeProc of the program's. }
procedure OwnRandomize;
var
  Before, After, Counter: Int64;
  Expected: UInt64;
begin
  RandomizeProc := Recorded;
  Next := 12345;
  Calls := 0;
  RandSeed := 99;
  QueryPerformanceCounter(Before);
  Randomize;
  QueryPerformanceCounter(After);
  WriteLn('RandomizeProc calls ', Seeds, ', Random32Proc calls ', Calls, ', RandSeed ', RandSeed);
  Expected := UInt32(Integer((UInt64(Next) * UInt64(MaxInt)) shr 32));
  WriteLn('Random(MaxInt) of ', Next, ': ', Expected);
  Counter := Int64(LastSeed xor (Expected shl 32));
  WriteLn('the seed is the counter with it in its high 32 bits: ', (Counter >= Before) and (Counter <= After));
  WriteLn('the counter read before Random32Proc: ', Counter <= InRandom);
end;

{ The defaults again. }
procedure Restored;
begin
  Random32Proc := DefaultRandom32;
  RandomizeProc := DefaultRandomize;
  RandSeed := 42;
  WriteLn('Random(1000) from 42: ', Random(1000), ' -> ', RandSeed);
  RandSeed := 7;
  Randomize;
  WriteLn('Randomize changes RandSeed: ', RandSeed <> 7);
end;

begin
  Defaults;
  OwnRandom32;
  OwnRandomize;
  Restored;
end.

(* Output:
assigned: TRUE TRUE
the defaults: TRUE TRUE
Random(1000) from 42: 317 -> 1365616851
2147483648: 5 50 2147483643 0 1073741823 0.5000000000, calls 6, RandSeed 42
4294967295: 9 99 -11 0 2147483646 0.9999999998, calls 6, RandSeed 42
0: 0 0 0 0 0 0.0000000000, calls 6, RandSeed 42
12345: 0 0 12344 0 6172 0.0000028743, calls 6, RandSeed 42
1073741825: 2 25 1073741822 0 536870912 0.2500000002, calls 6, RandSeed 42
DefaultRandom32 still steps RandSeed: 1365616851 -> 1365616851
RandomizeProc calls 1, Random32Proc calls 1, RandSeed 99
Random(MaxInt) of 12345: 6172
the seed is the counter with it in its high 32 bits: TRUE
the counter read before Random32Proc: TRUE
Random(1000) from 42: 317 -> 1365616851
Randomize changes RandSeed: TRUE
*)

# Getting Started with Native Pascal

Native Pascal is Delphi compiled to native executables and dynamic libraries for Windows (`win-x64`, `win-arm64` preview, `win-x86`), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), and Linux (`linux-x64`, `linux-arm64`) by the Native Compiler Platform. Its compiler, `npas`, takes Delphi source files (programs and units) and writes native binaries that need no Delphi run-time packages, no .NET, and (on Windows) no C runtime. If you know Delphi, almost everything here is what you expect: Native Pascal is Delphi 13's language (plus approved extensions such as multi-file partial classes), and a program means what it means in Delphi or is refused with a message saying what is not supported yet.

This tutorial goes from Hello, World to a program with classes, interfaces, generics, anonymous methods and files, one small program at a time. Each program is complete: save it, build it with `npas`, and run it. The output shown after each one is what it printed.

Two companion documents go further: the [npas User Manual](NPAS-User-Manual.md) describes the compiler (setting it up, its options, units and include files, messages and exit codes), and the [Native Pascal Language Reference](Native-Pascal-Language-Reference.md) gives the rules wherever Native Pascal differs from Delphi.

> **Targets and verification.** The commands below use Windows x64 (`win-x64`); pass `--platform <win-x64|win-arm64|win-x86|macos-arm64|macos-x64|macos-universal|linux-x64|linux-arm64>` to build for another target, and branch in Pascal source with `{$IFDEF MSWINDOWS}` / `{$IFDEF WIN64}` / `{$IFDEF WIN32}` / `{$IFDEF MACOS}` / `{$IFDEF LINUX}` / `{$IFDEF POSIX}` / `{$IFDEF CPUX64}` / `{$IFDEF CPUARM64}` / `{$IFDEF CPU386}` (see the [Language Reference](Native-Pascal-Language-Reference.md#14-compiler-directives-and-conditional-symbols)). When `npas` meets something it cannot compile yet, it says so with error `NP0001` instead of guessing; [section 16](#16-when-npas-says-no) shows what that looks like. The repository's checks build and run every program in this tutorial (`tests\PascalExecution`).

## Contents

1. [Before you begin](#1-before-you-begin)
2. [Hello, World](#2-hello-world)
3. [Variables, types and expressions](#3-variables-types-and-expressions)
4. [Control flow](#4-control-flow)
5. [Procedures and functions](#5-procedures-and-functions)
6. [Strings](#6-strings)
7. [Arrays](#7-arrays)
8. [Records, enumerations and sets](#8-records-enumerations-and-sets)
9. [Classes](#9-classes)
10. [Exceptions](#10-exceptions)
11. [Units](#11-units)
12. [Interfaces](#12-interfaces)
13. [Generics and collections](#13-generics-and-collections)
14. [Anonymous methods](#14-anonymous-methods)
15. [Files](#15-files)
16. [When npas says no](#16-when-npas-says-no)
17. [Where to go next](#17-where-to-go-next)

---

## 1. Before you begin

You need `npas.exe` and the LLVM toolchain it uses. The [User Manual's section 3](NPAS-User-Manual.md#3-setting-up) says how to get both: clone the repository, run `tools/fetch-toolchains.sh`, and build `npas` with `dotnet build`. Then put the folder of `npas.exe` on your `PATH`, or call it by its full path.

Any editor will do. Save each program of this tutorial in a folder of its own, under the name its first line gives, with the extension `.dpr`: `program Hello;` is `Hello.dpr`.

## 2. Hello, World

```pascal
program Hello;
begin
  WriteLn('Hello, World!');
end.
```

```text
Hello, World!
```

Build it and run it:

```bash
npas Hello.dpr
Hello.exe
```

`npas` writes `Hello.exe` beside `Hello.dpr` and prints nothing when the build succeeds. The executable imports only from `kernel32.dll`. There is no `{$APPTYPE CONSOLE}` to remember: every program `npas` builds is a console program.

By default `npas` optimizes (`-O2`); `-O0` builds faster and keeps the code as written, which helps with a debugger. The User Manual lists the other options.

## 3. Variables, types and expressions

Variables are declared before the block that uses them, or inline among the statements with `var`, as Delphi 10.3 and later allow. The types are Delphi's on Win64: `Integer` is 32 bits, `Int64` and `NativeInt` 64, `Double` and `Extended` are both 64-bit reals, `Char` is a UTF-16 code unit and `string` is Unicode.

```pascal
program Basics;
const
  Pi2 = 2 * Pi;
var
  Count: Integer;
  Big: Int64;
  Ratio: Double;
  Done: Boolean;
  Letter: Char;
  Name: string;
begin
  Count := 7;
  Big := Int64(Count) * 1000000000;
  Ratio := Count / 2;
  Done := Count > 5;
  Letter := 'Ω';
  Name := 'Native Pascal';
  WriteLn(Count, ' ', Big, ' ', Ratio:0:2, ' ', Done, ' ', Letter, ' ', Name);
  WriteLn(Count div 2, ' ', Count mod 2, ' ', Round(Ratio), ' ', Trunc(Pi2 * 100));
  WriteLn('[', Count:5, '] [', Ratio:8:3, '] [', Name:15, ']');
  var Total := Count + 3;
  WriteLn('Total: ', Total, ', SizeOf(Total) = ', SizeOf(Total));
  WriteLn(High(Integer), ' ', Low(ShortInt), ' ', Ord('A'), ' ', Chr(66));
end.
```

```text
7 7000000000 3.50 TRUE Ω Native Pascal
3 1 4 628
[    7] [   3.500] [  Native Pascal]
Total: 10, SizeOf(Total) = 4
2147483647 -128 65 B
```

`Write` and `WriteLn` take a width after a colon, and a real takes its decimals after a second one. `Round` rounds half to even, as Delphi's does: `Round(3.5)` is 4 and `Round(2.5)` is 2. The console is written as UTF-8, so `Ω` comes out as it is.

## 4. Control flow

```pascal
program ControlFlow;
const
  Colours: array[0..2] of string = ('red', 'green', 'blue');
var
  I, Sum: Integer;
  Grade: Char;
  Word: string;
begin
  Sum := 0;
  for I := 1 to 10 do
    if Odd(I) then
      Inc(Sum, I);
  WriteLn('Sum of odd numbers to 10: ', Sum);

  for I := 3 downto 1 do
    Write(I, ' ');
  WriteLn('lift-off');

  I := 1;
  while I < 1000 do
    I := I * 3;
  WriteLn('First power of 3 past 1000: ', I);

  repeat
    Dec(I, 500);
  until I < 0;
  WriteLn('Then: ', I);

  for Grade in ['A', 'C', 'F'] do
    case Grade of
      'A', 'B': WriteLn(Grade, ': good');
      'C'..'E': WriteLn(Grade, ': fair');
    else
      WriteLn(Grade, ': failed');
    end;

  for Word in Colours do
    case Word of
      'red': WriteLn('stop');
      'green': WriteLn('go');
    else
      WriteLn(Word, '?');
    end;

  WriteLn(if Sum > 20 then 'large' else 'small');
end.
```

```text
Sum of odd numbers to 10: 25
3 2 1 lift-off
First power of 3 past 1000: 2187
Then: -313
A: good
C: fair
F: failed
stop
go
blue?
large
```

Two things here are newer than most Delphi tutorials: the conditional expression `if … then … else` (Delphi 13), and `case` over strings, which is a Native Pascal extension: Delphi's `case` takes ordinal selectors only ([Language Reference, section 13](Native-Pascal-Language-Reference.md#13-extensions)).

## 5. Procedures and functions

```pascal
program Routines;

procedure Greet(const Name: string; Times: Integer = 1);
var
  I: Integer;
begin
  for I := 1 to Times do
    WriteLn('Hello, ', Name);
end;

function Square(X: Integer): Integer; overload;
begin
  Result := X * X;
end;

function Square(X: Double): Double; overload;
begin
  Result := X * X;
end;

procedure Swap(var A, B: Integer);
var
  T: Integer;
begin
  T := A;
  A := B;
  B := T;
end;

procedure Divide(A, B: Integer; out Quotient, Remainder: Integer);
begin
  Quotient := A div B;
  Remainder := A mod B;
end;

function Factorial(N: Integer): Int64;

  function Step(K: Integer; Acc: Int64): Int64;
  begin
    if K <= 1 then
      Exit(Acc);
    Result := Step(K - 1, Acc * K);
  end;

begin
  Result := Step(N, 1);
end;

var
  X, Y, Q, R: Integer;
begin
  Greet('World');
  Greet('again', 2);
  WriteLn(Square(12), ' ', Square(1.5):0:2);
  X := 1;
  Y := 2;
  Swap(X, Y);
  WriteLn(X, ' ', Y);
  Divide(17, 5, Q, R);
  WriteLn(Q, ' remainder ', R);
  WriteLn(Factorial(20));
end.
```

```text
Hello, World
Hello, again
Hello, again
144 2.25
2 1
3 remainder 2
2432902008176640000
```

A `const` parameter is passed without a copy and cannot be changed; `var` and `out` pass the variable itself. `Exit(Value)` sets the result and leaves. A nested routine like `Step` may use its outer routine's parameters and variables.

## 6. Strings

`string` is counted and copied on write: assigning one string to another copies a reference, and changing a character makes the string your own first. `SysUtils` has the string routines Delphi programs use.

```pascal
program Strings;
uses
  SysUtils;
var
  S, T: string;
  Parts: TArray<string>;
  C: Char;
  Vowels: Integer;
begin
  S := 'Native Pascal';
  T := S;
  T[1] := 'n';
  WriteLn(S, ' / ', T);
  WriteLn(Length(S), ' ', Pos('Pascal', S), ' ', Copy(S, 1, 6), ' ', UpperCase(S));
  WriteLn(StringReplace(S, 'a', '4', [rfReplaceAll]));
  WriteLn(Format('%s has %d characters, %.1f%% of them vowels', [S, Length(S), 5 / Length(S) * 100]));
  WriteLn(IntToStr(42) + '!', ' ', StrToInt('-17') * 2, ' ', FloatToStr(0.1 + 0.2));
  Parts := 'one,two,three'.Split([',']);
  WriteLn(Length(Parts), ' parts, the last ', Parts[High(Parts)].ToUpper);
  Vowels := 0;
  for C in S.ToLower do
    if Pos(C, 'aeiou') > 0 then
      Inc(Vowels);
  WriteLn(Vowels, ' vowels; trimmed: [', Trim('   spaced   '), ']');
  WriteLn(S.StartsWith('Native'), ' ', S.Contains('cal'), ' ', S.IndexOf('P'), ' ', QuotedStr(S));
end.
```

```text
Native Pascal / native Pascal
13 8 Native NATIVE PASCAL
N4tive P4sc4l
Native Pascal has 13 characters, 38.5% of them vowels
42! -34 0.3
3 parts, the last THREE
5 vowels; trimmed: [spaced]
TRUE TRUE 7 'Native Pascal'
```

Strings are indexed from 1, as in Delphi; the helper methods (`S.IndexOf`, `S.Split`) count from 0, as Delphi's do. `FloatToStr` writes at most 15 significant digits, as Delphi's does, so `0.1 + 0.2` is `0.3`. `AnsiString`, `UTF8String` and `ShortString` are there too, each in its own code page.

## 7. Arrays

```pascal
program Arrays;
uses
  SysUtils;

function Sum(const Values: array of Integer): Integer;
var
  V: Integer;
begin
  Result := 0;
  for V in Values do
    Inc(Result, V);
end;

var
  Days: array[1..7] of string = ('Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun');
  Grid: array[0..2, 0..2] of Integer;
  Primes: TArray<Integer>;
  Squares: array of Integer;
  I, J: Integer;
begin
  WriteLn(Days[1], '..', Days[High(Days)], ', ', Length(Days), ' days');
  for I := 0 to 2 do
    for J := 0 to 2 do
      Grid[I, J] := I * 3 + J;
  WriteLn('Centre ', Grid[1, 1], ', corner ', Grid[2, 2]);

  Primes := [2, 3, 5, 7];
  Primes := Primes + [11, 13];
  Insert(1, Primes, 0);
  WriteLn(Length(Primes), ' numbers, sum ', Sum(Primes));

  SetLength(Squares, 5);
  for I := 0 to High(Squares) do
    Squares[I] := I * I;
  WriteLn(Sum(Squares), ' ', Sum([10, 20, 30]), ' ', Sum(Copy(Squares, 1, 2)));
  Delete(Squares, 0, 3);
  for I in Squares do
    Write(' ', I);
  WriteLn;
end.
```

```text
Mon..Sun, 7 days
Centre 4, corner 8
7 numbers, sum 42
30 60 5
 9 16
```

A dynamic array (`array of Integer`, `TArray<Integer>`) is counted like a string and starts at 0. A static array has the bounds it declares. An open array parameter (`array of Integer`) takes either, or a list in brackets.

## 8. Records, enumerations and sets

```pascal
program RecordsAndSets;
uses
  SysUtils;

type
  TSuit = (Clubs, Diamonds, Hearts, Spades);
  TSuits = set of TSuit;

  TPoint = record
    X, Y: Integer;
    constructor Create(AX, AY: Integer);
    function Distance(const Other: TPoint): Double;
    class operator Add(const A, B: TPoint): TPoint;
    function ToString: string;
  end;

constructor TPoint.Create(AX, AY: Integer);
begin
  X := AX;
  Y := AY;
end;

function TPoint.Distance(const Other: TPoint): Double;
begin
  Result := Sqrt(Sqr(X - Other.X) + Sqr(Y - Other.Y));
end;

class operator TPoint.Add(const A, B: TPoint): TPoint;
begin
  Result := TPoint.Create(A.X + B.X, A.Y + B.Y);
end;

function TPoint.ToString: string;
begin
  Result := Format('(%d, %d)', [X, Y]);
end;

const
  Red = [Diamonds, Hearts];
var
  A, B: TPoint;
  Suit: TSuit;
  Hand: TSuits;
begin
  A := TPoint.Create(1, 2);
  B := TPoint.Create(4, 6);
  WriteLn(A.ToString, ' + ', B.ToString, ' = ', (A + B).ToString, ', distance ', A.Distance(B):0:1);
  B := A;
  B.X := 100;
  WriteLn('A is still ', A.ToString);

  Hand := [Clubs, Hearts];
  Include(Hand, Spades);
  for Suit := Low(TSuit) to High(TSuit) do
    WriteLn(Ord(Suit), ' ', Suit in Hand, ' ', Suit in Red);
  WriteLn(Hand * Red = [Hearts], ' ', Succ(Clubs) = Diamonds);
end.
```

```text
(1, 2) + (4, 6) = (5, 8), distance 5.0
A is still (1, 2)
0 TRUE FALSE
1 FALSE TRUE
2 TRUE TRUE
3 TRUE FALSE
TRUE TRUE
```

A record is a value: assigning one copies it, as `B := A` shows. Records may have methods, constructors and operators. A set holds up to 256 members of an ordinal type.

## 9. Classes

Classes are Delphi's: an object is made with a constructor and freed with `Free`. Nothing frees an object for you, so the usual pattern, as in Delphi, is to free it in the `finally` part of a `try` statement.

```pascal
program Shapes;
uses
  SysUtils;

type
  TShape = class
  private
    FName: string;
  public
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Area: Double; virtual; abstract;
    function Describe: string;
    property Name: string read FName;
  end;

  TCircle = class(TShape)
  private
    FRadius: Double;
  public
    constructor Create(ARadius: Double);
    function Area: Double; override;
  end;

  TRectangle = class(TShape)
  private
    FWidth, FHeight: Double;
  public
    constructor Create(AWidth, AHeight: Double);
    function Area: Double; override;
  end;

constructor TShape.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TShape.Destroy;
begin
  WriteLn('freeing ', FName);
  inherited;
end;

function TShape.Describe: string;
begin
  Result := Format('%s of area %.2f', [Name, Area]);
end;

constructor TCircle.Create(ARadius: Double);
begin
  inherited Create('circle');
  FRadius := ARadius;
end;

function TCircle.Area: Double;
begin
  Result := Pi * FRadius * FRadius;
end;

constructor TRectangle.Create(AWidth, AHeight: Double);
begin
  inherited Create('rectangle');
  FWidth := AWidth;
  FHeight := AHeight;
end;

function TRectangle.Area: Double;
begin
  Result := FWidth * FHeight;
end;

var
  Shapes: array of TShape;
  Shape: TShape;
begin
  Shapes := [TCircle.Create(1), TRectangle.Create(2, 3)];
  try
    for Shape in Shapes do
    begin
      WriteLn(Shape.Describe);
      if Shape is TCircle then
        WriteLn('  a ', Shape.ClassName, ' of radius ', TCircle(Shape).FRadius:0:1);
    end;
  finally
    for Shape in Shapes do
      Shape.Free;
  end;
end.
```

```text
circle of area 3.14
  a TCircle of radius 1.0
rectangle of area 6.00
freeing circle
freeing rectangle
```

Virtual and abstract methods, `inherited`, properties, `is` and `as`, class references and class methods all work as in Delphi. `TObject.Free` calls the destructor of a non-nil object; `FreeAndNil` (in `SysUtils`) also sets the variable to nil.

## 10. Exceptions

```pascal
program Errors;
uses
  SysUtils;

type
  EOverdrawn = class(Exception);

procedure Withdraw(var Balance: Integer; Amount: Integer);
begin
  if Amount <= 0 then
    raise EArgumentException.CreateFmt('Invalid amount %d', [Amount]);
  if Amount > Balance then
    raise EOverdrawn.Create('Not enough money');
  Dec(Balance, Amount);
end;

var
  Balance: Integer;
begin
  Balance := 100;
  try
    Withdraw(Balance, 30);
    Withdraw(Balance, 500);
    WriteLn('not reached');
  except
    on E: EOverdrawn do
      WriteLn('Overdrawn: ', E.Message, '; balance ', Balance);
  end;

  try
    try
      Withdraw(Balance, -5);
    finally
      WriteLn('finally runs either way');
    end;
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;

  try
    WriteLn(StrToInt('12x'));
  except
    on E: EConvertError do
      WriteLn(E.Message);
  end;

  try
    Balance := Balance div (Balance - Balance);
  except
    on E: EDivByZero do
      WriteLn(E.ClassName);
  end;
end.
```

```text
Overdrawn: Not enough money; balance 70
finally runs either way
EArgumentException: Invalid amount -5
'12x' is not a valid integer value
EDivByZero
```

An exception class derives from `Exception` (in `SysUtils`), and `raise` hands the object to the nearest handler, which frees it when it is done. Without `SysUtils`, an exception that nothing handles ends the program with `Runtime error 217`, as in Delphi; with it, the program writes the exception's class and message (`Exception EOverdrawn: Not enough money.`) and its exit code is 1. Errors the processor or the platform detects, such as a division by zero, an access through nil or an index outside a dynamic array, arrive as `SysUtils`' exception classes (`EDivByZero`, `EAccessViolation`, `ERangeError`).

## 11. Units

A unit keeps declarations apart from the programs that use them: its `interface` part says what others see, its `implementation` part how it works. Save this one as `Geometry.pas` beside the program:

```pascal
unit Geometry;

interface

type
  TVector = record
    X, Y: Double;
  end;

function Vector(X, Y: Double): TVector;
function Length(const V: TVector): Double;

var
  Created: Integer;

implementation

function Vector(X, Y: Double): TVector;
begin
  Result.X := X;
  Result.Y := Y;
  Inc(Created);
end;

function Length(const V: TVector): Double;
begin
  Result := Sqrt(V.X * V.X + V.Y * V.Y);
end;

initialization
  WriteLn('Geometry is ready');

finalization
  WriteLn('Geometry made ', Created, ' vectors');

end.
```

```pascal
program UsesGeometry;
uses
  Geometry;
var
  V: TVector;
begin
  V := Vector(3, 4);
  WriteLn('Length ', Geometry.Length(V):0:1);
  WriteLn(System.Length('four'), ' letters');
  V := Vector(0, 0);
end.
```

```text
Geometry is ready
Length 5.0
4 letters
Geometry made 2 vectors
```

`npas UsesGeometry.dpr` finds `Geometry.pas` in the program's folder; `-U` names other folders to search (the User Manual's section 5). A unit's `initialization` part runs before the program's block, and its `finalization` part after it, in the reverse order of the units. Where two units declare one name, the one named last in the `uses` clause wins, and a unit's name before a dot picks one: `Geometry.Length` is the unit's function, `System.Length` the built-in one.

## 12. Interfaces

An interface variable counts the object it refers to, as in Delphi: when the last reference goes away, the object frees itself. `TInterfacedObject` implements the counting.

```pascal
program Greeters;
uses
  SysUtils;

type
  IGreeter = interface
    ['{6A2D7E10-2B3C-4D5E-8F90-A1B2C3D4E5F6}']
    function Greet(const Name: string): string;
  end;

  TPolite = class(TInterfacedObject, IGreeter)
  public
    destructor Destroy; override;
    function Greet(const Name: string): string;
  end;

  TCasual = class(TInterfacedObject, IGreeter)
    function Greet(const Name: string): string;
  end;

destructor TPolite.Destroy;
begin
  WriteLn('TPolite freed');
  inherited;
end;

function TPolite.Greet(const Name: string): string;
begin
  Result := 'Good morning, ' + Name + '.';
end;

function TCasual.Greet(const Name: string): string;
begin
  Result := 'Hi ' + Name + '!';
end;

procedure Welcome(const Greeter: IGreeter);
begin
  WriteLn(Greeter.Greet('Ada'));
end;

var
  G: IGreeter;
begin
  G := TPolite.Create;
  Welcome(G);
  G := TCasual.Create;
  Welcome(G);
  WriteLn(Supports(G, IGreeter), ' ', G is TCasual);
  G := nil;
  WriteLn('done');
end.
```

```text
Good morning, Ada.
TPolite freed
Hi Ada!
TRUE TRUE
done
```

Assigning a new object to `G` released the `TPolite`, which freed itself. Mix interfaces and plain object references to one object with care, as in Delphi: an object that interfaces count is freed by its count, not by `Free`. `[Weak]` and `[Unsafe]` references work as Delphi's do.

## 13. Generics and collections

`System.Generics.Collections` has Delphi's `TList<T>`, `TObjectList<T>`, `TDictionary<TKey, TValue>`, `TStack<T>` and `TQueue<T>`. Generic types and methods of your own work as in Delphi. Native Pascal also allows generic routines outside classes, as C# does; Delphi does not.

```pascal
program Collections;
uses
  SysUtils, System.Generics.Collections, System.Generics.Defaults;

type
  TPair<TKey, TValue> = record
    Key: TKey;
    Value: TValue;
  end;

function Largest<T>(const Items: array of T): T;
var
  Comparer: IComparer<T>;
  Item: T;
begin
  Comparer := TComparer<T>.Default;
  Result := Items[0];
  for Item in Items do
    if Comparer.Compare(Item, Result) > 0 then
      Result := Item;
end;

var
  Numbers: TList<Integer>;
  Counts: TDictionary<string, Integer>;
  Word: string;
  Count: Integer;
  Pair: TPair<string, Integer>;
begin
  Numbers := TList<Integer>.Create;
  try
    Numbers.AddRange([5, 3, 9, 1]);
    Numbers.Sort;
    Write('Sorted:');
    for Count in Numbers do
      Write(' ', Count);
    WriteLn('; ', Numbers.Count, ' numbers, 9 at ', Numbers.IndexOf(9));
  finally
    Numbers.Free;
  end;

  Counts := TDictionary<string, Integer>.Create;
  try
    for Word in 'the cat and the hat and the bat'.Split([' ']) do
      if Counts.TryGetValue(Word, Count) then
        Counts[Word] := Count + 1
      else
        Counts.Add(Word, 1);
    WriteLn('"the" ', Counts['the'], ' times, "and" ', Counts['and'], ', ', Counts.Count, ' words');
    WriteLn(Counts.ContainsKey('dog'));
  finally
    Counts.Free;
  end;

  WriteLn(Largest<Integer>([4, 17, 8]), ' ', Largest<string>(['pear', 'apple', 'plum']));
  Pair.Key := 'answer';
  Pair.Value := 42;
  WriteLn(Pair.Key, ' = ', Pair.Value);
end.
```

```text
Sorted: 1 3 5 9; 4 numbers, 9 at 3
"the" 3 times, "and" 2, 5 words
FALSE
17 plum
answer = 42
```

Generics are specialized when the program is compiled: `TList<Integer>` and `TList<string>` are two classes, each with code of its own, as in Delphi. A `TDictionary` here gives its keys in the order they were added, where Delphi's order follows the hashes; a program should not depend on either.

## 14. Anonymous methods

```pascal
program Closures;
uses
  SysUtils;

function MakeCounter(Start: Integer): TFunc<Integer>;
var
  Count: Integer;
begin
  Count := Start;
  Result :=
    function: Integer
    begin
      Inc(Count);
      Result := Count;
    end;
end;

procedure Repeat3(const Action: TProc<Integer>);
var
  I: Integer;
begin
  for I := 1 to 3 do
    Action(I);
end;

function Apply(const F: TFunc<Integer, Integer>; X: Integer): Integer;
begin
  Result := F(X);
end;

var
  Next, Other: TFunc<Integer>;
  Total: Integer;
begin
  Next := MakeCounter(10);
  Other := MakeCounter(100);
  WriteLn(Next(), ' ', Next(), ' ', Other(), ' ', Next());

  Total := 0;
  Repeat3(procedure(N: Integer) begin Inc(Total, N * N); end);
  WriteLn('Sum of squares: ', Total);

  WriteLn(Apply(function(X: Integer): Integer begin Result := X * 2 + 1; end, 20));
end.
```

```text
11 12 101 13
Sum of squares: 14
41
```

An anonymous method keeps the variables it uses alive: each counter has its own `Count`, which lives on after `MakeCounter` returns. `TFunc<…>` and `TProc<…>` are `SysUtils`' method reference types; `reference to function …` declares your own.

## 15. Files

Text files are Delphi's: `AssignFile`, `Rewrite` to create, `Append` to add, `Reset` to read, `CloseFile`. `Read` and `ReadLn` read numbers and strings from a file or, without one, from the console.

```pascal
program Notes;
uses
  SysUtils;
var
  F: TextFile;
  Name, Line: string;
  Number, Sum: Integer;
begin
  Name := ChangeFileExt(ParamStr(0), '.txt');
  AssignFile(F, Name);
  Rewrite(F);
  WriteLn(F, 'Numbers:');
  WriteLn(F, 10, ' ', 20, ' ', 30);
  CloseFile(F);
  Append(F);
  WriteLn(F, 40);
  CloseFile(F);

  Reset(F);
  ReadLn(F, Line);
  Sum := 0;
  while not Eof(F) do
  begin
    Read(F, Number);
    Inc(Sum, Number);
    if Eoln(F) then
      ReadLn(F);
  end;
  CloseFile(F);
  WriteLn(Line, ' sum ', Sum);
  Erase(F);

  try
    Reset(F);
  except
    on E: EInOutError do
      WriteLn('Error ', E.ErrorCode, ': ', E.Message);
  end;
  {$I-}
  Reset(F);
  {$I+}
  WriteLn('IOResult ', IOResult);
end.
```

```text
Numbers: sum 100
Error 2: File not found
IOResult 2
```

A text file is written in Windows' ANSI code page unless `AssignFile` is given another (`AssignFile(F, Name, CP_UTF8)`), as in Delphi; the console is UTF-8. Under `{$I+}`, the default, a failing file routine raises `EInOutError` where the program uses `SysUtils`; under `{$I-}` it leaves its code in `IOResult`. Typed files (`file of TRecord`) and untyped files with `BlockRead` and `BlockWrite` work too. For streams and whole files at once, `System.Classes` has `TFileStream` and `TStringList.LoadFromFile`.

## 16. When npas says no

Native Pascal compiles a construct exactly as Delphi does, or refuses it; it never compiles something approximately. A construct it does not support yet is error `NP0001`, at each place the program uses it:

```pascal
program Partial;
var
  P, Q: Pointer;
begin
  P := Ptr($1000);
  Q := Ptr($2000);
  WriteLn(P = Q);
end.
```

```text
Partial.dpr(5,8): error NP0001: Native Pascal does not lower the System routine Ptr yet
Partial.dpr(6,8): error NP0001: Native Pascal does not lower the System routine Ptr yet
```

The program is not built. Write the code another way or wait for the construct's task. A Delphi error in your program is reported with Delphi's code and message, such as `E2003 Undeclared identifier`, and the [User Manual's section 6](NPAS-User-Manual.md#6-messages-and-exit-codes) explains the messages and exit codes. The [Language Reference, section 12](Native-Pascal-Language-Reference.md#12-refused-constructs) lists what is refused today.

## 17. Where to go next

- The [Native Pascal Language Reference](Native-Pascal-Language-Reference.md): every difference from Delphi, what the run-time library provides, and what is refused.
- The [npas User Manual](NPAS-User-Manual.md): the compiler's options, units and include files, messages and exit codes.
- [Native Pascal: the Dialect](Native-Pascal-Dialect.md): the decisions behind the language, and the extensions.
- The programs of `tests\PascalExecution\programs`: each feature the compiler supports, in a program with its output.

program TypedConstantData;

{ Typed constants and initialized variables of static arrays of numbers, Booleans and characters, which the image holds as
  its data, nothing copying them at the start (TO-DO-PAS "Native Pascal: Typed Constants of Numbers as Read-Only Data"),
  among its writable data as dcc64 37.0 places them: read from the program and from its unit, which is built as a .nlib too;
  written where dcc64 allows it, a typed constant under J+ by its own unit's routine and by the program, an initialized
  variable, and a typed constant under J- through a pointer, which dcc64's program writes as it writes a variable; two of
  the same bytes at two addresses, at -O2 too; a local typed constant under J+ counting the calls of its routine. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, TypedConstantDataUnit;

const
  Same1: array[0..3] of Integer = (7, 7, 7, 7);
  Same2: array[0..3] of Integer = (7, 7, 7, 7);
  Flags: array[0..2] of Boolean = (True, False, True);
  Narrow: array[0..2] of AnsiChar = ('x', #0, #255);
  Fractions: array[0..1] of Single = (0.25, -1.5);
  Rows: array[0..1] of array[0..2] of SmallInt = ((-1, 0, 1), (-32768, 32767, 5));
{$J+}
  Writable: array[0..3] of Integer = (1, 2, 3, 4);
{$J-}

var
  Counts: array[0..2] of Integer = (10, 20, 30);

function Calls: Integer;
{$J+}
const
  Count: array[0..0] of Integer = (0);
{$J-}
begin
  Inc(Count[0]);
  Result := Count[0];
end;

procedure Twice(var X: Integer);
begin
  X := X * 2;
end;

var
  P: PInteger;
begin
  try
    WriteLn(SumPrimes, ' ', Primes[7], ' ', Scales[lvHigh]:0:2, ' ', Masks[1, 3], ' ', Letters[1], Letters[5], ' ', Weights[2]);
    WriteLn(Hidden(0), ' ', Hidden(1), ' ', Hidden(2), ' ', Hidden(3));
    WriteLn(Flags[0], ' ', Flags[1], ' ', Ord(Narrow[0]), ' ', Ord(Narrow[2]), ' ', Fractions[1]:0:2, ' ', Rows[1, 0], ' ', Rows[1][1]);
    WriteLn(@Same1 = @Same2, ' ', @Same1 = @Same1, ' ', PrimesAddress = @Primes, ' ', Same1[0] + Same2[3]);
    Writable[0] := 50;
    Inc(Writable[1]);
    Twice(Writable[2]);
    WriteLn(Writable[0], ' ', Writable[1], ' ', Writable[2], ' ', Writable[3]);
    Hit(1);
    Hit(1);
    Hits[2] := 9;
    Inc(Hits[0], 4);
    WriteLn(Hits[0], ' ', Hits[1], ' ', Hits[2]);
    Counts[2] := Counts[0] + Counts[1];
    Weights[1] := 1;
    Twice(Counts[0]);
    WriteLn(Counts[0], ' ', Counts[2], ' ', Weights[1], ' ', Weights[3]);
    P := @Primes[0];
    P^ := 23;
    PInteger(@Same1[1])^ := 8;
    PDouble(@Scales[lvLow])^ := -4;
    WriteLn(Primes[0], ' ', SumPrimes, ' ', Same1[1], ' ', Same2[1], ' ', Scales[lvLow]:0:2);
    WriteLn(Calls, ' ', Calls, ' ', Calls);
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end.
(* Output:
77 19 2.50 128 Da 200
9223372036854775807 -9223372036854775808 -1 0
TRUE FALSE 120 255 -1.50 -32768 32767
FALSE TRUE TRUE 14
50 3 6 4
4 2 9
20 30 1 300
23 98 8 7 -4.00
1 2 3
*)

(* Libraries: TypedConstantDataUnit *)

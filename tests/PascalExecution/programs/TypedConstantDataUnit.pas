unit TypedConstantDataUnit;

{ TypedConstantData's unit: typed constants of its interface and of its implementation, one writable under J+, and an
  initialized variable, all arrays of numbers or characters, read and written by its routines and by the program. }

interface

type
  TLevel = (lvLow, lvMid, lvHigh);

const
  Primes: array[0..7] of Integer = (2, 3, 5, 7, 11, 13, 17, 19);
  Scales: array[TLevel] of Double = (0.5, 1.0, 2.5);
  Masks: array[0..1, 0..3] of Byte = (($01, $02, $04, $08), ($10, $20, $40, $80));
  Letters: array[1..5] of Char = 'Delta';
{$J+}
  Hits: array[0..2] of Integer = (0, 0, 0);
{$J-}

var
  Weights: array[1..3] of Word = (100, 200, 300);

function SumPrimes: Integer;
function Hidden(I: Integer): Int64;
procedure Hit(I: Integer);
function PrimesAddress: Pointer;

implementation

const
  Secret: array[0..3] of Int64 = (High(Int64), Low(Int64), -1, 0);

function SumPrimes: Integer;
var
  I: Integer;
begin
  Result := 0;
  for I := Low(Primes) to High(Primes) do Inc(Result, Primes[I]);
end;

function Hidden(I: Integer): Int64;
begin
  Result := Secret[I];
end;

procedure Hit(I: Integer);
begin
  Inc(Hits[I]);
end;

function PrimesAddress: Pointer;
begin
  Result := @Primes;
end;

end.

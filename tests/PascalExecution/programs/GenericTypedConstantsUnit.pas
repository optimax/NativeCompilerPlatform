unit GenericTypedConstantsUnit;
{ The generic types of GenericTypedConstants whose methods keep typed constants, each instance's own: a writable one, one of
  SizeOf(T), a record's, in a generic record's and a generic class's methods; and a routine that uses an instance the program
  uses too. Written for these checks. }

interface

type
  TPt = record
    X, Y: Integer;
  end;

  TCounter<T> = record
    V: T;
    function Count: Integer;
    function Sized: Integer;
    function Pair: Integer;
  end;

  TStore<T> = class
    class function Count: Integer;
  end;

function UnitCount: Integer;
function UnitStoreCount: Integer;

implementation

{$J+}
function TCounter<T>.Count: Integer;
const
  N: Integer = 10;
begin
  N := N + 1;
  Result := N;
end;

function TCounter<T>.Sized: Integer;
const
  K = SizeOf(T) * 2;
  TC: Integer = SizeOf(T);
  TK: Integer = K + 1;
begin
  TC := TC + 100;
  Result := TC * 1000 + TK;
end;

function TCounter<T>.Pair: Integer;
const
  R: TPt = (X: SizeOf(T); Y: 5);
begin
  R.X := R.X + 1;
  Result := R.X * 100 + R.Y;
end;

class function TStore<T>.Count: Integer;
const
  N: Integer = 50;
begin
  N := N + SizeOf(T);
  Result := N;
end;
{$J-}

function UnitCount: Integer;
var
  C: TCounter<Integer>;
begin
  Result := C.Count;
end;

function UnitStoreCount: Integer;
begin
  Result := TStore<Word>.Count;
end;

end.

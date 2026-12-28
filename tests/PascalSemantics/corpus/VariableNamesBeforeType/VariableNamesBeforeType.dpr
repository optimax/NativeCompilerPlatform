program VariableNamesBeforeType;

{$APPTYPE CONSOLE}

// A variable declaration's names declared before its type is read, as dcc64 37.0 declares them: a name of the type's is
// the variable there, E2007 at the type, the variables then of no type, a later declaration's type of that name too; the
// names read on after a forced dot alike (W: Nope.TMissing; I Integer; L: Integer); a record's fields not so.

type
  TR = record
    Byte: Byte;
    C: Byte;
  end;

var
  A, Word: Word;
  B: Word;
  W: Nope.TMissing;
  I Integer;
  L: Integer;

procedure P;
var
  Cardinal, D: Cardinal;
  W2: Nope.TMissing;
  I2 ShortInt;
  L2: ShortInt;
begin
  D := 'a';
  L2 := 'b';
end;

var
  K: Integer;

begin
  A := 'c';
  L := 'd';
  K := 'z';
end.

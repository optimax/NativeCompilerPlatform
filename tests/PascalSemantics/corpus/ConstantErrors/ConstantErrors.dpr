program ConstantErrors;
{ Constant expressions (TO-DO-PAS "Native Pascal: Types and Constant Expressions"): a variable, a typed constant and a
  function's call where a constant must be (E2026), a division by zero (E2098), an overflow beyond 64 bits (E2099),
  operands of incompatible kinds (E2008, as dcc64 37.0 reports them), an operator that does not take its operands (E2015), typed constants out of
  their types' ranges (W1012, as dcc64 37.0 warns of an integer's) or of other types (E2010), an array constant with too few elements (E2072), case labels
  that are no constants, and an error inside an expression reported once. Written for these checks. }

type
  TColor = (Red, Green, Blue);
  TDigit = 0..9;

var
  Count: Integer;

const
  Typed: Integer = 1;
  FromVariable = Count;
  FromTyped = Typed + 1;
  FromFunction = Random(10);
  Halved = 10 div 0;
  Quartered = 1 / 0;
  TooBig = High(Int64) + 1;
  Mixed = 1 + 'a';
  Logic = 'a' * 'b';
  Colors = Red + 1;
  Small: Byte = 256;
  Digit: TDigit = 10;
  Letter: Char = 'ab';
  Number: Integer = 'x';
  Three: array[0..2] of Integer = (1, 2);
  Once = Missing * (2 div 0);

procedure Pick(Selector: Integer);
begin
  case Selector of
    Typed: Count := 1;
    1..Count: Count := 2;
  end;
  Count := 5 mod 0;
end;

begin
  Pick(1);
end.

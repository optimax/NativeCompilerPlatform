program SuccPredConstantOverflow;

{ Succ and Pred of integer constants as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: Succ and Pred of Typed Constants
  Folded as dcc64"): computed in the type Succ gives, an Integer for a type narrower than a Cardinal, E2099 beyond it; a
  value beyond a narrower type is no error but an untyped constant, which W1012 warns of where it is assigned beyond a
  variable's type, a subrange's too, as dcc64 warns of B := 256. }

{$APPTYPE CONSOLE}

type
  TR = 1..10;

const
  A1 = Succ(Integer(2147483647));
  A2 = Pred(Cardinal(0));
  A3 = Succ(Int64(9223372036854775807));
  A4 = Pred(Integer(-2147483648));
  A5 = Succ(UInt64(18446744073709551615));
  A6 = Pred(UInt64(0));
  A7 = Succ(High(Cardinal));
  OK1 = Succ(Byte(255));
  OK2 = Pred(ShortInt(-128));
  OK3 = Succ(TR(10));
  OK4 = Pred(Word(0));

var
  B: Byte;
  S: ShortInt;
  R: TR;
  W: Word;
begin
  B := Succ(Byte(255));
  S := Pred(ShortInt(-128));
  R := Succ(TR(10));
  W := OK4;
  B := OK1;
  Writeln(B, S, R, W, OK2, OK3);
end.

program ConstantComparisons;

{$APPTYPE CONSOLE}

// W1021 and W1022 for a comparison of two integer constants as dcc64 37.0 warns them: each constant as a value of its
// type against the other, an untyped one of the least of ShortInt, Byte, SmallInt, Word, Integer and Cardinal that
// holds it, from 0 where it is 0 or more and of 2 bytes or more; W1023 as beside a value.

const
  K = 5;
  KI = Integer(5);
  KB = Byte(5);
  Always = Low(Integer) < 0;

type
  TThing = class
    procedure Check;
  end;

procedure Untyped;
begin
  WriteLn(1 > 2);
  WriteLn(K > 3);
  WriteLn(5 > 200);
  WriteLn(5 < 200);
  WriteLn(-1 < 100);
  WriteLn(-1 < 300);
  WriteLn(3000000000 > 5);
  WriteLn(-1 < 3000000000);
  WriteLn(MaxInt > 0);
  WriteLn(Low(Integer) <
    0);
end;

procedure Typed;
begin
  WriteLn(KI > 3);
  WriteLn(KB > 3);
  WriteLn(High(Byte) > 300);
  WriteLn(High(Byte) = 255);
  WriteLn(Byte(5) > 300);
  WriteLn(Byte(5) < 300);
  WriteLn(Low(Byte) >= 0);
  WriteLn(High(Integer) <= 2147483647);
  WriteLn(KB <= 255);
  WriteLn(KB >= 0);
  WriteLn(KB = 300);
  WriteLn(KB <> 300);
  WriteLn(SizeOf(Integer) = 4);
  WriteLn(Ord('a') > 0);
end;

procedure TThing.Check;
begin
  if Low(Integer) > 0 then
    WriteLn(Always);
end;

begin
  WriteLn(High(Byte) > 300, KB = 300);
  WriteLn(Always);
end.

program InstanceFieldsThroughType;
{$APPTYPE CONSOLE}
// dcc64 37.0's E2096 for an instance field named through its type, in SizeOf, High, Low and Length too (TO-DO-PAS "Native Pascal: E2096 and E2233 for Instance Fields and Properties Named Through Their Class").
type
  TRec = record
    X: Integer;
    A: array[1..5] of Byte;
    S: string[20];
  end;
  TFoo = class
    X: Int64;
    A: array[0..9] of Integer;
  end;
var
  I: Integer;
begin
  I := SizeOf(TRec.X);
  Writeln(I);
  I := SizeOf(TFoo.X);
  Writeln(I);
  I := High(TRec.A);
  Writeln(I);
  I := Length(TFoo.A);
  Writeln(I);
  I := SizeOf(TRec.S);
  Writeln(I);
  I := Low(TFoo.A);
  Writeln(I);
  I := High(TRec.S);
  Writeln(I);
end.

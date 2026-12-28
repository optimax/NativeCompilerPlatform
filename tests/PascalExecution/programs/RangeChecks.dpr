program RangeChecks;
{ $R+ (TO-DO-PAS "Native Pascal: Range and Overflow Checks"): a static array's index outside its bounds, in one
  dimension and in two, and an ordinal value assigned to a variable, passed to a value parameter or made a function's
  result (by Result and by Exit) where the target's type does not hold it (Byte, ShortInt, Cardinal, Integer from
  Int64, a subrange) raise ERangeError, as Delphi's do; values in range pass, and under $R- a value is truncated. }
{$R+}
uses
  SysUtils;

type
  TCase = reference to procedure;
  TDay = 1..31;

var
  A: array[1..3] of Integer;
  Grid: array[0..1, 0..2] of Byte;
  B: Byte;
  S: ShortInt;
  C: Cardinal;
  I, K: Integer;
  L: Int64;
  Day: TDay;

procedure Attempt(const What: string; const Run: TCase);
begin
  try
    Run;
  except
    on E: Exception do
      WriteLn(What, ': ', E.ClassName, ', ', E.Message);
  end;
end;

procedure TakeByte(Value: Byte);
begin
  WriteLn('byte ', Value);
end;

function AsByte(Value: Integer): Byte;
begin
  Result := Value;
end;

function ExitByte(Value: Integer): Byte;
begin
  Exit(Value);
end;

begin
  for I := 1 to 3 do
    A[I] := I * 10;
  I := 3;
  Attempt('A[3]', procedure begin WriteLn('A[3] = ', A[I]) end);
  I := 4;
  Attempt('A[4]', procedure begin WriteLn(A[I]) end);
  I := 0;
  Attempt('A[0]', procedure begin A[I] := 1 end);
  I := 1;
  K := 2;
  Attempt('Grid[1, 2]', procedure begin Grid[I, K] := 7; WriteLn('Grid[1, 2] = ', Grid[I, K]) end);
  K := 3;
  Attempt('Grid[1, 3]', procedure begin Grid[I, K] := 7 end);
  I := 255;
  Attempt('Byte := 255', procedure begin B := I; WriteLn('B = ', B) end);
  I := 256;
  Attempt('Byte := 256', procedure begin B := I end);
  I := -1;
  Attempt('Byte := -1', procedure begin B := I end);
  Attempt('Cardinal := -1', procedure begin C := I end);
  I := -129;
  Attempt('ShortInt := -129', procedure begin S := I end);
  I := 31;
  Attempt('TDay := 31', procedure begin Day := I; WriteLn('Day = ', Day) end);
  I := 32;
  Attempt('TDay := 32', procedure begin Day := I end);
  I := 0;
  Attempt('TDay := 0', procedure begin Day := I end);
  L := Int64(High(Integer)) + 1;
  Attempt('Integer := 2147483648', procedure begin K := L end);
  I := 300;
  Attempt('TakeByte(300)', procedure begin TakeByte(I) end);
  Attempt('AsByte(300)', procedure begin WriteLn(AsByte(I)) end);
  Attempt('ExitByte(300)', procedure begin WriteLn(ExitByte(I)) end);
  I := 200;
  Attempt('TakeByte(200)', procedure begin TakeByte(I) end);
{$R-}
  I := 300;
  B := I;
  WriteLn('unchecked Byte := 300: ', B);
{$R+}
  WriteLn('done');
end.
(* Output:
A[3] = 30
A[4]: ERangeError, Range check error
A[0]: ERangeError, Range check error
Grid[1, 2] = 7
Grid[1, 3]: ERangeError, Range check error
B = 255
Byte := 256: ERangeError, Range check error
Byte := -1: ERangeError, Range check error
Cardinal := -1: ERangeError, Range check error
ShortInt := -129: ERangeError, Range check error
Day = 31
TDay := 32: ERangeError, Range check error
TDay := 0: ERangeError, Range check error
Integer := 2147483648: ERangeError, Range check error
TakeByte(300): ERangeError, Range check error
AsByte(300): ERangeError, Range check error
ExitByte(300): ERangeError, Range check error
byte 200
unchecked Byte := 300: 44
done
*)

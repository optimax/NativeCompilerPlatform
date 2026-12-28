program ConstantIndexWarnings;

{ A constant index outside a static array's bounds, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: W1012 for a
  Constant Index Outside an Array's Bounds"): W1012 for an integer index type, directly, through a pointer and in each
  dimension; E1012 for an enumeration's, a character's or a Boolean's; nothing for a constant of the index type itself
  or within the bounds. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TWarm = Red..Green;
  TSmall = 1..3;
  TArr = array[TSmall] of Integer;
  PArr = ^TArr;

var
  A: TArr;
  P: PArr;
  Grid: array[0..1, 0..1] of Byte;
  Rows: array[0..1] of array[0..1] of Byte;
  Letters: array[0..1, 'a'..'b'] of Integer;
  ByColor: array[TColor] of Integer;
  ByWarm: array[TWarm] of Integer;
  ByChar: array['a'..'c'] of Integer;
  ByByte: array[Byte] of Integer;
  ByShort: array[ShortInt] of Byte;
  ByFlag: array[False..False] of Integer;
  I: Integer;

procedure Change(var X: Integer);
begin
  X := X + 1;
end;

begin
  P := @A;
  I := A[3];
  I := A[0];
  A[4] := I;
  Change(A[-1]);
  I := P^[5];
  I := P[0];
  I := A[Integer(0)];
  I := Grid[1, 2];
  I := Grid[2, 1];
  I := Rows[0][2];
  I := Rows[3, 0];
  I := ByByte[256];
  I := ByShort[200];
  I := ByChar['d'];
  I := ByFlag[True];
  I := ByWarm[Blue];
  I := Letters[0, 'c'];
  I := A[TSmall(5)];
  I := ByColor[TColor(3)];
  I := ByWarm[TWarm(2)];
  WriteLn(I);
end.

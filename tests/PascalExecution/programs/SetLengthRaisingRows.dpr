program SetLengthRaisingRows;
{ A SetLength of several dimensions whose row, resized in place, has an added element's Initialize raise (TO-DO-PAS
  "Native Pascal: A Raising SetLength's Row Resized in Place, Its Records Finalized as dcc64?", the user's answer (b) of
  2026-11-30; the Language Reference's section 3.4, item 2): the elements added before the raising one are finalized at
  the raise, as dcc64 37.0 finalizes them; the row keeps the elements it held before, each finalized once with the
  variable's array as the exception leaves, in its place among the rows; the raising element and those after it are
  never finalized. dcc64 finalizes the row's elements from an array it left as none a program may read, the raising one
  among them, and some not at all: ThreeRows Fin A1, A4, A2, A5, A3; ThreeRowsLater Fin A6, A1, A4, A5, A3; TwoOfTwo
  Fin A3, A4; Grown Fin A1, A3, A2, A4; ThreeDims Fin A3, A7, A4, A1, A5, A2, A6; PairRows Fin A7, A1, A2, A5, A6. Of one
  dimension (OneDim, OneDimFirstRaises, OneDimThenAgain, OneDimShrinkThenGrowRaises, OneDimPairs) the same rule holds
  (TO-DO-PAS "Native Pascal: A Raising SetLength of One Dimension, Its Old Records Finalized?", the user's answer (b)):
  where an array resized in place raises, the elements added before the raising one are finalized first, then the elements
  it held before, the variable left nil (so scope exit finalizes nothing and a later SetLength works cleanly), where dcc64
  37.0 finalizes only the added ones (Fin A3 alone in OneDim). The handlers in the multidimensional cases write nil over
  the variable (PPointer(@D)^ := nil) so that dcc64 does not end it again, where npas's variable is nil already. Init and
  Fin are the operators, with the record's serial number; the countdown RaiseAt names the Initialize that raises. Written
  for these checks; npas's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

var
  Serial: Integer;
  RaiseAt: Integer;

type
  TA = record
    X: Integer;
    class operator Initialize(out D: TA);
    class operator Finalize(var D: TA);
  end;

  TPair = array[0..1] of TA;
  TRow = array of TA;
  TPairRow = array of TPair;

class operator TA.Initialize(out D: TA);
begin
  Inc(Serial);
  D.X := Serial;
  Dec(RaiseAt);
  if RaiseAt = 0 then
  begin
    WriteLn('Init A', D.X, ' raises');
    raise Exception.Create('boomA');
  end;
  WriteLn('Init A', D.X);
end;

class operator TA.Finalize(var D: TA);
begin
  WriteLn('Fin A', D.X);
end;

procedure ThreeRows;
var
  D: array of TRow;
begin
  WriteLn('-- 3 rows of 1, to 3 by 2, the second row''s new one raising');
  Serial := 0;
  RaiseAt := 0;
  SetLength(D, 3, 1);
  RaiseAt := 2;
  try
    SetLength(D, 3, 2);
  except
    on E: Exception do
    begin
      WriteLn('caught ', E.Message);
      PPointer(@D)^ := nil;
    end;
  end;
  WriteLn('end of ThreeRows');
end;

procedure ThreeRowsLater;
var
  D: array of TRow;
begin
  WriteLn('-- 3 rows of 1, to 3 by 3, the second row''s second new one raising');
  Serial := 0;
  RaiseAt := 0;
  SetLength(D, 3, 1);
  RaiseAt := 4;
  try
    SetLength(D, 3, 3);
  except
    on E: Exception do
    begin
      WriteLn('caught ', E.Message);
      PPointer(@D)^ := nil;
    end;
  end;
  WriteLn('end of ThreeRowsLater');
end;

procedure TwoOfTwo;
var
  D: array of TRow;
begin
  WriteLn('-- 2 rows of 2, to 2 by 3, the first row''s new one raising');
  Serial := 0;
  RaiseAt := 0;
  SetLength(D, 2, 2);
  RaiseAt := 1;
  try
    SetLength(D, 2, 3);
  except
    on E: Exception do
    begin
      WriteLn('caught ', E.Message);
      PPointer(@D)^ := nil;
    end;
  end;
  WriteLn('end of TwoOfTwo');
end;

procedure Grown;
var
  D: array of TRow;
begin
  WriteLn('-- 2 rows of 1, to 3 by 2, the second row''s new one raising');
  Serial := 0;
  RaiseAt := 0;
  SetLength(D, 2, 1);
  RaiseAt := 2;
  try
    SetLength(D, 3, 2);
  except
    on E: Exception do
    begin
      WriteLn('caught ', E.Message);
      PPointer(@D)^ := nil;
    end;
  end;
  WriteLn('end of Grown');
end;

procedure ThreeDims;
var
  D: array of array of TRow;
begin
  WriteLn('-- 2 by 2 by 1, to 2 by 2 by 2, [1][0]''s new one raising');
  Serial := 0;
  RaiseAt := 0;
  SetLength(D, 2, 2, 1);
  RaiseAt := 3;
  try
    SetLength(D, 2, 2, 2);
  except
    on E: Exception do
    begin
      WriteLn('caught ', E.Message);
      PPointer(@D)^ := nil;
    end;
  end;
  WriteLn('end of ThreeDims');
end;

procedure PairRows;
var
  D: array of TPairRow;
begin
  WriteLn('-- 2 rows of 1 pair, to 2 by 2, the second row''s new pair''s second raising');
  Serial := 0;
  RaiseAt := 0;
  SetLength(D, 2, 1);
  RaiseAt := 4;
  try
    SetLength(D, 2, 2);
  except
    on E: Exception do
    begin
      WriteLn('caught ', E.Message);
      PPointer(@D)^ := nil;
    end;
  end;
  WriteLn('end of PairRows');
end;

procedure OneDim;
var
  D: TRow;
begin
  WriteLn('-- one dimension, 2 to 4, the second new one raising');
  Serial := 0;
  RaiseAt := 0;
  SetLength(D, 2);
  RaiseAt := 2;
  try
    SetLength(D, 4);
  except
    on E: Exception do
    begin
      WriteLn('caught ', E.Message);
      PPointer(@D)^ := nil;
    end;
  end;
  WriteLn('end of OneDim');
end;

procedure OneDimFirstRaises;
var
  D: TRow;
begin
  WriteLn('-- one dimension, 2 to 4, the first new one raising');
  Serial := 0;
  RaiseAt := 0;
  SetLength(D, 2);
  RaiseAt := 1;
  try
    SetLength(D, 4);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('D ', Length(D));
  WriteLn('end of OneDimFirstRaises');
end;

procedure OneDimThenAgain;
var
  D: TRow;
begin
  WriteLn('-- one dimension, 2 to 4 raising, then set again');
  Serial := 0;
  RaiseAt := 0;
  SetLength(D, 2);
  RaiseAt := 2;
  try
    SetLength(D, 4);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('D ', Length(D));
  RaiseAt := 0;
  SetLength(D, 2);
  WriteLn('D ', Length(D), ' ', D[0].X, ' ', D[1].X);
  WriteLn('end of OneDimThenAgain');
end;

procedure OneDimShrinkThenGrowRaises;
var
  D: TRow;
begin
  WriteLn('-- one dimension, 3 to 2 (shrink), then 2 to 4, the second new one raising');
  Serial := 0;
  RaiseAt := 0;
  SetLength(D, 3);
  SetLength(D, 2);
  RaiseAt := 2;
  try
    SetLength(D, 4);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('D ', Length(D));
  WriteLn('end of OneDimShrinkThenGrowRaises');
end;

procedure OneDimPairs;
var
  D: TPairRow;
begin
  WriteLn('-- one dimension pairs, 1 to 3, the third pair''s second raising');
  Serial := 0;
  RaiseAt := 0;
  SetLength(D, 1);
  RaiseAt := 4;
  try
    SetLength(D, 3);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('D ', Length(D));
  WriteLn('end of OneDimPairs');
end;

begin
  try
    ThreeRows;
    ThreeRowsLater;
    TwoOfTwo;
    Grown;
    ThreeDims;
    PairRows;
    OneDim;
    OneDimFirstRaises;
    OneDimThenAgain;
    OneDimShrinkThenGrowRaises;
    OneDimPairs;
    WriteLn('-- end');
  except
    on E: Exception do WriteLn('outer ', E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
-- 3 rows of 1, to 3 by 2, the second row's new one raising
Init A1
Init A2
Init A3
Init A4
Init A5 raises
Fin A1
Fin A4
Fin A2
Fin A3
caught boomA
end of ThreeRows
-- 3 rows of 1, to 3 by 3, the second row's second new one raising
Init A1
Init A2
Init A3
Init A4
Init A5
Init A6
Init A7 raises
Fin A6
Fin A1
Fin A4
Fin A5
Fin A2
Fin A3
caught boomA
end of ThreeRowsLater
-- 2 rows of 2, to 2 by 3, the first row's new one raising
Init A1
Init A2
Init A3
Init A4
Init A5 raises
Fin A1
Fin A2
Fin A3
Fin A4
caught boomA
end of TwoOfTwo
-- 2 rows of 1, to 3 by 2, the second row's new one raising
Init A1
Init A2
Init A3
Init A4 raises
Fin A1
Fin A3
Fin A2
caught boomA
end of Grown
-- 2 by 2 by 1, to 2 by 2 by 2, [1][0]'s new one raising
Init A1
Init A2
Init A3
Init A4
Init A5
Init A6
Init A7 raises
Fin A3
Fin A4
Fin A1
Fin A5
Fin A2
Fin A6
caught boomA
end of ThreeDims
-- 2 rows of 1 pair, to 2 by 2, the second row's new pair's second raising
Init A1
Init A2
Init A3
Init A4
Init A5
Init A6
Init A7
Init A8 raises
Fin A7
Fin A1
Fin A2
Fin A5
Fin A6
Fin A3
Fin A4
caught boomA
end of PairRows
-- one dimension, 2 to 4, the second new one raising
Init A1
Init A2
Init A3
Init A4 raises
Fin A3
Fin A1
Fin A2
caught boomA
end of OneDim
-- one dimension, 2 to 4, the first new one raising
Init A1
Init A2
Init A3 raises
Fin A1
Fin A2
caught boomA
D 0
end of OneDimFirstRaises
-- one dimension, 2 to 4 raising, then set again
Init A1
Init A2
Init A3
Init A4 raises
Fin A3
Fin A1
Fin A2
caught boomA
D 0
Init A5
Init A6
D 2 5 6
end of OneDimThenAgain
Fin A5
Fin A6
-- one dimension, 3 to 2 (shrink), then 2 to 4, the second new one raising
Init A1
Init A2
Init A3
Fin A3
Init A4
Init A5 raises
Fin A4
Fin A1
Fin A2
caught boomA
D 0
end of OneDimShrinkThenGrowRaises
-- one dimension pairs, 1 to 3, the third pair's second raising
Init A1
Init A2
Init A3
Init A4
Init A5
Init A6 raises
Fin A3
Fin A4
Fin A5
Fin A1
Fin A2
caught boomA
D 0
end of OneDimPairs
-- end
*)

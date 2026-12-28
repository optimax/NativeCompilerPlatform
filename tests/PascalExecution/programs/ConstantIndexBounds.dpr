program ConstantIndexBounds;

{ A constant index outside a static array's bounds (TO-DO-PAS "Native Pascal: W1012 for a Constant Index Outside an
  Array's Bounds"): dcc64 37.0 warns W1012 and compiles it, the element as far from the first as the index says, read
  and written as it is with range checks off, and failing with ERangeError where it is reached with them on, an index
  within the bounds still working. Each array sits in a record between fields, so the elements beyond it are those. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TArr = array[1..3] of Integer;
  PArr = ^TArr;
  TBox = record
    Before: Integer;
    A: TArr;
    After: Integer;
  end;
  TBytes2 = array[0..1, 0..1] of Byte;
  TGrid = record
    B: TBytes2;
    Tail: array[0..3] of Byte;
  end;

var
  Box: TBox;
  P: PArr;
  Grid: TGrid;
  I: Integer;

procedure Change(var X: Integer);
begin
  X := X + 100;
end;

begin
  P := @Box.A;
  Box.Before := 7;
  Box.After := 8;
  Box.A[1] := 11; Box.A[2] := 22; Box.A[3] := 33;
  Grid.B[0, 0] := 1; Grid.B[0, 1] := 2; Grid.B[1, 0] := 3; Grid.B[1, 1] := 4;
  Grid.Tail[0] := 5;
{$R-}
  I := Box.A[0];
  WriteLn('R- read A[0] ', I);
  I := Box.A[4];
  WriteLn('R- read A[4] ', I);
  Box.A[4] := 44;
  WriteLn('R- wrote A[4], After ', Box.After);
  Change(Box.A[0]);
  WriteLn('R- var A[0], Before ', Box.Before);
  I := P^[4];
  WriteLn('R- read P^[4] ', I);
  I := P[0];
  WriteLn('R- read P[0] ', I);
  I := Grid.B[0, 2];
  WriteLn('R- read B[0, 2] ', I);
  I := Grid.B[2, 0];
  WriteLn('R- read B[2, 0] ', I);
  Grid.B[1, 2] := 9;
  WriteLn('R- wrote B[1, 2], Tail[0] ', Grid.Tail[0]);
{$R+}
  WriteLn('R+ read A[3] ', Box.A[3]);
  try
    I := Box.A[0];
    WriteLn('R+ read A[0] ', I);
  except
    on E: Exception do WriteLn('R+ read A[0] ', E.ClassName, ': ', E.Message);
  end;
  try
    Box.A[4] := 45;
    WriteLn('R+ wrote A[4], After ', Box.After);
  except
    on E: Exception do WriteLn('R+ wrote A[4] ', E.ClassName, ', After ', Box.After);
  end;
  try
    I := P^[4];
    WriteLn('R+ read P^[4] ', I);
  except
    on E: Exception do WriteLn('R+ read P^[4] ', E.ClassName);
  end;
  try
    Change(Box.A[4]);
    WriteLn('R+ var A[4], After ', Box.After);
  except
    on E: Exception do WriteLn('R+ var A[4] ', E.ClassName, ', After ', Box.After);
  end;
  try
    I := Grid.B[0, 2];
    WriteLn('R+ read B[0, 2] ', I);
  except
    on E: Exception do WriteLn('R+ read B[0, 2] ', E.ClassName);
  end;
  try
    I := Grid.B[2, 1];
    WriteLn('R+ read B[2, 1] ', I);
  except
    on E: Exception do WriteLn('R+ read B[2, 1] ', E.ClassName);
  end;
end.

(* Output:
R- read A[0] 7
R- read A[4] 8
R- wrote A[4], After 44
R- var A[0], Before 107
R- read P^[4] 44
R- read P[0] 107
R- read B[0, 2] 3
R- read B[2, 0] 5
R- wrote B[1, 2], Tail[0] 9
R+ read A[3] 33
R+ read A[0] ERangeError: Range check error
R+ wrote A[4] ERangeError, After 44
R+ read P^[4] ERangeError
R+ var A[4] ERangeError, After 44
R+ read B[0, 2] ERangeError
R+ read B[2, 1] ERangeError
*)

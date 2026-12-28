program SetLengthDimensions;
{ SetLength of several dimensions (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps"), as Delphi's: of an array of
  arrays, its length set to the first and each of its arrays' to the next, and so on, the elements that stay kept and
  new ones empty; each array may be set again on its own afterwards. }
type
  TPoint = record
    X, Y: Integer;
  end;
var
  Grid: array of array of Integer;
  Cube: array of array of array of string;
  Points: array of array of TPoint;
  I, J: Integer;

procedure ShowGrid;
var
  I, J: Integer;
begin
  Write(Length(Grid), ':');
  for I := 0 to High(Grid) do
  begin
    Write(' [');
    for J := 0 to High(Grid[I]) do
    begin
      if J > 0 then Write(' ');
      Write(Grid[I][J]);
    end;
    Write(']');
  end;
  WriteLn;
end;

begin
  SetLength(Grid, 2, 3);
  for I := 0 to 1 do
    for J := 0 to 2 do
      Grid[I][J] := I * 10 + J + 1;
  ShowGrid;
  SetLength(Grid, 3, 4);
  ShowGrid;
  SetLength(Grid, 2, 2);
  ShowGrid;
  SetLength(Grid[1], 5);
  ShowGrid;
  SetLength(Grid, 0, 4);
  ShowGrid;
  SetLength(Cube, 2, 3, 2);
  Cube[1][2][1] := 'deep';
  Cube[0][0][0] := 'first';
  WriteLn(Length(Cube), ' ', Length(Cube[1]), ' ', Length(Cube[1][2]), ' ', Cube[0][0][0], ' ', Cube[1][2][1]);
  SetLength(Cube, 2, 3, 1);
  WriteLn(Length(Cube[1][2]), ' ', Cube[0][0][0], ' [', Cube[1][2][0], ']');
  SetLength(Points, 2, 2);
  Points[1][1].X := 7;
  Points[1][1].Y := 8;
  SetLength(Points, 3, 3);
  WriteLn(Points[1][1].X, ',', Points[1][1].Y, ' ', Points[2][2].X, ',', Points[2][2].Y);
end.
(* Output:
2: [1 2 3] [11 12 13]
3: [1 2 3 0] [11 12 13 0] [0 0 0 0]
2: [1 2] [11 12]
2: [1 2] [11 12 0 0 0]
0:
2 3 2 first deep
1 first []
7,8 0,0
*)

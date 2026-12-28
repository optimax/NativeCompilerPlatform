program ArrayCreateAndPChar;
{ A dynamic array type's Create and string literals as PChar (TO-DO-PAS "Native Pascal: A Dynamic Array Type's Create
  and String Literals as PChar"): TIntegers.Create(1, 2, 3) an array of its arguments, each converted to the element
  type (TDoubles.Create(1, 2.5)), a generic one's (TArray<string>.Create), Create() and Create without a call empty, in
  an expression; a string literal assigned and passed to a PChar, a PWideChar and a PAnsiChar, a pointer to its
  characters ending with #0, an empty one and one character; Write of a PChar, a PWideChar and a PAnsiChar, with a
  width. }
type
  TIntegers = array of Integer;
  TDoubles = array of Double;
  TPoint = record
    X, Y: Integer;
  end;
  TPoints = array of TPoint;

var
  A: TIntegers;
  D: TDoubles;
  Names: TArray<string>;
  Points: TPoints;
  First: TPoint;
  P: PChar;
  W: PWideChar;
  B: PAnsiChar;
  I: Integer;

function Count(S: PChar): Integer;
begin
  Result := 0;
  while S[Result] <> #0 do
    Inc(Result);
end;

function CountBytes(S: PAnsiChar): Integer;
begin
  Result := 0;
  while S[Result] <> #0 do
    Inc(Result);
end;

begin
  A := TIntegers.Create(1, 2, 3);
  D := TDoubles.Create(1, 2.5);
  Names := TArray<string>.Create('x', 'yy', 'zzz');
  First.X := 7;
  First.Y := 8;
  Points := TPoints.Create(First, First);
  for I in A do
    Write(I, ' ');
  WriteLn(Length(D), ' ', D[0]:0:1, ' ', D[1]:0:1, ' ', Names[2], ' ', Length(Names), ' ', Points[1].Y, ' ', Length(TIntegers.Create(4, 5)), ' ', TIntegers.Create(4, 5)[1]);
  A := TIntegers.Create();
  WriteLn(Length(A), ' ', Length(TIntegers.Create), ' ', A = nil);

  P := 'Text';
  W := 'Wide';
  B := 'Bytes';
  WriteLn(P, ' ', W, ' ', B, ' ', P[0], P[3], ' ', B[1], ' ', Count('hello'), ' ', CountBytes('four'), ' ', Count(''), ' ', Count('x'));
  P := '';
  B := 'B';
  WriteLn('[', P, '] ', Ord(P[0]), ' ', B, ' ', CountBytes(B));
  P := 'right';
  WriteLn('[', P:8, '] [', W:6, '] [', B:3, ']');
end.

(* Output:
1 2 3 2 1.0 2.5 zzz 3 8 2 5
0 0 TRUE
Text Wide Bytes Tt y 5 4 0 1
[] 0 B 1
[   right] [  Wide] [  B]
*)

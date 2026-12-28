program InsertedArrays;
{ Insert into a dynamic array of dynamic arrays, as dcc64 37.0 inserts (TO-DO-PAS "Native Pascal: Insert of One Array Into
  an Array of Arrays"; Binder.Intrinsics.cs' InsertedList): an array of the destination's type is its elements, one of the
  element's type one element, sharing its array; a bracketed list of values the element type takes, lists of the element
  array's elements and joins among them, is its elements, an empty one nothing; one of values the element array's element
  type takes is one element ([5, 6] into an array of arrays of Integer, [[4], [5]] into one of arrays of arrays); nil one
  element where the element type takes it; a Variant one element of an array of Variants, an array of Variants its
  elements. Written for these checks; dcc64 37.0's output. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils, System.Variants;

type
  TRow = TArray<Integer>;
  TGrid = TArray<TArray<Integer>>;
  TCube = TArray<TArray<TArray<Integer>>>;

function Grid(const N: TGrid): string;
var
  I, J: Integer;
begin
  Result := '';
  for I := 0 to High(N) do
  begin
    Result := Result + '(';
    for J := 0 to High(N[I]) do
      Result := Result + IntToStr(N[I][J]) + ' ';
    Result := Result + ')';
  end;
end;

procedure Show(const Name: string; const N: TGrid);
begin
  WriteLn(Name, ': ', Length(N), ' ', Grid(N));
end;

procedure ShowCube(const Name: string; const C: TCube);
var
  I: Integer;
  S: string;
begin
  S := '';
  for I := 0 to High(C) do S := S + '[' + Grid(C[I]) + ']';
  WriteLn(Name, ': ', Length(C), ' ', S);
end;

procedure ShowStrings(const Name: string; const N: TArray<TArray<string>>);
var
  I, J: Integer;
  S: string;
begin
  S := '';
  for I := 0 to High(N) do
  begin
    S := S + '(';
    for J := 0 to High(N[I]) do S := S + N[I][J] + ' ';
    S := S + ')';
  end;
  WriteLn(Name, ': ', Length(N), ' ', S);
end;

procedure Rows;
var
  N, M: TGrid;
  Row: TArray<Integer>;
  R2: TRow;
  E: TArray<Integer>;
begin
  Row := [1, 2];
  N := [[7], [8]];
  Insert(Row, N, 0);
  Show('Insert(Row, N, 0)', N);
  WriteLn(Pointer(N[0]) = Pointer(Row));
  Insert([5], N, 1);
  Show('Insert([5], N, 1)', N);
  Insert([Row], N, 1);
  Show('Insert([Row], N, 1)', N);
  Insert([5, 6], N, 9);
  Show('Insert([5, 6], N, 9)', N);
  Insert([[3], [4, 4]], N, 0);
  Show('Insert([[3], [4, 4]], N, 0)', N);
  Insert([[9, 9]], N, 0);
  Show('Insert([[9, 9]], N, 0)', N);
  M := [[0]];
  Insert(M, N, 0);
  Show('Insert(M, N, 0)', N);
  R2 := [6];
  Insert(R2, N, 0);
  Show('Insert(R2, N, 0)', N);
  Insert(E, N, 0);
  Show('Insert(E, N, 0)', N);
  Insert([], N, 0);
  Show('Insert([], N, 0)', N);
  Insert(Copy(Row), N, 0);
  Show('Insert(Copy(Row), N, 0)', N);
  Insert(N[1], N, 0);
  Show('Insert(N[1], N, 0)', N);
end;

procedure Deeper;
var
  C: TCube;
  N: TGrid;
  SS: TArray<TArray<string>>;
  CS: TArray<TArray<Char>>;
  Row: TArray<Integer>;
  I: Integer;
begin
  Insert([[1]], C, 0);
  ShowCube('Insert([[1]], C, 0)', C);
  Insert([[[2]], [[3, 3]]], C, 0);
  ShowCube('Insert([[[2]], [[3, 3]]], C, 0)', C);
  Insert([[4], [5]], C, 0);
  ShowCube('Insert([[4], [5]], C, 0)', C);
  N := [[7]];
  Insert(N, C, 0);
  ShowCube('Insert(N, C, 0)', C);
  Insert(nil, N, 0);
  Show('Insert(nil, N, 0)', N);
  Insert(['a', 'b'], SS, 0);
  ShowStrings('Insert([''a'', ''b''], SS, 0)', SS);
  Insert([['c'], ['d']], SS, 0);
  ShowStrings('Insert([[''c''], [''d'']], SS, 0)', SS);
  Insert(['x', 'y'], CS, 0);
  WriteLn('Insert([''x'', ''y''], CS, 0): ', Length(CS), ' ', Length(CS[0]));
  Row := [1, 2];
  I := 3;
  Insert([I, I + 1], N, 0);
  Show('Insert([I, I + 1], N, 0)', N);
  Insert([Row, [I]], N, 0);
  Show('Insert([Row, [I]], N, 0)', N);
  Insert([[I] + [I], Row + Row], N, 0);
  Show('Insert([[I] + [I], Row + Row], N, 0)', N);
end;

procedure Others;
var
  V, VA: TArray<Variant>;
  P, PA: TArray<Pointer>;
  O: Variant;
begin
  V := [1];
  VA := [2, 3];
  Insert(VA, V, 0);
  WriteLn('Insert(VA, V, 0): ', Length(V));
  O := 9;
  Insert(O, V, 0);
  WriteLn('Insert(O, V, 0): ', Length(V), ' ', Integer(V[0]));
  SetLength(PA, 2);
  Insert(PA, P, 0);
  WriteLn('Insert(PA, P, 0): ', Length(P));
  Insert(nil, P, 0);
  WriteLn('Insert(nil, P, 0): ', Length(P));
end;

begin
  Rows;
  Deeper;
  Others;
end.

(* Output:
Insert(Row, N, 0): 3 (1 2 )(7 )(8 )
TRUE
Insert([5], N, 1): 4 (1 2 )(5 )(7 )(8 )
Insert([Row], N, 1): 5 (1 2 )(1 2 )(5 )(7 )(8 )
Insert([5, 6], N, 9): 6 (1 2 )(1 2 )(5 )(7 )(8 )(5 6 )
Insert([[3], [4, 4]], N, 0): 8 (3 )(4 4 )(1 2 )(1 2 )(5 )(7 )(8 )(5 6 )
Insert([[9, 9]], N, 0): 9 (9 9 )(3 )(4 4 )(1 2 )(1 2 )(5 )(7 )(8 )(5 6 )
Insert(M, N, 0): 10 (0 )(9 9 )(3 )(4 4 )(1 2 )(1 2 )(5 )(7 )(8 )(5 6 )
Insert(R2, N, 0): 11 (6 )(0 )(9 9 )(3 )(4 4 )(1 2 )(1 2 )(5 )(7 )(8 )(5 6 )
Insert(E, N, 0): 12 ()(6 )(0 )(9 9 )(3 )(4 4 )(1 2 )(1 2 )(5 )(7 )(8 )(5 6 )
Insert([], N, 0): 12 ()(6 )(0 )(9 9 )(3 )(4 4 )(1 2 )(1 2 )(5 )(7 )(8 )(5 6 )
Insert(Copy(Row), N, 0): 13 (1 2 )()(6 )(0 )(9 9 )(3 )(4 4 )(1 2 )(1 2 )(5 )(7 )(8 )(5 6 )
Insert(N[1], N, 0): 14 ()(1 2 )()(6 )(0 )(9 9 )(3 )(4 4 )(1 2 )(1 2 )(5 )(7 )(8 )(5 6 )
Insert([[1]], C, 0): 1 [(1 )]
Insert([[[2]], [[3, 3]]], C, 0): 3 [(2 )][(3 3 )][(1 )]
Insert([[4], [5]], C, 0): 4 [(4 )(5 )][(2 )][(3 3 )][(1 )]
Insert(N, C, 0): 5 [(7 )][(4 )(5 )][(2 )][(3 3 )][(1 )]
Insert(nil, N, 0): 2 ()(7 )
Insert(['a', 'b'], SS, 0): 1 (a b )
Insert([['c'], ['d']], SS, 0): 3 (c )(d )(a b )
Insert(['x', 'y'], CS, 0): 1 2
Insert([I, I + 1], N, 0): 3 (3 4 )()(7 )
Insert([Row, [I]], N, 0): 5 (1 2 )(3 )(3 4 )()(7 )
Insert([[I] + [I], Row + Row], N, 0): 7 (3 3 )(1 2 1 2 )(1 2 )(3 )(3 4 )()(7 )
Insert(VA, V, 0): 3
Insert(O, V, 0): 4 9
Insert(PA, P, 0): 2
Insert(nil, P, 0): 3
*)

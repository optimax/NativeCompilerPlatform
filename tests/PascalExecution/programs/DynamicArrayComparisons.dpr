program DynamicArrayComparisons;
{ Dynamic arrays compared and joined as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: Dynamic Arrays Compared With
  Another Dynamic Array Type and a Typed Pointer"): two of one type, an alias's, and a generic type's beside an anonymous
  one compared by identity and joined; a dynamic array and an untyped pointer by the array's data pointer, its first
  element's address, nil for an empty one (DA = Pointer(DA), DA = @DA[0]), and nil. }
{$APPTYPE CONSOLE}

type
  TArr = array of Integer;
  TSame = TArr;

var
  DA, DB: TArr;
  DM: TSame;
  AN: array of Integer;
  G: TArray<Integer>;
  P: Pointer;
  I: Integer;

function Make: TArr;
begin
  Result := DA;
end;

begin
  DA := [1, 2];
  DB := DA;
  DM := [1, 2];
  WriteLn(DA = DB, ' ', DA = DM, ' ', DA <> DM, ' ', Make = DB);
  G := [3];
  AN := [4, 5];
  WriteLn(G = AN, ' ', AN = G);
  AN := G;
  WriteLn(G = AN, ' ', AN = G);
  G := G + AN;
  for I in G do Write(I, ' ');
  WriteLn;
  AN := AN + G;
  for I in AN do Write(I, ' ');
  WriteLn;
  P := Pointer(DA);
  WriteLn(DA = P, ' ', P = DA, ' ', DM = P, ' ', DA <> P, ' ', DA = @DA[0], ' ', DA = @DA[1], ' ', Make = P);
  P := nil;
  WriteLn(DA = P, ' ', DA <> P);
  DA := nil;
  WriteLn(DA = nil, ' ', DA = P, ' ', P = DA, ' ', DA <> P);
end.

(* Output:
TRUE FALSE TRUE TRUE
FALSE FALSE
TRUE TRUE
3 3 
3 3 3 
TRUE TRUE FALSE FALSE TRUE FALSE TRUE
FALSE TRUE
TRUE TRUE TRUE FALSE
*)

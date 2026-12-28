program PropertyValueIndexed;
{ An array property's value indexed again, its element, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: An Element of a
  TList<TArray<Integer>> Indexed Twice"): L[0][0] of a TList<TArray<Integer>> read, in WriteLn, in an operation, assigned
  from and written, L.Items[1][0] through the property's name, Length(L[1]); a TList<string>'s character; a
  TList<TList<Integer>>'s inner list's default property; a class's own default array property of a dynamic array type,
  C[0][1] and C.Items[0][0]. The output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.Generics.Collections;

type
  TC = class
    FA: TArray<Integer>;
    function GetItem(I: Integer): TArray<Integer>;
    property Items[I: Integer]: TArray<Integer> read GetItem; default;
  end;

function TC.GetItem(I: Integer): TArray<Integer>;
begin
  Result := FA;
end;

var
  L: TList<TArray<Integer>>;
  LS: TList<string>;
  LL: TList<TList<Integer>>;
  C: TC;
  X: Integer;
  S: string;
begin
  L := TList<TArray<Integer>>.Create;
  L.Add([1, 2, 3]);
  L.Add([4, 5]);
  WriteLn(L[0][0]);
  WriteLn(L[1][1], ' ', L[0][2]);
  WriteLn(Length(L[1]));
  X := L[0][1];
  WriteLn(X);
  WriteLn(L[0][0] + L[1][0]);
  L[0][0] := 10;
  WriteLn(L[0][0]);
  Inc(L[1][1]);
  WriteLn(L[1][1]);
  WriteLn(L.Items[1][0]);
  LS := TList<string>.Create;
  LS.Add('abc');
  WriteLn(LS[0][2]);
  S := LS[0];
  WriteLn(S);
  LL := TList<TList<Integer>>.Create;
  LL.Add(TList<Integer>.Create);
  LL[0].Add(7);
  WriteLn(LL[0][0]);
  LL[0][0] := 8;
  WriteLn(LL[0][0]);
  C := TC.Create;
  C.FA := [8, 9];
  WriteLn(C[0][1]);
  WriteLn(C.Items[0][0]);
  C[0][0] := 11;
  WriteLn(C.FA[0]);
end.

(* Output:
1
5 3
2
2
5
10
6
4
b
abc
7
8
9
8
11
*)

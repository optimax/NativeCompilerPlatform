program VariantArrayRedim;

{ VarArrayRedim, as dcc64 37.0's (TO-DO-PAS "Native Pascal: VarArrayRedim of a Multi-Dimensional Array"): it gives the
  last dimension a new high bound, of an array of one dimension or more, each row of the other dimensions keeping its
  elements at their indexes, as many as both bounds hold, the rest its kind's zero (Empty, 0, False, an empty string);
  EVariantArrayCreateError below the low bound less 1; a variant sharing the array keeps it as it was. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

procedure Dump(const Title: string; const V: Variant);
var
  I, J, K, D: Integer;
begin
  D := VarArrayDimCount(V);
  Write(Title, ' ', VarTypeAsText(VarType(V)), ' dims=', D);
  for I := 1 to D do
    Write(' [', VarArrayLowBound(V, I), '..', VarArrayHighBound(V, I), ']');
  WriteLn;
  if D = 1 then
  begin
    Write('  ');
    for I := VarArrayLowBound(V, 1) to VarArrayHighBound(V, 1) do
      Write(' ', VarTypeAsText(VarType(V[I])), ':', VarToStr(V[I]));
    WriteLn;
  end
  else if D = 2 then
    for I := VarArrayLowBound(V, 1) to VarArrayHighBound(V, 1) do
    begin
      Write('  ');
      for J := VarArrayLowBound(V, 2) to VarArrayHighBound(V, 2) do
        Write(' ', VarTypeAsText(VarType(V[I, J])), ':', VarToStr(V[I, J]));
      WriteLn;
    end
  else if D = 3 then
    for I := VarArrayLowBound(V, 1) to VarArrayHighBound(V, 1) do
      for J := VarArrayLowBound(V, 2) to VarArrayHighBound(V, 2) do
      begin
        Write('  ', I, ',', J, ':');
        for K := VarArrayLowBound(V, 3) to VarArrayHighBound(V, 3) do
          Write(' ', VarToStr(V[I, J, K]));
        WriteLn;
      end;
end;

procedure Fill2(var V: Variant);
var
  I, J: Integer;
begin
  for I := VarArrayLowBound(V, 1) to VarArrayHighBound(V, 1) do
    for J := VarArrayLowBound(V, 2) to VarArrayHighBound(V, 2) do
      V[I, J] := I * 10 + J;
end;

procedure Attempt(const Title: string; var V: Variant; High: Integer);
begin
  try
    VarArrayRedim(V, High);
    Dump(Title, V);
  except
    on E: Exception do WriteLn(Title, ' ', E.ClassName, ': ', E.Message);
  end;
end;

var
  V, W: Variant;
  I, J, K: Integer;
begin
  V := VarArrayCreate([0, 2, 0, 3], varVariant);
  Fill2(V);
  Dump('V', V);
  W := V;
  Attempt('grow to 5', V, 5);
  Dump('W kept', W);
  Attempt('shrink to 1', V, 1);
  Attempt('to -1 (empty)', V, -1);
  Attempt('regrow to 2', V, 2);
  Attempt('to -2', V, -2);
  V := VarArrayCreate([1, 2, 5, 7], varInteger);
  Fill2(V);
  Dump('V int', V);
  Attempt('int grow to 9', V, 9);
  Attempt('int shrink to 5', V, 5);
  Attempt('int to 4 (empty)', V, 4);
  Attempt('int to 3', V, 3);
  V := VarArrayCreate([0, 1, 0, 1, 0, 2], varVariant);
  for I := 0 to 1 do
    for J := 0 to 1 do
      for K := 0 to 2 do
        V[I, J, K] := I * 100 + J * 10 + K;
  Dump('V3', V);
  Attempt('3d grow to 4', V, 4);
  Attempt('3d shrink to 0', V, 0);
  V := VarArrayCreate([0, 2, 0, 1], varOleStr);
  V[1, 1] := 'x';
  Dump('V str', V);
  Attempt('str grow to 3', V, 3);
  V := VarArrayCreate([0, 2, 0, 1], varDouble);
  V[2, 1] := 2.5;
  Attempt('dbl grow to 2', V, 2);
  V := VarArrayCreate([0, 1, 0, 1], varBoolean);
  V[0, 1] := True;
  Attempt('bool grow to 2', V, 2);
  V := VarArrayCreate([0, 3, 0, -1], varVariant);
  Attempt('no rows grow to 2', V, 2);
  V := VarArrayCreate([0, -1, 0, 1], varVariant);
  Attempt('empty first grow to 3', V, 3);
  V := VarArrayOf([1, 'two', 3.5]);
  Attempt('1d grow to 4', V, 4);
  Attempt('1d shrink to 0', V, 0);
  V := VarArrayCreate([2, 3], varOleStr);
  V[3] := 'y';
  Attempt('1d str grow to 5', V, 5);
end.

(* Output:
V Array Variant dims=2 [0..2] [0..3]
   Integer:0 Integer:1 Integer:2 Integer:3
   Integer:10 Integer:11 Integer:12 Integer:13
   Integer:20 Integer:21 Integer:22 Integer:23
grow to 5 Array Variant dims=2 [0..2] [0..5]
   Integer:0 Integer:1 Integer:2 Integer:3 Empty: Empty:
   Integer:10 Integer:11 Integer:12 Integer:13 Empty: Empty:
   Integer:20 Integer:21 Integer:22 Integer:23 Empty: Empty:
W kept Array Variant dims=2 [0..2] [0..3]
   Integer:0 Integer:1 Integer:2 Integer:3
   Integer:10 Integer:11 Integer:12 Integer:13
   Integer:20 Integer:21 Integer:22 Integer:23
shrink to 1 Array Variant dims=2 [0..2] [0..1]
   Integer:0 Integer:1
   Integer:10 Integer:11
   Integer:20 Integer:21
to -1 (empty) Array Variant dims=2 [0..2] [0..-1]
  
  
  
regrow to 2 Array Variant dims=2 [0..2] [0..2]
   Empty: Empty: Empty:
   Empty: Empty: Empty:
   Empty: Empty: Empty:
to -2 EVariantArrayCreateError: Error creating variant or safe array
V int Array Integer dims=2 [1..2] [5..7]
   Integer:15 Integer:16 Integer:17
   Integer:25 Integer:26 Integer:27
int grow to 9 Array Integer dims=2 [1..2] [5..9]
   Integer:15 Integer:16 Integer:17 Integer:0 Integer:0
   Integer:25 Integer:26 Integer:27 Integer:0 Integer:0
int shrink to 5 Array Integer dims=2 [1..2] [5..5]
   Integer:15
   Integer:25
int to 4 (empty) Array Integer dims=2 [1..2] [5..4]
  
  
int to 3 EVariantArrayCreateError: Error creating variant or safe array
V3 Array Variant dims=3 [0..1] [0..1] [0..2]
  0,0: 0 1 2
  0,1: 10 11 12
  1,0: 100 101 102
  1,1: 110 111 112
3d grow to 4 Array Variant dims=3 [0..1] [0..1] [0..4]
  0,0: 0 1 2  
  0,1: 10 11 12  
  1,0: 100 101 102  
  1,1: 110 111 112  
3d shrink to 0 Array Variant dims=3 [0..1] [0..1] [0..0]
  0,0: 0
  0,1: 10
  1,0: 100
  1,1: 110
V str Array OleStr dims=2 [0..2] [0..1]
   OleStr: OleStr:
   OleStr: OleStr:x
   OleStr: OleStr:
str grow to 3 Array OleStr dims=2 [0..2] [0..3]
   OleStr: OleStr: OleStr: OleStr:
   OleStr: OleStr:x OleStr: OleStr:
   OleStr: OleStr: OleStr: OleStr:
dbl grow to 2 Array Double dims=2 [0..2] [0..2]
   Double:0 Double:0 Double:0
   Double:0 Double:0 Double:0
   Double:0 Double:2.5 Double:0
bool grow to 2 Array Boolean dims=2 [0..1] [0..2]
   Boolean:False Boolean:True Boolean:False
   Boolean:False Boolean:False Boolean:False
no rows grow to 2 Array Variant dims=2 [0..3] [0..2]
   Empty: Empty: Empty:
   Empty: Empty: Empty:
   Empty: Empty: Empty:
   Empty: Empty: Empty:
empty first grow to 3 Array Variant dims=2 [0..-1] [0..3]
1d grow to 4 Array Variant dims=1 [0..4]
   Byte:1 OleStr:two Currency:3.5 Empty: Empty:
1d shrink to 0 Array Variant dims=1 [0..0]
   Byte:1
1d str grow to 5 Array OleStr dims=1 [2..5]
   OleStr: OleStr:y OleStr: OleStr:
*)

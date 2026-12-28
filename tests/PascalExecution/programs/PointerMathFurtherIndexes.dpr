program PointerMathFurtherIndexes;
{ P[I, J…] of a typed pointer that moves by an index under POINTERMATH ON, its further indexes taking the element I
  after P's own, P[I][J…], as dcc64 37.0 reads and writes it (TO-DO-PAS "Native Pascal: A Pointer Indexed by Pointer Math
  With Further Indexes"): of an element that is a pointer to a static array (PPA[1, 1], P[I] of it being P^[I]), a pointer
  that moves, a static array of two dimensions, a dynamic array, a string, an AnsiString and a short string; read,
  written, given to a var parameter, Inc'ed and addressed (@PP[0, 2], @PS[1, 2]), in a routine's locals and the main
  block's globals. A long string's character so reached is passed by reference in the string made the variable's own
  first, as S[J] is (StringCharacterReferences). Its expected output is dcc64's. }

{$APPTYPE CONSOLE}
{$POINTERMATH ON}

type
  TArr = array[0..3] of Integer;
  PArr = ^TArr;
  PPArr = ^PArr;
  PPInt = ^PInteger;
  TGrid = array[0..1, 0..2] of Integer;
  PGridPtr = ^PGrid;
  PGrid = ^TGrid;
  PStr = ^string;
  PAnsi = ^AnsiString;
  PShort = ^ShortString;
  TDyn = array of Integer;
  PDyn = ^TDyn;

procedure TakeVar(var I: Integer);
begin
  I := I + 100;
end;

procedure Routine;
var
  Arrs: array[0..1] of TArr;
  PAs: array[0..1] of PArr;
  PPA: PPArr;
  Ints: array[0..2] of Integer;
  PInts: array[0..1] of PInteger;
  PP: PPInt;
  P: PInteger;
begin
  Arrs[0][2] := 5;
  Arrs[1][3] := 7;
  PAs[0] := @Arrs[0];
  PAs[1] := @Arrs[1];
  PPA := @PAs[0];
  WriteLn('pointer to array ', PPA[0, 2], ' ', PPA[1, 3], ' ', PPA[0][2]);
  PPA[1, 1] := 9;
  WriteLn('pointer to array written ', Arrs[1][1]);
  TakeVar(PPA[1, 1]);
  WriteLn('pointer to array var ', Arrs[1][1]);
  P := @PPA[1, 3];
  WriteLn('pointer to array address ', P^);
  Inc(PPA[0, 2]);
  WriteLn('pointer to array Inc ', Arrs[0][2]);
  Ints[0] := 1;
  Ints[1] := 2;
  Ints[2] := 3;
  PInts[0] := @Ints[0];
  PInts[1] := @Ints[1];
  PP := @PInts[0];
  WriteLn('pointer ', PP[0, 2], ' ', PP[1, 1], ' ', PP[0][2]);
  PP[0, 1] := 20;
  WriteLn('pointer written ', Ints[1]);
  TakeVar(PP[1, 0]);
  WriteLn('pointer var ', Ints[1]);
  P := @PP[0, 2];
  WriteLn('pointer address ', P^);
end;

var
  Grids: array[0..1] of TGrid;
  PGs: array[0..0] of PGrid;
  PG: PGridPtr;
  Strs: array[0..1] of string;
  PS: PStr;
  Ansis: array[0..1] of AnsiString;
  PAn: PAnsi;
  Shorts: array[0..1] of ShortString;
  PSh: PShort;
  Dyns: array[0..1] of TDyn;
  PD: PDyn;
  C: Char;
  PC: PChar;
begin
  Routine;
  Grids[0][1, 2] := 42;
  PGs[0] := @Grids[0];
  PG := @PGs[0];
  WriteLn('grid ', PG[0, 1, 2], ' ', PG[0][1, 2]);
  PG[0, 0, 1] := 43;
  WriteLn('grid written ', Grids[0][0, 1]);
  Strs[0] := 'abc';
  Strs[1] := 'xyz';
  PS := @Strs[0];
  C := PS[1, 2];
  WriteLn('string ', C, ' ', PS[0, 3], ' ', PS[0][1]);
  PS[1, 1] := 'Q';
  WriteLn('string written ', Strs[1], ' ', Strs[0]);
  PC := @PS[1, 2];
  WriteLn('string address ', PC^);
  Ansis[0] := 'def';
  Ansis[1] := 'ghi';
  PAn := @Ansis[0];
  WriteLn('AnsiString ', PAn[1, 2], ' ', PAn[0, 1]);
  PAn[1, 3] := 'Z';
  WriteLn('AnsiString written ', Ansis[1]);
  Shorts[0] := 'jkl';
  Shorts[1] := 'mno';
  PSh := @Shorts[0];
  WriteLn('short ', PSh[1, 2], ' ', Ord(PSh[1, 0]));
  PSh[0, 1] := 'W';
  WriteLn('short written ', Shorts[0]);
  SetLength(Dyns[0], 2);
  SetLength(Dyns[1], 2);
  Dyns[1][1] := 77;
  PD := @Dyns[0];
  WriteLn('dynamic ', PD[1, 1]);
  PD[0, 0] := 66;
  WriteLn('dynamic written ', Dyns[0][0]);
  TakeVar(PD[1, 0]);
  WriteLn('dynamic var ', Dyns[1][0]);
end.

(* Output:
pointer to array 5 7 5
pointer to array written 9
pointer to array var 109
pointer to array address 7
pointer to array Inc 6
pointer 3 3 3
pointer written 20
pointer var 120
pointer address 3
grid 42 42
grid written 43
string y c a
string written Qyz abc
string address y
AnsiString h d
AnsiString written ghZ
short n 3
short written Wkl
dynamic 77
dynamic written 66
dynamic var 100
*)

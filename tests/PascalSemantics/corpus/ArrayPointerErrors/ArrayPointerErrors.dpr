program ArrayPointerErrors;
{ A pointer indexed where dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: A Pointer to an Array Indexed as the Array"):
  E2016 for a pointer to a dynamic array, a string or a pointer to an array, an untyped pointer (where $POINTERMATH is on
  too), a typed pointer to no array where $POINTERMATH is off (a pointer to a character type the program declares among
  them), and more indexes than the array has dimensions, through a pointer and on the array itself. A pointer to a
  static array, PChar, PByte and a pointer type declared under $POINTERMATH ON are indexed. Written for these checks. }

type
  TDynamic = array of Integer;
  PDynamic = ^TDynamic;
  TFixed = array[0..3] of Integer;
  PFixed = ^TFixed;
  PPFixed = ^PFixed;
  TGrid = array[0..1, 0..2] of Integer;
  PGrid = ^TGrid;
  PMyChar = ^Char;
{$POINTERMATH ON}
  PMathInt = ^Integer;
{$POINTERMATH OFF}

var
  D: TDynamic;
  PD: PDynamic;
  S: string;
  PS: PString;
  P: Pointer;
  Q: PInteger;
  M: PMathInt;
  F: TFixed;
  PF: PFixed;
  PP: PPFixed;
  G: TGrid;
  PG: PGrid;
  I: Integer;

begin
  PD := @D;
  PS := @S;
  PF := @F;
  PP := @PF;
  PG := @G;
  P := @F;
  Q := @F[0];
  M := @F[0];
  I := PF[1] + PF^[2] + PG[1, 2] + PG[1][0] + PByte(P)[1] + Ord(PChar(P)[1]) + M[1];
  I := PD[1];
  I := PS[1];
  I := P[1];
  I := Q[1];
  I := PP[1];
  I := Ord(PMyChar(P)[1]);
  I := PF[1, 2];
  I := PG[1, 2, 0];
  I := F[1, 2];
{$POINTERMATH ON}
  I := P[1];
  I := PF[1, 2];
  I := Q[1] + PD[0][1] + PP[0][1];
{$POINTERMATH OFF}
end.

program WideCaseSelectors;

{ A case statement's selector of 8 bytes compared as an Integer, as dcc64 37.0 compiles it (TO-DO-PAS "Native Pascal:
  NativeInt and NativeUInt Typed as dcc64 Types Them"): the selector cut to its 32 bits, and each label beyond an Integer
  cut so with W1012, so that 705032704 matches 5000000000's label and 4294967295 -1's. An operation's value of a NativeUInt,
  a UInt64 or a Cardinal, which dcc64 names by the signed type of its size in E2010, keeps its unsigned type for overloads
  and its value. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.Variants;

procedure Show(const What: string; X: Int64); overload;
begin
  WriteLn(What, ' Int64 ', X);
end;

procedure Show(const What: string; X: UInt64); overload;
begin
  WriteLn(What, ' UInt64 ', X);
end;

procedure Show(const What: string; X: Integer); overload;
begin
  WriteLn(What, ' Integer ', X);
end;

procedure Show(const What: string; X: Cardinal); overload;
begin
  WriteLn(What, ' Cardinal ', X);
end;

procedure Pick(X: Int64);
begin
  case X of
    5000000000: WriteLn(X, ' five billion');
    -1: WriteLn(X, ' minus one');
    10..20: WriteLn(X, ' ten to twenty');
  else
    WriteLn(X, ' else');
  end;
end;

procedure PickU(X: UInt64);
begin
  case X of
    0..9: WriteLn(X, ' small');
    High(UInt64): WriteLn(X, ' highest');
  else
    WriteLn(X, ' else');
  end;
end;

procedure PickN(X: NativeInt);
begin
  case X of
    0: WriteLn(X, ' zero');
    4294967297: WriteLn(X, ' two to the 32 plus one');
  else
    WriteLn(X, ' else');
  end;
end;

procedure PickNU(X: NativeUInt);
begin
  case X div 2 of
    9223372036854775807: WriteLn(X, ' halved is the highest Int64');
    5: WriteLn(X, ' halved is five');
  else
    WriteLn(X, ' else');
  end;
end;

var
  NU: NativeUInt;
  U64: UInt64;
  C: Cardinal;
  V: Variant;

begin
  Pick(5000000000);
  Pick(705032704);
  Pick(-1);
  Pick(4294967295);
  Pick(5000000000 + 4294967296);
  Pick(15);
  Pick(4294967311);
  Pick(-4294967281);
  PickU(5);
  PickU(High(UInt64));
  PickU(4294967296 + 5);
  PickU(4294967295);
  PickN(0);
  PickN(4294967296);
  PickN(4294967297);
  PickN(1);
  PickNU(High(NativeUInt));
  PickNU(10);
  PickNU(8589934602);
  PickNU(12);
  NU := High(NativeUInt);
  U64 := High(UInt64);
  C := High(Cardinal);
  Show('NU div 2', NU div 2);
  Show('NU + 0', NU + 0);
  Show('NU and 255', NU and 255);
  Show('U64 div 2', U64 div 2);
  Show('C div 2', C div 2);
  Show('C + 0', C + 0);
  Show('NU div C', NU div C);
  Show('Succ(C - 1)', Succ(C - 1));
  Show('Pred(NU)', Pred(NU));
  V := NU div 2;
  WriteLn(VarType(V));
  V := C div 2;
  WriteLn(VarType(V));
end.

(* Output:
5000000000 five billion
705032704 five billion
-1 minus one
4294967295 minus one
9294967296 five billion
15 ten to twenty
4294967311 ten to twenty
-4294967281 ten to twenty
5 small
18446744073709551615 highest
4294967301 small
4294967295 highest
0 zero
4294967296 zero
4294967297 two to the 32 plus one
1 two to the 32 plus one
18446744073709551615 halved is the highest Int64
10 halved is five
8589934602 halved is five
12 else
NU div 2 UInt64 9223372036854775807
NU + 0 UInt64 18446744073709551615
NU and 255 UInt64 255
U64 div 2 UInt64 9223372036854775807
C div 2 Cardinal 2147483647
C + 0 Cardinal 4294967295
NU div C UInt64 4294967297
Succ(C - 1) Cardinal 4294967295
Pred(NU) UInt64 18446744073709551614
21
19
*)

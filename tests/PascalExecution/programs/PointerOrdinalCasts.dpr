program PointerOrdinalCasts;

{ Typecasts between pointers and ordinals that are no integers (TO-DO-PAS "Native Pascal: E2089 for Integers Cast to
  Strings and Procedural Values"), which npas reported as E2089: a Char, an AnsiChar, a Boolean, a ByteBool, a WordBool,
  a LongBool and an enumeration of 1, 2 and 4 bytes, a signed one too, cast to a pointer is widened by its sign (a
  Boolean 0 or 1), a constant's too, but a constant character cast to a PChar or a PAnsiChar is its literal; a pointer
  cast to one of them is cut to its size, a Boolean true where its low byte is not 0, a function's result's too; a
  constant pointer's is cut too, but its Boolean of any size is True where it is not nil, and nil is 0, #0 or False.
  Booleans kept in a TList's items and read back (Boolean(BreakList[0]) of the VCL's Vcl.ExtCtrls). Its expected output
  is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.Classes;

type
  TE1 = (a1, b1, c1);
  TE2 = (a2, b2 = 40000);
  TE4 = (a4, b4 = 100000);
  TEN = (an = -5, bn = 5);

const
  CE = c1;
  CP = Pointer($0000000100018002);

function Truth(B: Boolean): string;
begin
  if B then Result := 'T' else Result := 'F';
end;

function MakePointer(N: NativeUInt): Pointer;
begin
  Result := Pointer(N);
end;

var
  P, Q: Pointer; PC: PChar; PA: PAnsiChar; C: Char; AC: AnsiChar; B: Boolean; BB: ByteBool; WB: WordBool; LB: LongBool;
  E1: TE1; E2: TE2; E4: TE4; EN: TEN; L: TList;

begin
  C := 'A';
  AC := 'z';
  BB := True;
  WB := True;
  LB := True;
  E1 := c1;
  E2 := b2;
  E4 := b4;
  EN := an;
  WriteLn(NativeUInt(Pointer(C)), ' ', NativeUInt(PByte(C)), ' ', NativeUInt(PInteger(AC)), ' ', NativeUInt(Pointer(AC)));
  WriteLn(NativeInt(Pointer(BB)), ' ', NativeInt(Pointer(WB)), ' ', NativeInt(PChar(LB)));
  BB := False;
  WB := False;
  LB := False;
  WriteLn(NativeInt(Pointer(BB)), ' ', NativeInt(Pointer(WB)), ' ', NativeInt(PChar(LB)));
  WriteLn(NativeUInt(Pointer(E1)), ' ', NativeUInt(Pointer(E2)), ' ', NativeUInt(PChar(E4)), ' ', NativeInt(Pointer(EN)));
  EN := bn;
  WriteLn(NativeInt(Pointer(EN)), ' ', NativeUInt(Pointer('A')), ' ', NativeUInt(PChar(b1)), ' ', NativeUInt(Pointer(CE)), ' ', NativeInt(Pointer(an)));
  P := Pointer($0000000100018002);
  WriteLn(Ord(Char(P)), ' ', Ord(AnsiChar(P)), ' ', Ord(TE1(P)), ' ', Ord(TE2(P)), ' ', Ord(TE4(P)), ' ', Ord(TEN(P)));
  WriteLn(Truth(ByteBool(P)), Truth(WordBool(P)), Truth(LongBool(P)));
  Q := Pointer($0000000100000000);
  WriteLn(Truth(ByteBool(Q)), Truth(WordBool(Q)), Truth(LongBool(Q)));
  PC := PChar(P);
  PA := PAnsiChar(Q);
  WriteLn(Ord(Char(PC)), ' ', Ord(AnsiChar(PA)), ' ', Ord(TE2(PC)), ' ', Truth(LongBool(PA)));
  WriteLn(Ord(Char(CP)), ' ', Ord(TE1(CP)), ' ', Ord(TE4(CP)), ' ', Ord(Char(Pointer(67))), ' ', Ord(TE2(Pointer(1))));
  WriteLn(Ord(Char(MakePointer($10044))), ' ', Ord(TE1(MakePointer($301))), ' ', Truth(WordBool(MakePointer($10000))));
  C := Char(MakePointer($2000000000000042));
  E1 := TE1(P);
  WriteLn(C, ' ', Ord(E1));
  PC := PChar('A');
  PA := PAnsiChar('z');
  WriteLn(PC^, PA^, PChar(#66)^, ' ', NativeUInt(PByte('A')), ' ', NativeUInt(PChar(E2)));
  B := True;
  WriteLn(NativeUInt(Pointer(B)), ' ', NativeUInt(PChar(B)), ' ', NativeUInt(Pointer(True)), ' ', NativeUInt(PByte(False)));
  B := False;
  WriteLn(NativeUInt(Pointer(B)));
  PC := PChar(MakePointer($200));
  WriteLn(Truth(Boolean(P)), Truth(Boolean(PC)), Truth(Boolean(MakePointer($301))), Truth(Boolean(MakePointer($300))), Truth(Boolean(Q)));
  WriteLn(Truth(Boolean(CP)), Truth(Boolean(Pointer($100))), Truth(Boolean(Pointer(0))), Truth(WordBool(Pointer($10000))), Truth(Boolean(nil)));
  WriteLn(Ord(Char(nil)), ' ', Ord(TE1(nil)), ' ', Ord(Boolean(nil)), ' ', Ord(LongBool(nil)));
  L := TList.Create;
  L.Add(Pointer(True));
  L.Add(Pointer(False));
  B := Boolean(L[0]);
  WriteLn(Truth(B), Truth(Boolean(L[1])), ' ', L.Count);
  L.Free;
end.

(* Output:
65 65 122 122
-1 -1 -1
0 0 0
2 40000 100000 -5
5 65 1 2 -5
32770 2 2 32770 98306 2
TTT
FFF
32770 0 32770 F
32770 2 98306 67 1
68 1 F
B 2
AzB 65 40000
1 1 1 0
0
TFTFF
TTFTF
0 0 0 0
TF 2
*)

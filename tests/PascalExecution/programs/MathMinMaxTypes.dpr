program MathMinMaxTypes;

{ System.Math's Min and Max of ShortInt, Byte, SmallInt and Word beside those of Integer, Cardinal, Int64, UInt64 and
  the reals (TO-DO-PAS "Native Pascal: System.Math's Min and Max of ShortInt, Byte, SmallInt and Word"), as dcc64 37.0
  chooses among them: an integer constant takes the smallest type that holds it, a signed one before an unsigned one of
  its size (Max(3, 5) a ShortInt's, Max(200, 5) a Byte's, Max(-3, 200) a SmallInt's, Max(40000, 5) a Word's); two
  variables the smallest type that holds both (a ShortInt and a Byte a SmallInt's, a Byte and a Word a Word's, a ShortInt
  and a Word an Integer's); a typecast constant as any other (Max(Int64(3), 5) a ShortInt's). Each result is shown by
  the overload of its type that takes it. }

{$APPTYPE CONSOLE}

uses
  Math;

procedure Show(X: ShortInt); overload; begin Write(' ShortInt ', X); end;
procedure Show(X: Byte); overload; begin Write(' Byte ', X); end;
procedure Show(X: SmallInt); overload; begin Write(' SmallInt ', X); end;
procedure Show(X: Word); overload; begin Write(' Word ', X); end;
procedure Show(X: Integer); overload; begin Write(' Integer ', X); end;
procedure Show(X: Cardinal); overload; begin Write(' Cardinal ', X); end;
procedure Show(X: Int64); overload; begin Write(' Int64 ', X); end;
procedure Show(X: UInt64); overload; begin Write(' UInt64 ', X); end;

var
  SI: ShortInt;
  B: Byte;
  SM: SmallInt;
  W: Word;
  I: Integer;
  C: Cardinal;
  L: Int64;
begin
  SI := -3;
  B := 200;
  SM := -300;
  W := 40000;
  I := -70000;
  C := 3000000000;
  L := 5;
  Write('1:'); Show(Max(3, 5)); Show(Min(3, 5)); WriteLn;
  Write('2:'); Show(Max(-3, 5)); Show(Max(200, 5)); Show(Max(-3, 200)); Show(Max(300, 5)); Show(Max(-300, 5)); WriteLn;
  Write('3:'); Show(Max(40000, 5)); Show(Max(-40000, 5)); Show(Max(70000, 5)); Show(Max(3000000000, 5)); WriteLn;
  Write('4:'); Show(Max(SI, SI)); Show(Max(B, B)); Show(Max(SM, SM)); Show(Max(W, W)); WriteLn;
  Write('5:'); Show(Max(SI, B)); Show(Max(B, W)); Show(Max(SI, W)); Show(Max(SM, W)); Show(Max(B, SM)); WriteLn;
  Write('6:'); Show(Max(SI, 5)); Show(Max(B, 5)); Show(Max(SM, 5)); Show(Max(W, 5)); Show(Max(B, -1)); Show(Max(W, -1)); WriteLn;
  Write('7:'); Show(Max(I, 5)); Show(Max(C, 5)); Show(Max(L, 5)); Show(Max(I, B)); Show(Max(C, W)); WriteLn;
  Write('8:'); Show(Min(SI, B)); Show(Min(B, W)); Show(Min(B, 300)); Show(Min(W, 70000)); Show(Min(-3, 5)); WriteLn;
  Write('9:'); Show(Max(Int64(3), 5)); Show(Min(SI, -100)); Show(Min(B, 0)); Show(Max(W, 65535)); Show(Min(SM, 32767)); WriteLn;
end.

(* Output:
1: ShortInt 5 ShortInt 3
2: ShortInt 5 Byte 200 SmallInt 200 SmallInt 300 SmallInt 5
3: Word 40000 Integer 5 Integer 70000 Cardinal 3000000000
4: ShortInt -3 Byte 200 SmallInt -300 Word 40000
5: SmallInt 200 Word 40000 Integer 40000 Integer 40000 SmallInt 200
6: ShortInt 5 Byte 200 SmallInt 5 Word 40000 SmallInt 200 Integer 40000
7: Integer 5 Cardinal 3000000000 Int64 5 Integer 200 Cardinal 3000000000
8: SmallInt -3 Word 200 SmallInt 200 Integer 40000 ShortInt -3
9: ShortInt 5 ShortInt -100 Byte 0 Word 65535 SmallInt -300
*)

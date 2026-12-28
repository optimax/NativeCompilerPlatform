program GenericOperationInference;
{ The type an integer operation of a Byte or a Word gives a generic routine's type parameter, as dcc64 37.0 gives it (TO-DO-PAS
  "Native Pascal: A Byte Expression's Type Given to a Type Parameter as dcc64's"): +, *, div, mod, shl and shr of values that
  are never negative nor above High(Integer) (a Byte, a Word, a subrange 0..200, a constant from 0, another such operation),
  and + of one, the anonymous 0..2147483647, named :2, whose instance of TBox<T> shares its class variable with the integer
  constants' (One(70000)); and, or and xor of two such values the one of the two types with the higher bound (B or 300 a
  0..32767, B and W a Word); -, unary -, an operand that may be negative and Succ an Integer, a Cardinal's a Cardinal, an
  Int64's an Int64; in a call's arguments, two of them, and a bracketed list's elements. Each line: the argument, the type
  parameter's name, size and bounds, and the count of TBox<T>'s class variable. The output is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  System.TypInfo;

type
  TBox<T> = class
    class var Count: Integer;
  end;

  TUtil = class
    class procedure Show<T>(const Tag: string; const X: T);
    class procedure Two<T>(const Tag: string; const X, Y: T);
    class procedure Elem<T>(const Tag: string; const A: array of T);
  end;

  TSmall = 0..200;

class procedure TUtil.Show<T>(const Tag: string; const X: T);
var
  Info: PTypeInfo;
  Data: PTypeData;
begin
  Info := TypeInfo(T);
  Data := GetTypeData(Info);
  Inc(TBox<T>.Count);
  Write(Tag, ' ', Info^.Name, ' ', SizeOf(T));
  if Info^.Kind = tkInteger then Write(' ', Data^.MinValue, '..', Data^.MaxValue);
  WriteLn(' #', TBox<T>.Count);
end;

class procedure TUtil.Two<T>(const Tag: string; const X, Y: T);
begin
  Show<T>(Tag, X);
end;

class procedure TUtil.Elem<T>(const Tag: string; const A: array of T);
begin
  Show<T>(Tag, A[0]);
end;

procedure Run;
var
  B: Byte;
  W: Word;
  SI: ShortInt;
  I: Integer;
  C: Cardinal;
  L: Int64;
  R: TSmall;
  AC: AnsiChar;
begin
  B := 5;
  W := 7;
  SI := -3;
  I := 9;
  C := 11;
  L := 13;
  R := 15;
  AC := 'a';
  TUtil.Show('B', B);
  TUtil.Show('B+1', B + 1);
  TUtil.Show('B+B', B + B);
  TUtil.Show('B*2', B * 2);
  TUtil.Show('B shl 1', B shl 1);
  TUtil.Show('B shr 1', B shr 1);
  TUtil.Show('B div 2', B div 2);
  TUtil.Show('B mod 2', B mod 2);
  TUtil.Show('+B', +B);
  TUtil.Show('(B)', (B));
  TUtil.Show('B+300', B + 300);
  TUtil.Show('B+70000', B + 70000);
  TUtil.Show('B+W', B + W);
  TUtil.Show('W*2', W * 2);
  TUtil.Show('R+1', R + 1);
  TUtil.Show('Ord(AC)+1', Ord(AC) + 1);
  TUtil.Show('Byte(I)+1', Byte(I) + 1);
  TUtil.Show('(B+1)+1', (B + 1) + 1);
  TUtil.Show('B+B+B', B + B + B);
  TUtil.Show('70000', 70000);
  TUtil.Show('B and 1', B and 1);
  TUtil.Show('not B', not B);
  TUtil.Show('B and W', B and W);
  TUtil.Show('B or 300', B or 300);
  TUtil.Show('W and (B+1)', W and (B + 1));
  TUtil.Show('(B+1) and B', (B + 1) and B);
  TUtil.Show('B-1', B - 1);
  TUtil.Show('-B', -B);
  TUtil.Show('B+SI', B + SI);
  TUtil.Show('B+I', B + I);
  TUtil.Show('(B+1)*I', (B + 1) * I);
  TUtil.Show('Succ(B)', Succ(B));
  TUtil.Show('B+C', B + C);
  TUtil.Show('B+L', B + L);
  TUtil.Two('Two(B+1, 70000)', B + 1, 70000);
  TUtil.Two('Two(B+1, W*2)', B + 1, W * 2);
  TUtil.Two('Two(B or W, W)', B or W, W);
  TUtil.Elem('[B+1]', [B + 1]);
  TUtil.Elem('[B+1, W*2]', [B + 1, W * 2]);
  TUtil.Elem('[B or W]', [B or W]);
end;

begin
  Run;
end.

(* Output:
B Byte 1 0..255 #1
B+1 :2 4 0..2147483647 #1
B+B :2 4 0..2147483647 #2
B*2 :2 4 0..2147483647 #3
B shl 1 :2 4 0..2147483647 #4
B shr 1 :2 4 0..2147483647 #5
B div 2 :2 4 0..2147483647 #6
B mod 2 :2 4 0..2147483647 #7
+B :2 4 0..2147483647 #8
(B) Byte 1 0..255 #2
B+300 :2 4 0..2147483647 #9
B+70000 :2 4 0..2147483647 #10
B+W :2 4 0..2147483647 #11
W*2 :2 4 0..2147483647 #12
R+1 :2 4 0..2147483647 #13
Ord(AC)+1 :2 4 0..2147483647 #14
Byte(I)+1 :2 4 0..2147483647 #15
(B+1)+1 :2 4 0..2147483647 #16
B+B+B :2 4 0..2147483647 #17
70000 :2 4 0..2147483647 #18
B and 1 Byte 1 0..255 #3
not B Byte 1 0..255 #4
B and W Word 2 0..65535 #1
B or 300 :2 2 0..32767 #19
W and (B+1) :2 4 0..2147483647 #20
(B+1) and B :2 4 0..2147483647 #21
B-1 Integer 4 -2147483648..2147483647 #1
-B Integer 4 -2147483648..2147483647 #2
B+SI Integer 4 -2147483648..2147483647 #3
B+I Integer 4 -2147483648..2147483647 #4
(B+1)*I Integer 4 -2147483648..2147483647 #5
Succ(B) Integer 4 -2147483648..2147483647 #6
B+C Cardinal 4 0..-1 #1
B+L Int64 8 #1
Two(B+1, 70000) :2 4 0..2147483647 #22
Two(B+1, W*2) :2 4 0..2147483647 #23
Two(B or W, W) Word 2 0..65535 #2
[B+1] :2 4 0..2147483647 #24
[B+1, W*2] :2 4 0..2147483647 #25
[B or W] Word 2 0..65535 #3
*)

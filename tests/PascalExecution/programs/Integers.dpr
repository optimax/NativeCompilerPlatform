program Integers;
{ Integer arithmetic as Delphi's, overflow checks off (Delphi's default, $Q-): sums wrap at the type's size, div and mod
  truncate toward zero, shr shifts in zeros, a constant beside an unsigned operand is of its type. }
var
  I, J: Integer;
  C: Cardinal;
  L: Int64;
  U: UInt64;
  B: Byte;
  S: ShortInt;
  W: Word;
begin
  I := 17;
  J := 5;
  WriteLn(I + J, ' ', I - J, ' ', I * J, ' ', I div J, ' ', I mod J);
  WriteLn(-I div J, ' ', -I mod J, ' ', I div -J, ' ', I mod -J);
  I := MaxInt;
  Inc(I);
  WriteLn(I);
  C := High(Cardinal);
  Inc(C);
  WriteLn(C);
  C := 3000000000;
  WriteLn(C + C, ' ', C * 2);
  L := High(Int64);
  WriteLn(L, ' ', Low(Int64));
  U := High(UInt64);
  WriteLn(U, ' ', U div 10, ' ', U mod 10);
  B := 255;
  Inc(B);
  WriteLn(B);
  S := 127;
  Inc(S);
  WriteLn(S);
  W := 0;
  Dec(W);
  WriteLn(W);
  I := -8;
  WriteLn(I shr 1, ' ', I shl 2, ' ', 1 shl 4, ' ', $F0 shr 4);
  I := 12;
  J := 10;
  WriteLn(I and J, ' ', I or J, ' ', I xor J, ' ', not I);
  WriteLn(Abs(-5), ' ', Abs(I - 20), ' ', Sqr(7), ' ', Sqr(J), ' ', Odd(I), ' ', Odd(7));
  WriteLn(Succ(I), ' ', Pred(I), ' ', High(Byte), ' ', Low(ShortInt), ' ', SizeOf(Int64));
  L := I;
  L := L * 1000000000;
  WriteLn(L, ' ', L div 7, ' ', L mod 7);
  WriteLn(I:5, '|', -I:5, '|', I:1, '|');
end.

(* Output:
22 12 85 3 2
-3 -2 -3 2
-2147483648
0
1705032704 1705032704
9223372036854775807 -9223372036854775808
18446744073709551615 1844674407370955161 5
0
-128
65535
2147483644 -32 16 15
8 14 6 -13
5 8 49 100 FALSE TRUE
13 11 255 -128 8
12000000000 1714285714 2
   12|  -12|12|
*)

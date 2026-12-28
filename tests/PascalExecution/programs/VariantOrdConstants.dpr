program VariantOrdConstants;
{ A variant of Ord of an untyped integer constant (TO-DO-PAS "Native Pascal: A Variant of Ord of an Integer Constant as
  dcc64's"), of the kind dcc64 37.0 gives it by the constant's value: from 0 to 127 a ShortInt, to 255 a Byte, to 65535
  a Word, to 4294967295 a Cardinal, from -128 a ShortInt, from -32768 a SmallInt, else an Integer, and an Integer of its
  low 32 bits beyond 32 bits; a constant declared as one, Ord of such an Ord and Ord in an operation alike; Ord of a
  typed value or a typecast of its type's kind. }
uses
  System.SysUtils, System.Variants;

const
  C = 5;
  CN = -1;
  CB = 300;
  CO = Ord(5);

type
  TE = (eA, eB, eC);

var
  V: Variant;
  I: Integer;
  B: Byte;
  W: Word;
  S: ShortInt;
  X: Cardinal;
  L: Int64;
  U: UInt64;
  Ch: Char;
  A: AnsiChar;

procedure Show(const Name: string; const V: Variant);
begin
  WriteLn(Name, ' ', VarType(V), ' ', VarToStr(V));
end;

begin
  I := 7;
  B := 8;
  W := 9;
  S := -3;
  X := 10;
  L := 11;
  U := 12;
  Ch := 'a';
  A := 'b';
  Show('Ord(5)', Ord(5));
  Show('Ord(C)', Ord(C));
  Show('Ord(-1)', Ord(-1));
  Show('Ord(CN)', Ord(CN));
  Show('Ord(0)', Ord(0));
  Show('Ord(127)', Ord(127));
  Show('Ord(128)', Ord(128));
  Show('Ord(200)', Ord(200));
  Show('Ord(255)', Ord(255));
  Show('Ord(256)', Ord(256));
  Show('Ord(300)', Ord(300));
  Show('Ord(CB)', Ord(CB));
  Show('Ord(32767)', Ord(32767));
  Show('Ord(32768)', Ord(32768));
  Show('Ord(40000)', Ord(40000));
  Show('Ord(65535)', Ord(65535));
  Show('Ord(65536)', Ord(65536));
  Show('Ord(-128)', Ord(-128));
  Show('Ord(-129)', Ord(-129));
  Show('Ord(-200)', Ord(-200));
  Show('Ord(-32768)', Ord(-32768));
  Show('Ord(-32769)', Ord(-32769));
  Show('Ord(2147483647)', Ord(2147483647));
  Show('Ord(2147483648)', Ord(2147483648));
  Show('Ord(3000000000)', Ord(3000000000));
  Show('Ord(4294967295)', Ord(4294967295));
  Show('Ord(4294967296)', Ord(4294967296));
  Show('Ord(-2147483648)', Ord(-2147483648));
  Show('Ord(-2147483649)', Ord(-2147483649));
  Show('CO', CO);
  Show('Ord(I)', Ord(I));
  Show('Ord(B)', Ord(B));
  Show('Ord(W)', Ord(W));
  Show('Ord(S)', Ord(S));
  Show('Ord(X)', Ord(X));
  Show('Ord(L)', Ord(L));
  Show('Ord(U)', Ord(U));
  Show('Ord(Ch)', Ord(Ch));
  Show('Ord(A)', Ord(A));
  Show('Ord(''a'')', Ord('a'));
  Show('Ord(Integer(5))', Ord(Integer(5)));
  Show('Ord(Byte(5))', Ord(Byte(5)));
  Show('Ord(True)', Ord(True));
  Show('Ord(eB)', Ord(eB));
  Show('X - Ord(5)', X - Ord(5));
  Show('X - Integer(5)', X - Integer(5));
  Show('X - 5', X - 5);
  Show('Ord(5) + 1', Ord(5) + 1);
  Show('Ord(5) + B', Ord(5) + B);
  Show('Ord(300) + B', Ord(300) + B);
  Show('CB + B', Ord(CB) + B);
  Show('Ord(-1) + B', Ord(-1) + B);
  Show('-Ord(5)', -Ord(5));
  Show('Ord(5) and B', Ord(5) and B);
  Show('Ord(Ord(5))', Ord(Ord(5)));
  Show('Ord(Ord(300))', Ord(Ord(300)));
  WriteLn(SizeOf(Ord(5)), ' ', SizeOf(Ord(300)), ' ', SizeOf(Ord(-1)), ' ', SizeOf(Ord(40000)), ' ', SizeOf(Ord(3000000000)));
  V := Ord(5);
  Show('V := Ord(5)', V);
  V := Ord(40000);
  Show('V := Ord(40000)', V);
  V := Ord(-200);
  Show('V := Ord(-200)', V);
end.

(* Output:
Ord(5) 16 5
Ord(C) 16 5
Ord(-1) 16 -1
Ord(CN) 16 -1
Ord(0) 16 0
Ord(127) 16 127
Ord(128) 17 128
Ord(200) 17 200
Ord(255) 17 255
Ord(256) 18 256
Ord(300) 18 300
Ord(CB) 18 300
Ord(32767) 18 32767
Ord(32768) 18 32768
Ord(40000) 18 40000
Ord(65535) 18 65535
Ord(65536) 19 65536
Ord(-128) 16 -128
Ord(-129) 2 -129
Ord(-200) 2 -200
Ord(-32768) 2 -32768
Ord(-32769) 3 -32769
Ord(2147483647) 19 2147483647
Ord(2147483648) 19 2147483648
Ord(3000000000) 19 3000000000
Ord(4294967295) 19 4294967295
Ord(4294967296) 3 0
Ord(-2147483648) 3 -2147483648
Ord(-2147483649) 3 2147483647
CO 16 5
Ord(I) 3 7
Ord(B) 17 8
Ord(W) 18 9
Ord(S) 16 -3
Ord(X) 19 10
Ord(L) 3 11
Ord(U) 3 12
Ord(Ch) 18 97
Ord(A) 17 98
Ord('a') 18 97
Ord(Integer(5)) 3 5
Ord(Byte(5)) 17 5
Ord(True) 16 1
Ord(eB) 16 1
X - Ord(5) 20 5
X - Integer(5) 20 5
X - 5 19 5
Ord(5) + 1 17 6
Ord(5) + B 3 13
Ord(300) + B 19 308
CB + B 19 308
Ord(-1) + B 3 7
-Ord(5) 16 -5
Ord(5) and B 2 0
Ord(Ord(5)) 16 5
Ord(Ord(300)) 18 300
1 2 1 2 4
V := Ord(5) 16 5
V := Ord(40000) 18 40000
V := Ord(-200) 2 -200
*)

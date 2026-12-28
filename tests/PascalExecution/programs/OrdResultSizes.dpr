program OrdResultSizes;
{ Ord's result of its argument's size (TO-DO-PAS "Native Pascal: Ord's Result of Its Argument's Size"), as dcc64 37.0
  types it: of an integer its own type, a subrange's of its size and sign, of an 8-byte integer an Integer of its low 32
  bits (a constant's too); of a Char a Word, of an AnsiChar a Byte, of an enumeration the least integer type that holds
  its values, a signed one first, whatever its size (TBig's 0..256 a SmallInt, a Word in a variant), of a Boolean a
  ShortInt, of a ByteBool, a WordBool and a LongBool a Byte, a Word and an Integer of True's value; shown by overloads,
  SizeOf, variants and typecasts to records of its size; Ord of a constant ranks among overloads by its value while a
  variant of it takes its type's kind. Ord of an enumeration, a ByteBool and a WordBool so too (TO-DO-PAS "Native Pascal:
  Ord of an Enumeration and of a ByteBool or WordBool as dcc64's"); its values in Write, arithmetic, assignments and
  comparisons are OrdEnumerationValues'. }

{$APPTYPE CONSOLE}

uses System.Variants;

type
  TE = (eA, eB, eC);
  TBig = (b0, b1, b2, b3, b4, b5, b6, b7, b8, b9, b10, b11, b12, b13, b14, b15, b16, b17, b18, b19, b20, b21, b22, b23, b24,
    b25, b26, b27, b28, b29, b30, b31, b32, b33, b34, b35, b36, b37, b38, b39, b40, b41, b42, b43, b44, b45, b46, b47, b48, b49,
    b50, b51, b52, b53, b54, b55, b56, b57, b58, b59, b60, b61, b62, b63, b64, b65, b66, b67, b68, b69, b70, b71, b72, b73, b74,
    b75, b76, b77, b78, b79, b80, b81, b82, b83, b84, b85, b86, b87, b88, b89, b90, b91, b92, b93, b94, b95, b96, b97, b98, b99,
    b100, b101, b102, b103, b104, b105, b106, b107, b108, b109, b110, b111, b112, b113, b114, b115, b116, b117, b118, b119,
    b120, b121, b122, b123, b124, b125, b126, b127, b128, b129, b130, b131, b132, b133, b134, b135, b136, b137, b138, b139,
    b140, b141, b142, b143, b144, b145, b146, b147, b148, b149, b150, b151, b152, b153, b154, b155, b156, b157, b158, b159,
    b160, b161, b162, b163, b164, b165, b166, b167, b168, b169, b170, b171, b172, b173, b174, b175, b176, b177, b178, b179,
    b180, b181, b182, b183, b184, b185, b186, b187, b188, b189, b190, b191, b192, b193, b194, b195, b196, b197, b198, b199,
    b200, b201, b202, b203, b204, b205, b206, b207, b208, b209, b210, b211, b212, b213, b214, b215, b216, b217, b218, b219,
    b220, b221, b222, b223, b224, b225, b226, b227, b228, b229, b230, b231, b232, b233, b234, b235, b236, b237, b238, b239,
    b240, b241, b242, b243, b244, b245, b246, b247, b248, b249, b250, b251, b252, b253, b254, b255, b256);
{$Z4}
  TE4 = (d1, d2, d3);
{$Z1}
  TV = (v1 = 1, v2 = 200);
  TW = (w1 = 1, w2 = 40000);
  TN = (n1 = -300, n2 = 5);
  TES = eB..eC;
  TSB = 0..200;
  TSI = -5..70000;
  TS8 = 0..5000000000;
  TR1 = packed record A: Byte; end;
  TR2 = packed record A, B: Byte; end;
  TR4 = packed record A, B, C, D: Byte; end;

procedure P(X: Byte); overload; begin Writeln('Byte ', X); end;
procedure P(X: ShortInt); overload; begin Writeln('ShortInt ', X); end;
procedure P(X: Word); overload; begin Writeln('Word ', X); end;
procedure P(X: SmallInt); overload; begin Writeln('SmallInt ', X); end;
procedure P(X: Integer); overload; begin Writeln('Integer ', X); end;
procedure P(X: Cardinal); overload; begin Writeln('Cardinal ', X); end;
procedure P(X: Int64); overload; begin Writeln('Int64 ', X); end;
procedure P(X: UInt64); overload; begin Writeln('UInt64 ', X); end;

var
  B: Byte; S: ShortInt; W: Word; M: SmallInt; I: Integer; C: Cardinal; L: Int64; U: UInt64;
  Ch: Char; AC: AnsiChar; E: TE; G: TBig; Bo: Boolean; BB: ByteBool; WB: WordBool; LB: LongBool;
  ES: TES; SB: TSB; SI: TSI; S8: TS8; E4: TE4; EV: TV; EW: TW; EN: TN;
  V: Variant;
  N: Int64;
begin
  B := 200; S := -5; W := 60000; M := -300; I := -7; C := 4000000000; L := 5000000000; U := 18000000000000000000;
  Ch := 'A'; AC := 'B'; E := eC; G := b256; Bo := True; BB := True; WB := True; LB := True;
  ES := eC; SB := 7; SI := 8; S8 := 4000000001;
  P(Ord(B)); P(Ord(S)); P(Ord(W)); P(Ord(M)); P(Ord(I)); P(Ord(C)); P(Ord(L)); P(Ord(U));
  P(Ord(Ch)); P(Ord(AC)); P(Ord(E)); P(Ord(G)); P(Ord(Bo)); P(Ord(BB)); P(Ord(WB)); P(Ord(LB));
  P(Ord(ES)); P(Ord(SB)); P(Ord(SI)); P(Ord(S8));
  Writeln(SizeOf(Ord(B)), SizeOf(Ord(S)), SizeOf(Ord(W)), SizeOf(Ord(M)), SizeOf(Ord(I)), SizeOf(Ord(C)), SizeOf(Ord(L)),
    SizeOf(Ord(U)), SizeOf(Ord(Ch)), SizeOf(Ord(AC)), SizeOf(Ord(E)), SizeOf(Ord(G)), SizeOf(Ord(Bo)), SizeOf(Ord(BB)),
    SizeOf(Ord(WB)), SizeOf(Ord(LB)), SizeOf(Ord(ES)), SizeOf(Ord(SB)), SizeOf(Ord(SI)), SizeOf(Ord(S8)));
  V := Ord(B); Write(VarType(V), ' ');
  V := Ord(S); Write(VarType(V), ' ');
  V := Ord(W); Write(VarType(V), ' ');
  V := Ord(M); Write(VarType(V), ' ');
  V := Ord(C); Write(VarType(V), ' ');
  V := Ord(L); Write(VarType(V), ' ');
  V := Ord(Ch); Write(VarType(V), ' ');
  V := Ord(AC); Write(VarType(V), ' ');
  V := Ord(E); Write(VarType(V), ' ');
  V := Ord(G); Write(VarType(V), ' ');
  V := Ord(Bo); Write(VarType(V), ' ');
  V := Ord(BB); Write(VarType(V), ' ');
  V := Ord(WB); Write(VarType(V), ' ');
  V := Ord(LB); Writeln(VarType(V));
  V := Ord(B) + 1; Write(VarType(V), ' ');
  V := Ord(W) + 1; Write(VarType(V), ' ');
  V := Ord('A') + W; Write(VarType(V), ' ');
  V := Ord(True); Write(VarType(V), ' ');
  V := Ord('A'); Writeln(VarType(V));
  P(Ord(5)); P(Ord(300)); P(Ord(5000000000)); P(Ord(Int64(5))); P(Ord(Byte(5))); P(Ord('A')); P(Ord(eB)); P(Ord(True));
  Writeln(Ord(L), ' ', Ord(U), ' ', Ord(S8), ' ', Ord(5000000000), ' ', SizeOf(Ord(5000000000)), ' ', SizeOf(Ord(Int64(5))));
  N := Ord(L);
  Writeln(N, ' ', Ord(L) + 1, ' ', Ord(L) div 2, ' ', Ord(Bo), ' ', Ord(LB));
  Writeln(TR1(Ord(B)).A, ' ', TR2(Ord(Ch)).A, ' ', TR1(Ord(E)).A, ' ', TR4(Ord(I)).A, ' ', TR2(Ord(W)).B, ' ', TR4(Ord(L)).D);
  E4 := d3; EV := v2; EW := w2; EN := n1;
  P(Ord(E4)); P(Ord(EV)); P(Ord(EW)); P(Ord(EN));
  V := Ord(E4); Write(VarType(V), ' ');
  V := Ord(EV); Write(VarType(V), ' ', V, ' ');
  V := Ord(EW); Write(VarType(V), ' ', V, ' ');
  V := Ord(EN); Write(VarType(V), ' ', V, ' ');
  V := Ord(G) + 0; Writeln(VarType(V));
  Writeln(SizeOf(E4), SizeOf(EV), SizeOf(EW), SizeOf(EN), ' ', SizeOf(Ord(E4)), SizeOf(Ord(EV)), SizeOf(Ord(EW)), SizeOf(Ord(EN)),
    ' ', TR1(Ord(E4)).A, ' ', TR1(Ord(EV)).A, ' ', TR2(Ord(EW)).B, ' ', TR2(Ord(EN)).B);
end.
(* Output:
Byte 200
ShortInt -5
Word 60000
SmallInt -300
Integer -7
Cardinal 4000000000
Integer 705032704
Integer -989331456
Word 65
Byte 66
ShortInt 2
SmallInt 256
ShortInt 1
Byte 255
Word 65535
Integer -1
ShortInt 2
Byte 7
Integer 8
Integer -294967295
11224444211211241144
17 16 18 2 19 3 18 17 16 18 16 17 18 3
19 19 19 16 18
ShortInt 5
SmallInt 300
Integer 705032704
ShortInt 5
ShortInt 5
ShortInt 65
ShortInt 1
ShortInt 1
705032704 -989331456 -294967295 705032704 4 4
705032704 705032705 352516352 1 -1
200 65 2 249 234 42
ShortInt 2
Byte 200
Word 40000
SmallInt -300
16 17 200 18 40000 2 -300 19
4122 1122 2 200 156 254
*)

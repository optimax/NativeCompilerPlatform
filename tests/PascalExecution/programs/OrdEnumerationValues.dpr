program OrdEnumerationValues;
{ Ord of an enumeration, a ByteBool, a WordBool and a LongBool in each context (TO-DO-PAS "Native Pascal: Ord of an
  Enumeration and of a ByteBool or WordBool as dcc64's"), as dcc64 37.0 types and computes it: its type, the least integer
  type that holds the enumeration's values, a signed one first, whatever its size (three values a ShortInt, 0..256 a
  SmallInt but a Word in a variant), a ByteBool's a Byte, a WordBool's a Word, a LongBool's an Integer, chooses among
  overloads, gives SizeOf, a variant's kind and a typecast to a record of its size, and its value widened to 8 bytes (an
  Int64's 255 of a ByteBool's True); where the argument is of its type's size, its value widened to 2 or 4 bytes is
  widened by the argument's own sign, an enumeration's of values from 0 without it, a ByteBool's or a WordBool's with it
  (Write(Ord(BB)) -1 of True, Ord(E) 144 of a three values' ShortInt holding 144): in Write, arithmetic, an Integer's,
  a Cardinal's and a Word's assignment, an Integer parameter, Inc of an Integer, and a comparison with an Integer or with
  a constant beyond its type (Ord(BB) = -1 True), while a comparison with a constant within its type compares its type's
  value (Ord(BB) = 255 True). Of globals and of a routine's locals. The expected output is dcc64's. }

{$APPTYPE CONSOLE}

uses System.Variants;

type
  TE = (eA, eB, eC);
{$Z2}
  TE2 = (fA, fB, fC);
{$Z4}
  TE4 = (dA, dB, dC);
{$Z1}
  TV = (v1 = 1, v2 = 200);
  TW = (w1 = 1, w2 = 40000);
  TN = (n1 = -300, n2 = 5);
  TS = (s1 = -5, s2 = 5);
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
  TR1 = packed record A: Byte; end;
  TR2 = packed record A, B: Byte; end;
  TR4 = packed record A, B, C, D: Byte; end;

procedure P(X: ShortInt); overload; begin Write('ShortInt ', X, '; '); end;
procedure P(X: Byte); overload; begin Write('Byte ', X, '; '); end;
procedure P(X: SmallInt); overload; begin Write('SmallInt ', X, '; '); end;
procedure P(X: Word); overload; begin Write('Word ', X, '; '); end;
procedure P(X: Integer); overload; begin Write('Integer ', X, '; '); end;
procedure P(X: Cardinal); overload; begin Write('Cardinal ', X, '; '); end;
procedure P(X: Int64); overload; begin Write('Int64 ', X, '; '); end;
procedure P(X: UInt64); overload; begin Write('UInt64 ', X, '; '); end;

procedure Q(X: Integer); begin Write('Q ', X, '; '); end;
procedure Q64(X: Int64); begin Write('Q64 ', X, '; '); end;

var
  E: TE; E2: TE2; E4: TE4; EV: TV; EW: TW; EN: TN; ES: TS; G: TBig;
  BB: ByteBool; WB: WordBool; LB: LongBool;
  V: Variant;
  I, J: Integer; L: Int64; C: Cardinal; W: Word; SI: ShortInt; BY: Byte;

procedure Show(const What: string; const VV: Variant);
begin
  Write(What, ' vt ', VarType(VV), ' ', VV, '; ');
end;

procedure Locals;
var
  LE: TE;
  LBB: ByteBool;
  LWB: WordBool;
  LI: Integer;
  LL: Int64;
begin
  PByte(@LE)^ := 200;
  LBB := True;
  LWB := True;
  LI := Ord(LE);
  LL := Ord(LE);
  WriteLn('locals ', Ord(LE), ' ', Ord(LBB), ' ', Ord(LWB), ' ', LI, ' ', LL, ' ', Ord(LBB) + 1, ' ', Ord(LWB) div 2, ' ', SizeOf(Ord(LWB)));
  LI := Ord(LBB);
  LL := Ord(LBB);
  Write('locals2 ', LI, ' ', LL, ' ', Ord(LBB) = -1, ' ', Ord(LBB) = 255, ' ', Ord(LE) = 200, ' ', Ord(LE) < 0, ' ');
  P(Ord(LE)); P(Ord(LBB)); Q(Ord(LWB)); Q64(Ord(LWB));
  WriteLn;
end;

begin
  PByte(@E)^ := 144; PWord(@E2)^ := $9090; PCardinal(@E4)^ := $90909090;
  EV := v2; EW := w2; EN := n1; ES := s1; G := b256;
  PByte(@BB)^ := $FF; PWord(@WB)^ := $FFFF; PCardinal(@LB)^ := $FFFFFFFF;
  WriteLn('write ', Ord(E), ' ', Ord(E2), ' ', Ord(E4), ' ', Ord(EV), ' ', Ord(EW), ' ', Ord(EN), ' ', Ord(ES), ' ', Ord(G), ' ',
    Ord(BB), ' ', Ord(WB), ' ', Ord(LB));
  P(Ord(E)); P(Ord(E2)); P(Ord(E4)); P(Ord(EV)); P(Ord(EW)); P(Ord(EN)); P(Ord(ES)); P(Ord(G)); P(Ord(BB)); P(Ord(WB)); P(Ord(LB));
  WriteLn;
  Q(Ord(E)); Q(Ord(E2)); Q(Ord(E4)); Q(Ord(EV)); Q(Ord(EW)); Q(Ord(EN)); Q(Ord(ES)); Q(Ord(G)); Q(Ord(BB)); Q(Ord(WB)); Q(Ord(LB));
  WriteLn;
  Q64(Ord(E)); Q64(Ord(E2)); Q64(Ord(E4)); Q64(Ord(EV)); Q64(Ord(EW)); Q64(Ord(EN)); Q64(Ord(ES)); Q64(Ord(G)); Q64(Ord(BB));
  Q64(Ord(WB)); Q64(Ord(LB));
  WriteLn;
  WriteLn('sizeof ', SizeOf(Ord(E)), SizeOf(Ord(E2)), SizeOf(Ord(E4)), SizeOf(Ord(EV)), SizeOf(Ord(EW)), SizeOf(Ord(EN)),
    SizeOf(Ord(ES)), SizeOf(Ord(G)), SizeOf(Ord(BB)), SizeOf(Ord(WB)), SizeOf(Ord(LB)));
  Show('E', Ord(E)); Show('E2', Ord(E2)); Show('E4', Ord(E4)); Show('EV', Ord(EV)); Show('EW', Ord(EW)); Show('EN', Ord(EN));
  WriteLn;
  Show('ES', Ord(ES)); Show('G', Ord(G)); Show('BB', Ord(BB)); Show('WB', Ord(WB)); Show('LB', Ord(LB));
  WriteLn;
  V := Ord(E); Write('V ', VarType(V), ' ', V, '; ');
  V := Ord(G); Write(VarType(V), ' ', V, '; ');
  V := Ord(BB); Write(VarType(V), ' ', V, '; ');
  V := Ord(WB); WriteLn(VarType(V), ' ', V);
  WriteLn('rec ', TR1(Ord(E)).A, ' ', TR1(Ord(E2)).A, ' ', TR1(Ord(E4)).A, ' ', TR1(Ord(EV)).A, ' ', TR2(Ord(EW)).B, ' ',
    TR2(Ord(EN)).B, ' ', TR2(Ord(G)).B, ' ', TR1(Ord(BB)).A, ' ', TR2(Ord(WB)).B, ' ', TR4(Ord(LB)).D);
  WriteLn('add ', Ord(E) + 0, ' ', Ord(E2) + 0, ' ', Ord(E4) + 0, ' ', Ord(G) + 0, ' ', Ord(BB) + 0, ' ', Ord(WB) + 0, ' ',
    Ord(LB) + 0);
  WriteLn('div ', Ord(E) div 2, ' ', Ord(E2) div 2, ' ', Ord(E4) div 2, ' ', Ord(ES) div 2, ' ', Ord(BB) div 2, ' ',
    Ord(WB) div 2, ' ', Ord(LB) div 2);
  WriteLn('neg ', -Ord(E), ' ', -Ord(ES), ' ', -Ord(BB), ' ', -Ord(WB), ' mul ', Ord(E) * 2, ' ', Ord(BB) * 2, ' ', Ord(WB) * 2);
  Show('addv E', Ord(E) + 0); Show('G', Ord(G) + 0); Show('BB', Ord(BB) + 0); Show('WB', Ord(WB) + 0); Show('ES', Ord(ES) + 0);
  WriteLn;
  I := Ord(E); Write('int ', I, ' '); I := Ord(ES); Write(I, ' '); I := Ord(BB); Write(I, ' '); I := Ord(WB); Write(I, ' ');
  I := Ord(E4); WriteLn(I);
  L := Ord(E); Write('int64 ', L, ' '); L := Ord(ES); Write(L, ' '); L := Ord(BB); Write(L, ' '); L := Ord(WB); Write(L, ' ');
  L := Ord(E4); Write(L, ' '); L := Ord(LB); WriteLn(L);
  C := Ord(E); Write('card ', C, ' '); C := Ord(BB); Write(C, ' '); C := Ord(WB); WriteLn(C);
  W := Ord(E); Write('word ', W, ' '); W := Ord(BB); Write(W, ' '); W := Ord(ES); WriteLn(W);
  SI := Ord(E); Write('short ', SI, ' '); BY := Ord(BB); WriteLn(BY);
  I := 0; Inc(I, Ord(BB)); Write('inc ', I, ' '); L := 0; Inc(L, Ord(WB)); WriteLn(L);
  I := 144; J := -112;
  WriteLn('E var ', Ord(E) = I, ' ', Ord(E) = J, ' ', Ord(E) < I, ' ', Ord(E) > 0, ' ', Ord(E) >= -128);
  I := -1; J := 255;
  WriteLn('BB var ', Ord(BB) = I, ' ', Ord(BB) = J, ' ', Ord(BB) > 254);
  L := 255;
  WriteLn('int64 cmp ', Ord(BB) = L, ' ', Ord(WB) = L, ' ', Ord(E) = L);
  SI := -112; BY := 255;
  WriteLn('narrow cmp ', Ord(E) = SI, ' ', Ord(BB) = BY);
  WriteLn('const ', Ord(eC), ' ', Ord(b256), ' ', Ord(n1), ' ', SizeOf(Ord(eC)), SizeOf(Ord(b0)), SizeOf(Ord(n1)),
    SizeOf(Ord(ByteBool(True))), SizeOf(Ord(WordBool(True))), SizeOf(Ord(LongBool(True))), ' ', Ord(ByteBool(True)), ' ',
    Ord(WordBool(True)), ' ', Ord(LongBool(True)));
  P(Ord(eC)); P(Ord(b256)); P(Ord(v2)); P(Ord(ByteBool(True))); P(Ord(WordBool(True)));
  WriteLn;
  Show('ceC', Ord(eC)); Show('cb256', Ord(b256)); Show('cBB', Ord(ByteBool(True)));
  WriteLn;
  Locals;
end.
(* Output:
write 144 -112 -112 200 40000 -300 -5 256 -1 -1 -1
ShortInt -112; ShortInt -112; ShortInt -112; Byte 200; Word 40000; SmallInt -300; ShortInt -5; SmallInt 256; Byte 255; Word 65535; Integer -1; 
Q 144; Q -112; Q -112; Q 200; Q 40000; Q -300; Q -5; Q 256; Q -1; Q -1; Q -1; 
Q64 -112; Q64 -112; Q64 -112; Q64 200; Q64 40000; Q64 -300; Q64 -5; Q64 256; Q64 255; Q64 65535; Q64 -1; 
sizeof 11112212124
E vt 16 -112; E2 vt 16 -112; E4 vt 16 -112; EV vt 17 200; EW vt 18 40000; EN vt 2 -300; 
ES vt 16 -5; G vt 18 256; BB vt 17 255; WB vt 18 65535; LB vt 3 -1; 
V 16 -112; 18 256; 17 255; 18 65535
rec 144 144 144 200 156 254 1 255 255 255
add 144 -112 -112 256 -1 -1 -1
div 72 -56 -56 -2 2147483647 2147483647 0
neg -144 5 1 1 mul 288 -2 -2
addv E vt 3 144; G vt 19 256; BB vt 19 4294967295; WB vt 19 4294967295; ES vt 3 -5; 
int 144 -5 -1 -1 -112
int64 -112 -5 255 65535 -112 -1
card 144 4294967295 4294967295
word 144 65535 65531
short -112 255
inc -1 65535
E var TRUE FALSE FALSE FALSE TRUE
BB var TRUE FALSE TRUE
int64 cmp TRUE FALSE FALSE
narrow cmp TRUE TRUE
const 2 256 -300 122124 255 65535 -1
ShortInt 2; SmallInt 256; Byte 200; Byte 255; Word 65535; 
ceC vt 16 2; cb256 vt 18 256; cBB vt 17 255; 
locals 200 -1 -1 200 -56 0 2147483647 2
locals2 -1 255 TRUE TRUE TRUE TRUE ShortInt -56; Byte 255; Q -1; Q64 65535; 
*)
